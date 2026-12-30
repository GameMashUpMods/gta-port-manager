// The two settings files all ports share. They are inside OpenIV's copy of GTA's archive, mods\update\update.rpf:
//   dlclist.xml     one line for each add-on pack
//   gameconfig.xml  how much room the game keeps for models and the like
// New text is written behind the end of the archive and then two small entries are pointed at it. So undoing is exact:
// put the two entries back and cut the end off.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public class Edit { public long pos; public string old, now; }

/// <summary>What was changed in the archive. Saved before the change is made.</summary>
public class SharedNote
{
    public bool placed, line; public List<string> packs = new List<string>(); public string toc; public long length, time;
    public List<Edit> edits = new List<Edit>(); public Dictionary<string, int[]> limits = new Dictionary<string, int[]>();
}

/// <summary>Just enough of GTA's archive format (RPF7) to change a text file in an archive that is not encrypted.</summary>
public class Rpf : IDisposable
{
    public const string List = "common/data/dlclist.xml", Config = "common/data/gameconfig.xml";
    public class Unreadable : Exception { public Unreadable(string s) : base(s) { } }
    readonly FileStream f; readonly byte[] toc; readonly int count;

    public Rpf(string path, bool write)
    {
        f = new FileStream(path, FileMode.Open, write ? FileAccess.ReadWrite : FileAccess.Read, write ? FileShare.None : FileShare.ReadWrite | FileShare.Delete);
        try
        {
            var h = At(0, 16); count = BitConverter.ToInt32(h, 4); var names = BitConverter.ToInt32(h, 8); var lockKind = BitConverter.ToUInt32(h, 12);
            if (BitConverter.ToUInt32(h, 0) != 0x52504637) throw new Unreadable("not an archive of GTA V");
            if (lockKind != 0x4E45504F && lockKind != 0) throw new Unreadable("encrypted");
            if (count < 1 || names < 0 || 16 + count * 16L + names > f.Length) throw new Unreadable("damaged");
            toc = At(0, 16 + count * 16 + names);
        }
        catch { f.Dispose(); throw; }
    }
    public void Dispose() { f.Dispose(); }

    public static bool Readable(string path)
    {
        if (!File.Exists(path)) return false;
        try { using (var r = new Rpf(path, false)) { r.Read(List); r.Read(Config); return true; } } catch (Unreadable) { return false; }
    }

    byte[] At(long pos, int n)
    {
        var b = new byte[n]; f.Position = pos;
        for (int i = 0, k; i < n; i += k) if ((k = f.Read(b, i, n - i)) == 0) throw new Unreadable("damaged");
        return b;
    }
    uint U32(int entry, int at) { return BitConverter.ToUInt32(toc, 16 + entry * 16 + at); }
    int U24(int entry, int at) { var p = 16 + entry * 16 + at; return toc[p] | toc[p + 1] << 8 | toc[p + 2] << 16; }
    bool Folder(int entry) { return U32(entry, 4) == 0x7FFFFF00; }
    string Name(int entry)
    {
        var a = 16 + count * 16 + (Folder(entry) ? (int)U32(entry, 0) : BitConverter.ToUInt16(toc, 16 + entry * 16));
        var z = a < toc.Length && a > 0 ? Array.IndexOf(toc, (byte)0, a) : -1;
        if (z < 0) throw new Unreadable("damaged");
        return Encoding.UTF8.GetString(toc, a, z - a);
    }
    int Entry(string path)
    {
        var at = 0;
        foreach (var part in path.Split('/'))
        {
            if (!Folder(at)) throw new Unreadable("damaged");
            long first = U32(at, 8), n = U32(at, 12); if (first + n > count) throw new Unreadable("damaged");
            at = Enumerable.Range((int)first, (int)n).Where(i => Name(i).Equals(part, StringComparison.OrdinalIgnoreCase)).DefaultIfEmpty(-1).First();
            if (at < 0) throw new Unreadable(path + " is missing");
        }
        if (Folder(at)) throw new Unreadable("damaged");
        return at;
    }

    public string Read(string path)
    {
        var e = Entry(path); if (U32(e, 12) != 0 || (U24(e, 5) & 0x800000) != 0) throw new Unreadable(path + " is encrypted");
        int packed = U24(e, 2), size = (int)U32(e, 8); if (size < 0 || size > 50000000) throw new Unreadable("damaged");
        var b = At(U24(e, 5) * 512L, packed == 0 ? size : packed);
        if (packed != 0)
            try { using (var d = new DeflateStream(new MemoryStream(b), CompressionMode.Decompress)) using (var m = new MemoryStream()) { d.CopyTo(m); b = m.ToArray(); } }
            catch (InvalidDataException) { throw new Unreadable(path + " is damaged"); }
        var s = Encoding.UTF8.GetString(b);
        if (b.Length != size || !Encoding.UTF8.GetBytes(s).SequenceEqual(b)) throw new Unreadable(path + " is damaged");
        return s;  // byte for byte the same when written again, the mark at its start included
    }

