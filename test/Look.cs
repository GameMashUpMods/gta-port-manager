// Runs the real window beside the screen, without taking the keyboard, presses its buttons and saves pictures of it.
// Look.exe (pretend folder like bin\demo) (folder for the pictures)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class LookTest
{
    static ManagerWindow w; static string to; static int bad, sharp = 1;
    static IEnumerable<DependencyObject> Under(DependencyObject o) { for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); yield return c; foreach (var d in Under(c)) yield return d; } }
    static string Name(Button b) { return b.GetValue(System.Windows.Automation.AutomationProperties.NameProperty) as string; }
    static Button Find(Visual where, string name, int n = 0) { return Under(where).OfType<Button>().Where(b => b.IsVisible && Name(b) == name).Skip(n).FirstOrDefault(); }
    static void Press(Visual where, string name, int n = 0)
    {
        var b = Find(where, name, n); if (b == null || !b.IsEnabled) { Check(false, "button " + name + (b == null ? " is not there" : " is off")); return; }
        w.Dispatcher.BeginInvoke((Action)(() => typeof(ButtonBase).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(b, null)));  // later: it may open a question and wait there
    }
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAILED ") + what); if (!ok) bad++; }
    static void Snap(FrameworkElement e, string name)
    {
        var r = new RenderTargetBitmap((int)Math.Ceiling(e.ActualWidth * sharp), (int)Math.Ceiling(e.ActualHeight * sharp), 96 * sharp, 96 * sharp, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var c = d.RenderOpen()) c.DrawRectangle(w.Background, null, new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        r.Render(d); r.Render(e); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(Path.Combine(to, name + ".png"))) p.Save(f);
    }
    static T Field<T>(object o, string name) { return (T)o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o); }
    static string Texts(Visual v) { return string.Join("\n", Under(v).OfType<TextBlock>().Where(x => x.IsVisible).Select(x => new TextRange(x.ContentStart, x.ContentEnd).Text)); }
    static FrameworkElement Page { get { return (FrameworkElement)w.Content; } }
    static Window Question() { return Application.Current.Windows.OfType<Window>().FirstOrDefault(x => x != w && x.IsVisible); }
    static async Task Wear(string theme)
    {
        Press(Page, "Settings"); await Task.Delay(400); var sheet = Find(Page, "Settings"); Popup p = null; foreach (var x in PresentationSource.CurrentSources.OfType<PresentationSource>()) if (x.RootVisual != null && Find((Visual)x.RootVisual, theme) != null) { Snap((FrameworkElement)x.RootVisual, "settings " + theme); Press((Visual)x.RootVisual, theme); p = new Popup(); }
        Check(p != null, "the settings offer " + theme); await Task.Delay(700); Check(File.ReadAllText(Path.Combine(kept, "folders.json")).Contains("\"theme\":\"" + theme + "\""), theme + " is remembered");
    }
    static string kept;

    static async Task Run(string demo)
    {
        Gallery.Live = true; await Task.Delay(2600); Snap(Page, "1 harbour"); var g = Under(Page).OfType<Gallery>().ToList(); Check(g.Count == 2, "two galleries");
        foreach (var x in g) { var f = Field<MediaElement>(x, "film"); Check(f != null && f.HasVideo && f.Position.TotalSeconds > .5, "the film plays, at " + (f == null ? "none" : f.Position.TotalSeconds.ToString("0.0") + " s of " + (f.NaturalDuration.HasTimeSpan ? f.NaturalDuration.TimeSpan.TotalSeconds : 0))); Check(f != null && f.IsMuted && !f.HasAudio, "without sound"); }
        var film = Field<MediaElement>(g[0], "film"); film.Position = TimeSpan.FromSeconds(29.2); await Task.Delay(1800); Check(film.Position.TotalSeconds < 5, "it starts again at its end: " + film.Position.TotalSeconds.ToString("0.0"));
        Press(g[0], "Pause the film"); await Task.Delay(300); var at = film.Position; await Task.Delay(400); Check(film.Position == at, "pause"); Press(g[0], "Play the film"); await Task.Delay(500); Check(film.Position != at, "and on");
        for (var i = 0; i < 3; i++) Press(g[0], "Next picture"); await Task.Delay(700); Check(Texts(g[0]).Contains("Glide into the Batmobile  ·  4 of 7"), "three quick clicks: the fourth picture"); Snap(Page, "2 harbour photo"); Press(g[0], "Previous picture"); await Task.Delay(600); Check(Texts(g[0]).Contains("Freeflow fights  ·  3 of 7"), "back"); for (var i = 0; i < 5; i++) Press(g[0], "Next picture"); await Task.Delay(700); Check(Texts(g[0]).Contains("Film  ·  1 of 7"), "round to the film");
        await Wear("Hearth"); await Task.Delay(500); Snap(Page, "3 hearth"); await Wear("Moss"); await Task.Delay(500); Snap(Page, "4 moss"); Press(Page, "Darth Vader (The Force Unleashed)"); await Task.Delay(800); Snap(Page, "5 moss vader"); Check(Under(Page).OfType<Gallery>().Count() == 1, "one large"); Press(Page, "Batman: Arkham Knight Madness"); await Task.Delay(500);

        foreach (var theme in new[] { "Moss", "Hearth", "Harbour" })
        {
            if (theme != "Moss") await Wear(theme);
            Field<Manager>(w, "manager").Running = () => false;  // the folder is a pretend one, the player's own game may be running
            Press(Page, "Install"); await Task.Delay(500); var q = Question(); Check(q != null, "it asks before it installs"); if (q == null) return; Snap((FrameworkElement)q.Content, "question " + theme); Press(q, "Install"); await Task.Delay(4300);
            var k = Under(Page).OfType<Key>().First(x => Name(x) == "Install" && x.IsVisible); Snap(Page, "6 " + theme + " at work"); Check(Texts(k).Contains("%"), "it shows how far it is: " + Texts(k).Trim()); Check(Find(Page, "Stop") != null && !Find(Page, "Settings").IsEnabled, "stop is there, the settings are off");
            if (theme == "Moss") { Press(Page, "Stop"); await Task.Delay(1500); q = Question(); Check(q != null && Texts(q).Contains("Stopped"), "stopped"); if (q != null) Press(q, "OK"); await Task.Delay(500); Check(Find(Page, "Install") != null, "install is back"); continue; }
            for (var i = 0; i < 120 && Find(Page, "Put in the game") == null; i++) await Task.Delay(300); await Task.Delay(700); Snap(Page, "7 " + theme + " installed"); Check(!File.Exists(Path.Combine(demo, "GTA V", "AKMash.asi")), "not in the game yet");
            Press(Page, "Put in the game"); await Task.Delay(1500); Check(Texts(Page).Contains("In the game  ·  version 1.0") && File.Exists(Path.Combine(demo, "GTA V", "AKMash.asi")), "in the game"); Snap(Page, "8 " + theme + " active");
            Press(Page, "Take out of the game"); await Task.Delay(1200); Check(!File.Exists(Path.Combine(demo, "GTA V", "AKMash.asi")) && Find(Page, "Put in the game") != null, "switched off");
            Press(Page, "Uninstall"); await Task.Delay(500); q = Question(); Check(q != null, "it asks before it uninstalls"); if (q != null) Press(q, "Uninstall"); await Task.Delay(1200); Check(Find(Page, "Install") != null, "uninstalled");
        }
        w.Width = 900; w.Height = 560; File.Delete(Path.Combine(demo, "GTA V", "OpenIV.asi")); File.Delete(Path.Combine(demo, "GTA V", "ScriptHookV.dll")); await Task.Delay(2600); foreach (var theme in new[] { "", "Hearth", "Moss" }) { if (theme != "") await Wear(theme); await Task.Delay(400); Snap(Page, "9 small, something missing " + theme); Check(Find(Page, "Install requirements") != null && !Find(Page, "Install").IsEnabled, "first the requirements"); }
    }

    static object Call(string name, params object[] a) { return typeof(ManagerWindow).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w, a); }
    static void Set(string name, object v) { typeof(ManagerWindow).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(w, v); }
    static void Click(string link, int n = 0)
    {
        var h = Under(Page).OfType<TextBlock>().Where(x => x.IsVisible).SelectMany(x => x.Inlines.OfType<Hyperlink>()).Where(x => new TextRange(x.ContentStart, x.ContentEnd).Text == link).Skip(n).FirstOrDefault(); if (h == null) { Check(false, "link " + link + " is not there"); return; }
        w.Dispatcher.BeginInvoke((Action)(() => h.RaiseEvent(new RoutedEventArgs(Hyperlink.ClickEvent))));
    }
    /// <summary>Does it, and answers the window that comes up. Checks what that window says.</summary>
    static async Task Answer(Action what, string says, string button)
    {
        var later = w.Dispatcher.BeginInvoke(what); for (var i = 0; i < 30 && Question() == null; i++) await Task.Delay(100); await Task.Delay(200); var q = Question(); if (q == null) { Check(false, "it says: " + says + " (nothing came)"); return; }
        Check(Texts(q).Contains(says), "it says: " + says + (Texts(q).Contains(says) ? "" : "\n       but said: " + Texts(q))); Press(q, button); await Task.Delay(500);
    }
    static async Task Until(Func<bool> ok, string what) { for (var i = 0; i < 100 && !ok(); i++) await Task.Delay(150); await Task.Delay(300); Check(ok(), what); }
    static void Pack(string file, string id, string version) { using (var z = System.IO.Compression.ZipFile.Open(file, System.IO.Compression.ZipArchiveMode.Create)) foreach (var f in new[] { "port.json={\"id\":\"" + id + "\",\"version\":\"" + version + "\"}", "gta/VaderTFU.asi=PortMenuLink new " + version, "gta/VaderTFU.ini=fresh settings", "gta/VaderTFU/data/t.bin=x", "gta/mods/update/x64/dlcpacks/vadertfu/dlc.rpf=pack" }) using (var t = new StreamWriter(z.CreateEntry(f.Substring(0, f.IndexOf('='))).Open())) t.Write(f.Substring(f.IndexOf('=') + 1)); }

    /// <summary>Everything Run does not do.</summary>
    static async Task Features(string demo)
    {
        const string Vad = "Darth Vader (The Force Unleashed)"; Func<string, string> G = f => Path.Combine(demo, "GTA V", f), mods = f => Path.Combine(demo, "My mods", f); var ports = Field<Port[]>(w, "ports"); var bat = ports[0]; var vad = ports[1]; var m = Field<Manager>(w, "manager"); m.Running = () => false; Gallery.Live = true;
        await Task.Delay(800); Click("show the list"); await Task.Delay(400); Check(Texts(Page).Contains("Your own Batman: Arkham Knight"), "show the list"); Click("hide"); await Task.Delay(400); Check(!Texts(Page).Contains("Your own Batman"), "hide it");
        var g = Under(Page).OfType<Gallery>().First(); g.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(g), 0, System.Windows.Input.Key.Right) { RoutedEvent = UIElement.KeyDownEvent }); await Task.Delay(600); Check(Texts(g).Contains("The Dark Knight  ·  2 of 7"), "the arrow key turns the pictures");

        // choosing a zip
        var zips = Field<Folders>(w, "folders").zips; zips.Clear(); Call("Reload", true); await Task.Delay(500); Check(Texts(Page).Contains("The mod AKMash_1.1.0.zip missing:") && Find(Page, "Download the mod") != null && Find(Page, "Open the download page") != null && Find(Page, "Choose the zip") != null && Find(Page, "Install") == null, "without a zip: where to get it, and Choose the zip"); Snap(Page, "f1 no zip");
        await Answer(() => Call("Take", mods("packed again.rar"), null), "is not the zip of one of these ports", "OK"); await Answer(() => Call("Take", mods("Vader.zip"), bat), "belongs to " + Vad, "OK"); Check(zips.Count == 0, "wrong ones are not taken");
        Call("Take", mods("Vader.zip"), vad); Call("Take", mods(@"Batman\Batman 12 1.0.zip"), null); Call("Reload", false); await Task.Delay(500); Check(Find(Page, "Install", 1) != null && File.ReadAllText(Path.Combine(kept, "folders.json")).Contains("Vader.zip"), "both chosen, and remembered");

        // while the game runs, and closing while it works
        m.Running = () => true; Press(Page, "Install", 1); await Answer(() => { }, "from this file?", "Install"); await Answer(() => { }, "GTA V is running", "OK"); Check(!File.Exists(G("VaderTFU.asi")) && m.Get(vad.id) == null, "nothing is done while GTA runs"); m.Running = () => false;
        Press(Page, "Install", 0); await Answer(() => { }, "from this file?", "Cancel"); Check(m.Get(bat.id) == null && Find(Page, "Install") != null, "cancel in the question"); Check(Question() == null, "and the question is gone"); Press(Page, "Install", 0); await Answer(() => { }, "from this file?", "Install"); await Task.Delay(1500); await Answer(() => w.Close(), "It is still working", "OK"); Check(w.IsVisible, "it stays open while it works"); if (!w.IsVisible) return; await Until(() => Find(Page, "Put in the game") != null, "and finishes");

        // two mods, one active; a newer zip; a newer version online
        Press(Page, "Install"); await Answer(() => { }, "from this file?", "Install"); await Until(() => m.Get(vad.id) != null && Find(Page, "Put in the game", 1) != null, "both are installed"); Press(Page, "Put in the game", 0); await Until(() => m.Active.Contains(bat.id) && Find(Page, "Take out of the game") != null, "Batman is in the game"); Press(Page, "Put in the game", 0); await Until(() => m.Active.Length == 2 && Find(Page, "Take out of the game", 1) != null && File.Exists(G("VaderTFU.asi")) && File.Exists(G("AKMash.asi")) && File.Exists(G("PortMenu.asi")), "Vader beside Batman, and the shared menu"); Check(Texts(Page).Contains("press F10"), "it says how to choose"); Snap(Page, "f2 two mods");
        File.WriteAllText(G("VaderTFU.ini"), "my settings"); await Answer(() => Call("Take", mods("Vader.zip"), vad), "You already have version 1.1.0", "OK"); Pack(mods("Vader2.zip"), vad.id, "1.2.0"); Call("Take", mods("Vader2.zip"), vad); Call("Reload", false); await Task.Delay(500); Press(Page, "Update to 1.2.0"); await Answer(() => { }, "1.2.0 from this file?", "Install"); await Until(() => m.Get(vad.id).version == "1.2.0" && Find(Page, "Update to 1.2.0") == null, "the mod is updated"); Check(!Texts(Page).Contains("had to go out") && File.Exists(G("VaderTFU.asi")), "and still in the game"); Check(File.ReadAllText(G("VaderTFU.ini")) == "my settings", "its settings are kept"); Check(File.ReadAllText(G("VaderTFU.asi")) == "PortMenuLink new 1.2.0" && m.Active.Length == 2, "with the new file");
        var list = Path.Combine(demo, "online.json"); var own = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ports.json")); File.WriteAllText(list, own.Replace("\"version\": \"" + Updates.Mine + "\"", "\"version\": \"9.0\"").Replace("\"version\": \"1.1.0\",\n      \"zip\": \"" + vad.zip, "\"version\": \"1.3\",\n      \"zip\": \"" + vad.zip)); Call("AskForUpdates"); await Until(() => Find(Page, "Get version 1.3") != null && Texts(Page).Contains("Port Manager 9.0 is out"), "a newer mod and a newer program are announced"); Snap(Page, "f3 news"); File.WriteAllText(list, own); Call("AskForUpdates"); await Until(() => Texts(Page).Contains("you are up to date") && !Texts(Page).Contains("9.0 is out"), "up to date");
        File.Delete(list); Call("AskForUpdates"); await Until(() => Texts(Page).Contains("could not look for updates"), "no connection: one line, no window"); Check(Question() == null, "no window");
        Press(Page, "Uninstall", 1); await Answer(() => { }, "out of the GTA folder?", "Uninstall"); await Until(() => m.Get(vad.id) == null && !File.Exists(G("VaderTFU.asi")), "the active one is uninstalled");

        // installed by hand
        File.WriteAllText(G("VaderTFU.asi"), "by hand"); await Until(() => Texts(Page).Contains("not put there by this program"), "one put there by hand is seen by itself"); Check(!Find(Page, "Install").IsEnabled, "and left alone"); Snap(Page, "f4 by hand"); File.Delete(G("VaderTFU.asi"));

        // Install requirements. "opened" is set first, so that no page opens in the browser of whoever runs this
        var down = Path.Combine(demo, "Downloads"); File.Delete(G("ScriptHookV.dll")); File.Delete(G("OpenIV.asi")); await Until(() => Find(Page, "Install requirements") != null, "Install requirements shows up when something is missing"); Set("opened", "hook"); Set("guided", true); Call("Step"); await Task.Delay(400); Check(Texts(Page).Contains("click \"Download\" on the page that opened"), "Script Hook V is explained"); Snap(Page, "f5 guide"); await Wear("Moss"); Check(Texts(Page).Contains("click \"Download\" on the page that opened"), "the guide stays when the theme changes"); await Wear("Hearth"); await Wear("Harbour");
        using (var z = System.IO.Compression.ZipFile.Open(Path.Combine(down, "ScriptHookV_9000.0_1.zip"), System.IO.Compression.ZipArchiveMode.Create)) foreach (var f in new[] { "bin/ScriptHookV.dll", "bin/dinput8.dll" }) using (var t = new StreamWriter(z.CreateEntry(f).Open())) t.Write("hook");
        await Answer(() => { }, "Put Script Hook V from this file", "Go on"); await Until(() => File.Exists(G("ScriptHookV.dll")), "Script Hook V is put in"); Set("opened", "openiv"); if (Texts(Page).Contains("OpenIV")) Check(true, "then OpenIV"); await Until(() => Texts(Page).Contains("OpenIV.ASI: install it inside OpenIV") || Texts(Page).Contains("OpenIV: open the downloaded"), "OpenIV is explained"); Snap(Page, "f6 guide openiv");
        File.WriteAllText(G("OpenIV.asi"), "iv"); await Until(() => Texts(Page).Contains("All requirements are there"), "it sees when all is there"); Click("Close"); await Task.Delay(400); Check(!Texts(Page).Contains("All requirements are there") && Find(Page, "Install requirements") == null, "close the guide");
        File.Delete(Path.Combine(kept, "CodeWalker.Core.dll")); Set("opened", ""); Call("Reload", true); Press(Page, "Install requirements"); await Until(() => File.Exists(Path.Combine(kept, "CodeWalker.Core.dll")), "CodeWalker.Core is downloaded for real, from nuget.org");
        await Until(() => Texts(Page).Contains("All requirements are there"), "and that was the last one"); Field<Folders>(w, "folders").gta = Path.Combine(demo, "nowhere"); Call("Open"); await Task.Delay(400); Check(Texts(Page).Contains("GTA V Legacy was not found") && !Find(Page, "Install").IsEnabled, "without GTA: choose the folder first"); Snap(Page, "f7 no gta");
    }
    /// <summary>The program dies in the middle of an install ...</summary>
    static async Task Cut() { Field<Manager>(w, "manager").Running = () => false; await Task.Delay(500); await Wear("Moss"); Press(Page, "Install"); await Answer(() => { }, "from this file?", "Install"); await Task.Delay(2500); Check(Under(Page).OfType<Key>().Any(k => Texts(k).Contains("%")), "cut off at work"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
    /// <summary>... and is started again.</summary>
    static async Task After(string demo) { await Until(() => Texts(Page).Contains("The last step was cut off. Everything was put back") || Field<Manager>(w, "manager").Running(), "after a crash everything is put back, and it says so"); await Task.Delay(500); Check(Field<Theme>(w, "t").Name == "Moss", "the theme is the chosen one"); Check(Find(Page, "Install") != null && !File.Exists(Path.Combine(demo, "GTA V", "AKMash.asi")), "it can be installed again"); }
    /// <summary>The mod's file and CodeWalker.Core: downloaded, stopped and picked by hand, in every theme. A slow server of our own stands in for GitHub.</summary>
    static async Task Mods(string demo)
    {
        var bat = Field<Port[]>(w, "ports")[0]; var mods = Path.Combine(demo, @"Downloads\GTA5 Port Mods"); var folders = Field<Folders>(w, "folders"); var dll = Path.Combine(kept, "CodeWalker.Core.dll"); Gallery.Live = true; var real = Path.Combine(demo, "AKMash_1.1.0.zip"); using (var z = System.IO.Compression.ZipFile.Open(real, System.IO.Compression.ZipArchiveMode.Create)) { using (var t = new StreamWriter(z.CreateEntry("port.json").Open())) t.Write("{\"id\":\"akmash\",\"version\":\"1.1.0\"}"); var b = new byte[3 << 20]; new Random(1).NextBytes(b); using (var t = z.CreateEntry("pad.bin").Open()) t.Write(b, 0, b.Length); }
        var bytes = File.ReadAllBytes(real); var web = new System.Net.HttpListener(); web.Prefixes.Add("http://localhost:8791/"); web.Start(); var serve = Task.Run(() => { while (true) { var c = web.GetContext(); try { c.Response.ContentLength64 = bytes.Length; for (var i = 0; i < bytes.Length; i += 65536) { c.Response.OutputStream.Write(bytes, i, Math.Min(65536, bytes.Length - i)); System.Threading.Thread.Sleep(45); } c.Response.Close(); } catch (Exception) { } } });
        Updates.Home = "http://localhost:8791/"; bat.zip = Updates.Home + "AKMash_1.1.0.zip"; bat.sha = CodeWalker.Hash(bytes);
        foreach (var theme in new[] { "Harbour", "Hearth", "Moss" })
        {
            Console.WriteLine("-- " + theme); if (Field<Theme>(w, "t").Name != theme) await Wear(theme); if (Directory.Exists(mods)) Directory.Delete(mods, true); File.Delete(dll); folders.zips.Clear(); Call("Reload", true); await Task.Delay(600); Snap(Page, "m1 " + theme);
            var says = Texts(Page); Check(says.Contains("The mod AKMash_1.1.0.zip missing:") && says.Contains("CodeWalker.Core missing:") && says.Contains("Its file is called codewalker.core.1.0.3.nupkg") && says.Contains("called \"GTA5 Port Mods\""), "both files are named, with the tip"); foreach (var b in new[] { "Download the mod", "Choose the zip", "Open the download page" }) Check(Find(Page, b) != null && Find(Page, b).IsEnabled, "button " + b);
            Click("download it", 0); await Until(() => File.Exists(dll) && Texts(Page).Contains("CodeWalker.Core is ready"), "CodeWalker.Core is downloaded"); var pack = Path.Combine(mods, "codewalker.core.1.0.3.nupkg"); Check(File.Exists(pack), "its file is in the folder"); File.Copy(pack, Path.Combine(demo, "picked.nupkg"), true);
            File.Delete(dll); Call("Reload", true); await Task.Delay(300); Check(Texts(Page).Contains("CodeWalker.Core missing:"), "missing again"); await Answer(() => Call("TakeLibrary", real), "is not the CodeWalker.Core these mods need", "OK"); Check(!File.Exists(dll), "a wrong file is not taken"); Call("TakeLibrary", Path.Combine(demo, "picked.nupkg")); await Task.Delay(300); Check(File.Exists(dll) && !Texts(Page).Contains("CodeWalker.Core missing:"), "picked by hand");
            Press(Page, "Download the mod"); await Task.Delay(1300); Snap(Page, "m2 " + theme); var k = Under(Page).OfType<Key>().First(x => x.IsVisible && Texts(x).Contains("%")); Check(k != null, "it shows how far it is: " + Texts(k).Trim()); Press(Page, "Stop"); await Answer(() => { }, "Stopped. Nothing was downloaded.", "OK"); await Task.Delay(300); Check(Directory.GetFiles(mods).Length == 1 && Find(Page, "Download the mod") != null, "stopped, nothing left over");
            Click("download it", 0); await Task.Delay(900); Check(Find(Page, "Stop") != null, "the link does the same as the button"); await Until(() => Find(Page, "Install") != null, "downloaded and chosen"); Check(File.Exists(Path.Combine(mods, "AKMash_1.1.0.zip")) && File.ReadAllText(Path.Combine(kept, "folders.json")).Contains("AKMash_1.1.0.zip") && Find(Page, "Install").IsEnabled, "in the folder, remembered, and it can be installed"); Snap(Page, "m3 " + theme); Click("show the list"); await Task.Delay(400); Check(Texts(Page).Contains("The mod AKMash_1.1.0.zip") && Texts(Page).Contains("choose another") && (theme == "Harbour" || theme == "Hearth" || !Texts(Page).Contains("Tip:")), "on the list with a tick"); Snap(Page, "m4 " + theme); Click("hide"); await Task.Delay(200);
            folders.zips.Clear(); Call("Reload", true); await Answer(() => Call("Take", Path.Combine(demo, @"My mods\Vader.zip"), bat), "belongs to Darth Vader", "OK"); Call("Take", Path.Combine(mods, "AKMash_1.1.0.zip"), bat); Call("Reload", false); await Task.Delay(300); Check(Find(Page, "Install") != null, "picked by hand from the folder");
        }
    }
    /// <summary>A copy of the program without the media folder.</summary>
    static async Task Bare() { await Task.Delay(800); foreach (var theme in new[] { "Hearth", "Moss", "Harbour" }) { await Wear(theme); Check(Find(Page, "Install") != null, theme + " works without films and photos"); } Snap(Page, "bare"); }

    /// <summary>The pictures of the page on GitHub, twice as sharp and without the folder names of this PC.</summary>
    static async Task Docs(string demo)
    {
        Action<string> snap = n => { Field<TextBlock>(w, "where").Text = @"GTA V Legacy:  C:\Program Files\Epic Games\GTAV"; Page.UpdateLayout(); Snap(Page, n); }; sharp = 2; w.Height = 620; await Task.Delay(1500);
        foreach (var theme in new[] { "Harbour", "Hearth", "Moss" }) { if (theme != "Harbour") { w.Height = 740; await Wear(theme); } foreach (var g in Under(Page).OfType<Gallery>().ToList()) while (!Texts(g).Contains("3 of 7")) { Press(g, "Next picture"); await Task.Delay(600); } await Task.Delay(400); snap(theme); }
        await Wear("Harbour"); File.Delete(Path.Combine(demo, @"GTA V\ScriptHookV.dll")); File.Delete(Path.Combine(demo, @"GTA V\OpenIV.asi")); w.Height = 780; Set("opened", "hook"); Set("guided", true); await Until(() => Texts(Page).Contains("on the page that opened"), "the guide"); snap("requirements"); File.Delete(Path.Combine(kept, "CodeWalker.Core.dll")); Set("guided", false); Call("EndGuide"); foreach (var f in new[] { "ScriptHookV.dll", "OpenIV.asi" }) File.WriteAllText(Path.Combine(demo, "GTA V", f), "x"); Field<Folders>(w, "folders").zips.Clear(); Call("Reload", true); await Task.Delay(500); snap("download");
    }
    /// <summary>Only pictures: every theme with a photo in front.</summary>
    static async Task Photos()
    {
        Snap(Page, "start"); await Task.Delay(1500); Snap(Page, "waiting"); Gallery.Live = true; await Task.Delay(1500); Snap(Page, "playing");
        foreach (var theme in new[] { "Harbour", "Hearth", "Moss" })
        {
            if (theme != "Harbour") await Wear(theme); foreach (var g in Under(Page).OfType<Gallery>().ToList()) while (!Texts(g).Contains("3 of 7")) { Press(g, "Next picture"); await Task.Delay(600); }
            await Task.Delay(400); Snap(Page, theme);
        }
    }

    /// <summary>"Update now" while both films play, in a copy of the program: a film that is open cannot be replaced.</summary>
    static async Task Renew(string demo)
    {
        Gallery.Live = true; Updates.Home = new Uri(Path.Combine(demo, "down") + "\\").AbsoluteUri; await Task.Delay(2500); foreach (var g in Under(Page).OfType<Gallery>()) Check(Field<MediaElement>(g, "film").Position.TotalSeconds > .3, "a film plays"); Snap(Page, "update");
        var here = AppDomain.CurrentDomain.BaseDirectory; Check(new FileInfo(Path.Combine(here, @"media\akmash\film.mp4")).Length > 100, "the old film"); var closed = false; w.Closed += (o, e) => closed = true; Press(Page, "Update now"); for (var i = 0; i < 60 && !closed && Question() == null; i++) await Task.Delay(200);
        if (Question() != null) Check(false, Texts(Question())); Check(closed, "it closes to start again"); foreach (var id in new[] { "akmash", "vadertfu" }) Check(File.ReadAllText(Path.Combine(here, "media", id, "film.mp4")) == "new film", "the new film of " + id); Check(File.ReadAllText(Path.Combine(here, "PortManager.exe")) == "new program", "the new program");
    }

    [STAThread]
    static int Main(string[] a)
    {
        var demo = Path.GetFullPath(a[0]); to = Path.GetFullPath(a[1]); Directory.CreateDirectory(to); kept = Path.Combine(demo, "kept"); var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (o, e) => { Check(false, e.Exception.ToString()); e.Handled = true; };
        w = new ManagerWindow(Path.Combine(demo, "GTA V"), Path.Combine(demo, "Downloads"), kept, new Uri(Path.Combine(demo, "online.json")).AbsoluteUri) { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 0, ShowInTaskbar = false };
        Field<List<string>>(w, "games").Clear();  // never the real GTA of this PC
        w.Loaded += async (o, e) => { try { var what = a.Length > 2 ? a[2] : ""; if (what == "photos") await Photos(); else if (what == "docs") await Docs(demo); else if (what == "update") await Renew(demo); else if (what == "cut") await Cut(); else if (what == "after") await After(demo); else if (what == "bare") await Bare(); else if (what == "mods") await Mods(demo); else if (what == "features") await Features(demo); else await Run(demo); } catch (Exception x) { Check(false, x.ToString()); } app.Shutdown(); }; w.Show(); app.Run(); Console.WriteLine(bad == 0 ? "ALL OK" : bad + " FAILED"); return bad;
    }
}
