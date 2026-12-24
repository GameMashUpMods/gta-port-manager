// cwtool: headless GTA V (Legacy, gen8) file helper on CodeWalker.Core 1.0.3 (official NuGet package by dexyfex),
// for the converters of our ports. For .NET Framework 4.8, which is part of Windows.
// CodeWalker.Core.dll is not ours to pass on and is not in the package: the player gets it, and PORT_CODEWALKER says where it is.
// Reads the user's own install; writes only the files it is told to.
//   cwtool key     <gtadir> <keyfile>                    derive the archive AES key from <gtadir>\GTA5.exe (cached)
//   cwtool find    <gtadir> <keyfile> <substr> [...]     list archive entries whose path contains every substr
//   cwtool extract <gtadir> <keyfile> <entry> <outdir> [--xml]   copy an entry out (and its CodeWalker XML)
//   cwtool xml2bin <file.xxx.xml> <outdir>               CodeWalker/Sollumz XML -> binary resource
//   cwtool bin2xml <file> <outdir>                       binary resource -> CodeWalker XML
//   cwtool mkrpf   <keyfile> <out.rpf> <srcdir>          new OPEN rpf with srcdir's tree (fails if out exists)
//   cwtool rpfls   <keyfile> <file.rpf>                  list an rpf's entries (nested rpfs included)
//   cwtool rpfget  <keyfile> <file.rpf> <innerpath> <outfile>
//   cwtool rpfput  <keyfile> <file.rpf> <innerdir> <file>   add/replace a file inside an existing rpf
//   cwtool open    <gtadir> <copy of update.rpf>         make it an OPEN archive whose dlclist.xml and gameconfig.xml are not encrypted
using System.Xml;
using CodeWalker.GameFiles;

