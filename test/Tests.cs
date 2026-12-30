// Tests on a made-up GTA folder. Tests.exe            all of them
//                                Tests.exe demo                              makes the pretend folder for demo.cmd
//                                Tests.exe ask <address>                     looks at the real online file once
//                                Tests.exe archive <copy of an update.rpf>   puts Batman's lines in and takes them out again; for a check with real tools
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

static class Tests
{
    const string ListXml = "\uFEFF<SMandatoryPacksData>\r\n\t<Paths>\r\n\t\t<Item>platform:/dlcPacks/mpBeach/</Item>\r\n\t\t<Item>dlcpacks:/other/</Item>\r\n\t</Paths>\t\r\n</SMandatoryPacksData>\r\n";
    const string ConfigXml = "<Item>\r\n<PoolName>MetaDataStore</PoolName>\r\n<PoolSize value=\"3200\"/>\r\n</Item>\r\n<MaxExtraPedModelInfos value=\"440\"/>\r\n";
    static readonly string Self = Process.GetCurrentProcess().MainModule.FileName;
    static readonly Port[] Ports = Catalogue.Read(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json")).ports;
    static string box, gta, down, kept, guest, link = "";  // link: what makes a plugin one that knows the shared menu
    static int count;

    static void True(bool ok, string what) { count++; if (!ok) throw new Exception("FAILED: " + what); }
    static string Refuses(Action a, string part, string what)
    {
        try { a(); } catch (Refused x) { True(x.Message.Contains(part), what + ": said \"" + x.Message + "\""); return x.Message; }
        throw new Exception("FAILED, was not refused: " + what);
    }
    static void Put(string file, string text) { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, text, new UTF8Encoding(false)); }
    static string G(string rel) { return Path.Combine(gta, rel.Replace('/', '\\')); }
    static Port P(string id) { return Ports.First(p => p.id == id); }
    static Manager M() { return new Manager(gta, Ports, kept) { Running = () => false, Menu = Path.Combine(guest, "PortMenu.asi") }; }
    static string In() { return string.Join(" ", M().Active); }  // who is in the game

