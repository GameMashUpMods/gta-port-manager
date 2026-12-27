// Where the games are. Only looks; the player can always pick a folder instead.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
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

    /// <summary>Whether the file is of an older version than this one. A file without a version is not called old.</summary>
    public static bool Older(string file, string version)
    {
        var f = FileVersionInfo.GetVersionInfo(file); var own = f.FileMajorPart + "." + f.FileMinorPart + "." + f.FileBuildPart + "." + f.FilePrivatePart;
        return own != "0.0.0.0" && Zips.Compare(own, version) < 0;
    }

    /// <summary>OpenIV.exe, null when it is not installed.</summary>
    public static string OpenIv()
    {
        var dir = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenIV", "InstallLocation", null) as string;
        var exe = string.IsNullOrEmpty(dir) ? null : Path.Combine(dir, "OpenIV.exe"); return File.Exists(exe) ? exe : null;
    }

    /// <summary>The newest Script Hook V zip in the Downloads folder that is whole and not older than this version; null when there is none.</summary>
    public static string HookZip(string downloads, string version)
    {
        if (!Directory.Exists(downloads)) return null;
        Func<FileInfo, string> v = f => Regex.Match(f.Name, HookName).Groups[1].Value;
        return new DirectoryInfo(downloads).GetFiles("ScriptHookV_*.zip").Where(f => v(f) != "" && (version == "" || Zips.Compare(v(f), version) >= 0) && Whole(f.FullName))
            .OrderByDescending(v, Comparer<string>.Create(Zips.Compare)).ThenByDescending(f => f.LastWriteTimeUtc).Select(f => f.FullName).FirstOrDefault();
    }
    public const string HookName = @"ScriptHookV_(\d+(\.\d+){1,3})[_. ]";
    static bool Whole(string zip)
    {
        try { using (var z = ZipFile.OpenRead(zip)) return z.GetEntry("bin/ScriptHookV.dll") != null && z.GetEntry("bin/dinput8.dll") != null; } catch (InvalidDataException) { return false; } catch (IOException) { return false; }  // still downloading
    }

    public static string Downloads()
    {
        var d = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}", null) as string;
        return d ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }
}

/// <summary>CodeWalker.Core, the library the converters read and write GTA's files with. It is not ours to pass on, so the player downloads it like Script Hook V.
/// "Install requirements" downloads it from nuget.org, or the player does and leaves it in the Downloads folder. No other version than the tested one is taken.</summary>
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
                using (var s = f.OpenRead()) if (Take(s, dll)) return dll;
            }
            catch (InvalidDataException) { }  // still downloading, or something else with that name
            catch (IOException) { }
        return null;
    }
    public const string Package = "codewalker.core.1.0.3.nupkg";
    /// <summary>Downloads the package into this folder and takes the dll out of it.</summary>
    public static void Get(string kept, string folder)
    {
        var m = Updates.Download(Page, 16 << 20); if (!Take(m, Path.Combine(kept, "CodeWalker.Core.dll"))) throw new Refused("The download of CodeWalker.Core is not the file that was expected. It was thrown away.");
        Directory.CreateDirectory(folder); File.WriteAllBytes(Path.Combine(folder, Package), m.ToArray());
    }
    /// <summary>The file the player picked: the package, or the dll out of it. False when it is something else.</summary>
    public static bool Pick(string file, string kept)
    {
        var dll = Path.Combine(kept, "CodeWalker.Core.dll"); if (new FileInfo(file).Length > 16 << 20) return false;
        try { using (var s = File.OpenRead(file)) return Take(s, dll); } catch (InvalidDataException) { }
        var b = File.ReadAllBytes(file); if (!Fits(b)) return false; Directory.CreateDirectory(kept); File.WriteAllBytes(dll, b); return true;
    }
    static bool Take(Stream package, string dll)
    {
        using (var z = new ZipArchive(package, ZipArchiveMode.Read))
        {
            var e = z.GetEntry("lib/netstandard2.0/CodeWalker.Core.dll"); if (e == null || e.Length > 16 << 20) return false;
            var m = new MemoryStream(); using (var s = e.Open()) s.CopyTo(m); if (!Fits(m.ToArray())) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(dll)); File.WriteAllBytes(dll, m.ToArray()); return true;
        }
    }
    static bool Fits(byte[] b) { return Hash(b) == Sha; }
    public static string Hash(byte[] b) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }
}

/// <summary>The zip the player chose for each port. A zip is opened once; after that only its size and time are looked at.</summary>
public class Zips
{
    readonly Dictionary<string, string> chosen; readonly Dictionary<string, Package> seen = new Dictionary<string, Package>();
    public Zips(Dictionary<string, string> chosen) { this.chosen = chosen; }

    /// <summary>null when none was chosen, or when it is not there any more.</summary>
    public Package Get(string id)
    {
        string zip; if (!chosen.TryGetValue(id, out zip) || !File.Exists(zip)) return null;
        var p = Look(new FileInfo(zip)); return p != null && p.id == id ? p : null;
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