    /// <summary>A check sum of the table of contents, with the given entries left out.</summary>
    public string Sum(IEnumerable<Edit> without)
    {
        var t = (byte[])toc.Clone(); foreach (var e in without) if (e.pos + 16 <= t.Length) Array.Clear(t, (int)e.pos, 16);
        using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(t));
    }
    public string Raw(long pos) { return pos + 16 <= toc.Length ? Convert.ToBase64String(toc, (int)pos, 16) : ""; }

    /// <summary>Writes the new texts behind the end, then points the entries at them. note is called with everything needed for the undo, before anything is written.</summary>
    public void Write(Dictionary<string, string> texts, Action<List<Edit>, string, long> note)
    {
        var tail = new MemoryStream(); var start = (f.Length + 511) / 512 * 512; var edits = new List<Edit>();
        foreach (var t in texts)
        {
            var e = Entry(t.Key); var raw = Encoding.UTF8.GetBytes(t.Value); var m = new MemoryStream();
            using (var d = new DeflateStream(m, CompressionLevel.Optimal, true)) d.Write(raw, 0, raw.Length);
            var block = (start + tail.Length) / 512; if (block >= 0x800000 || m.Length > 0xFFFFFF) throw new Refused("mods\\update\\update.rpf is too big for another change. Rebuild it with OpenIV.");
            var now = toc.Skip(16 + e * 16).Take(16).ToArray();
            for (int i = 0; i < 3; i++) { now[2 + i] = (byte)(m.Length >> 8 * i); now[5 + i] = (byte)(block >> 8 * i); }
            BitConverter.GetBytes(raw.Length).CopyTo(now, 8);
            edits.Add(new Edit { pos = 16 + e * 16, old = Raw(16 + e * 16), now = Convert.ToBase64String(now) });
            m.WriteTo(tail); tail.SetLength((tail.Length + 511) / 512 * 512); tail.Position = tail.Length;
        }
        note(edits, Sum(edits), f.Length); if (edits.Count == 0) return;
        f.Position = f.Length; f.Write(new byte[start - f.Length], 0, (int)(start - f.Length)); tail.WriteTo(f); f.Flush(true); Manager.Tick();
        foreach (var e in edits) { Put(e.pos, e.now); f.Flush(true); Manager.Tick(); }
    }
    void Put(long pos, string entry) { var b = Convert.FromBase64String(entry); f.Position = pos; f.Write(b, 0, 16); b.CopyTo(toc, (int)pos); }

    /// <summary>true when only our own change is in the archive and it is now byte for byte as before</summary>
    public bool Undo(SharedNote n)
    {
        if (f.Length < n.length || Sum(n.edits) != n.toc || n.edits.Any(e => Raw(e.pos) != e.old && Raw(e.pos) != e.now)) return false;
        foreach (var e in n.edits) Put(e.pos, e.old);
        f.Flush(true); Manager.Tick(); f.SetLength(n.length); f.Flush(true); return true;
    }
}

public static class Texts
{
    static string Line(string pack) { return @"[ \t]*<Item>\s*dlcpacks:[/\\]" + pack + @"[/\\]?\s*</Item>[ \t]*(\r?\n)?"; }
    public static bool Has(string list, string pack) { return Regex.IsMatch(list, Line(pack), RegexOptions.IgnoreCase); }
    public static string Drop(string list, string pack) { return Regex.Replace(list, Line(pack), "", RegexOptions.IgnoreCase); }
    public static string Add(string list, string pack)
    {
        var end = Regex.Match(list, @"[ \t]*</Paths>"); if (!end.Success) throw new Refused("dlclist.xml in mods\\update\\update.rpf looks different from what this program knows. Nothing was changed.");
        return list.Insert(end.Index, "\t\t<Item>dlcpacks:/" + pack + "/</Item>" + (list.Contains("\r\n") ? "\r\n" : "\n"));
    }

    static Match Limit(string config, string name)
    {
        var n = Regex.Escape(name); var m = Regex.Matches(config, "<PoolName>" + n + @"</PoolName>\s*<PoolSize\s+value=""(\d+)""|<" + n + @"\s+value=""(\d+)""");
        if (m.Count != 1) throw new Refused(name + " stands " + m.Count + " times in gameconfig.xml instead of once. Nothing was changed.");
        return m[0];
    }
    static Group Number(Match m) { return m.Groups[1].Success ? m.Groups[1] : m.Groups[2]; }
    public static int Get(string config, string name) { return int.Parse(Number(Limit(config, name)).Value); }
    public static string Set(string config, string name, int v) { var g = Number(Limit(config, name)); return config.Remove(g.Index, g.Length).Insert(g.Index, v.ToString()); }
}
