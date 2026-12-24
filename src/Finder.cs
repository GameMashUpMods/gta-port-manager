// Where the games are. Only looks; the player can always pick a folder instead.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public static class Finder
{
    public static bool IsGta(string dir)
    {
        return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "GTA5.exe")) && File.Exists(Path.Combine(dir, @"update\update.rpf")) && !File.Exists(Path.Combine(dir, "GTA5_Enhanced.exe"));
    }
    public static bool IsGame(string dir, Port p) { return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, p.game.file.Replace('/', '\\'))); }

    /// <summary>The folder of every game Steam, Epic, GOG and Rockstar know of on this PC.</summary>
    public static List<string> Games()
    {
        var found = new List<string>();
        Try(() =>
        {
            var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string; if (steam == null) return;
            var libs = new List<string> { steam }; var list = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
            if (File.Exists(list)) libs.AddRange(Regex.Matches(File.ReadAllText(list), "\"path\"\\s+\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value.Replace(@"\\", @"\")));
            foreach (var l in libs) Below(found, Path.Combine(l, @"steamapps\common"));
        });
        Try(() =>
        {
            foreach (var f in Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests"), "*.item"))
                Try(() => { object dir; if (Json.Read<Dictionary<string, object>>(f).TryGetValue("InstallLocation", out dir)) found.Add((string)dir); });
        });
        Try(() => { var dir = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Rockstar Games\Grand Theft Auto V", "InstallFolder", null) as string; if (dir != null) found.Add(dir); });
        Try(() => Below(found, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"GOG Galaxy\Games")));
        return found.Select(f => Path.GetFullPath(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    static void Below(List<string> to, string dir) { if (Directory.Exists(dir)) to.AddRange(Directory.GetDirectories(dir)); }
    static void Try(Action a) { try { a(); } catch (Exception) { } }  // a launcher that is not there, or keeps its list differently: the player picks the folder

    public static string Downloads()
    {
        var d = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}", null) as string;
        return d ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }
}

/// <summary>CodeWalker.Core, the library the converters read and write GTA's files with. It is not ours to pass on, so the player downloads it like Script Hook V.
/// The program only looks for the downloaded package in the Downloads folder, and takes no other version than the tested one.</summary>
public static class CodeWalker
{
    public const string Page = "https://www.nuget.org/api/v2/package/CodeWalker.Core/1.0.3";
    public static string Sha = "80404bb376be56633f4c72e210d8d2c7bc448b7e8ef62f2c6f2361ad04c1037c";  // of the dll in it; the tests put in another one

    /// <summary>The dll in the program's own folder, taken out of the package if it is not there yet; null when the player still has to get it.</summary>
    public static string Find(string downloads, string kept)
    {
        var dll = Path.Combine(kept, "CodeWalker.Core.dll"); if (File.Exists(dll) && Fits(File.ReadAllBytes(dll))) return dll;
        if (!Directory.Exists(downloads)) return null;
        foreach (var f in new DirectoryInfo(downloads).GetFiles("codewalker.core*").Where(f => f.Length < 16 << 20))
            try
            {
                using (var z = ZipFile.OpenRead(f.FullName))
                {
                    var e = z.GetEntry("lib/netstandard2.0/CodeWalker.Core.dll"); if (e == null || e.Length > 16 << 20) continue;
                    var m = new MemoryStream(); using (var s = e.Open()) s.CopyTo(m); if (!Fits(m.ToArray())) continue;
                    Directory.CreateDirectory(kept); File.WriteAllBytes(dll, m.ToArray()); return dll;
                }
            }
            catch (InvalidDataException) { }  // still downloading, or something else with that name
            catch (IOException) { }
        return null;
    }
    static bool Fits(byte[] b) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant() == Sha; }
}

/// <summary>Watches the Downloads folder. A zip is opened once; after that only its size and time are looked at.</summary>
public class Zips
{
    readonly string folder; readonly Dictionary<string, Package> seen = new Dictionary<string, Package>(); readonly List<string> dropped = new List<string>();
    public Zips(string folder) { this.folder = folder; }
    public void Add(string zip) { dropped.Add(zip); }

    /// <summary>The newest zip of a port: the highest version, then the latest file.</summary>
    public Package Newest(string id)
    {
        var files = (Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles("*.zip") : new FileInfo[0]).Concat(dropped.Select(d => new FileInfo(d))).Where(f => f.Exists);
        return files.OrderByDescending(f => f.LastWriteTimeUtc).Select(Look).Where(p => p != null && p.id == id).OrderByDescending(p => p, Comparer<Package>.Create((a, b) => Compare(a.version, b.version))).FirstOrDefault();
    }
    Package Look(FileInfo f)
    {
        var key = f.FullName + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; Package p;
        if (!seen.TryGetValue(key, out p)) seen[key] = p = Package.Peek(f.FullName);
        return p;
    }
    static Version Full(Version v) { return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0)); }  // 1.0 and 1.0.0 are the same
    public static int Compare(string a, string b)
    {
        Version x, y; return Version.TryParse(a, out x) && Version.TryParse(b, out y) ? Full(x).CompareTo(Full(y)) : string.CompareOrdinal(a, b);
    }
}
