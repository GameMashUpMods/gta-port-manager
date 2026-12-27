// The catalogue (ports.json), the rules for file names, and a port's zip.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

/// <summary>Something the player can be told in plain words. Everything else is a fault of the program or the disk.</summary>
public class Refused : Exception { public Refused(string say) : base(say) { } }

public class Game { public string name = "", file = ""; }

public class Port
{
    public string id = "", name = "", text = "", version = "", page = "", pack = "", zip = "", sha = "";  // zip: where its file is in our releases, sha: its check sum
    public Game game = new Game();
    public string[] files = { }, settings = { }, written = { }, shots = { };  // shots: the names of the photos in media\(id)
    public Dictionary<string, int> limits = new Dictionary<string, int>();

    /// <summary>The name of its zip, to know what to look for. Empty when it cannot be downloaded by the program.</summary>
    [ScriptIgnore] public string File { get { return zip.Substring(zip.LastIndexOf('/') + 1); } }
    /// <summary>Only a zip of our own releases with a check sum is downloaded. Otherwise there is just the page.</summary>
    public void Tidy() { if (zip == null || sha == null || !zip.StartsWith(Updates.Home) || !Regex.IsMatch(zip, @"/[\w.-]+\.zip$") || !Regex.IsMatch(sha, "^[0-9a-f]{64}$")) zip = sha = ""; }

    public IEnumerable<string> All { get { return files.Concat(settings).Concat(written); } }
}

/// <summary>Where the makers of the other programs keep their newest version. In ports.json, so that a moved page is put right for everybody at once.</summary>
public class Links
{
    public string hook = "https://www.dev-c.com/gtav/scripthookv/", openiv = "https://openiv.com/WebIV/guest.php?get=1";
    public bool Good { get { return hook != null && openiv != null && hook.StartsWith("https://www.dev-c.com/") && openiv.StartsWith("https://openiv.com/"); } }  // the makers' own sites, nowhere else
}

public class Catalogue
{
    /// <summary>Links lead to Nexus or to our own GitHub, nowhere else.</summary>
    public static bool Ours(string page) { return page.StartsWith("https://www.nexusmods.com/") || page.StartsWith("https://github.com/GameMashUpMods/"); }
    public About manager = new About(); public Links links = new Links(); public string updates = ""; public Port[] ports = { };

    public static Catalogue Read(string file)
    {
        Catalogue c;
        try { c = Json.Read<Catalogue>(file); }
        catch (Exception x) { throw new Refused("ports.json cannot be read: " + x.Message); }
        if (c.updates != "" && !c.updates.StartsWith("https://")) throw new Refused("ports.json: the address for updates must begin with https://");
        if (c.manager.page != "" && !Ours(c.manager.page)) throw new Refused("ports.json: the page of the manager is not on nexusmods.com or our GitHub");
        if (c.links == null || !c.links.Good) throw new Refused("ports.json: the links to Script Hook V and OpenIV must lead to their makers' sites");
        var all = c.ports; foreach (var p in all)
        {
            if (!Regex.IsMatch(p.id, @"^[a-z0-9_]+$") || all.Count(q => q.id == p.id) > 1) throw new Refused("ports.json: each port needs its own id of small letters and digits, not \"" + p.id + "\"");
            p.Tidy(); if (p.files.Length == 0) throw new Refused("ports.json: " + p.id + " lists no files");
            if (!Regex.IsMatch(p.pack, @"^[a-z0-9_]*$")) throw new Refused("ports.json: " + p.id + " has a wrong pack name");
            if (p.page != "" && !Ours(p.page)) throw new Refused("ports.json: the page of " + p.id + " is not on nexusmods.com or our GitHub");
            foreach (var f in p.All)
            {
                Names.Check(f.TrimEnd('/').Replace('*', 'x'));
                if (f.Contains("*") && (f.EndsWith("/") || f.LastIndexOf('/') > f.IndexOf('*'))) throw new Refused("ports.json: * is only for file names, not folders: " + f);
                if (Regex.IsMatch(f, @"^\*|(^|/)update\.rpf$", RegexOptions.IgnoreCase)) throw new Refused("ports.json: no port can own " + f);
            }
        }
        return c;
    }
}

public static class Json
{
    static readonly JavaScriptSerializer S = new JavaScriptSerializer();
    public static T Read<T>(string file) { return Parse<T>(File.ReadAllText(file, Encoding.UTF8)); }
    public static T Parse<T>(string text) { var v = S.Deserialize<T>(text); if (v == null) throw new InvalidDataException("empty"); return v; }

    /// <summary>The old file stays whole until the new one is safely on the disk.</summary>
    public static void Write(string file, object value)
    {
        var fresh = file + ".new"; var b = Encoding.UTF8.GetBytes(S.Serialize(value));
        using (var f = new FileStream(fresh, FileMode.Create)) { f.Write(b, 0, b.Length); f.Flush(true); }
        if (File.Exists(file)) File.Replace(fresh, file, null); else File.Move(fresh, file);
    }
}

