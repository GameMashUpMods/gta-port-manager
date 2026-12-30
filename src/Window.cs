// The window: every port in ports.json, laid out as the chosen theme wants it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Path = System.IO.Path;

public class Folders { public string gta = "", theme = ""; public Dictionary<string, string> games = new Dictionary<string, string>(), zips = new Dictionary<string, string>(); }

public class ManagerWindow : Window
{
    class Need { public string name, note, then, page, again, old = "", other; public bool ok; public Action pick, choose; }  // choose: the second link, "other" or "choose the file"
    class Row
    {
        public Port p, latest; public Package zip; public Installed here; public string guest; public bool active, foreign; public Need[] needs; public Action fetch;
        /// <summary>Where its zip can be downloaded: the newest version the online list knows, or the one of our own list. null when there is only a page.</summary>
        public Port Source { get { return latest != null && latest.zip != "" ? latest : p.zip != "" ? p : null; } }
        public bool Ready { get { return needs.All(n => n.ok); } }
        public bool Newer { get { return here != null && zip != null && Zips.Compare(zip.version, here.version) > 0; } }
        public bool OutNow { get { return here != null && latest != null && Zips.Compare(latest.version, Newer ? zip.version : here.version) > 0; } }
        public string Short { get { return active ? "In the game" : foreign ? "Installed by hand" : here != null ? "Installed" : zip != null ? "Ready to install" : "Not installed"; } }
    }

    readonly Catalogue book; readonly Port[] ports; readonly string kept, updates, downloads, mods; readonly Zips zips; readonly Folders folders; readonly List<string> games; readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
    Catalogue online; Manager manager; string hookOut = "", opened = "", told = "", toldText = "", shown, chosen, fresh, status = "", heard = "not looked for updates yet"; volatile bool halt; bool guided, hookFine, ivFine, libraryFine, asking, busy; DateTime asked; Key atWork;
    readonly Dictionary<string, Gallery> galleries = new Dictionary<string, Gallery>(); readonly HashSet<string> unfolded = new HashSet<string>(); List<Row> rows = new List<Row>();
    Theme t; TextBlock where, say, version; StackPanel news, guide; Key pick, require; Button gear; ScrollViewer list;

    public ManagerWindow(string gta, string downloads, string kept, string updates)
    {
        this.kept = kept; this.downloads = downloads; mods = Path.Combine(downloads == Finder.Downloads() ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) : downloads, ModsFolder); book = Catalogue.Read(Path.Combine(Here, "ports.json")); ports = book.ports; this.updates = updates ?? book.updates;
        folders = File.Exists(FoldersFile) ? Json.Read<Folders>(FoldersFile) : new Folders(); zips = new Zips(folders.zips); games = Finder.Games(); if (gta != null) folders.gta = gta;
        t = Theme.All.FirstOrDefault(x => x.Name == folders.theme) ?? Theme.All[0]; chosen = ports.Length > 0 ? ports[0].id : "";
        foreach (var p in ports) galleries[p.id] = new Gallery(Path.Combine(Here, "media", p.id), p.name, p.shots);
        Title = "Port Manager for GTA V story mode"; Width = 1120; Height = Math.Min(780, SystemParameters.WorkArea.Height); MinWidth = 900; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterScreen; AllowDrop = true;
        FontFamily = new FontFamily("Segoe UI"); FontSize = 14; UseLayoutRounding = true; Build();

