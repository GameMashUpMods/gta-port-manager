// Asks one online text file what the newest versions are. It is the ports.json of the newest release, so there is only one file to keep up to date.
// Then reads the public page of Script Hook V for its newest version: a GTA update makes the old one stop working.
// Looking changes nothing, and nothing about the player is sent. Of the online file only versions, a check sum, news and links to our own pages and the makers' sites are used.
// Only the button "Update now" replaces the program: with the zip of our own GitHub release, and only when it is exactly the file the check sum was made of.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>The part of ports.json about the program itself.</summary>
public class About { public string version = "", page = "", sha = ""; public string[] news = { }; }

public static class Updates
{
    public const string Mine = Build.Version;
    const int Most = 256 * 1024;

    /// <summary>Throws when there is no connection or the answer makes no sense.</summary>
    public static Catalogue Ask(string address)
    {
        var c = Json.Parse<Catalogue>(Fetch(address)); Version v;
        if (c.manager == null || !Version.TryParse(c.manager.version, out v) || c.ports == null) throw new InvalidDataException("the update file holds no version");
        c.manager.page = Page(c.manager.page); if (!Regex.IsMatch(c.manager.sha ?? "", "^[0-9a-f]{64}$") || !Regex.IsMatch(c.manager.version, @"^\d+(\.\d+)+$")) c.manager.sha = "";  // then there is only the link
        c.manager.news = (c.manager.news ?? new string[0]).Where(t => t != null).Take(8).Select(t => t.Length > 160 ? t.Substring(0, 160) + "…" : t).ToArray();
        c.ports = c.ports.Where(p => p != null && Version.TryParse(p.version, out v)).ToArray(); foreach (var p in c.ports) { p.page = Page(p.page); p.Tidy(); }
        if (c.links == null || !c.links.Good) c.links = new Links();
        return c;
    }
    /// <summary>The newest Script Hook V for GTA V Legacy, like "3889.0", from the name of the file its page offers. Throws when the page says none.</summary>
    public static string Hook(string page)
    {
        var m = Regex.Match(Fetch(page), "/" + Finder.HookName); if (!m.Success) throw new InvalidDataException("the page of Script Hook V names no version");
        return m.Groups[1].Value;
    }
    static string Fetch(string address)
    {
        var q = WebRequest.Create(address); q.Timeout = 10000; q.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.Reload);
        var h = q as HttpWebRequest; if (h != null) { h.UserAgent = "PortManager"; h.ReadWriteTimeout = 10000; h.AllowAutoRedirect = false; }
        using (var a = q.GetResponse()) using (var s = a.GetResponseStream())
        {
            if (h != null && ((HttpWebResponse)a).StatusCode != HttpStatusCode.OK) throw new InvalidDataException("the page has moved");
            var b = new byte[Most + 1]; int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k;
            if (n > Most) throw new InvalidDataException("the page is too big");
            return Encoding.UTF8.GetString(b, 0, n).TrimStart('\uFEFF');
        }
    }
    /// <summary>A whole file, not more than "most" bytes of it.</summary>
    public static MemoryStream Download(string address, int most)
    {
        var q = WebRequest.Create(address); q.Timeout = 30000; var h = q as HttpWebRequest; if (h != null) { h.UserAgent = "PortManager"; h.ReadWriteTimeout = 30000; }
        var m = new MemoryStream(); using (var a = q.GetResponse()) using (var s = a.GetResponseStream()) { var b = new byte[65536]; for (int n; (n = s.Read(b, 0, b.Length)) > 0 && m.Length < most; ) m.Write(b, 0, n); }
        return m;
    }
    /// <summary>The zip of a port into this folder, checked. Says how far it is, and stops when asked. Returns the file.</summary>
    public static string Fetch(Port p, string folder, Action<double> far, Func<bool> stop)
    {
        var file = Path.Combine(folder, p.File); var part = file + ".part"; Directory.CreateDirectory(folder); if (File.Exists(file) && Sum(file) == p.sha) return file;
        try
        {
            var q = WebRequest.Create(p.zip); q.Timeout = 30000; var h = q as HttpWebRequest; if (h != null) { h.UserAgent = "PortManager"; h.ReadWriteTimeout = 30000; }
            using (var a = q.GetResponse()) using (var s = a.GetResponseStream()) using (var o = File.Create(part))
            {
                var all = a.ContentLength; if (all > 0) Disk.Need(folder, all); var b = new byte[65536]; long done = 0;
                for (int n; (n = s.Read(b, 0, b.Length)) > 0; ) { if (stop()) throw new Refused("Stopped. Nothing was downloaded."); o.Write(b, 0, n); done += n; if (all > 0) far((double)done / all); }
            }
            if (Sum(part) != p.sha) throw new Refused("The download is not the file that was expected. It was thrown away. Try again later, or get it from the download page.");
            File.Delete(file); File.Move(part, file); return file;  // one with this name that was not whole
        }
        catch (WebException x) { throw new Refused(p.File + " could not be downloaded: " + x.Message + "\n\nTry again later, or get it from the download page."); }
        finally { File.Delete(part); }
    }
    static string Sum(string file) { using (var h = System.Security.Cryptography.SHA256.Create()) using (var s = File.OpenRead(file)) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }

    // ------------------------------------------------------------------------------------------------------- update now

    public static string Home = "https://github.com/GameMashUpMods/gta-port-manager/releases/download/";  // the tests put in another one
    const string Root = "Port Manager/", Exe = "PortManager.exe";

    /// <summary>The zip of a new version, checked.</summary>
    public static MemoryStream Get(About latest)
    {
        MemoryStream m; try { m = Download(Home + latest.version + "/PortManager_" + latest.version + ".zip", 64 << 20); }
        catch (WebException x) { throw new Refused("Version " + latest.version + " could not be downloaded: " + x.Message + "\n\nNothing was changed. Try again later, or get it from the download page."); }
        if (latest.sha == "" || CodeWalker.Hash(m.ToArray()) != latest.sha) throw new Refused("The download is not the file that was expected. It was thrown away and nothing was changed. Try again later, or get it from the download page.");
        return m;
    }
    /// <summary>Puts the files of the zip into the program's folder. Windows lets a running program be moved, not overwritten: the old files go aside until the next start.
    /// When one file cannot be replaced, all old ones come back.</summary>
    public static void Put(Stream zip, string folder)
    {
        string box = Aside(folder), fresh = Path.Combine(box, "new"), old = Path.Combine(box, "old"); if (Directory.Exists(box)) Directory.Delete(box, true);
        using (var z = new ZipArchive(zip, ZipArchiveMode.Read))
        {
            var files = z.Entries.Where(e => e.Name != "").ToList(); foreach (var e in files) { if (!e.FullName.StartsWith(Root)) throw new Refused("The new version is not packed as expected. Nothing was changed."); Names.Check(e.FullName.Substring(Root.Length)); }
            var names = files.Select(e => e.FullName.Substring(Root.Length)).OrderBy(n => n == Exe).ToList(); if (!names.Contains(Exe)) throw new Refused("The new version holds no program. Nothing was changed.");  // the program itself comes last
            Action<string, string> move = (a, b) => { Directory.CreateDirectory(Path.GetDirectoryName(b)); File.Move(a, b); }; var done = 0;
            try
            {
                foreach (var e in files) { var f = Path.Combine(fresh, e.FullName.Substring(Root.Length)); Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f); }
                foreach (var n in names) { var f = Path.Combine(folder, n); done++; if (File.Exists(f)) move(f, Path.Combine(old, n)); move(Path.Combine(fresh, n), f); }
            }
            catch
            {
                foreach (var n in names.Take(done)) { var f = Path.Combine(folder, n); if (!File.Exists(Path.Combine(fresh, n))) File.Delete(f); if (File.Exists(Path.Combine(old, n))) File.Move(Path.Combine(old, n), f); }
                Tidy(folder); throw;
            }
        }
    }
    static string Aside(string folder) { return Path.Combine(folder, "PortManager.update"); }
    /// <summary>At the start: throws the old version away. True when there was one.</summary>
    public static bool Tidy(string folder)
    {
        var box = Aside(folder); if (!Directory.Exists(box)) return false;
        try { Directory.Delete(box, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }  // still closing: the next start does it
        return true;
    }
    static string Page(string s) { return s != null && Catalogue.Ours(s) ? s : ""; }  // a link from the net leads to our own pages or nowhere
}
