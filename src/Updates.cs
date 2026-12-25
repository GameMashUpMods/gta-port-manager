// Asks one online text file what the newest versions are. It is the ports.json of the newest release, so there is only one file to keep up to date.
// Then reads the public page of Script Hook V for its newest version: a GTA update makes the old one stop working.
// Only looks: nothing is downloaded or replaced, and nothing about the player is sent. Of the online file only versions, news and links to our own pages and the makers' sites are used.
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>The part of ports.json about the program itself.</summary>
public class About { public string version = "", page = ""; public string[] news = { }; }

public static class Updates
{
    public const string Mine = Build.Version;
    const int Most = 256 * 1024;

    /// <summary>Throws when there is no connection or the answer makes no sense.</summary>
    public static Catalogue Ask(string address)
    {
        var c = Json.Parse<Catalogue>(Fetch(address)); Version v;
        if (c.manager == null || !Version.TryParse(c.manager.version, out v) || c.ports == null) throw new InvalidDataException("the update file holds no version");
        c.manager.page = Page(c.manager.page); c.manager.news = (c.manager.news ?? new string[0]).Where(t => t != null).Take(8).Select(t => t.Length > 160 ? t.Substring(0, 160) + "…" : t).ToArray();
        c.ports = c.ports.Where(p => p != null && Version.TryParse(p.version, out v)).ToArray(); foreach (var p in c.ports) p.page = Page(p.page);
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
    static string Page(string s) { return s != null && Catalogue.Ours(s) ? s : ""; }  // a link from the net leads to our own pages or nowhere
}