/// <summary>File names are always written with / and start at the GTA folder.</summary>
public static class Names
{
    static readonly Regex Device = new Regex(@"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase);

    public static void Check(string rel)
    {
        foreach (var part in rel.Split('/'))
            if (part == "" || part.EndsWith(".") || part.EndsWith(" ") || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Device.IsMatch(part))
                throw new Refused("A file name in it is not allowed: \"" + rel + "\". Nothing was installed.");
    }

    public static bool Match(IEnumerable<string> patterns, string rel)
    {
        return patterns.Any(p => Regex.IsMatch(rel, "^" + Regex.Escape(p).Replace(@"\*", "[^/]*") + (p.EndsWith("/") ? ".+" : "") + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    }

    /// <summary>The files that are there and belong to these patterns. Looks only where the patterns point.</summary>
    public static List<string> Find(string root, IEnumerable<string> patterns)
    {
        var hit = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in patterns)
        {
            var cut = p.LastIndexOf('/') + 1; var dir = Path.Combine(root, p.Substring(0, cut).Replace('/', '\\')); var name = p.Substring(cut);
            if (!Directory.Exists(dir)) continue;
            foreach (var f in Directory.GetFiles(dir, name == "" ? "*" : name, name == "" ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
            {
                var rel = Rel(root, f);
                if (Match(new[] { p }, rel)) hit.Add(rel);
            }
        }
        return hit.ToList();
    }

    public static string Rel(string root, string file) { return file.Substring(root.TrimEnd('\\').Length + 1).Replace('\\', '/'); }
    public static List<string> Under(string root) { return !Directory.Exists(root) ? new List<string>() : Directory.GetFiles(root, "*", SearchOption.AllDirectories).Select(f => Rel(root, f)).ToList(); }
}

/// <summary>A port's zip. PACKAGE.md says how it must look.</summary>
public class Package
{
    public string id = "", version = "", converter = "";
    [ScriptIgnore] public string zip;

    /// <summary>null when it is not one of our zips, or not completely downloaded yet.</summary>
    public static Package Peek(string zip)
    {
        try
        {
            using (var z = ZipFile.OpenRead(zip))
            {
                var e = z.GetEntry("port.json");
                if (e == null || e.Length > 65536) return null;
                using (var r = new StreamReader(e.Open(), Encoding.UTF8))
                {
                    var buf = new char[65536]; var p = Json.Parse<Package>(new string(buf, 0, r.ReadBlock(buf, 0, buf.Length)));
                    if (p.id == "" || p.version == "" || !Regex.IsMatch(p.converter, @"^([\w-]+\.(exe|cmd))?$")) return null;
                    p.zip = zip; return p;
                }
            }
        }
        catch (Exception) { return null; }  // half a download, a locked file, another kind of file: simply not a port
    }

    /// <summary>Every name is checked before the first file is written.</summary>
    public void Unpack(string to)
    {
        using (var z = ZipFile.OpenRead(zip))
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); long total = 0;
            foreach (var e in z.Entries)
            {
                var rel = e.FullName.Replace('\\', '/');
                Names.Check(rel.EndsWith("/") ? rel.Substring(0, rel.Length - 1) : rel);
                if (!seen.Add(rel)) throw new Refused("The zip holds the same file twice: \"" + rel + "\". Nothing was installed.");
                total += e.Length;
            }
            Disk.Need(to, total);
            Directory.CreateDirectory(to); var root = Path.GetFullPath(to).TrimEnd('\\') + "\\"; var buf = new byte[1 << 20];
            foreach (var e in z.Entries)
            {
                var full = Path.GetFullPath(Path.Combine(root, e.FullName.Replace('/', '\\')));
                if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new Refused("The zip points outside its folder. Nothing was installed.");
                if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) { Directory.CreateDirectory(full); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(full)); long left = e.Length;
                using (var i = e.Open()) using (var o = new FileStream(full, FileMode.CreateNew))
                    for (int n; (n = i.Read(buf, 0, buf.Length)) > 0; ) { if ((left -= n) < 0) throw new Refused("The zip is damaged. Download it again."); o.Write(buf, 0, n); }
                if (left != 0) throw new Refused("The zip is damaged. Download it again.");
            }
        }
    }
}

public static class Disk
{
    public static void Need(string where, long bytes)
    {
        var d = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(where)));
        if (d.AvailableFreeSpace < bytes + (200L << 20)) throw new Refused(string.Format("Not enough room on drive {0} {1:0.0} GB are needed.", d.Name, (bytes + (200L << 20)) / 1e9));
    }
}
