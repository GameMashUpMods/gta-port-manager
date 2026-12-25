// Install, play, switch off, uninstall. Everything it keeps is in one folder inside the GTA folder, so that moving a file is a rename:
//   _port_manager\ports\<id>\port.json   what was installed: the catalogue entry, the version, every file
//   _port_manager\ports\<id>\files\      the port's files while it is parked, laid out like the GTA folder
//   _port_manager\ports\<id>\before\     files that were in its way, put back when it is parked
//   _port_manager\state.json             which port is in the GTA folder, how far the last step came, what was changed in update.rpf
//   _port_manager\backup\, ready.rpf     whole copy of mods\update\update.rpf; one the port's converter prepared
// Installing only fills ports\<id>. Play is the only step that puts something into the game, Park the only one that takes it out again,
// and Park works from any point at which Play was cut off.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

public class State { public string current, step; public List<string> dirs = new List<string>(); public SharedNote shared; }
public class Installed { public Port port; public string version = ""; public List<string> put = new List<string>(); }

public class Manager
{
    public static Action Tick = () => { };                    // called at every point where a power cut could happen; the tests stop the program there
    public static string[] GameNames = { "GTA5", "GTA5_BE", "PlayGTAV", "GTAVLauncher" };
    public Func<bool> Running = () => GameNames.Any(n => Process.GetProcessesByName(n).Length > 0);
    public Action<string> Say = s => { };

    /// <summary>CodeWalker.Core.dll, for the converters</summary>
    public string Library = "";
    readonly string gta, home, kept; readonly Port[] all; State st; Process converter; volatile bool cancelled;
    const string Archive = "mods/update/update.rpf";

    /// <param name="kept">where the settings of uninstalled ports and the log go</param>
    public Manager(string gta, Port[] all, string kept)
    {
        this.gta = Path.GetFullPath(gta).TrimEnd('\\'); this.all = all; this.kept = kept; home = Path.Combine(this.gta, "_port_manager"); Load();
    }
    void Load() { st = File.Exists(In("state.json")) ? Json.Read<State>(In("state.json")) : new State(); }
    string In(params string[] p) { return p.Aggregate(home, (a, b) => Path.Combine(a, b.Replace('/', '\\'))); }
    string Game(string rel) { return Path.Combine(gta, rel.Replace('/', '\\')); }
    void Save() { Json.Write(In("state.json"), st); Tick(); }

    public string Active { get { return st.step == "active" ? st.current : null; } }
    public bool Interrupted { get { return st.step != null && st.step != "active" || Directory.Exists(In("old")) || Directory.Exists(In("work")); } }
    public Installed Get(string id) { var f = In("ports", id, "port.json"); return File.Exists(f) ? Json.Read<Installed>(f) : null; }

    /// <summary>The port is in the GTA folder, but was not put there by this program.</summary>
    public bool Foreign(Port p) { return Get(p.id) == null && Names.Find(gta, p.files).Count > 0; }

    void Guard()
    {
        if (Running()) throw new Refused("GTA V is running. Close the game and its launcher first. Nothing was changed.");
        Recover();
    }

    /// <summary>Finishes what a crash or a power cut left half done: always back to "parked".</summary>
    public void Recover()
    {
        Load();
        if (st.step != null && st.step != "active") { Say("Cleaning up after a step that was cut off"); Park(); }
        if (Directory.Exists(In("old")))
            foreach (var d in Directory.GetDirectories(In("old")))
            {
                var now = In("ports", Path.GetFileName(d));
                if (Directory.Exists(now)) Wipe(d); else { Directory.CreateDirectory(In("ports")); Directory.Move(d, now); }
            }
        Wipe(In("old")); Wipe(Temp); Wipe(In("work")); Finish();
    }

    // ---------------------------------------------------------------------------------------------- install