    /// <summary>every file with its check sum and time, every folder</summary>
    static string Tree(bool withHome = true)
    {
        using (var sha = SHA256.Create())
            return string.Join("\n", Directory.GetFileSystemEntries(gta, "*", SearchOption.AllDirectories).Where(f => withHome || !f.Contains("_port_manager")).OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => Names.Rel(gta, f) + (Directory.Exists(f) ? "/" : " " + Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(f))) + " " + File.GetLastWriteTimeUtc(f).Ticks)));
    }

    /// <summary>a small archive like update.rpf: open, or locked like GTA's own</summary>
    static byte[] MakeRpf(string list, string config, bool locked)
    {
        string[] names = { "", "common", "data", "dlclist.xml", "gameconfig.xml", "zz.bin" }; var n = new MemoryStream(); var at = names.Select(s => { var p = (int)n.Length; var b = Encoding.ASCII.GetBytes(s + "\0"); n.Write(b, 0, b.Length); return p; }).ToArray();
        while (n.Length % 16 != 0) n.WriteByte(0);
        var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(0x52504637); w.Write(6); w.Write((int)n.Length); w.Write(locked ? 0x0FEFFFFF : 0x4E45504F);
        Action<int, int, int> dir = (i, first, c) => { w.Write(at[i]); w.Write(0x7FFFFF00); w.Write(first); w.Write(c); };
        dir(0, 1, 1); dir(1, 2, 1); dir(2, 3, 3); var body = new MemoryStream(); long block = 1;
        foreach (var t in new[] { Tuple.Create(3, Encoding.UTF8.GetBytes(list)), Tuple.Create(4, Encoding.UTF8.GetBytes(config)), Tuple.Create(5, new byte[3000]) })
        {
            var z = new MemoryStream(); using (var d = new DeflateStream(z, CompressionLevel.Optimal, true)) d.Write(t.Item2, 0, t.Item2.Length);
            var here = block + body.Length / 512; w.Write((ushort)at[t.Item1]); foreach (var v in new[] { z.Length, here }) for (int i = 0; i < 3; i++) w.Write((byte)(v >> 8 * i));
            w.Write(t.Item2.Length); w.Write(0); z.WriteTo(body); body.SetLength((body.Length + 511) / 512 * 512); body.Position = body.Length;
        }
        n.WriteTo(m); m.SetLength(512); m.Position = 512; body.WriteTo(m); return m.ToArray();
    }

    static void Fresh(bool modsArchive = true, string at = null)
    {
        box = at ?? Path.Combine(Path.GetTempPath(), "port manager test (x86) & co " + Process.GetCurrentProcess().Id); if (Directory.Exists(box)) Directory.Delete(box, true);
        gta = Path.Combine(box, "GTA V"); down = Path.Combine(box, "Downloads"); kept = Path.Combine(box, "kept"); guest = Path.Combine(box, "guest");
        foreach (var f in new[] { "GTA5.exe", "ScriptHookV.dll", "dinput8.dll", "OpenIV.asi", "other.asi", "update/x64/keep.rpf" }) Put(G(f), "stock " + f);
        File.WriteAllBytes(G("update/update.rpf"), MakeRpf(ListXml, ConfigXml, true)); Directory.CreateDirectory(G("scripts/empty"));
        if (modsArchive) { Directory.CreateDirectory(G("mods/update")); File.WriteAllBytes(G("mods/update/update.rpf"), MakeRpf(ListXml, ConfigXml, false)); File.SetLastWriteTimeUtc(G("mods/update/update.rpf"), new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)); }
        Directory.CreateDirectory(down); Put(Path.Combine(guest, "model.txt"), "the player's own model"); Put(Path.Combine(guest, "PortMenu.asi"), "the shared menu");
        File.WriteAllBytes(Path.Combine(guest, "open.rpf"), MakeRpf(ListXml, ConfigXml, false));  // what the pretend converter makes of the locked archive
    }

    static string Zip(string name, params string[] files)  // "name=text"
    {
        var f = Path.Combine(down, name); File.Delete(f);
        using (var z = ZipFile.Open(f, ZipArchiveMode.Create)) foreach (var s in files) using (var w = new StreamWriter(z.CreateEntry(s.Substring(0, s.IndexOf('='))).Open())) w.Write(s.Substring(s.IndexOf('=') + 1));
        return f;
    }
    static string BatZip(string version = "1.0", string ini = "AKMash.ini=default", string extra = "")
    {
        return Zip("Batman 12 " + version + ".zip", "port.json={\"id\":\"akmash\",\"version\":\"" + version + "\",\"converter\":\"convert.cmd\"}", "gta/AKMash.asi=plugin " + version + link, "gta/" + ini, "menu/PortMenu.asi=for an install by hand", "README.txt=hello",
            "converter/convert.cmd=@echo off\r\nif %PORT_STEP%==open copy /y \"%PORT_GTA%\\..\\guest\\open.rpf\" \"%PORT_FILE%\" >nul & exit /b 0\r\necho reading %PORT_GAME%\r\ncopy \"%PORT_GAME%\\model.txt\" \"%PORT_OUT%\\AKMashCombat.bin\" >nul\r\nmkdir \"%PORT_OUT%\\mods\\update\\x64\\dlcpacks\\akmash\"\r\necho pack> \"%PORT_OUT%\\mods\\update\\x64\\dlcpacks\\akmash\\dlc.rpf\"\r\n" + extra);
    }
    static string VadZip()
    {
        return Zip("Vader.zip", "port.json={\"id\":\"vadertfu\",\"version\":\"1.1.0\"}", "gta/VaderTFU.asi=vader" + link, "gta/VaderTFU/audio/a.wav=sound", "gta/VaderTFU/data/t.bin=table", "gta/mods/update/x64/dlcpacks/vadertfu/dlc.rpf=vader pack");
    }
    static Package Got(string id) { return Directory.GetFiles(down, "*.zip").Select(Package.Peek).Where(p => p != null && p.id == id).OrderByDescending(p => p.version, Comparer<string>.Create(Zips.Compare)).FirstOrDefault(); }
    static void Install(string id) { M().Install(Got(id), P(id), guest); }
    static string List() { using (var r = new Rpf(G("mods/update/update.rpf"), false)) return r.Read(Rpf.List); }
    static string Config() { using (var r = new Rpf(G("mods/update/update.rpf"), false)) return r.Read(Rpf.Config); }

    // ------------------------------------------------------------------------------------------------------------------

    static void ZipChosen()
    {
        Fresh(); var c = new Dictionary<string, string>(); var z = new Zips(c); BatZip("0.9"); True(z.Get("akmash") == null, "one in Downloads is not taken by itself");
        var mine = Path.Combine(box, "my mods é", "bat.zip"); Directory.CreateDirectory(Path.GetDirectoryName(mine)); File.Move(BatZip("2.0"), mine); c["akmash"] = mine; True(z.Get("akmash").zip == mine && z.Get("akmash").version == "2.0" && z.Get("vadertfu") == null, "the chosen one, in any folder");
        File.Delete(mine); True(z.Get("akmash") == null, "deleted"); File.Move(BatZip("2.1"), mine); True(z.Get("akmash").version == "2.1", "another file with the same name");
        c["akmash"] = VadZip(); True(z.Get("akmash") == null, "the zip of another port"); True(Package.Peek(Zip("holiday.zip", "photo.jpg=x")) == null, "not a port"); File.WriteAllText(mine, "PK half a download"); c["akmash"] = mine; True(z.Get("akmash") == null, "half a download");
    }

    static void LibrarySeen()
    {
        Fresh(); True(CodeWalker.Find(down, kept) == null && CodeWalker.Find(Path.Combine(box, "no such folder"), kept) == null, "no CodeWalker yet");
        File.WriteAllText(Path.Combine(down, "codewalker.core.1.0.3.nupkg"), "PK half a download"); Zip("codewalker.core.9.nupkg", "lib/netstandard2.0/CodeWalker.Core.dll=another one"); True(CodeWalker.Find(down, kept) == null && !Directory.Exists(kept), "half a download and another version are not taken");
        using (var h = SHA256.Create()) CodeWalker.Sha = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("the library"))).Replace("-", "").ToLowerInvariant();
        Zip("codewalker.core.1.0.3 (1).nupkg", "lib/netstandard2.0/CodeWalker.Core.dll=the library"); var dll = CodeWalker.Find(down, kept); True(dll != null && File.ReadAllText(dll) == "the library", "the right one is taken");
        File.Delete(dll); var picked = Path.Combine(down, "codewalker.core.1.0.3 (1).nupkg"); True(CodeWalker.Pick(picked, kept) && File.ReadAllText(dll) == "the library", "the player picks the package"); File.Delete(dll); var alone = Path.Combine(box, "CodeWalker.Core.dll"); File.WriteAllText(alone, "the library"); True(CodeWalker.Pick(alone, kept) && File.Exists(dll), "or the dll out of it"); File.Delete(dll); File.WriteAllText(alone, "PK something"); True(!CodeWalker.Pick(alone, kept) && !CodeWalker.Pick(Path.Combine(down, "codewalker.core.9.nupkg"), kept) && !File.Exists(dll), "another file is not taken"); CodeWalker.Pick(picked, kept);
        Directory.Delete(down, true); True(CodeWalker.Find(down, kept) == dll, "and kept when Downloads is tidied up"); File.WriteAllText(dll, "changed"); True(CodeWalker.Find(down, kept) == null, "a changed one is not used");
        Fresh(); BatZip(extra: "if not \"%PORT_CODEWALKER%\"==\"C:\\x & y\\a.dll\" exit /b 1\r\n"); var m = M(); m.Library = "C:\\x & y\\a.dll"; m.Install(Got("akmash"), P("akmash"), guest); True(m.Get("akmash") != null, "the converter is told where it is");
    }

    static void SwitchAndUninstall()
    {
        Fresh(); var before = Tree(); BatZip(); VadZip();
        Install("akmash"); True(Tree(false) == before && In() == "" && M().Get("akmash").version == "1.0", "installing puts nothing into the game");
        Install("vadertfu"); M().Play("akmash");
        True(In() == "akmash" && File.ReadAllText(G("AKMashCombat.bin")) == "the player's own model" && File.Exists(G("mods/update/x64/dlcpacks/akmash/dlc.rpf")), "Batman is in");
        True(List().Contains("\t\t<Item>dlcpacks:/akmash/</Item>\r\n\t</Paths>") && Texts.Get(Config(), "MetaDataStore") == 3600 && Texts.Get(Config(), "MaxExtraPedModelInfos") == 560, "Batman's lines are in");
        True(File.ReadAllBytes(G("_port_manager/backup/update.rpf")).SequenceEqual(MakeRpf(ListXml, ConfigXml, false)), "a whole copy was made first");
        Put(G("AKMash.ini"), "my own choices"); Put(G("AKMash.log"), "log");

        M().Play("vadertfu"); var t = Tree(false);
        True(!t.Contains("AKMash") && !t.Contains("akmash") && File.Exists(G("VaderTFU/audio/a.wav")), "only Vader is in the game folder");
        True(!List().Contains("akmash") && List().Contains("vadertfu") && Texts.Get(Config(), "MetaDataStore") == 3400 && Texts.Get(Config(), "MaxExtraPedModelInfos") == 440, "only Vader's lines");
        M().Play("akmash"); True(File.ReadAllText(G("AKMash.ini")) == "my own choices" && !Directory.Exists(G("VaderTFU")), "settings survive switching");

        BatZip("1.1"); Install("akmash"); True(In() == "akmash" && File.ReadAllText(G("AKMash.asi")) == "plugin 1.1" && File.ReadAllText(G("AKMash.ini")) == "my own choices" && M().Get("akmash").version == "1.1", "settings survive an update, and he stays in the game");
        M().SwitchOff(); True(Tree(false) == before, "switched off: the game folder is as before"); M().Play("akmash");

        M().Uninstall("vadertfu"); True(In() == "akmash", "uninstalling a parked port leaves the other alone");
        M().Uninstall("akmash"); True(Tree() == before, "uninstall gives back the same folder, byte for byte");
        Install("akmash"); M().Play("akmash"); True(File.ReadAllText(G("AKMash.ini")) == "my own choices", "settings are there again after a new install"); M().Uninstall("akmash"); True(Tree() == before, "and again the same folder");
    }

    static void SeveralAtOnce()
    {
        Fresh(); link = " PortMenuLink"; var before = Tree(); BatZip(); VadZip(); Install("akmash"); Install("vadertfu"); M().Play("akmash"); True(M().Leave("vadertfu").Length == 0 && File.ReadAllText(G("PortMenu.asi")) == "the shared menu", "the shared menu is in"); Put(G("AKMash.ini"), "my own choices");
        File.SetAttributes(M().Menu, FileAttributes.ReadOnly); File.WriteAllText(G("PortMenu.asi"), "an older menu"); File.SetAttributes(G("PortMenu.asi"), FileAttributes.ReadOnly); M().SwitchOff(); True(!File.Exists(G("PortMenu.asi")), "a write-protected menu goes too"); M().Play("akmash"); True((File.GetAttributes(G("PortMenu.asi")) & FileAttributes.ReadOnly) == 0, "and comes back without the protection"); File.SetAttributes(M().Menu, FileAttributes.Normal);
        M().Play("vadertfu"); True(In() == "akmash vadertfu" && File.Exists(G("AKMash.asi")) && File.Exists(G("VaderTFU/audio/a.wav")) && File.ReadAllText(G("AKMash.ini")) == "my own choices", "both are in the game");
        True(Texts.Has(List(), "akmash") && Texts.Has(List(), "vadertfu") && Texts.Get(Config(), "MetaDataStore") == 3600 && Texts.Get(Config(), "MaxExtraPedModelInfos") == 560, "both lines, and the higher numbers");
        M().SwitchOff("akmash"); True(In() == "vadertfu" && !File.Exists(G("AKMash.asi")) && File.Exists(G("PortMenu.asi")) && !Texts.Has(List(), "akmash") && Texts.Get(Config(), "MetaDataStore") == 3400 && Texts.Get(Config(), "MaxExtraPedModelInfos") == 440, "one goes, the other stays"); M().Play("akmash");
        BatZip("1.1"); Install("akmash"); True(In() == "vadertfu akmash" && File.ReadAllText(G("AKMash.asi")).StartsWith("plugin 1.1") && File.ReadAllText(G("AKMash.ini")) == "my own choices", "an update leaves both in"); M().SwitchOff(); True(Tree(false) == before, "all out: as before");
        var menu = M().Menu; M().Play("akmash"); File.Delete(menu); Refuses(() => M().Play("vadertfu"), "PortMenu.asi", "a program without its menu file"); True(In() == "akmash", "nothing changed"); Put(menu, "the shared menu"); M().Play("vadertfu");
        using (var r = new Rpf(G("mods/update/update.rpf"), true)) r.Write(new Dictionary<string, string> { { Rpf.List, Texts.Add(r.Read(Rpf.List), "newmod") } }, (a, b, c) => { });
        M().Uninstall("akmash"); True(In() == "vadertfu" && Texts.Has(List(), "newmod") && Texts.Has(List(), "vadertfu") && !Texts.Has(List(), "akmash"), "another mod's line stays, only one of ours goes"); M().Uninstall("vadertfu"); True(List() == Texts.Add(ListXml, "newmod") && Config() == ConfigXml && !Directory.Exists(G("_port_manager")) && !File.Exists(G("PortMenu.asi")), "nothing of ours stays");

        // versions from before the shared menu are only ever in alone
        Fresh(); before = Tree(); BatZip(); VadZip(); Install("vadertfu"); link = ""; BatZip(); Install("akmash"); M().Play("vadertfu"); True(M().Leave("akmash").Single() == "vadertfu", "it says who has to go"); M().Play("akmash"); True(In() == "akmash", "an old one is in alone"); M().Play("vadertfu"); True(In() == "vadertfu", "and goes when a new one comes");
        link = " PortMenuLink"; BatZip("1.1"); Install("akmash"); M().Play("akmash"); True(In() == "vadertfu akmash", "updated, it fits in too"); M().SwitchOff("vadertfu");
        var note = G("_port_manager/state.json"); var text = File.ReadAllText(note); True(text.Contains("\"packs\":[\"akmash\"]"), "the note names the line"); File.WriteAllText(note, text.Replace("\"packs\":[\"akmash\"]", "\"packs\":[]").Replace("\"line\":false", "\"line\":true"));  // as version 0.8 wrote it
        using (var r = new Rpf(G("mods/update/update.rpf"), true)) r.Write(new Dictionary<string, string> { { Rpf.List, Texts.Add(r.Read(Rpf.List), "newmod") } }, (a, b, c) => { }); M().SwitchOff(); True(List() == Texts.Add(ListXml, "newmod"), "what version 0.8 put in is taken out too");
    }

    static void ThingsInTheWay()
    {
        Fresh(); Put(G("VaderTFU.ini"), "older settings"); Put(G("VaderTFU_old.log"), "older log"); var before = Tree(); VadZip(); BatZip();
        Install("vadertfu"); M().Play("vadertfu"); Put(G("VaderTFU.ini"), "new"); M().Uninstall("vadertfu"); True(Tree() == before, "files that were in the way come back");
        Put(G("VaderTFU.asi"), "put there by hand"); before = Tree();
        Refuses(() => Install("vadertfu"), "not put there by this program", "a port installed in another way"); True(Tree() == before, "nothing changed");
        Install("akmash"); Refuses(() => M().Play("akmash"), "not put there by this program", "beside one put there by hand"); True(In() == "", "Batman stays parked"); M().Uninstall("akmash"); True(Tree() == before, "same folder");
    }

    static void LockedArchive()
    {
        foreach (var there in new[] { false, true })
        {
            Fresh(false); if (there) { Directory.CreateDirectory(G("mods/update")); File.Copy(G("update/update.rpf"), G("mods/update/update.rpf")); }
            var before = Tree(); BatZip(); VadZip(); Refuses(() => Install("vadertfu"), "encrypted", "a locked archive and no converter"); True(Tree() == before, "nothing changed");
            Install("akmash"); Install("vadertfu"); M().Play("akmash"); True(List().Contains("akmash"), "in the opened copy"); M().Play("vadertfu"); True(List().Contains("vadertfu") && !List().Contains("akmash"), "switched in the opened copy");
            M().SwitchOff(); True(Tree(false) == before, "switched off: as before");
            M().Play("akmash"); M().Uninstall("vadertfu"); M().Uninstall("akmash"); True(Tree() == before, "locked archive, already there: " + there);
            Install("akmash"); File.SetLastWriteTimeUtc(G(there ? "mods/update/update.rpf" : "update/update.rpf"), DateTime.UtcNow); var now = Tree(false); Refuses(() => M().Play("akmash"), "has changed since", "a game update meanwhile"); True(Tree(false) == now && In() == "", "nothing changed");
        }
    }

    static void OtherModsChange()
    {
        Fresh(); BatZip(); Install("akmash"); M().Play("akmash");
        using (var r = new Rpf(G("mods/update/update.rpf"), true)) r.Write(new Dictionary<string, string> { { Rpf.List, Texts.Add(r.Read(Rpf.List), "newmod") }, { Rpf.Config, Texts.Set(r.Read(Rpf.Config), "MetaDataStore", 9000) } }, (a, b, c) => { });
        M().Uninstall("akmash"); True(List() == Texts.Add(ListXml, "newmod"), "another mod's line stays"); True(Config() == Texts.Set(ConfigXml, "MetaDataStore", 9000), "another mod's number stays, ours goes back"); True(!Directory.Exists(G("_port_manager")), "nothing of ours stays");
        Fresh(); BatZip(); Install("akmash"); M().Play("akmash"); File.WriteAllBytes(G("mods/update/update.rpf"), MakeRpf(ListXml, ConfigXml, true)); var put = File.ReadAllBytes(G("mods/update/update.rpf"));
        M().Uninstall("akmash"); True(File.ReadAllBytes(G("mods/update/update.rpf")).SequenceEqual(put), "a fresh archive put there by somebody is left alone");
        Fresh(); File.WriteAllBytes(G("mods/update/update.rpf"), MakeRpf(ListXml, "<nothing/>", false)); var before = Tree(); BatZip(); Install("akmash"); Refuses(() => M().Play("akmash"), "stands 0 times", "an unknown gameconfig.xml"); True(Tree(false) == before && In() == "", "rolled back");
        Fresh(); File.WriteAllBytes(G("mods/update/update.rpf"), MakeRpf(Texts.Add(ListXml, "akmash"), Texts.Set(Texts.Set(ConfigXml, "MetaDataStore", 5000), "MaxExtraPedModelInfos", 5000), false).Concat(new byte[] { 7 }).ToArray()); before = Tree(); BatZip(); Install("akmash"); M().Play("akmash"); M().Uninstall("akmash"); True(Tree() == before, "nothing to add, odd length");
    }

    static void GameRunning()
    {
        Fresh(); BatZip(); VadZip(); Install("akmash"); Install("vadertfu"); M().Play("akmash"); var before = Tree();
        var exe = Path.Combine(box, "PretendGTA5.exe"); File.Copy(Self, exe); Manager.GameNames = new[] { "PretendGTA5" };
        using (var p = Process.Start(new ProcessStartInfo(exe, "sleep") { UseShellExecute = false }))
            try
            {
                var m = new Manager(gta, Ports, kept) { Menu = M().Menu };
                foreach (var a in new Action[] { () => m.Play("vadertfu"), () => m.Uninstall("akmash"), () => m.SwitchOff(), () => m.Install(Got("akmash"), P("akmash"), guest) }) Refuses(a, "GTA V is running", "while the game runs");
            }
            finally { p.Kill(); p.WaitForExit(); }
        True(Tree() == before, "nothing changed while the game ran"); new Manager(gta, Ports, kept) { Menu = M().Menu }.Play("vadertfu"); True(In() == "vadertfu", "the game is closed again");
    }

    static void BadPackages()
    {
        Fresh(); var before = Tree(); const string ok = "port.json={\"id\":\"akmash\",\"version\":\"9\"}";
        Action<string, string, string[]> bad = (what, say, files) => { Zip("bad.zip", new[] { ok, "gta/AKMash.asi=x" }.Concat(files).ToArray()); Refuses(() => Install("akmash"), say, what); True(Tree() == before && Directory.GetFiles(box).Length == 0, what + ": nothing changed"); };
        foreach (var n in new[] { "../evil.txt", "gta/../../../../evil.txt", "..\\..\\evil.txt", "C:/evil.txt", "/evil.txt", "gta//evil.txt", "gta/a:b", "gta/nul.txt", "gta/x./y", "gta/ /y" }) bad(n, "not allowed", new[] { n + "=x" });
        bad("the same file twice", "twice", new[] { "gta/akmash.ASI=y" });
        bad("somebody else's file", "own list", new[] { "gta/dinput8.dll=x" }); bad("GTA's archive", "own list", new[] { "gta/mods/update/update.rpf=x" }); bad("another port's file", "own list", new[] { "gta/VaderTFU.asi=x" }); bad("not complete", "missing", new string[0]);
        File.Delete(Path.Combine(down, "bad.zip"));

        BatZip("2", extra: "echo big> \"%TEMP%\\big.tmp\"\r\necho no model found\r\nexit /b 3\r\n"); True(Refuses(() => Install("akmash"), "no model found", "a converter that fails").Contains("Nothing was installed") && Tree() == before && !Directory.Exists(Path.Combine(kept, "temp")), "nothing changed, no temporary files left");
        BatZip("3", extra: "echo x> \"%PORT_OUT%\\steam_api64.dll\"\r\n"); Refuses(() => Install("akmash"), "own list", "a converter that makes a wrong file"); True(Tree() == before, "nothing changed");
        BatZip("4", extra: "powershell -NoProfile -Command \"$d = '\\\\?\\' + $env:TEMP + ('\\' + 'x' * 90) * 3; [void][IO.Directory]::CreateDirectory($d); [IO.File]::WriteAllText($d + '\\big.tmp', 'x')\"\r\necho long path made: %errorlevel%\r\nping -n 60 127.0.0.1 >nul\r\n"); var m = M(); var clock = Stopwatch.StartNew(); m.Say = s => { if (s.StartsWith("long path made: 0")) ThreadPool.QueueUserWorkItem(o => { Thread.Sleep(300); m.Cancel(); }); };
        Refuses(() => m.Install(Got("akmash"), P("akmash"), guest), "Stopped", "a converter that is stopped"); True(clock.ElapsedMilliseconds < 20000, "stopped at once"); m = M(); m.Recover(); True(!Directory.Exists(Path.Combine(kept, "temp")), "a stopped one leaves no temporary files");
        M().Recover(); True(Tree() == before, "a stopped install leaves nothing");

        foreach (var j in new[] { "\"files\":[\"../x\"]", "\"files\":[\"*\"]", "\"files\":[\"mods/update/update.rpf\"]", "\"files\":[\"a*/b\"]", "\"files\":[]", "\"files\":[\"a\"],\"page\":\"https://example.com\"" })
        { var f = Path.Combine(box, "ports.json"); Put(f, "{\"ports\":[{\"id\":\"a\"," + j + "}]}"); try { Catalogue.Read(f); } catch (Refused) { count++; continue; } throw new Exception("FAILED: catalogue took " + j); }
    }

    /// <summary>A small web server on this PC that gives one answer to every question.</summary>
    static string Serve(string status, string body, Action<string> asked = null)
    {
        var l = new TcpListener(IPAddress.Loopback, 0); l.Start();
        new Thread(() =>
        {
            using (var c = l.AcceptTcpClient()) using (var s = c.GetStream())
            {
                var b = new byte[8192]; var q = Encoding.ASCII.GetString(b, 0, s.Read(b, 0, b.Length)); if (asked != null) asked(q);
                if (status == "") return;  // hangs up without a word
                var t = Encoding.UTF8.GetBytes(body); var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Length: " + t.Length + "\r\nConnection: close\r\n\r\n");
                try { s.Write(h, 0, h.Length); s.Write(t, 0, t.Length); } catch (IOException) { }
            }
            l.Stop();
        }) { IsBackground = true }.Start();
        return "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/ports.json";
    }

    static void ProgramRenewed()
    {
        Fresh(); var here = Path.Combine(box, "program"); Func<string, string> at = f => Path.Combine(here, f); Func<string> all = () => string.Join("|", Directory.GetFiles(here, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).Select(f => f.Substring(here.Length) + "=" + File.ReadAllText(f)));
        Put(at("ports.json"), "old list"); Put(at("pictures/a.jpg"), "old picture"); Put(at("my notes.txt"), "mine"); Directory.CreateDirectory(here); File.Copy(Environment.ExpandEnvironmentVariables(@"%SystemRoot%\System32\PING.EXE"), at("PortManager.exe"));
        var zip = Zip("PortManager_9.0.zip", "Port Manager/PortManager.exe=new program", "Port Manager/ports.json=new list", "Port Manager/pictures/a.jpg=new picture", "Port Manager/pictures/b.jpg=another"); var sha = CodeWalker.Hash(File.ReadAllBytes(zip));
        Directory.CreateDirectory(Path.Combine(down, "9.0")); File.Copy(zip, Path.Combine(down, "9.0", "PortManager_9.0.zip")); Updates.Home = new Uri(down + "\\").AbsoluteUri; var before = all();
        Refuses(() => Updates.Get(new About { version = "9.0", sha = new string('0', 64) }), "not the file", "another file than the published one"); Refuses(() => Updates.Get(new About { version = "9.0" }), "not the file", "no check sum"); Refuses(() => Updates.Get(new About { version = "9.1", sha = sha }), "could not be downloaded", "no such version");
        foreach (var bad in new[] { "Port Manager/../../evil.txt=x", "elsewhere/a.txt=x", "Port Manager/readme.txt=no program" }) using (var s = File.OpenRead(Zip("bad.zip", bad.StartsWith("Port Manager/r") ? bad : "Port Manager/PortManager.exe=x", bad.StartsWith("Port Manager/r") ? "Port Manager/b=x" : bad))) try { Updates.Put(s, here); throw new Exception("FAILED: took " + bad); } catch (Refused) { count++; }
        True(all() == before && !File.Exists(Path.Combine(box, "evil.txt")), "nothing was changed by those");
        using (var held = File.Open(at("ports.json"), FileMode.Open, FileAccess.Read, FileShare.Read)) try { Updates.Put(Updates.Get(new About { version = "9.0", sha = sha }), here); throw new Exception("FAILED: replaced a locked file"); } catch (IOException) { count++; }
        True(all() == before, "a file in use: the whole old version is back");
        using (var p = Process.Start(new ProcessStartInfo(at("PortManager.exe"), "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }))
        {
            Updates.Put(Updates.Get(new About { version = "9.0", sha = sha }), here); True(!p.HasExited, "it was running all the time"); True(Updates.Tidy(here) && Directory.Exists(at("PortManager.update")), "the running old one cannot be thrown away yet"); p.Kill(); p.WaitForExit();
        }
        for (var i = 0; i < 20 && Directory.Exists(at("PortManager.update")); i++) { Updates.Tidy(here); Thread.Sleep(100); }
        True(all() == @"\PortManager.exe=new program|\my notes.txt=mine|\pictures\a.jpg=new picture|\pictures\b.jpg=another|\ports.json=new list", "the new version, and other files untouched"); True(!Updates.Tidy(here), "nothing left over");
        var c = "{\"manager\":{\"version\":\"9.0\",\"sha\":\"" + sha + "\"},\"ports\":[]}"; True(Updates.Ask(Serve("200 OK", c)).manager.sha == sha, "the check sum is read"); True(Updates.Ask(Serve("200 OK", c.Replace(sha, "../x"))).manager.sha == "" && Updates.Ask(Serve("200 OK", c.Replace("\"" + sha + "\"", "null"))).manager.sha == "", "a wrong one is none");
    }

    /// <summary>The zip of the program for a release, and its check sum into ports.json. The ports.json inside the zip has none: it cannot hold its own.</summary>
    static int Pack()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Self), "..")); var list = Path.Combine(root, "ports.json"); var text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(list), "(\"manager\": \\{[^}]*?\"sha\": \")[0-9a-f]*", "$1");  // only the program's own: the ports have theirs too
        var zip = Path.Combine(root, "bin", "release for GitHub", "PortManager_" + Updates.Mine + ".zip"); Directory.CreateDirectory(Path.GetDirectoryName(zip)); File.Delete(zip);
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            foreach (var f in new[] { @"bin\PortManager.exe", @"bin\menu\PortMenu.asi", "README.md" }.Concat(Directory.GetFiles(Path.Combine(root, "media"), "*", SearchOption.AllDirectories).Select(f => f.Substring(root.Length).TrimStart((char)92)))) z.CreateEntryFromFile(Path.Combine(root, f), "Port Manager/" + f.Replace(@"bin\", "").Replace('\\', '/'));
            using (var w = new StreamWriter(z.CreateEntry("Port Manager/ports.json").Open())) w.Write(text);
        }
        var sha = CodeWalker.Hash(File.ReadAllBytes(zip)); File.WriteAllText(list, text.Replace("\"sha\": \"\"", "\"sha\": \"" + sha + "\"")); if (Catalogue.Read(list).ports.Any(p => p.sha == "" || p.sha == sha)) throw new Exception("ports.json: a port has no check sum of its own"); Console.WriteLine(zip + "\r\n" + sha); return 0;
    }

    /// <summary>"Download the mod".</summary>
    static void PortFetched()
    {
        Fresh(); Updates.Home = new Uri(down + "\\").AbsoluteUri; BatZip("1.2"); var from = Directory.GetFiles(down, "*.zip").Single(); var name = Path.Combine(down, "AKMash_1.2.zip"); if (from != name) File.Move(from, name); var sha = CodeWalker.Hash(File.ReadAllBytes(name)); var mods = Path.Combine(box, "GTA5 Port Mods"); var there = Path.Combine(mods, "AKMash_1.2.zip"); var last = 0.0;
        Func<string, string, Port> port = (z, s) => { var x = new Port { id = "akmash", version = "1.2", zip = z, sha = s }; x.Tidy(); return x; }; var p = port(Updates.Home + "AKMash_1.2.zip", sha); True(p.File == "AKMash_1.2.zip", "its name is known");
        foreach (var bad in new[] { "https://evil.example/a.zip", Updates.Home + "a.exe", Updates.Home + "../a b.zip", null }) True(port(bad, sha).zip == "" && port(bad, sha).File == "", "not a zip of ours: " + bad); True(port(Updates.Home + "a.zip", "12").zip == "" && port(Updates.Home + "a.zip", null).zip == "", "nothing without a check sum");
        Refuses(() => Updates.Fetch(p, mods, x => { }, () => true), "Stopped", "stop"); Refuses(() => Updates.Fetch(port(p.zip, new string('0', 64)), mods, x => { }, () => false), "not the file", "another file than the published one"); Refuses(() => Updates.Fetch(port(Updates.Home + "none.zip", sha), mods, x => { }, () => false), "could not be downloaded", "no such file"); True(Directory.GetFiles(mods).Length == 0, "nothing is left of those");
        File.WriteAllText(there, "half a download"); True(Updates.Fetch(p, mods, x => last = x, () => false) == there && CodeWalker.Hash(File.ReadAllBytes(there)) == sha && last == 1 && Package.Peek(there).version == "1.2", "downloaded over a damaged one"); File.Delete(name); True(Updates.Fetch(p, mods, x => { }, () => false) == there, "what is there already is not downloaded again");
    }

    static void HookPut()
    {
        Fresh(); File.Delete(G("ScriptHookV.dll")); File.Delete(G("dinput8.dll")); True(Finder.HookZip(down, "") == null && Finder.HookZip(Path.Combine(box, "no such folder"), "") == null, "no Script Hook V yet"); File.WriteAllText(Path.Combine(down, "ScriptHookV_4000.0_1.0.zip"), "PK half a download"); Zip("ScriptHookV_SDK_9999.0.zip", "bin/ScriptHookV.dll=sdk", "bin/dinput8.dll=sdk"); Zip("ScriptHookV_3999.0_1.0.zip", "other=x");
        True(Finder.HookZip(down, "") == null, "half a download, the SDK and another zip are not taken");
        Zip("ScriptHookV_3700.0_1.0.zip", "bin/ScriptHookV.dll=hook 3700", "bin/dinput8.dll=loader 3700", "bin/NativeTrainer.asi=t", "bin/args.txt=a"); True(Finder.HookZip(down, "3889.0") == null, "an old one does not do when a newer one is out");
        var before = Tree(); var m = M(); m.Running = () => true; Refuses(() => m.PutHook(Finder.HookZip(down, "")), "GTA V is running", "while the game runs"); Refuses(() => M().PutHook(Path.Combine(down, "ScriptHookV_3999.0_1.0.zip")), "not Script Hook V", "another zip"); True(Tree() == before, "nothing changed");
        M().PutHook(Finder.HookZip(down, "")); True(File.ReadAllText(G("ScriptHookV.dll")) == "hook 3700" && File.ReadAllText(G("dinput8.dll")) == "loader 3700" && !File.Exists(G("NativeTrainer.asi")) && !File.Exists(G("args.txt")), "the two files, no others");
        Zip("ScriptHookV_3889.0_1158.13 (1).zip", "bin/ScriptHookV.dll=hook 3889", "bin/dinput8.dll=loader 3889"); M().PutHook(Finder.HookZip(down, "3889.0")); M().PutHook(Finder.HookZip(down, "3889.0"));
        True(File.ReadAllText(G("ScriptHookV.dll")) == "hook 3889" && File.Exists(G("ScriptHookV.dll.old")) && File.ReadAllText(G("dinput8.dll")) == "loader 3700" && !File.Exists(G("ScriptHookV.dll.new")), "newer over older, the loader stays");
    }

    static void UpdatesSeen()
    {
        var mine = Catalogue.Read(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json")); True(mine.manager.version == Updates.Mine, "ports.json and About.cs name the same version");
        True(Zips.Compare("0.10", "0.9") > 0 && Zips.Compare("1.0", "1.0.0") == 0 && Zips.Compare("1.0.1", "1.0") > 0 && Zips.Compare("0.1", Updates.Mine) < 0, "comparing versions");
        var question = ""; var c = Updates.Ask(Serve("200 OK", "\uFEFF{\"manager\":{\"version\":\"9.0\",\"page\":\"https://www.nexusmods.com/gta5/mods/1\",\"news\":[\"New port\",null,\"" + new string('x', 5000) + "\"]},\"later\":1,\"ports\":[null,{\"id\":\"akmash\",\"version\":\"2.0\",\"page\":\"https://evil.example\"},{\"id\":\"b\",\"version\":\"soon\"}]}", q => question = q));
        True(c.manager.version == "9.0" && c.manager.page.EndsWith("/1") && c.manager.news.Length == 2 && c.manager.news[1].Length < 200, "the news");
        True(Catalogue.Ours("https://github.com/GameMashUpMods/gta-port-manager/releases") && !Catalogue.Ours("https://github.com/GameMashUpModsX/a") && !Catalogue.Ours("https://github.com/other/a") && !Catalogue.Ours("http://www.nexusmods.com/a"), "only Nexus and our own GitHub are linked");
        True(c.ports.Length == 1 && c.ports[0].version == "2.0" && c.ports[0].page == "", "a port's version; a link to somewhere else is dropped");
        Func<string, Links> links = j => Updates.Ask(Serve("200 OK", "{\"manager\":{\"version\":\"9.0\"},\"ports\":[],\"links\":" + j + "}")).links; var own = new Links();
        True(c.links.Good && links("{\"hook\":\"https://www.dev-c.com/new/\"}").hook == "https://www.dev-c.com/new/", "a maker's page that moved is put right online");
        foreach (var j in new[] { "null", "{\"hook\":null}", "{\"hook\":\"https://www.dev-c.com.evil.example/\"}", "{\"openiv\":\"http://openiv.com/\"}", "{\"openiv\":\"file:///C:/x.exe\"}" }) { var l = links(j); True(l.hook == own.hook && l.openiv == own.openiv, "links to somewhere else are not taken: " + j); }
        True(Updates.Hook(Serve("200 OK", "<a href=\"/files/ScriptHookV_SDK_1.0.617.1a.zip\">SDK</a><a href=\"/files/ScriptHookV_3889.0_1158.13.zip\">")) == "3889.0" && Updates.Hook(Serve("200 OK", "/files/ScriptHookV_1.0.4001.0.zip")) == "1.0.4001.0", "the newest Script Hook V");
        try { Updates.Hook(Serve("200 OK", "<html>moved</html>")); throw new Exception("FAILED: a version out of nothing"); } catch (InvalidDataException) { count++; }
        var v = FileVersionInfo.GetVersionInfo(typeof(object).Assembly.Location); var lib = typeof(object).Assembly.Location; True(Finder.Older(lib, (v.FileMajorPart + 1) + ".0") && !Finder.Older(lib, v.FileMajorPart + "." + v.FileMinorPart) && !Finder.Older(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json"), "1.0"), "older, the same, and a file without a version");
        True(question.StartsWith("GET /ports.json ") && !question.Contains(Environment.UserName) && !question.Contains(Environment.MachineName) && !question.Contains("Cookie"), "nothing about the player is sent");
        True(Updates.Ask(Serve("200 OK", File.ReadAllText(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json")))).manager.version == Updates.Mine, "our own ports.json works as the online file");
        foreach (var bad in new[] { new[] { "404 Not Found", "" }, new[] { "302 Found\r\nLocation: http://127.0.0.1/x", "" }, new[] { "200 OK", "" }, new[] { "200 OK", "<html>sign in to the hotel's network</html>" }, new[] { "200 OK", "{}" }, new[] { "200 OK", "{\"manager\":null}" }, new[] { "200 OK", "{\"manager\":{\"version\":\"new\"}}" }, new[] { "200 OK", new string(' ', 300000) }, new[] { "", "" } })
        { try { Updates.Ask(Serve(bad[0], bad[1])); } catch (Exception) { count++; continue; } throw new Exception("FAILED: took the answer " + bad[0] + " " + bad[1].Substring(0, Math.Min(40, bad[1].Length))); }
    }

    /// <summary>Kills the program at every single point of every step. After the next start everything must be whole.</summary>
    static void PowerCuts(bool open, string job, int first, int step)
    {
        var n = first - step;
        for (var done = false; !done; )
        {
            n += step; Fresh(open); link = " PortMenuLink"; var before = Tree(); BatZip(); VadZip(); Install("akmash"); Install("vadertfu");
            if (job != "play akmash") { M().Play("akmash"); Put(G("AKMash.ini"), "my own choices"); } if (!job.StartsWith("play")) M().Play("vadertfu");  // else both are in
            if (job.StartsWith("install")) BatZip("1.1");
            using (var p = Process.Start(new ProcessStartInfo(Self, "die " + n + " " + job + " \"" + box + "\"") { UseShellExecute = false })) { p.WaitForExit(); done = p.ExitCode == 0; True(done || p.ExitCode == 77, "child ended with " + p.ExitCode + " in " + job); }
            var at = job + ", cut at point " + n + (open ? "" : ", locked archive"); var m = M(); m.Recover(); True(!m.Interrupted, at + ": recovered"); m.SwitchOff(); True(Tree(false) == before, at + ": the game folder is as before");
            foreach (var id in new[] { "akmash", "vadertfu" })
            {
                if (m.Get(id) == null) { True(job == "uninstall akmash" && id == "akmash", at + ": " + id + " is still installed"); continue; }
                m.Play(id); if (id == "akmash" && job != "play akmash") True(File.ReadAllText(G("AKMash.ini")) == "my own choices", at + ": settings"); m.Uninstall(id);
            }
            True(Tree() == before, at + ": uninstall gives back the same folder");
        }
        Console.WriteLine("   " + job + (open ? "" : ", locked archive") + ": cut at every " + step + "th point from " + first + " to " + (n - step));
    }
    static int Die(string[] a)
    {
        var left = int.Parse(a[1]); box = a[4]; gta = Path.Combine(box, "GTA V"); down = Path.Combine(box, "Downloads"); kept = Path.Combine(box, "kept"); guest = Path.Combine(box, "guest");
        Manager.Tick = () => { if (--left == 0) Environment.Exit(77); };  // no finally blocks run
        if (a[2] == "play") M().Play(a[3]); else if (a[2] == "off") M().SwitchOff(a[3]); else if (a[2] == "uninstall") M().Uninstall(a[3]); else Install(a[3]);
        return 0;
    }

    static int Archive(string file)
    {
        if (!Rpf.Readable(file)) { Console.WriteLine("not readable"); return 1; }
        var p = P("akmash"); var length = new FileInfo(file).Length; var note = new SharedNote();
        using (var r = new Rpf(file, true))
        {
            string list = r.Read(Rpf.List), config = r.Read(Rpf.Config); Console.WriteLine("has it: " + Texts.Has(list, p.pack)); foreach (var l in p.limits) { Console.WriteLine(l.Key + " " + Texts.Get(config, l.Key)); config = Texts.Set(config, l.Key, l.Value + 1); }
            r.Write(new Dictionary<string, string> { { Rpf.List, Texts.Add(list, "porttest") }, { Rpf.Config, config } }, (e, t, n) => { note.edits = e; note.toc = t; note.length = n; });
        }
        Console.WriteLine("written; press Enter to undo"); Console.ReadLine();
        using (var r = new Rpf(file, true)) Console.WriteLine("exact undo: " + r.Undo(note)); Console.WriteLine("same length: " + (new FileInfo(file).Length == length)); return 0;
    }

    /// <summary>a pretend GTA folder and pretend packages, to click through the window; see demo.cmd</summary>
    static int Demo()
    {
        Fresh(true, Path.Combine(Path.GetDirectoryName(Self), "demo")); link = " PortMenuLink"; BatZip(extra: "for /l %%i in (1,1,6) do (echo converting part %%i of 6& ping -n 2 127.0.0.1 >nul)\r\n"); VadZip(); var f = new Dictionary<string, string>();
        foreach (var p in Ports) { Put(Path.Combine(guest, p.game.file.Replace('/', '\\')), "pretend"); f[p.id] = guest; }
        // the pretend online file: change it while the window is open, then press "Check now"
        File.WriteAllText(Path.Combine(box, "online.json"), "{\r\n  \"manager\": { \"version\": \"" + Updates.Mine + "\", \"page\": \"https://www.nexusmods.com/gta5\", \"news\": [\"New port: somebody new\", \"New theme: Gotham at night\"] },\r\n  \"ports\": [{ \"id\": \"vadertfu\", \"version\": \"1.1.0\", \"page\": \"https://www.nexusmods.com/gta5\" }]\r\n}\r\n");
        Directory.CreateDirectory(kept); var real = CodeWalker.Find(Finder.Downloads(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Port Manager")); if (real != null) File.Copy(real, Path.Combine(kept, "CodeWalker.Core.dll"));  // else the window says it is missing
        Json.Write(Path.Combine(kept, "folders.json"), new { gta = gta, games = f }); box = null; return 0;
    }

    /// <summary>Before a release: do the links in ports.json work, and is our CodeWalker.Core still the newest? Asks the real sites, so it is not one of the tests.</summary>
    static int LinksWork()
    {
        var bad = 0; var l = Catalogue.Read(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json")).links;
        Action<string, Func<string>> look = (n, f) => { try { Console.WriteLine("ok   " + n + ": " + f()); } catch (Exception x) { bad++; Console.WriteLine("BAD  " + n + ": " + x.Message); } };
        Func<string, string> head = a => { var q = (HttpWebRequest)WebRequest.Create(a); q.UserAgent = "PortManager"; using (var r = q.GetResponse()) { if (r.ContentType.StartsWith("text/")) throw new Exception("a page, not a file"); return a + " gives " + Path.GetFileName(r.ResponseUri.AbsolutePath); } };
        look("Script Hook V", () => "newest version " + Updates.Hook(l.hook)); look("OpenIV", () => head(l.openiv)); look("CodeWalker.Core", () => { var d = Path.Combine(Path.GetTempPath(), "port manager link check"); CodeWalker.Get(d, d); Directory.Delete(d, true); return "downloaded, and it is the right file"; });
        foreach (var port in Catalogue.Read(Path.Combine(Path.GetDirectoryName(Self), @"..\ports.json")).ports) { var q = port; look(q.name, () => { if (q.zip == "") throw new Exception("no zip to download"); var d = Path.Combine(Path.GetTempPath(), "port manager link check"); var f = Updates.Fetch(q, d, x => { }, () => false); var v = Package.Peek(f); Directory.Delete(d, true); if (v.id != q.id || v.version != q.version) throw new Exception("holds " + v.id + " " + v.version); return q.File + " downloaded, version " + v.version; }); }
        look("its newest version", () => { using (var w = new WebClient()) { var all = Json.Parse<Dictionary<string, string[]>>(w.DownloadString("https://api.nuget.org/v3-flatcontainer/codewalker.core/index.json"))["versions"]; if (!CodeWalker.Page.EndsWith("/" + all.Last())) throw new Exception(all.Last() + " is out: try the ports with it, then change Page and Sha in Finder.cs"); return all.Last(); } });
        return bad;
    }

    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "demo") return Demo();
        if (a.Length > 1 && a[0] == "ask") { try { var c = Updates.Ask(a[1]); Console.WriteLine("works: the online file names version " + c.manager.version + " and " + c.ports.Length + " ports"); if (c.manager.sha != "") Console.WriteLine("works: \"Update now\" gets the right zip, " + Updates.Get(c.manager).Length + " bytes"); return 0; } catch (Exception x) { Console.WriteLine("does not work: " + x.Message); return 1; } }
        if (a.Length > 0 && a[0] == "links") return LinksWork();
        if (a.Length > 0 && a[0] == "pack") return Pack();
        if (a.Length > 0 && a[0] == "sleep") { Thread.Sleep(60000); return 0; }
        if (a.Length > 0 && a[0] == "die") return Die(a);
        if (a.Length > 1 && a[0] == "archive") return Archive(a[1]);
        try
        {
            var tests = new Action[] { ZipChosen, LibrarySeen, SwitchAndUninstall, SeveralAtOnce, ThingsInTheWay, LockedArchive, OtherModsChange, GameRunning, BadPackages, UpdatesSeen, HookPut, ProgramRenewed, PortFetched }.ToDictionary(t => t.Method.Name);
            foreach (var job in new[] { "play akmash", "play vadertfu", "off akmash", "uninstall akmash", "install akmash" }) foreach (var open in new[] { true, false }) foreach (var first in new[] { 1, 2, 3 }) { var o = open; var j = job; var f = first; tests["cuts " + f + ", " + j + (o ? "" : ", locked archive")] = () => PowerCuts(o, j, f, 3); }
            if (a.Length > 0) { tests[a[0]](); Console.WriteLine("ok  " + a[0] + ", " + count + " checks"); return 0; }
            // each one in its own process with its own folder, a few at a time, the long ones first
            var bad = Partitioner.Create(tests.Keys.Reverse().ToList(), true).AsParallel().WithDegreeOfParallelism(Math.Max(2, Math.Min(tests.Count, Environment.ProcessorCount * 3 / 4))).Count(t =>
            {
                using (var p = Process.Start(new ProcessStartInfo(Self, "\"" + t + "\"") { UseShellExecute = false })) { p.WaitForExit(); return p.ExitCode != 0; }
            });
            Console.WriteLine(bad == 0 ? "ALL OK" : bad + " FAILED"); return bad;
        }
        catch (Exception x) { Console.WriteLine(string.Join(" ", a) + ": " + x); return 1; }
        finally { if (box != null && Directory.Exists(box)) try { Directory.Delete(box, true); } catch (IOException) { } }
    }
}