static class P
{
    static void Key(string gta, string keyfile)
    {
        if (File.Exists(keyfile)) { GTA5Keys.LoadFromPath(gta, File.ReadAllText(keyfile).Trim()); return; }
        GTA5Keys.LoadFromPath(gta, null);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(keyfile)));
        File.WriteAllText(keyfile, Convert.ToBase64String(GTA5Keys.PC_AES_KEY));
    }

    static void KeyOnly(string keyfile)
    {
        // magic data only needs the AES key; the gta dir is not read when a key is given
        GTA5Keys.LoadFromPath(".", File.ReadAllText(keyfile).Trim());
    }

    static RpfManager Mgr(string gta)
    {
        var m = new RpfManager();
        m.Init(gta, s => { }, e => Console.Error.WriteLine("rpf: " + e));
        return m;
    }

    static RpfFile OpenRpf(string path)
    {
        var f = new RpfFile(Path.GetFullPath(path), Path.GetFileName(path));
        f.ScanStructure(s => { }, e => Console.Error.WriteLine("rpf: " + e));
        return f;
    }

    static IEnumerable<RpfEntry> AllEntries(RpfFile f)
    {
        foreach (var e in f.AllEntries) yield return e;
        if (f.Children != null)
            foreach (var c in f.Children)
                foreach (var e in AllEntries(c)) yield return e;
    }

    static RpfDirectoryEntry Dir(RpfFile f, string inner, bool create)
    {
        var d = f.Root;
        foreach (var part in inner.Replace('/', '\\').Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = d.Directories.FirstOrDefault(x => x.NameLower == part.ToLowerInvariant());
            if (next == null)
            {
                // descend into a nested rpf if the part names one
                var nf = d.Files.FirstOrDefault(x => x.NameLower == part.ToLowerInvariant() && x.NameLower.EndsWith(".rpf"));
                var child = nf == null ? null : f.Children?.FirstOrDefault(c => c.ParentFileEntry == nf);
                if (child != null) { f = child; next = child.Root; }
                else if (create) next = RpfFile.CreateDirectory(d, part);
                else throw new Exception("no directory " + part + " in " + d.Path);
            }
            d = next;
        }
        return d;
    }

    static void AddTree(RpfDirectoryEntry dir, string src)
    {
        foreach (var f in Directory.GetFiles(src).OrderBy(x => x))
            RpfFile.CreateFile(dir, Path.GetFileName(f), File.ReadAllBytes(f));
        foreach (var d in Directory.GetDirectories(src).OrderBy(x => x))
        {
            var name = Path.GetFileName(d);
            if (name.EndsWith(".rpf", StringComparison.OrdinalIgnoreCase))
            {
                var sub = RpfFile.CreateNew(dir, name);
                AddTree(sub.Root, d);
            }
            else AddTree(RpfFile.CreateDirectory(dir, name), d);
        }
    }

    // .NET Framework writes -0 as 0 and some floats with a 9th digit. The clips' rotations get their sign from these numbers, so the bones
    // are written again with the shortest text that gives the same float, as newer .NET does.
    static string Num(float v)
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        if (v == 0) return BitConverter.GetBytes(v)[3] == 0 ? "0" : "-0";
        for (var n = 6; n < 9; n++) { var t = ((double)v).ToString("G" + n, c); if (float.Parse(t, c) == v) return t; }
        return ((double)v).ToString("G9", c);
    }
    static string Exact(string xml, Skeleton sk)
    {
        int from = xml.IndexOf("<Bones>"), to = xml.IndexOf("</Bones>"); var bones = sk.Bones.Items; var part = xml.Substring(from, to - from);
        foreach (var tag in new[] { "Rotation", "Translation", "Scale", "TransformUnk" })
        {
            var i = 0;
            part = System.Text.RegularExpressions.Regex.Replace(part, "<" + tag + " [^/]*/>", m =>
            {
                var b = bones[i++];
                var v = tag == "Rotation" ? b.Rotation.ToArray() : tag == "Translation" ? b.Translation.ToArray() : tag == "Scale" ? b.Scale.ToArray() : b.TransformUnk.ToArray();
                return "<" + tag + string.Concat(v.Select((x, k) => " " + "xyzw"[k] + "=\"" + Num(x) + "\"")) + " />";
            });
            if (i != bones.Length) throw new Exception("the skeleton's XML does not fit its bones: " + tag);
        }
        return xml.Substring(0, from) + part + xml.Substring(to);
    }

    static int Main(string[] a)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            var f = Environment.GetEnvironmentVariable("PORT_CODEWALKER");
            return e.Name.StartsWith("CodeWalker.Core,") && File.Exists(f) ? System.Reflection.Assembly.LoadFrom(f) : null;
        };
        return Run(a);
    }

    static int Run(string[] a)
    {
        try
        {
            switch (a[0])
            {
                case "key":
                    Key(a[1], a[2]); Console.WriteLine("key ok"); break;
                case "find":
                {
                    Key(a[1], a[2]);
                    var m = Mgr(a[1]);
                    var subs = a.Skip(3).Select(s => s.ToLowerInvariant()).ToArray();
                    foreach (var e in m.AllRpfs.SelectMany(r => r.AllEntries))
                        if (e is RpfFileEntry && subs.All(s => e.Path.ToLowerInvariant().Contains(s)))
                            Console.WriteLine(e.Path);
                    break;
                }
                case "extract":
                {
                    Key(a[1], a[2]);
                    var m = Mgr(a[1]);
                    var e = m.GetEntry(a[3]) as RpfFileEntry ?? throw new Exception("not found: " + a[3]);
                    var data = e.File.ExtractFile(e);
                    Directory.CreateDirectory(a[4]);
                    File.WriteAllBytes(Path.Combine(a[4], e.Name), data);
                    if (a.Contains("--rsc") && e is RpfResourceFileEntry re)  // also a loadable RSC7 file with the stock version/flags
                    {
                        File.WriteAllBytes(Path.Combine(a[4], e.Name + ".rsc"), ResourceBuilder.AddResourceHeader(re, ResourceBuilder.Compress(data)));
                        Console.WriteLine($"rsc7 v{re.Version} sys {re.SystemFlags:X8} gfx {re.GraphicsFlags:X8}");
                    }
                    if (a.Contains("--xml"))
                    {
                        var xml = MetaXml.GetXml(e, data, out string fn, a[4]);
                        if (e.NameLower.EndsWith(".yft")) xml = Exact(xml, RpfFile.GetFile<YftFile>(e, data).Fragment.Drawable.Skeleton);
                        if (!string.IsNullOrEmpty(xml)) File.WriteAllText(Path.Combine(a[4], fn), xml);
                    }
                    Console.WriteLine($"extracted {e.Path} ({data.Length} bytes)");
                    break;
                }
                case "xml2bin":
                {
                    var fn = Path.GetFileName(a[1]);
                    var fmt = XmlMeta.GetXMLFormat(fn.ToLowerInvariant(), out int trim);
                    var doc = new XmlDocument(); doc.Load(a[1]);
                    // textures are read from <dir>\<name> (the folder bin2xml writes), as CodeWalker's ExploreForm import does
                    var stem = fn.Substring(0, fn.Length - trim);
                    var texdir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(a[1])), Path.GetFileNameWithoutExtension(stem));
                    var data = XmlMeta.GetData(doc, fmt, texdir);
                    if (data == null) throw new Exception("conversion failed (" + fmt + ")");
                    Directory.CreateDirectory(a[2]);
                    var outp = Path.Combine(a[2], fn.Substring(0, fn.Length - trim));
                    File.WriteAllBytes(outp, data);
                    Console.WriteLine($"{a[1]} -> {outp} ({fmt}, {data.Length} bytes)");
                    break;
                }
                case "bin2xml":
                {
                    var data = File.ReadAllBytes(a[1]);
                    var e = RpfFile.CreateResourceFileEntry(ref data, 0);
                    data = ResourceBuilder.Decompress(data);
                    e.Name = Path.GetFileName(a[1]); e.NameLower = e.Name.ToLowerInvariant();
                    Directory.CreateDirectory(a[2]);
                    var xml = MetaXml.GetXml(e, data, out string fn, a[2]);
                    File.WriteAllText(Path.Combine(a[2], fn), xml);
                    Console.WriteLine("wrote " + Path.Combine(a[2], fn));
                    break;
                }
                case "mkrpf":
                {
                    KeyOnly(a[1]);
                    var full = Path.GetFullPath(a[2]);
                    var f = RpfFile.CreateNew(Path.GetDirectoryName(full), Path.GetFileName(full));  // dir + name (CodeWalker.Core 1.0.3 joins them itself)
                    AddTree(f.Root, a[3]);
                    Console.WriteLine("created " + a[2]);
                    break;
                }
                case "rpfls":
                {
                    KeyOnly(a[1]);
                    foreach (var e in AllEntries(OpenRpf(a[2])))
                        Console.WriteLine(e is RpfFileEntry fe ? $"{e.Path}\t{fe.FileSize}" : e.Path + "\\");
                    break;
                }
                case "rpfhash":  // rpfhash <keyfile> <file.rpf> : "<path>\t<sha1 of extracted data>" for every file
                {
                    KeyOnly(a[1]);
                    var f = OpenRpf(a[2]);
                    using var sha = System.Security.Cryptography.SHA1.Create();
                    foreach (var e in AllEntries(f).OfType<RpfFileEntry>())
                    {
                        string h;
                        try
                        {
                            var d = e.NameLower.EndsWith(".rpf") && e is RpfBinaryFileEntry ? null : e.File.ExtractFile(e);
                            h = d == null ? "rpf" : BitConverter.ToString(sha.ComputeHash(d)).Replace("-", "");
                        }
                        catch (Exception ex) { h = "ERR " + ex.GetType().Name; }
                        var p = e.Path; var i = p.IndexOf('\\');
                        Console.WriteLine((i >= 0 ? p.Substring(i) : p) + "\t" + h);
                    }
                    break;
                }
                case "rpfget":
                {
                    KeyOnly(a[1]);
                    var f = OpenRpf(a[2]);
                    var want = a[3].Replace('/', '\\').ToLowerInvariant();
                    var e = AllEntries(f).OfType<RpfFileEntry>().FirstOrDefault(x => x.Path.ToLowerInvariant().EndsWith(want))
                            ?? throw new Exception("not found: " + a[3]);
                    File.WriteAllBytes(a[4], e.File.ExtractFile(e));
                    Console.WriteLine($"{e.Path} -> {a[4]}");
                    break;
                }
                case "rpfput":
                {
                    KeyOnly(a[1]);
                    var f = OpenRpf(a[2]);
                    var d = Dir(f, a[3], false);
                    RpfFile.CreateFile(d, Path.GetFileName(a[4]), File.ReadAllBytes(a[4]));
                    Console.WriteLine($"put {a[4]} -> {d.Path}");
                    break;
                }
                case "open":
                {
                    GTA5Keys.LoadFromPath(a[1], null);
                    var f = OpenRpf(a[2]); var d = Dir(f, "common/data", false);
                    var texts = new[] { "dlclist.xml", "gameconfig.xml" }.ToDictionary(n => n, n =>
                    {
                        var e = d.Files.FirstOrDefault(x => x.NameLower == n) ?? throw new Exception(n + " is not in " + a[2]);
                        return f.ExtractFile(e) ?? throw new Exception(n + " cannot be read");   // before the archive's own encryption goes
                    });
                    Console.WriteLine("was " + f.Encryption);
                    RpfFile.SetEncryptionType(f, RpfEncryption.OPEN);
                    foreach (var t in texts) RpfFile.CreateFile(d, t.Key, t.Value);
                    Console.WriteLine("opened " + a[2]);
                    break;
                }
                default: Console.Error.WriteLine("unknown command"); return 2;
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("ERROR: " + ex); return 1; }
    }
}