    public void Install(Package pkg, Port port, string guest)
    {
        cancelled = false; Guard();
        if (pkg.id != port.id) throw new Refused("This zip belongs to another port.");
        if (Foreign(port)) throw new Refused(ForeignSay(port));
        var work = In("work"); Wipe(work); Wipe(Temp); Directory.CreateDirectory(work);
        try
        {
            var zip = In("work", "zip"); var fresh = In("work", "port"); var files = Path.Combine(fresh, "files");
            Say("Unpacking"); pkg.Unpack(zip); Directory.CreateDirectory(fresh);
            if (Directory.Exists(Path.Combine(zip, "gta"))) Directory.Move(Path.Combine(zip, "gta"), files); else Directory.CreateDirectory(files);
            if (pkg.converter != "")
            {
                Say("Converting your own copy of " + port.game.name + ". This can take long");
                Convert(zip, pkg, "build", new Dictionary<string, string> { { "PORT_GTA", gta }, { "PORT_GAME", guest }, { "PORT_OUT", files } });
            }

            var now = new Installed { port = port, version = pkg.version, put = Names.Under(files) };
            foreach (var f in now.put)
            {
                Names.Check(f);
                if (!Names.Match(port.files.Concat(port.settings), f)) throw new Refused("\"" + f + "\" is not on this port's own list. Nothing was installed.");
            }
            foreach (var f in port.files)
                if (!now.put.Any(g => Names.Match(new[] { f }, g))) throw new Refused("\"" + f + "\" is missing: the package or its converter is not complete. Nothing was installed.");
            if (port.pack != "" && !Rpf.Readable(Game(Archive)) && !(File.Exists(In("ready.rpf")) && ReadyFits())) Prepare(zip, pkg);
            if (Running()) throw new Refused("GTA V was started meanwhile. Close it and install again. Nothing was changed.");

            // the player's own choices win over the ones in the package
            var keep = Path.Combine(kept, "settings", port.id); var had = Get(port.id); var play = Active == port.id;
            if (had == null) foreach (var f in Names.Find(keep, port.settings)) CopyOver(Path.Combine(keep, f.Replace('/', '\\')), Path.Combine(files, f.Replace('/', '\\')));
            else
            {
                if (play) Park();
                var old = In("ports", port.id, "files");
                foreach (var f in Names.Under(old).Where(f => !Names.Match(port.files.Concat(had.port.files), f) || Names.Match(port.settings, f))) CopyOver(Path.Combine(old, f.Replace('/', '\\')), Path.Combine(files, f.Replace('/', '\\')));
            }
            Json.Write(Path.Combine(fresh, "port.json"), now); Directory.CreateDirectory(In("ports")); Tick();
            if (had != null) { Directory.CreateDirectory(In("old")); Directory.Move(In("ports", port.id), In("old", port.id)); Tick(); }
            Directory.Move(fresh, In("ports", port.id)); Tick();
            if (had != null) Wipe(In("old"));
            if (play) Play(port.id);
        }
        finally { try { Wipe(Temp); Wipe(work); Finish(); } catch (Exception x) { Log("tidying up is left for the next start: " + x.Message); } }  // a stopped converter can hold its files a moment longer
    }

    /// <summary>The converter's temp folder: short, because games have long paths, and ours, so nothing is left behind when it is stopped.</summary>
    string Temp { get { return Path.Combine(kept, "temp"); } }

    static void CopyOver(string a, string b) { Directory.CreateDirectory(Path.GetDirectoryName(b)); File.Copy(a, b, true); }