        DragOver += (o, e) => { e.Effects = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += (o, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null && !busy) Dispatcher.BeginInvoke((Action)(() => { foreach (var x in f) Take(x, null); Reload(false); })); };
        Closing += (o, e) => { if (busy) { e.Cancel = true; Tell("It is still working. Wait until it is done, or press Stop first."); } };
        SourceInitialized += (o, e) => Frame(this, t); Activated += (o, e) => { Gallery.Live = true; Reload(false); }; Deactivated += (o, e) => Gallery.Live = false; StateChanged += (o, e) => { if (WindowState == WindowState.Minimized) Gallery.Live = false; };
        timer.Tick += (o, e) => { Reload(false); Step(); if (DateTime.UtcNow - asked > TimeSpan.FromHours(1)) AskForUpdates(); };
        Loaded += (o, e) => { if (Updates.Tidy(Here)) Status("Updated. This is version " + Updates.Mine + " now."); Open(); timer.Start(); AskForUpdates(); };
    }
    const string ModsFolder = "GTA5 Port Mods";
    static readonly string Here = AppDomain.CurrentDomain.BaseDirectory; static bool again;
    string FoldersFile { get { return Path.Combine(kept, "folders.json"); } }
    void SaveFolders() { Directory.CreateDirectory(kept); Json.Write(FoldersFile, folders); }

    // ------------------------------------------------------------------------------------------------- the frame of it all

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);
    /// <summary>The title bar in the colours of the theme. Windows 10 only knows light and dark.</summary>
    static void Frame(Window w, Theme t)
    {
        Func<Color, int> c = x => x.R | x.G << 8 | x.B << 16; Action<int, int> set = (what, v) => DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, what, ref v, 4);
        set(20, 1); set(35, c(t.win)); set(36, c(t.dim)); set(34, c(t.edge));
    }

    /// <summary>Everything around the ports. Built again when the theme changes.</summary>
    void Build()
    {
        Background = Theme.Ink(t.win); Foreground = Theme.Ink(t.ink); Resources[typeof(ScrollBar)] = Look.Bar(t);
        var page = new DockPanel(); where = Look.Text("", t.dim); where.VerticalAlignment = VerticalAlignment.Center; where.Margin = new Thickness(0, 0, 14, 0);
        pick = MakeKey("Change folder", false, k => PickGta()); pick.MinHeight = 34; pick.Padding = new Thickness(14, 0, 14, 0);
        require = MakeKey("Install requirements", true, k => { guided = true; opened = ""; Step(); }); require.MinHeight = 34; require.Margin = new Thickness(10, 0, 0, 0); require.Visibility = Visibility.Collapsed;
        gear = Look.Round("\uE713", "Settings", t.ink, Brushes.Transparent, null); ((TextBlock)gear.Content).FontSize = 18; gear.Width = gear.Height = 38; gear.VerticalAlignment = VerticalAlignment.Top; Choice();
        var top = new DockPanel { Margin = new Thickness(20, 12, 16, 12), LastChildFill = true }; Put(top, gear, Dock.Right); var line = new WrapPanel(); line.Children.Add(where); line.Children.Add(pick); line.Children.Add(require); top.Children.Add(line);

        var foot = new StackPanel { Margin = new Thickness(20, 10, 20, 14) }; say = Look.Text("", t.ink); say.Margin = new Thickness(0, 0, 0, 6); foot.Children.Add(say); Status(status);
        var low = new WrapPanel(); foot.Children.Add(low); var warn = Look.Text("Story mode only. Never go into GTA Online while a port is in the game: take it out first.", Theme.Amber, 13); warn.Margin = new Thickness(0, 0, 22, 0); low.Children.Add(warn);
        version = Look.Text("", t.dim, 13); version.Margin = new Thickness(0, 0, 8, 0); low.Children.Add(version); if (updates != "") { var now = Look.Link("Check now", t.acc, AskForUpdates); now.FontSize = 13; low.Children.Add(now); }
        news = Banner(Theme.Mix(t.card, t.acc, .16)); guide = Banner(Theme.Mix(t.card, t.ok, .16));
        list = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        Put(page, top, Dock.Top); Put(page, (UIElement)news.Parent, Dock.Top); Put(page, (UIElement)guide.Parent, Dock.Top); Put(page, foot, Dock.Bottom); page.Children.Add(list); Content = page; ShowVersion(); ShowGuide();
    }
    static void Put(DockPanel to, UIElement e, Dock side) { DockPanel.SetDock(e, side); to.Children.Add(e); }
    StackPanel Banner(Color c) { var s = new StackPanel(); var b = new Border { Background = Theme.Ink(c), CornerRadius = new CornerRadius(t.r), Padding = new Thickness(18, 12, 18, 14), Margin = new Thickness(20, 0, 20, 12), Child = s, Visibility = Visibility.Collapsed }; return s; }
    static void Show(StackPanel banner, bool on) { var b = (Border)banner.Parent; if (on && b.Visibility != Visibility.Visible) Look.Appear(b); b.Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
    void Status(string s) { status = s; say.Text = s; say.Visibility = s == "" ? Visibility.Collapsed : Visibility.Visible; }

    /// <summary>The settings: a small sheet under the gear, with the themes to choose from.</summary>
    void Choice()
    {
        var inside = new StackPanel(); var title = Look.Text("Theme", t.ink, 16, true); title.Margin = new Thickness(6, 0, 0, 8); inside.Children.Add(title);
        var sheet = new Popup { PlacementTarget = gear, Placement = PlacementMode.Left, HorizontalOffset = 38, VerticalOffset = 42, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade, Child = new Border { Background = Theme.Ink(t.card), BorderBrush = Theme.Ink(t.edge), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Width = 330, Child = inside } };
        foreach (var x in Theme.All)
        {
            var it = x; var k = MakeKey(it.Name, false, b => { sheet.IsOpen = false; Wear(it); }); k.MinHeight = 58; k.Margin = new Thickness(0, 0, 0, it == Theme.All.Last() ? 0 : 8); k.HorizontalContentAlignment = HorizontalAlignment.Left; k.Padding = new Thickness(12, 0, 12, 0);
            var swatch = new Grid { Width = 40, Height = 34, Margin = new Thickness(0, 0, 12, 0) }; swatch.Children.Add(new Border { Background = Theme.Ink(it.win), BorderBrush = Theme.Ink(it.edge), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) }); swatch.Children.Add(new Ellipse { Width = 16, Height = 16, Fill = Theme.Ink(it.acc) });
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(Look.Text(it.Name + (it == t ? "   ✓" : ""), t.ink, 14, true)); words.Children.Add(Look.Text(it.say, t.dim, 12.5));
            var both = new StackPanel { Orientation = Orientation.Horizontal }; both.Children.Add(swatch); both.Children.Add(words); k.Content = both; if (it == t) k.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, it.Name + ", chosen"); inside.Children.Add(k);
        }
        gear.Click += (o, e) => sheet.IsOpen = true;
    }
    void Wear(Theme now)
    {
        if (busy || now == t) return;
        t = now; folders.theme = t.Name; SaveFolders(); Build(); Frame(this, t); Named(); Draw(); Look.Appear((FrameworkElement)Content);
    }

    /// <summary>Finds GTA, and puts right what an earlier crash left half done.</summary>
    void Open()
    {
        if (!Finder.IsGta(folders.gta)) folders.gta = games.FirstOrDefault(Finder.IsGta) ?? "";
        manager = null; Named();
        if (folders.gta != "")
        {
            try { using (var i = System.Drawing.Icon.ExtractAssociatedIcon(Path.Combine(folders.gta, "GTA5.exe"))) Icon = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); } catch (Exception) { }  // GTA's own icon, out of the player's copy: we ship none
            try { manager = new Manager(folders.gta, ports, kept); manager.Say = s => Dispatcher.BeginInvoke((Action)(() => Heard(s))); }
            catch (Exception x) { Fault(x); }
            if (manager != null && manager.Interrupted && !manager.Running()) { Do(null, "The last step was cut off. Everything was put back; no port is in the game.", m => m.Recover()); return; }
        }
        Reload(true);
    }
    void Named() { where.Text = folders.gta == "" ? "GTA V Legacy was not found. Choose the folder that holds GTA5.exe." : "GTA V Legacy:  " + folders.gta; }
    /// <summary>What a step says while it works. A converter counts its own steps, like "[3/12] ...": that is how far it is.</summary>
    void Heard(string s)
    {
        if (!busy) return;
        Status(s.Length > 130 ? s.Substring(0, 130) + "…" : s); var m = Regex.Match(s, @"^\[(\d{1,4})/(\d{1,4})\]"); if (m.Success && atWork != null) atWork.Done(Math.Min(.99, double.Parse(m.Groups[1].Value) / Math.Max(1, int.Parse(m.Groups[2].Value))));
    }
    void PickGta()
    {
        var d = Ask("Choose the folder of GTA V Legacy. It holds GTA5.exe."); if (d == null) return;
        if (!Finder.IsGta(d)) { Tell("That is not a folder of GTA V Legacy: it must hold GTA5.exe and update\\update.rpf. GTA V Enhanced does not work with these ports."); return; }
        folders.gta = d; SaveFolders(); Open();
    }
    string Ask(string what)
    {
        var owner = new Forms.NativeWindow(); owner.AssignHandle(new WindowInteropHelper(this).Handle);
        try { using (var f = new Forms.FolderBrowserDialog { Description = what, ShowNewFolderButton = false }) return f.ShowDialog(owner) == Forms.DialogResult.OK ? f.SelectedPath : null; } finally { owner.ReleaseHandle(); }
    }
    string Guest(Port p) { string d; return folders.games.TryGetValue(p.id, out d) && Finder.IsGame(d, p) ? d : games.FirstOrDefault(g => Finder.IsGame(g, p)); }

    void PickZip(Port p)
    {
        string old; folders.zips.TryGetValue(p.id, out old);
        var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose the zip of " + p.name, Filter = "Zip files|*.zip|All files|*.*", InitialDirectory = old != null && File.Exists(old) ? Path.GetDirectoryName(old) : Saved };
        if (f.ShowDialog(this) == true) { Take(f.FileName, p); Reload(false); }
    }
    string Saved { get { return Directory.Exists(mods) ? mods : downloads; } }
    void PickLibrary()
    {
        var f = new Microsoft.Win32.OpenFileDialog { Title = "Choose the file of CodeWalker.Core", Filter = "CodeWalker.Core|*.nupkg;*.zip;CodeWalker.Core.dll|All files|*.*", InitialDirectory = Saved };
        if (f.ShowDialog(this) == true) TakeLibrary(f.FileName);
    }
    void TakeLibrary(string file)
    {
        try { if (!CodeWalker.Pick(file, kept)) { Tell(Path.GetFileName(file) + " is not the CodeWalker.Core these mods need. Look for " + CodeWalker.Package + ", or press \"download it\"."); return; } Status("CodeWalker.Core is ready."); Reload(true); }
        catch (Exception x) { Fault(x); }
    }
    void GetLibrary() { if (!busy) Do(null, "CodeWalker.Core is ready. Its file is in " + mods, m => CodeWalker.Get(kept, mods)); }
    /// <summary>Downloads the zip of a port into the folder on the desktop and chooses it.</summary>
    void Fetch(Port p, Port from, Key k)
    {
        string file = null; var last = -1; Action<double> far = x => { var n = (int)(x * 100); if (n == last) return; last = n; Dispatcher.BeginInvoke((Action)(() => { if (busy && atWork != null) atWork.Done(Math.Min(.99, x)); })); };
        Do(k, from.File + " is downloaded and chosen. It is in " + mods, m => file = Updates.Fetch(from, mods, far, () => halt), true, () => Take(file, p)); Status("Downloading " + from.File);
    }
    /// <summary>Remembers this zip for its port, also for the next start. "wanted" is null when it was dropped on the window.</summary>
    void Take(string file, Port wanted)
    {
        var z = Package.Peek(file); var p = z == null ? null : ports.FirstOrDefault(q => q.id == z.id); var here = p == null || manager == null ? null : manager.Get(p.id); string no = null;
        if (p == null) no = " is not the zip of one of these ports. Choose it exactly as it came from the port's own page, not unzipped or packed again.";
        else if (wanted != null && p.id != wanted.id) no = " belongs to " + p.name + ", not to " + wanted.name + ".";
        else if (here != null && Zips.Compare(z.version, here.version) <= 0) no = " is version " + z.version + ". You already have version " + here.version + ".";
        if (no != null) { Tell(Path.GetFileName(file) + no); return; }
        folders.zips[p.id] = file; chosen = p.id; SaveFolders();
    }

    // ------------------------------------------------------------------------------------------------------------- ports

    /// <summary>Looks at everything again, and draws it again when something is different.</summary>
    void Reload(bool always)
    {
        if (busy) return;
        try
        {
            Func<string, bool> has = f => manager != null && File.Exists(Path.Combine(folders.gta, f)); bool hook = has("ScriptHookV.dll") && has("dinput8.dll"), iv = has("OpenIV.asi"); var links = (online ?? book).links;
            var hookOld = hook && hookOut != "" && Finder.Older(Path.Combine(folders.gta, "ScriptHookV.dll"), hookOut) ? "is old, version " + hookOut + " is out:" : "";
            var library = CodeWalker.Find(downloads, kept); if (manager != null) manager.Library = library ?? "";
            hookFine = hook && hookOld == ""; ivFine = iv; libraryFine = library != null;
            var found = ports.Select(p => new Row { p = p, zip = zips.Get(p.id), guest = Guest(p), here = manager == null ? null : manager.Get(p.id), active = manager != null && manager.Active.Contains(p.id), foreign = manager != null && manager.Foreign(p), latest = online == null ? null : online.ports.FirstOrDefault(o => o.id == p.id) }).ToList();
            foreach (var r in found)
            {
                var p = r.p; r.needs = new[] {
                    new Need { ok = manager != null, name = "GTA V Legacy", note = "choose its folder above" },
                    new Need { ok = hook, name = "Script Hook V", note = "download it", then = "On that page click Download. Copy ScriptHookV.dll and dinput8.dll from the zip's bin folder into your GTA V folder. The HOW_TO_INSTALL note in the zip says more.", page = links.hook, again = "open its download page", old = hookOld },
                    new Need { ok = iv, name = "OpenIV.asi", note = "download OpenIV", then = "Open ovisetup.exe in your Downloads folder and install it. In OpenIV choose GTA V, then Tools > ASI Manager, and press Install at OpenIV.ASI.", page = links.openiv, again = "download the newest version" },
                    new Need { ok = library != null, name = "CodeWalker.Core", note = "download it", then = "Its file is called " + CodeWalker.Package + ".", pick = GetLibrary, again = "download it again", choose = PickLibrary },
                    new Need { ok = r.zip != null || r.here != null, name = "The mod" + (r.zip != null ? " " + Path.GetFileName(r.zip.zip) : r.here != null ? ", version " + r.here.version : r.Source != null ? " " + r.Source.File : "'s zip"), note = r.Source != null ? "download it" : "open its download page", then = "Do not unzip it.", pick = p.page == "" && r.Source == null ? null : (Action)(() => r.fetch()), choose = r.foreign ? null : (Action)(() => PickZip(p)), other = r.zip != null ? "choose another" : r.here != null ? "" : null },
                    new Need { ok = r.guest != null, name = "Your own " + p.game.name, note = "choose its folder", pick = () => PickGuest(p) } };
            }
            var now = string.Join("|", found.Select(r => r.p.id + (r.zip == null ? "" : r.zip.zip + r.zip.version) + r.guest + (r.here == null ? "" : r.here.version) + r.active + r.foreign + (r.latest == null ? "" : r.latest.version + r.latest.page + r.latest.zip))) + hook + hookOld + iv + links.hook + links.openiv + (library != null) + folders.gta;
            if (now == shown && !always) return;
            shown = now; rows = found; Draw();
        }
        catch (Exception x) { if (always) Fault(x); }  // on the timer: a file in use just now; the next look is in two seconds
    }
    void PickGuest(Port p)
    {
        var d = Ask("Choose the folder of your own " + p.game.name + ". It holds " + p.game.file.Replace('/', '\\')); if (d == null) return;
        if (!Finder.IsGame(d, p)) { Tell(p.game.file.Replace('/', '\\') + " is not in that folder."); return; }
        folders.games[p.id] = d; SaveFolders(); Reload(true);
    }

    void Draw()
    {
        require.Visibility = manager != null && !(hookFine && ivFine && libraryFine) ? Visibility.Visible : Visibility.Collapsed; var was = list.VerticalOffset;
        foreach (var g in galleries.Values) if (g.Parent != null) ((Panel)g.Parent).Children.Remove(g);
        if (t.kind == Kind.Harbour) { var s = new StackPanel { Margin = new Thickness(20, 0, 20, 0) }; foreach (var r in rows) s.Children.Add(Wide(r)); list.Content = s; }
        if (t.kind == Kind.Hearth) { var u = new UniformGrid { Columns = 2, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top }; foreach (var r in rows) u.Children.Add(Cover(r)); list.Content = u; }
        if (t.kind == Kind.Moss && rows.Count > 0) list.Content = Large();
        list.ScrollToVerticalOffset(was); fresh = null;
    }
    static T At<T>(Grid g, T e, int column) where T : UIElement { Grid.SetColumn(e, column); g.Children.Add(e); return e; }
    Gallery Film(Row r, Color into, bool side, double from) { var g = galleries[r.p.id]; g.Fade(into, side, from); return g; }
    Grid Columns(params GridLength[] w) { var g = new Grid(); foreach (var x in w) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x }); return g; }

    /// <summary>Harbour: picture, text and buttons side by side.</summary>
    FrameworkElement Wide(Row r)
    {
        var g = Look.Clip(Columns(new GridLength(350), new GridLength(1, GridUnitType.Star), GridLength.Auto), t.r); g.Background = Theme.Ink(t.card); g.Margin = new Thickness(0, 0, 0, 14); g.MinHeight = 204;
        var film = At(g, Film(r, t.card, true, .86), 0); film.VerticalAlignment = VerticalAlignment.Top; film.Height = 204; g.SizeChanged += (o, e) => { if (film.Parent == g) film.Height = Math.Min(250, e.NewSize.Height); };
        var text = At(g, Words(r, 20), 1); text.Margin = new Thickness(14, 18, 12, 16); var keys = At(g, Keys(r, Orientation.Vertical), 2); keys.Margin = new Thickness(8, 20, 20, 12); keys.VerticalAlignment = r.Ready ? VerticalAlignment.Center : VerticalAlignment.Top; return g;
    }
    /// <summary>Hearth: a cover with everything below it.</summary>
    FrameworkElement Cover(Row r)
    {
        var d = Look.Clip(new DockPanel { Background = Theme.Ink(t.card), Margin = new Thickness(8, 0, 8, 14) }, t.r); var film = Film(r, t.card, false, .84); film.VerticalAlignment = VerticalAlignment.Top; film.Height = 290; d.SizeChanged += (o, e) => { if (film.Parent == d) film.Height = Math.Min(340, e.NewSize.Width * (rows.All(x => x.Ready) ? .5625 : .42)); }; Put(d, film, Dock.Top);
        var keys = Keys(r, Orientation.Horizontal); var text = Words(r, 20, keys); text.Margin = new Thickness(20, 4, 20, 6); Put(d, text, Dock.Top); if (keys.Parent == null) { keys.Margin = new Thickness(20, 6, 10, 10); keys.VerticalAlignment = VerticalAlignment.Top; d.Children.Add(keys); } return d;
    }
    /// <summary>Moss: all of them in a list, the chosen one large beside it.</summary>
    FrameworkElement Large()
    {
        var g = Columns(new GridLength(246), new GridLength(1, GridUnitType.Star)); g.SetBinding(MinHeightProperty, new System.Windows.Data.Binding("ViewportHeight") { Source = list }); var r = rows.FirstOrDefault(x => x.p.id == chosen) ?? rows[0];
        var side = At(g, new StackPanel { Background = Theme.Ink(Theme.C(0x161c18)) }, 0); var first = true;
        foreach (var x in rows)
        {
            var it = x; var k = MakeKey(it.p.name, false, b => { if (chosen == it.p.id) return; chosen = it.p.id; Draw(); Look.Appear((FrameworkElement)((Grid)list.Content).Children[1]); }); k.MinHeight = 64; k.Margin = new Thickness(10, first ? 12 : 4, 10, 4); k.Padding = new Thickness(10, 0, 10, 0); k.HorizontalContentAlignment = HorizontalAlignment.Left; first = false;
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(Look.Text(it.p.name, it == r ? t.ink : t.dim, 14, it == r)); words.Children.Add(Look.Text(it.Short, it.active ? t.ok : t.dim, 12.5)); var both = new DockPanel(); Put(both, new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(7), Background = galleries[it.p.id].First, Margin = new Thickness(0, 0, 11, 0) }, Dock.Left); both.Children.Add(words); k.Content = both; k.MaxWidth = 226; side.Children.Add(k);
        }
        var big = At(g, new StackPanel(), 1); var film = Film(r, t.win, false, .84); film.Height = 400; big.SizeChanged += (o, e) => { if (film.Parent == big) film.Height = Math.Max(230, Math.Min(460, e.NewSize.Width * (r.Ready ? .5 : .33))); }; big.Children.Add(film);
        var keys = Keys(r, Orientation.Horizontal); var text = Words(r, 24, keys); text.Margin = new Thickness(24, -12, 24, 6); big.Children.Add(text); if (keys.Parent == null) { keys.Margin = new Thickness(24, 6, 14, 12); big.Children.Add(keys); } return g;
    }

    /// <summary>Name, state, what it is, and what it still needs.</summary>
    StackPanel Words(Row r, double size, Panel keys = null)
    {
        var s = new StackPanel { LayoutTransform = new ScaleTransform(.93, .93) }; var p = r.p; Action<UIElement, double> add = (e, below) => { ((FrameworkElement)e).Margin = new Thickness(0, 0, 0, below); s.Children.Add(e); };
        add(Look.Text(p.name, t.ink, size, true), 2); string state; var colour = t.dim;
        if (r.active) { state = "In the game  ·  version " + r.here.version; colour = t.ok; }
        else if (r.foreign) { state = "Already in the GTA folder, but not put there by this program. Remove it with its own uninstaller first."; colour = Theme.Red; }
        else if (r.here != null) state = "Installed  ·  version " + r.here.version + ", not in the game at the moment";
        else if (r.zip != null) state = "Ready to install  ·  version " + r.zip.version + "  ·  " + Path.GetFileName(r.zip.zip);
        else state = p.page == "" ? "Mod not installed. Not published yet." : r.Source != null ? "Mod not installed" : "Mod not installed: download the mod at";
        if (r.Newer) state += "  ·  version " + r.zip.version + " is ready";
        add(Look.Text(state, colour, 13), 6);
        if (r.here == null && r.zip == null && p.page != "" && r.Source == null) add(Look.Link(p.page, t.acc, () => Browse(p.page)), 6);
        if (r.OutNow) add(Look.Text("Update: version " + r.latest.version + " is out, you have " + r.here.version + ".", Theme.Amber), 6);
        add(Look.Text(p.text, t.dim), 8);

        var fine = r.needs.All(n => n.ok && n.old == ""); var open = !fine || unfolded.Contains(p.id);
        if (fine)
        {
            var line = new WrapPanel(); var all = Look.Text("✓  Everything it needs is there", t.ok, 13.5); all.Margin = new Thickness(0, 0, 10, 0); line.Children.Add(all);
            line.Children.Add(Look.Link(open ? "hide" : "show the list", t.acc, () => { if (!busy) { if (!unfolded.Remove(p.id)) unfolded.Add(p.id); Draw(); } })); add(line, 4);
        }
        if (!fine && keys != null) { keys.LayoutTransform = new ScaleTransform(1 / .93, 1 / .93); add(keys, 2); }  // above the list: below it they would be out of sight
        if (open) foreach (var n in r.needs)
        {
            var line = new WrapPanel(); var need = n; var name = Look.Text((n.old != "" ? "!  " : n.ok ? "✓  " : "✗  ") + n.name + (n.old != "" ? " " + n.old : n.ok ? "" : " missing:"), n.old != "" ? Theme.Amber : n.ok ? t.ok : Theme.Red, 13.5); name.Margin = new Thickness(0, 0, 8, 0); line.Children.Add(name);
            if (!n.ok && (n.page ?? "") == "" && n.pick == null) line.Children.Add(Look.Text(n.note, t.dim, 13.5));
            else if (!n.ok || n.again != null) line.Children.Add(Look.Link(n.ok && n.old == "" ? n.again : n.note, t.acc, need.pick ?? (() => Browse(need.page))));
            if (n.choose != null && n.other != "" && (!n.ok || n.other != null))
            {
                if (!n.ok) { var or = Look.Text("or", t.dim, 13.5); or.Margin = new Thickness(6, 0, 6, 0); line.Children.Add(or); }
                line.Children.Add(Look.Link(n.other ?? "choose the file", t.acc, () => { if (!busy) need.choose(); }));
            }
            add(line, 2); if (n.then != null && (!n.ok || n.old != "")) { add(Look.Text(n.then, t.dim, 13), 6); ((FrameworkElement)s.Children[s.Children.Count - 1]).Margin = new Thickness(18, 0, 0, 6); }
        }
        if (!r.foreign && r.needs.Any(n => !n.ok && n.choose != null))
        {
            var tip = Look.Text("Tip: make a folder on your desktop called \"" + ModsFolder + "\" and save CodeWalker.Core and the mod's zip in it. Then press \"choose the file\" next to each of them and pick it there. \"download it\" does all of that for you.", t.ink, 13);
            s.Children.Add(new Border { Background = Theme.Ink(Theme.Mix(t.card, t.acc, .13)), CornerRadius = new CornerRadius(Math.Min(t.r, 10)), Padding = new Thickness(12, 8, 12, 9), Margin = new Thickness(0, 6, 0, 6), Child = tip });
        }
        return s;
    }

    const string Choose = "Choose the zip";
    Panel Keys(Row r, Orientation way)
    {
        var p = r.p; var up = way == Orientation.Vertical; Panel s = up ? (Panel)new StackPanel() : new WrapPanel(); Action<Key> add = k => { k.Margin = new Thickness(0, 0, up ? 0 : 10, 10); s.Children.Add(k); }; var page = r.latest != null && r.latest.page != "" ? r.latest.page : p.page;
        Action<Key> install = k =>
        {
            if (Sure("Install " + p.name + " " + r.zip.version + " from this file?\n\n" + r.zip.zip + "\n\nGo on only if you downloaded it from the port's own page: a mod is a program that runs on your PC.", "Install"))
                Do(k, p.name + " " + r.zip.version + " is installed.", m => m.Install(r.zip, p, r.guest), true, () => fresh = p.id);
        };
        Key get = null; if (r.Source != null && ((r.here == null && r.zip == null) || (r.OutNow && r.latest == r.Source))) add(get = MakeKey(r.here == null ? "Download the mod" : "Get version " + r.Source.version, true, k => Fetch(p, r.Source, k), !r.foreign, Key.Down));
        r.fetch = () => { if (busy) return; if (r.Source != null) Fetch(p, r.Source, get); else Browse(p.page); };
        if (r.here == null && r.zip == null && r.Source == null) add(MakeKey(p.page == "" ? "Not published yet" : "Open the download page", true, k => Browse(p.page), p.page != ""));
        if (r.here == null && r.zip != null) add(MakeKey("Install", true, install, r.Ready && !r.foreign, Key.Down));
        if (r.here != null && !r.active) add(MakeKey("Put in the game", true, k => { var gone = string.Join(" and ", manager.Leave(p.id).Select(a => manager.Get(a).port.name)); Do(k, p.name + " is in the game now. Start GTA V in story mode and press F10." + (gone == "" ? "" : " " + gone + " had to go out: only the newest versions fit in together."), m => m.Play(p.id)); }, r.Ready, fresh == p.id ? Key.Tick : Key.Start, fresh == p.id));
        if (r.active) add(MakeKey("Take out of the game", false, k => Do(k, manager.Active.Length > 1 ? p.name + " is out of the game. The others stay in." : "No port is in the game. GTA V is as it was.", m => m.SwitchOff(p.id))));
        if (r.Newer) add(MakeKey("Update to " + r.zip.version, true, install, r.Ready, Key.Down));
        if (r.OutNow && r.latest != r.Source && page != "") add(MakeKey("Get version " + r.latest.version, true, k => Browse(page)));
        if (r.here == null || r.Newer || r.OutNow) add(MakeKey(r.zip != null && (r.here == null || r.Newer) ? "Choose another zip" : Choose, r.here == null && r.zip == null && r.Source == null, k => PickZip(p), !r.foreign));
        if (r.here == null && r.zip == null && r.Source != null && p.page != "") add(MakeKey("Open the download page", false, k => Browse(p.page)));
        if (r.here != null) add(MakeKey("Uninstall", false, k => { if (Sure("Take " + p.name + " out of the GTA folder? Your settings for it are kept for the next time.", "Uninstall")) Do(k, p.name + " is uninstalled.", m => m.Uninstall(p.id)); }));
        if (!r.Ready && (r.here != null || r.zip != null) && !r.active) { var hint = Look.Text(hookFine && ivFine && libraryFine ? "First get what is marked with ✗" : "First press \"Install requirements\" at the top", t.dim, 13); hint.MaxWidth = up ? 170 : 400; s.Children.Add(hint); }
        return s;
    }
    Key MakeKey(string text, bool main, Action<Key> click, bool on = true, string icon = null, bool draw = false) { var k = new Key(t, text, main, icon, draw) { IsEnabled = on }; k.Click += (o, e) => { if (!busy) click(k); }; return k; }
    static void Browse(string page) { Process.Start(page); }

    /// <summary>A question or a message in the colours of the program.</summary>
    bool Sure(string text, string yes, bool ask = true)
    {
        var w = new Window { Owner = IsLoaded ? this : null, Title = "Port Manager", ShowActivated = ShowActivated, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = IsLoaded ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen, ShowInTaskbar = false, Background = Theme.Ink(t.win), FontFamily = FontFamily, FontSize = 14, UseLayoutRounding = true }; w.SourceInitialized += (o, e) => Frame(w, t);
        var s = new StackPanel { Margin = new Thickness(26, 20, 26, 22) }; var say = Look.Text(text, t.ink); say.MaxWidth = 500; say.HorizontalAlignment = HorizontalAlignment.Left; say.MinWidth = 280; s.Children.Add(say); var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 20, 0, 0), HorizontalAlignment = HorizontalAlignment.Right }; s.Children.Add(line);
        var go = new Key(t, yes, true) { MinWidth = 110, IsDefault = true }; go.Click += (o, e) => w.DialogResult = true; if (ask) { var no = new Key(t, "Cancel", false) { MinWidth = 100, IsCancel = true, Margin = new Thickness(0, 0, 10, 0) }; line.Children.Add(no); } else go.IsCancel = true; line.Children.Add(go); w.Content = s; return w.ShowDialog() == true;
    }
    void Tell(string text) { Sure(text, "OK", false); }

    // ----------------------------------------------------------------------------------------------------- requirements

    /// <summary>"Install requirements": does the next thing that is missing, and looks again every two seconds until all is there. What the makers leave to the player
    /// (the Download button of Script Hook V, OpenIV's own ASI Manager) is opened and explained; the rest goes by itself.</summary>
    void Step()
    {
        if (!guided || busy || manager == null) return;
        try
        {
            var links = (online ?? book).links;
            if (!libraryFine)
            {
                if (opened == "library") { EndGuide(); return; }  // it did not work, and the player was told why
                opened = "library"; Guide("CodeWalker.Core", "It is being downloaded."); Do(null, "CodeWalker.Core is ready.", m => CodeWalker.Get(kept, mods));
            }
            else if (!hookFine)
            {
                var zip = Finder.HookZip(downloads, hookOut);
                if (zip != null)
                {
                    if (opened == zip) { EndGuide(); return; }
                    opened = zip; busy = true; bool yes; Activate();
                    try { yes = Sure("Put Script Hook V from this file into your GTA V folder?\n\n" + zip + "\n\nGo on only if you downloaded it from dev-c.com, the page of its maker.", "Go on"); } finally { busy = false; }
                    if (yes) Do(null, "Script Hook V is in your GTA V folder.", m => m.PutHook(zip)); else EndGuide();
                    return;
                }
                Guide("Script Hook V: click \"Download\" on the page that opened", "Save the zip in your Downloads folder and leave it there. This program sees it and does the rest.");
                if (opened != "hook") { opened = "hook"; Browse(links.hook); }
            }
            else if (!ivFine)
            {
                var exe = Finder.OpenIv();
                if (exe == null || Process.GetProcessesByName("ovisetup").Length > 0)
                {
                    Guide("OpenIV: open the downloaded ovisetup.exe", "1.  Your browser is downloading it. Open ovisetup.exe in your Downloads folder.\n2.  If Windows warns you, go on only if the file came from openiv.com: \"More info\", then \"Run anyway\".\n3.  Click through until it is installed. This program sees that and shows what comes next.");
                    if (exe == null && opened != "setup") { opened = "setup"; Browse(links.openiv); }
                    return;
                }
                Guide("OpenIV.ASI: install it inside OpenIV", "1.  In OpenIV choose Grand Theft Auto V for Windows.\n2.  If it asks where the game is, press Browse... and choose this folder:  " + folders.gta + "\n3.  In the menu at the top click Tools, then ASI Manager.\n4.  Next to OpenIV.ASI press Install. Leave the other things in that list alone.\nThis program sees when it is done. You can close OpenIV then.");
                if (opened != "openiv") { opened = "openiv"; if (Process.GetProcessesByName("OpenIV").Length == 0) Process.Start(exe); }
            }
            else
            {
                guided = false; Guide("All requirements are there", "Now the mod: press \"Download the mod\" below, or \"" + Choose + "\" if you have it already. Then press Install. If GTA V starts with BattlEye and the mod does not load, read the HOW_TO_INSTALL note in the zip of Script Hook V.");
            }
        }
        catch (Exception x) { EndGuide(); Fault(x); }
    }
    void EndGuide() { guided = false; Guide("", ""); }
    void Guide(string head, string text) { if (told == head) return; told = head; toldText = text; ShowGuide(); }
    void ShowGuide()
    {
        guide.Children.Clear(); Show(guide, told != ""); if (told == "") return;
        guide.Children.Add(Look.Text(told, t.ink, 16, true)); var text = Look.Text(toldText, t.ink); text.Margin = new Thickness(0, 4, 0, 6); text.MaxWidth = 860; text.HorizontalAlignment = HorizontalAlignment.Left; guide.Children.Add(text); guide.Children.Add(Look.Link(guided ? "Stop" : "Close", t.acc, EndGuide));
    }

    // ---------------------------------------------------------------------------------------------------------- updates

    /// <summary>At the start, every hour, and when the player asks. No connection is no reason for a message box.</summary>
    async void AskForUpdates()
    {
        if (updates == "" || asking) return;
        asking = true; asked = DateTime.UtcNow; heard = "looking for updates"; ShowVersion();
        try { online = await Task.Run(() => Updates.Ask(updates)); heard = ""; } catch (Exception) { heard = "could not look for updates, is there a connection?"; }
        try { hookOut = await Task.Run(() => Updates.Hook((online ?? book).links.hook)); } catch (Exception) { }  // the link to the page is there all the same
        asking = false; ShowVersion(); Reload(false);
    }
    void ShowVersion()
    {
        var latest = online == null ? null : online.manager; var old = latest != null && Zips.Compare(latest.version, Updates.Mine) > 0;
        version.Text = "Port Manager " + Updates.Mine + (updates == "" ? "" : "  ·  " + (heard != "" ? heard : "latest version " + latest.version + (old ? "" : ", you are up to date") + "  ·  checked " + asked.ToLocalTime().ToString("HH:mm")));
        if (busy) return;  // its button may be the one at work
        news.Children.Clear(); Show(news, old); if (!old) return;
        news.Children.Add(Look.Text("Port Manager " + latest.version + " is out. You have " + Updates.Mine + ".", t.ink, 16, true)); foreach (var n in latest.news) { var one = Look.Text("•  " + n, t.ink); one.Margin = new Thickness(0, 3, 0, 0); news.Children.Add(one); }
        var page = latest.page != "" ? latest.page : book.manager.page; var line = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) }; news.Children.Add(line);
        if (latest.sha != "") line.Children.Add(MakeKey("Update now", true, k => Renew(k, latest), true, Key.Down));
        if (page != "") line.Children.Add(MakeKey("Open the download page", latest.sha == "", k => Browse(page))); foreach (Key k in line.Children) k.Margin = new Thickness(0, 0, 10, 0);
    }
    /// <summary>Replaces the program with the newest version, closes it, and Main starts the new one.</summary>
    void Renew(Key by, About latest)
    {
        foreach (var g in galleries.Values) g.Close();
        Do(by, "Updated.", m => { using (var zip = Updates.Get(latest)) { Free(); Updates.Put(zip, Here); } }, false, () => { again = true; Close(); }); Status("Getting version " + latest.version + ". The program starts again by itself.");
    }
    /// <summary>Waits until Windows has let go of the films: a file that is open cannot be replaced.</summary>
    void Free()
    {
        foreach (var f in ports.Select(p => Path.Combine(Here, "media", p.id, "film.mp4")).Where(File.Exists))
            for (var i = 0; i < 50; i++) try { using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) break; } catch (IOException) { Thread.Sleep(100); }
    }

    // ------------------------------------------------------------------------------------------------------------- work

    /// <summary>Runs one step beside the window. The button that started it shows the work, the others are off until it is done.</summary>
    async void Do(Key by, string done, Action<Manager> step, bool canStop = false, Action then = null)
    {
        busy = true; halt = false; atWork = by; gear.IsEnabled = false; var off = Under(this).OfType<Key>().Where(k => k != by && k.IsEnabled).ToList(); foreach (var k in off) k.IsEnabled = false; Status("Working"); Exception fault = null; var m = manager;
        if (by != null) by.Work();
        if (canStop && by != null)
        {
            var place = (Panel)by.Parent; foreach (UIElement e in place.Children) if (e != by) e.Visibility = Visibility.Collapsed;
            var stop = new Key(t, "Stop", false) { Margin = by.Margin }; stop.Click += (o, e) => { stop.IsEnabled = false; halt = true; if (m != null) m.Cancel(); }; place.Children.Add(stop);
        }
        try { await Task.Run(() => step(m)); } catch (Exception x) { fault = x; }
        busy = false; atWork = null; gear.IsEnabled = true; foreach (var k in off) k.IsEnabled = true; Status(fault == null ? done : "Not done."); if (fault == null && then != null) then(); if (again) return;
        ShowVersion(); Reload(true); if (fault != null) Fault(fault);
    }
    static IEnumerable<DependencyObject> Under(DependencyObject o) { for (var i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); yield return c; foreach (var d in Under(c)) yield return d; } }
    void Fault(Exception x)
    {
        if (!(x is Refused) && manager != null) try { manager.Log(x.ToString()); } catch (Exception) { }  // the message below still shows
        Tell(x is Refused ? x.Message : x is UnauthorizedAccessException ? "Windows does not let this program write there:\n" + x.Message + "\n\nClose it, then right-click PortManager.exe and choose \"Run as administrator\"."
            : x.Message + "\n\nIf a step was cut off, it is put back at the next start. Details are in " + Path.Combine(kept, "log.txt"));
    }

    /// <summary>--gta, --downloads, --data and --updates name other places, to try the program on a pretend GTA folder and pretend updates.</summary>
    [STAThread]
    static void Main(string[] a)
    {
        Func<string, string> given = n => { var i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; };
        bool first; using (new Mutex(true, "PortManagerForGtaV", out first))
        {
            if (!first) { MessageBox.Show("Port Manager is already open."); return; }
            try
            {
                var app = new Application(); var w = new ManagerWindow(given("--gta"), given("--downloads") ?? Finder.Downloads(), given("--data") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Port Manager"), given("--updates"));
                app.DispatcherUnhandledException += (o, e) => { e.Handled = true; w.Fault(e.Exception); }; app.Run(w);
            }
            catch (Refused x) { MessageBox.Show(x.Message, "Port Manager"); }
        }
        if (again) Process.Start(new ProcessStartInfo(Path.Combine(Here, "PortManager.exe"), string.Join(" ", a.Select(x => "\"" + x + "\""))) { UseShellExecute = false, WorkingDirectory = Here });  // only now: two at once are refused
    }
}