    void Convert(string zip, Package pkg, string step, Dictionary<string, string> give)
    {
        var dir = Path.Combine(zip, "converter"); var exe = Path.Combine(dir, pkg.converter);
        if (!File.Exists(exe)) throw new Refused("The converter is missing in the zip. Nothing was installed.");
        var cmd = exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase); var last = "";
        var p = new Process { StartInfo = new ProcessStartInfo(cmd ? Path.Combine(Environment.SystemDirectory, "cmd.exe") : exe, cmd ? "/d /c .\\" + pkg.converter : "")
            { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 } };
        p.StartInfo.EnvironmentVariables["PORT_STEP"] = step; p.StartInfo.EnvironmentVariables["PORT_CODEWALKER"] = Library;
        Directory.CreateDirectory(Temp); p.StartInfo.EnvironmentVariables["TEMP"] = p.StartInfo.EnvironmentVariables["TMP"] = Temp;
        foreach (var g in give) p.StartInfo.EnvironmentVariables[g.Key] = g.Value ?? "";
        DataReceivedEventHandler heard = (o, e) => { if (string.IsNullOrWhiteSpace(e.Data)) return; last = e.Data.Trim(); Log(last); Say(last); };
        p.OutputDataReceived += heard; p.ErrorDataReceived += heard;
        using (p)
        {
            p.Start(); converter = p; p.BeginOutputReadLine(); p.BeginErrorReadLine();
            if (cancelled) Cancel();
            p.WaitForExit(); converter = null;
            if (cancelled) throw new Refused("Stopped. Nothing was installed.");
            if (p.ExitCode != 0) throw new Refused("The port's converter stopped with a fault: " + last + "\n\nNothing was installed. All it said is in " + LogFile);
        }
    }

    /// <summary>Stops a converter that is at work, with everything it started. Nothing is in the game at that point.</summary>
    public void Cancel()
    {
        cancelled = true; var p = converter;
        try { if (p != null) Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true }).WaitForExit(); }
        catch (InvalidOperationException) { }  // it ended by itself just now
    }

    /// <summary>Puts Script Hook V and its loader out of the maker's zip into the GTA folder. A loader that is there stays; an old Script Hook V stays beside the new one as .old.</summary>
    public void PutHook(string zip)
    {
        if (Running()) throw new Refused("GTA V is running. Close the game and its launcher first. Nothing was changed.");
        Say("Putting Script Hook V into the GTA folder");
        using (var z = ZipFile.OpenRead(zip))
            foreach (var name in new[] { "dinput8.dll", "ScriptHookV.dll" })
            {
                var to = Game(name); if (name == "dinput8.dll" && File.Exists(to)) continue;
                var e = z.GetEntry("bin/" + name); if (e == null || e.Length > 32 << 20) throw new Refused("That zip is not Script Hook V as its maker packs it. Nothing was changed.");
                e.ExtractToFile(to + ".new", true);
                if (File.Exists(to)) File.Replace(to + ".new", to, to + ".old"); else File.Move(to + ".new", to);
            }
    }

    // ---------------------------------------------------------------------------------- play, switch off, uninstall

    public void Play(string id)
    {
        Guard(); if (Active == id) return;
        var i = Get(id); if (i == null) throw new Refused("This port is not installed.");
        foreach (var p in all.Where(p => p.id != id && Foreign(p))) throw new Refused(ForeignSay(p));
        var store = In("ports", id, "files"); var lost = i.put.Where(f => !Names.Match(i.port.settings, f) && !File.Exists(Path.Combine(store, f.Replace('/', '\\')))).ToList();
        if (lost.Count > 0) throw new Refused(lost.Count + " files of this port are gone, for example " + lost[0] + ". Install it again from its zip.");
        if (Active != null) Park();

        Say("Putting it into the game"); var files = Names.Under(store);
        st = new State { current = id, step = "aside", dirs = NewDirs(files.Concat(i.port.pack == "" ? new string[0] : new[] { Archive })) }; Save();
        try
        {
            foreach (var f in Names.Find(gta, i.port.All)) Move(Game(f), In("ports", id, "before", f));
            st.step = "in"; Save();
            foreach (var f in files) Move(Path.Combine(store, f.Replace('/', '\\')), Game(f));
            if (i.port.pack != "") SharedOn(i.port);
            st.step = "active"; Save();
        }
        catch (Exception)
        {
            try { Park(); } catch (Exception x) { Log("putting back failed, tried again at the next start: " + x); }
            throw;
        }
    }

    public void SwitchOff() { Guard(); if (Active != null) Park(); Finish(); }

    public void Uninstall(string id)
    {
        Guard(); var i = Get(id); if (i == null) return;
        if (Active == id) Park();
        var store = In("ports", id, "files"); foreach (var f in Names.Find(store, i.port.settings)) CopyOver(Path.Combine(store, f.Replace('/', '\\')), Path.Combine(kept, "settings", id, f.Replace('/', '\\')));
        Say("Removing"); Wipe(In("work")); Directory.CreateDirectory(In("work")); Directory.Move(In("ports", id), In("work", id)); Tick();
        Wipe(In("work")); Finish();
    }

    void Park()
    {
        var id = st.current; var p = Get(id).port; Say("Parking " + p.name);
        if (st.step == "active" || st.step == "in")
        {
            st.step = "in"; Save();
            SharedOff();  // first: the game must not look for a pack that is gone
            foreach (var f in Names.Find(gta, p.All))
            {
                var to = In("ports", id, "files", f); if (File.Exists(to)) File.Delete(to);  // the one that was in use is the newer one
                Move(Game(f), to);
            }
            st.step = "back"; Save();
        }
        foreach (var f in Names.Under(In("ports", id, "before")))
        {
            var to = Game(f); for (var n = 1; File.Exists(to); n++) to = Game(f) + ".before-port-" + n;  // never over something
            Move(In("ports", id, "before", f), to);
        }
        foreach (var d in st.dirs.OrderByDescending(d => d.Length)) DropEmpty(Game(d));
        st = new State(); Save();
    }

    void Move(string a, string b) { Directory.CreateDirectory(Path.GetDirectoryName(b)); File.Move(a, b); Tick(); }

    List<string> NewDirs(IEnumerable<string> files)
    {
        var d = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in files) for (var i = f.LastIndexOf('/'); i > 0; i = f.LastIndexOf('/', i - 1)) if (!Directory.Exists(Game(f.Substring(0, i)))) d.Add(f.Substring(0, i));
        return d.ToList();
    }
    static void DropEmpty(string dir)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var d in Directory.GetDirectories(dir)) DropEmpty(d);
        if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    /// <summary>Nothing installed any more: nothing of this program stays in the GTA folder.</summary>
    void Finish()
    {
        if (st.step == null && !(Directory.Exists(In("ports")) && Directory.GetDirectories(In("ports")).Length > 0) && !Directory.Exists(In("old"))) Wipe(home);
    }
    static void Wipe(string dir)
    {
        dir = @"\\?\" + Path.GetFullPath(dir);  // so that paths may be longer than 260 characters
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)) if ((File.GetAttributes(f) & FileAttributes.ReadOnly) != 0) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(dir, true);
    }

    // --------------------------------------------------------------------- the archive all ports share: mods\update\update.rpf

    string Source { get { return File.Exists(Game(Archive)) ? Game(Archive) : Game("update/update.rpf"); } }
    static string Stamp(string f) { var i = new FileInfo(f); return i.Length + " " + i.LastWriteTimeUtc.Ticks; }
    bool ReadyFits() { return File.Exists(In("ready.txt")) && File.ReadAllText(In("ready.txt")) == Stamp(Source); }

    /// <summary>GTA's own archive is encrypted. The port's converter, which has the tools for it, opens a copy; the original is only read.</summary>
    void Prepare(string zip, Package pkg)
    {
        if (!File.Exists(Source)) throw new Refused("update\\update.rpf is missing in the GTA folder. Let the launcher check the game's files.");
        if (pkg.converter == "") throw new Refused("mods\\update\\update.rpf is missing or encrypted. Open it once with OpenIV in edit mode, then install again.");
        Say("Copying update.rpf for the mods folder"); File.Delete(In("ready.rpf")); File.Delete(In("ready.txt"));
        var f = In("work", "update.rpf"); var stamp = Stamp(Source); Disk.Need(home, new FileInfo(Source).Length); File.Copy(Source, f); File.SetAttributes(f, FileAttributes.Normal);
        Say("Opening the copy"); Convert(zip, pkg, "open", new Dictionary<string, string> { { "PORT_GTA", gta }, { "PORT_FILE", f } });
        if (!Rpf.Readable(f)) throw new Refused("The port's converter could not open the copy of update.rpf. Nothing was installed.");
        File.Move(f, In("ready.rpf")); File.WriteAllText(In("ready.txt"), stamp);
    }

    void SharedOn(Port p)
    {
        var path = Game(Archive); st.shared = new SharedNote();
        if (!Rpf.Readable(path))
        {
            if (!File.Exists(In("ready.rpf")) || !ReadyFits()) throw new Refused("GTA's update.rpf has changed since this port was installed, probably by a game update. Install the port again from its zip.");
            st.shared.placed = true; Save();
            if (File.Exists(path)) Move(path, In("aside.rpf"));
            Move(In("ready.rpf"), path);
        }
        else if (!File.Exists(In("backup", "update.rpf")) || Stamp(In("backup", "update.rpf")) != Stamp(path))
        {
            Say("Making a safety copy of update.rpf"); Directory.CreateDirectory(In("backup")); Disk.Need(home, new FileInfo(path).Length);
            File.Copy(path, In("backup", "update.rpf"), true); Tick();
        }
        var time = File.GetLastWriteTimeUtc(path); var fresh = new Dictionary<string, string>();
        using (var r = new Rpf(path, true))
        {
            string list = r.Read(Rpf.List), config = r.Read(Rpf.Config), config2 = config; var n = st.shared;
            if (!Texts.Has(list, p.pack)) { fresh[Rpf.List] = Texts.Add(list, p.pack); n.line = true; }
            foreach (var l in p.limits) { var had = Texts.Get(config2, l.Key); if (had < l.Value) { config2 = Texts.Set(config2, l.Key, l.Value); n.limits[l.Key] = new[] { had, l.Value }; } }
            if (config2 != config) fresh[Rpf.Config] = config2;
            r.Write(fresh, (edits, toc, length) => { n.edits = edits; n.toc = toc; n.length = length; n.time = time.Ticks; Save(); });
        }
        Check(path, fresh);
    }

    void SharedOff()
    {
        var n = st.shared; if (n == null) return;
        var path = Game(Archive); var untouched = true;
        if (!(n.placed && File.Exists(In("ready.rpf"))))  // else it never got there, or is back already
        {
            if (File.Exists(path) && n.toc != null)
            {
                untouched = false;
                try
                {
                    using (var r = new Rpf(path, true)) untouched = r.Undo(n);
                    if (untouched) File.SetLastWriteTimeUtc(path, new DateTime(n.time, DateTimeKind.Utc)); else TakeOut(path, n);
                }
                catch (Rpf.Unreadable) { }  // somebody put a fresh archive there: nothing of ours is in it
            }
            if (n.placed && untouched && File.Exists(path)) Move(path, In("ready.rpf"));
        }
        if (File.Exists(In("aside.rpf")))
        {
            var to = path; for (var i = 1; File.Exists(to); i++) to = path + ".before-port-" + i;
            Move(In("aside.rpf"), to);
        }
        if (!untouched && File.Exists(In("backup", "update.rpf"))) File.Delete(In("backup", "update.rpf"));  // out of date; the next Play makes a new one
        st.shared = null; Save();
    }

    /// <summary>Another mod changed the archive since: its changes stay, only our own line and numbers go.</summary>
    void TakeOut(string path, SharedNote n)
    {
        var fresh = new Dictionary<string, string>(); var pack = Get(st.current).port.pack;
        using (var r = new Rpf(path, true))
        {
            string list = r.Read(Rpf.List), config = r.Read(Rpf.Config), config2 = config;
            if (n.line && Texts.Has(list, pack)) fresh[Rpf.List] = Texts.Drop(list, pack);
            foreach (var l in n.limits) if (Texts.Get(config2, l.Key) == l.Value[1]) config2 = Texts.Set(config2, l.Key, l.Value[0]);
            if (config2 != config) fresh[Rpf.Config] = config2;
            r.Write(fresh, (e, t, l) => { });
        }
        Check(path, fresh);
    }

    static void Check(string path, Dictionary<string, string> want)
    {
        using (var r = new Rpf(path, false)) foreach (var w in want) if (r.Read(w.Key) != w.Value) throw new IOException(w.Key + " did not read back as written");
    }

    // -------------------------------------------------------------------------------------------------------------------

    static string ForeignSay(Port p) { return p.name + " is already in the GTA folder, but was not put there by this program. Remove it first the way it was installed (its own uninstaller), so that nothing gets mixed up."; }

    public string LogFile { get { return Path.Combine(kept, "log.txt"); } }
    public void Log(string s) { lock (this) { Directory.CreateDirectory(kept); File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n", Encoding.UTF8); } }
}
