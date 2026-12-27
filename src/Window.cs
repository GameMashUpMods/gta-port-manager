// The window: one row for each port in ports.json.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public class Folders { public string gta = ""; public Dictionary<string, string> games = new Dictionary<string, string>(), zips = new Dictionary<string, string>(); }

public class Window : Form
{
    static readonly Color Back = Color.FromArgb(24, 26, 31), Card = Color.FromArgb(36, 39, 46), Text1 = Color.FromArgb(238, 240, 244), Text2 = Color.FromArgb(176, 182, 194), Blue = Color.FromArgb(48, 102, 190), Line = Color.FromArgb(84, 90, 104),
        Green = Color.FromArgb(112, 214, 138), Red = Color.FromArgb(255, 138, 128), Link = Color.FromArgb(140, 186, 255), Amber = Color.FromArgb(255, 208, 120);

    readonly Catalogue book; readonly Port[] ports; readonly string kept, updates, downloads; Catalogue online; string hookOut = "", opened = "", told = ""; bool guided, hookFine, ivFine, libraryFine; DateTime asked; bool asking; string heard = "not looked for updates yet"; readonly Zips zips; readonly Folders folders; List<string> games; Manager manager; bool busy; string shown;
    readonly FlowLayoutPanel list = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 4, 12, 4) };
    readonly Label where = new Label { AutoSize = true, ForeColor = Text2, Margin = new Padding(0, 7, 12, 0) }, say = new Label { AutoSize = true, ForeColor = Text1, Margin = new Padding(0, 7, 12, 0) };
    readonly ProgressBar bar = new ProgressBar { Style = ProgressBarStyle.Marquee, Width = 150, Height = 14, Margin = new Padding(0, 9, 12, 0), Visible = false };
    readonly Label version = new Label { AutoSize = true, ForeColor = Text2, Margin = new Padding(0, 0, 8, 0), UseMnemonic = false };
    readonly FlowLayoutPanel news = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16, 10, 16, 8), BackColor = Color.FromArgb(30, 58, 104), Visible = false };
    readonly FlowLayoutPanel guide = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16, 10, 16, 10), BackColor = Color.FromArgb(30, 74, 58), Visible = false };
    readonly Button pick, stop, require; readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 2000 };

    public Window(string gta, string downloads, string kept, string updates)
    {
        this.kept = kept; this.downloads = downloads; book = Catalogue.Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ports.json")); ports = book.ports; this.updates = updates ?? book.updates;
        folders = File.Exists(FoldersFile) ? Json.Read<Folders>(FoldersFile) : new Folders(); zips = new Zips(folders.zips); games = Finder.Games(); if (gta != null) folders.gta = gta;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96); Font = new Font("Segoe UI", 9.5f); BackColor = Back; ForeColor = Text1;
        Text = "Port Manager for GTA V story mode"; ClientSize = new Size(980, 640); MinimumSize = new Size(820, 420); StartPosition = FormStartPosition.CenterScreen; AllowDrop = true;

        pick = MakeButton("Change folder", false, PickGta); stop = MakeButton("Stop", false, () => { if (manager != null) manager.Cancel(); }); stop.Visible = false;
        require = MakeButton("Install requirements", true, () => { guided = true; opened = ""; Step(); }); require.Visible = false; require.Margin = new Padding(8, 0, 0, 8);
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 8, 12, 4) }; top.Controls.Add(where); top.Controls.Add(pick); top.Controls.Add(require);
        var foot = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 6, 12, 10) };
        var work = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0) }; work.Controls.AddRange(new Control[] { bar, say, stop });
        foot.Controls.Add(work); foot.Controls.Add(new Label { AutoSize = true, ForeColor = Amber, Margin = new Padding(0, 4, 0, 0), Text = "Story mode only. Never go into GTA Online while a port is active: switch it off first." });
        var line = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 0) }; line.Controls.Add(version); if (this.updates != "") line.Controls.Add(MakeLink("Check now", AskForUpdates)); foot.Controls.Add(line); ShowVersion();
        Controls.Add(list); Controls.Add(guide); Controls.Add(news); Controls.Add(top); Controls.Add(foot);

        DragEnter += (o, e) => { if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (o, e) => { var f = (string[])e.Data.GetData(DataFormats.FileDrop); BeginInvoke((Action)(() => Dropped(f))); };
        FormClosing += (o, e) => { if (busy) { e.Cancel = true; MessageBox.Show(this, "It is still working. Wait until it is done, or press Stop first.", Text); } };
        list.Resize += (o, e) => Fit(); Activated += (o, e) => Reload(false); timer.Tick += (o, e) => { Reload(false); Step(); if (DateTime.UtcNow - asked > TimeSpan.FromHours(1)) AskForUpdates(); };
        Shown += (o, e) => { if (Updates.Tidy(Here)) say.Text = "Updated. This is version " + Updates.Mine + " now."; Open(); timer.Start(); AskForUpdates(); };
    }
    static readonly string Here = AppDomain.CurrentDomain.BaseDirectory; static bool again;
    string FoldersFile { get { return Path.Combine(kept, "folders.json"); } }
    void SaveFolders() { Directory.CreateDirectory(kept); Json.Write(FoldersFile, folders); }

    /// <summary>Finds GTA, and puts right what an earlier crash left half done.</summary>
    void Open()
    {
        if (!Finder.IsGta(folders.gta)) folders.gta = games.FirstOrDefault(Finder.IsGta) ?? "";
        manager = null; where.Text = folders.gta == "" ? "GTA V Legacy was not found. Choose the folder that holds GTA5.exe." : "GTA V Legacy:  " + folders.gta;
        if (folders.gta != "")
        {
            try { Icon = Icon.ExtractAssociatedIcon(Path.Combine(folders.gta, "GTA5.exe")); } catch (Exception) { }  // GTA's own icon, out of the player's copy: we ship none
            try { manager = new Manager(folders.gta, ports, kept); manager.Say = s => BeginInvoke((Action)(() => { if (busy) say.Text = s.Length > 110 ? s.Substring(0, 110) + "…" : s; })); }
            catch (Exception x) { Fault(x); }
            if (manager != null && manager.Interrupted && !manager.Running()) { Do("The last step was cut off. Everything was put back; no port is active.", m => m.Recover()); return; }
        }
        Reload(true);
    }
    void PickGta()
    {
        var d = Ask("Choose the folder of GTA V Legacy. It holds GTA5.exe."); if (d == null) return;
        if (!Finder.IsGta(d)) { MessageBox.Show(this, "That is not a folder of GTA V Legacy: it must hold GTA5.exe and update\\update.rpf. GTA V Enhanced does not work with these ports.", Text); return; }
        folders.gta = d; SaveFolders(); Open();
    }
    string Ask(string what) { using (var f = new FolderBrowserDialog { Description = what, ShowNewFolderButton = false }) return f.ShowDialog(this) == DialogResult.OK ? f.SelectedPath : null; }
    string Guest(Port p) { string d; return folders.games.TryGetValue(p.id, out d) && Finder.IsGame(d, p) ? d : games.FirstOrDefault(g => Finder.IsGame(g, p)); }

    void Dropped(string[] files)
    {
        foreach (var f in files) Take(f, null);
        Reload(false);
    }
    void PickZip(Port p)
    {
        string old; folders.zips.TryGetValue(p.id, out old);
        using (var f = new OpenFileDialog { Title = "Choose the zip of " + p.name, Filter = "Zip files|*.zip|All files|*.*", InitialDirectory = old != null && File.Exists(old) ? Path.GetDirectoryName(old) : downloads })
            if (f.ShowDialog(this) == DialogResult.OK) { Take(f.FileName, p); Reload(false); }
    }
    /// <summary>Remembers this zip for its port, also for the next start. "wanted" is null when it was dropped on the window.</summary>
    void Take(string file, Port wanted)
    {
        var z = Package.Peek(file); var p = z == null ? null : ports.FirstOrDefault(q => q.id == z.id); var here = p == null || manager == null ? null : manager.Get(p.id); string no = null;
        if (p == null) no = " is not the zip of one of these ports. Choose it exactly as it came from the port's own page, not unzipped or packed again.";
        else if (wanted != null && p.id != wanted.id) no = " belongs to " + p.name + ", not to " + wanted.name + ".";
        else if (here != null && Zips.Compare(z.version, here.version) <= 0) no = " is version " + z.version + ". You already have version " + here.version + ".";
        if (no != null) { MessageBox.Show(this, Path.GetFileName(file) + no, Text); return; }
        folders.zips[p.id] = file; SaveFolders();
    }

    // ------------------------------------------------------------------------------------------------------------- rows

    class Need { public string name, note, then, page, again, old = ""; public bool ok; public Action pick; }

    /// <summary>Builds the rows again, but only when something on them is different.</summary>
    void Reload(bool always)
    {
        if (busy) return;
        try
        {
            var rows = ports.Select(p => new { p, zip = zips.Get(p.id), guest = Guest(p), here = manager == null ? null : manager.Get(p.id), active = manager != null && manager.Active == p.id, foreign = manager != null && manager.Foreign(p), latest = online == null ? null : online.ports.FirstOrDefault(o => o.id == p.id) }).ToList();
            Func<string, bool> has = f => manager != null && File.Exists(Path.Combine(folders.gta, f)); bool hook = has("ScriptHookV.dll") && has("dinput8.dll"), iv = has("OpenIV.asi"); var links = (online ?? book).links;
            var hookOld = hook && hookOut != "" && Finder.Older(Path.Combine(folders.gta, "ScriptHookV.dll"), hookOut) ? "is old, version " + hookOut + " is out:" : "";
            var library = CodeWalker.Find(downloads, kept); if (manager != null) manager.Library = library ?? "";
            hookFine = hook && hookOld == ""; ivFine = iv; libraryFine = library != null; require.Visible = manager != null && !(hookFine && ivFine && libraryFine);
            var now = string.Join("|", rows.Select(r => r.p.id + (r.zip == null ? "" : r.zip.zip + r.zip.version) + r.guest + (r.here == null ? "" : r.here.version) + r.active + r.foreign + (r.latest == null ? "" : r.latest.version + r.latest.page))) + hook + hookOld + iv + links.hook + links.openiv + (library != null) + folders.gta;
            if (now == shown && !always) return;
            shown = now; list.SuspendLayout(); foreach (var c in list.Controls.Cast<Control>().ToList()) c.Dispose();
            foreach (var r in rows)
            {
                var p = r.p;
                list.Controls.Add(Row(p, r.zip, r.here, r.active, r.foreign, r.guest, r.latest, new[] {
                    new Need { ok = manager != null, name = "GTA V Legacy", note = "choose its folder above" },
                    new Need { ok = hook, name = "Script Hook V", note = "download it", then = "On that page click Download. Copy ScriptHookV.dll and dinput8.dll from the zip's bin folder into your GTA V folder. The HOW_TO_INSTALL note in the zip says more.", page = links.hook, again = "open its download page", old = hookOld },
                    new Need { ok = iv, name = "OpenIV.asi", note = "download OpenIV", then = "Open ovisetup.exe in your Downloads folder and install it. In OpenIV choose GTA V, then Tools > ASI Manager, and press Install at OpenIV.ASI.", page = links.openiv, again = "download the newest version" },
                    new Need { ok = library != null, name = "CodeWalker.Core", note = "download it", then = "Leave the file in your Downloads folder, the program finds it there.", page = CodeWalker.Page, again = "download it again" },
                    new Need { ok = r.guest != null, name = "Your own " + p.game.name, note = "choose its folder", pick = () => PickGuest(p) } }));
            }
            Fit(); list.ResumeLayout();
        }
        catch (Exception x) { if (always) Fault(x); }  // on the timer: a file in use just now; the next look is in two seconds
    }
    void PickGuest(Port p)
    {
        var d = Ask("Choose the folder of your own " + p.game.name + ". It holds " + p.game.file.Replace('/', '\\')); if (d == null) return;
        if (!Finder.IsGame(d, p)) { MessageBox.Show(this, p.game.file.Replace('/', '\\') + " is not in that folder.", Text); return; }
        folders.games[p.id] = d; SaveFolders(); Reload(true);
    }

    Control Row(Port p, Package zip, Installed here, bool active, bool foreign, string guest, Port latest, Need[] needs)
    {
        var ready = needs.All(n => n.ok); var newer = here != null && zip != null && Zips.Compare(zip.version, here.version) > 0;
        var row = new TableLayoutPanel { ColumnCount = 3, RowCount = 1, AutoSize = true, BackColor = Card, Padding = new Padding(12), Margin = new Padding(0, 6, 0, 6), AccessibleName = p.name };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        row.Controls.Add(new PictureBox { Size = new Size(Px(224), Px(126)), SizeMode = PictureBoxSizeMode.Zoom, Image = Picture(p), Margin = new Padding(0, 0, 14, 0), AccessibleName = "Picture of " + p.name }, 0, 0);

        var mid = Stack(); row.Controls.Add(mid, 1, 0);
        mid.Controls.Add(new Label { Text = p.name, Font = new Font("Segoe UI Semibold", 13f), AutoSize = true, Margin = new Padding(0), UseMnemonic = false });
        string state; var colour = Text2;
        if (active) { state = "Active  ·  version " + here.version; colour = Green; }
        else if (foreign) { state = "Already in the GTA folder, but not put there by this program. Remove it with its own uninstaller first."; colour = Red; }
        else if (here != null) { state = "Installed  ·  version " + here.version + ", not in the game at the moment"; colour = Link; }
        else if (zip != null) { state = "Ready to install  ·  version " + zip.version + "  ·  " + Path.GetFileName(zip.zip); colour = Link; }
        else state = p.page == "" ? "Mod not installed. Not published yet." : "Mod not installed: download the mod at";
        var known = here == null ? "" : newer ? zip.version : here.version; var outNow = here != null && latest != null && Zips.Compare(latest.version, known) > 0; var page = latest != null && latest.page != "" ? latest.page : p.page;
        if (newer) state += "  ·  version " + zip.version + " is ready";
        mid.Controls.Add(new Label { Text = state, ForeColor = colour, AutoSize = true, Margin = new Padding(0, 2, 0, 4), UseMnemonic = false, Tag = "wrap" });
        if (here == null && zip == null && p.page != "")
        {
            mid.Controls.Add(MakeLink(p.page, () => Browse(p.page)));
            mid.Controls.Add(new Label { Text = "Save it anywhere and do not unzip it. Then press \"" + Choose + "\".", ForeColor = Text2, AutoSize = true, Margin = new Padding(0, 2, 0, 6), UseMnemonic = false, Tag = "wrap" });
        }
        if (outNow) mid.Controls.Add(new Label { Text = "Update: version " + latest.version + " is out, you have " + here.version + ".", ForeColor = Amber, AutoSize = true, Margin = new Padding(0, 0, 0, 4), UseMnemonic = false, Tag = "wrap" });
        mid.Controls.Add(new Label { Text = p.text, ForeColor = Text2, AutoSize = true, Margin = new Padding(0, 0, 0, 6), UseMnemonic = false, Tag = "wrap" });
        foreach (var n in needs)
        {
            var line = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), WrapContents = false };
            line.Controls.Add(new Label { Text = (n.old != "" ? "!  " : n.ok ? "✓  " : "✗  ") + n.name + (n.old != "" ? " " + n.old : n.ok ? "" : " missing:"), ForeColor = n.old != "" ? Amber : n.ok ? Green : Red, AutoSize = true, Margin = new Padding(0, 0, 6, 0), AccessibleName = n.name + (n.old != "" ? ": " + n.old : n.ok ? ": found" : ": missing"), UseMnemonic = false });
            if (!n.ok && (n.page ?? "") == "" && n.pick == null) line.Controls.Add(new Label { Text = n.note, ForeColor = Text2, AutoSize = true, Margin = new Padding(0) });
            else if (!n.ok || n.page != null) { var need = n; line.Controls.Add(MakeLink(n.ok && n.old == "" ? n.again : n.note, need.pick ?? (() => Browse(need.page)))); }
            mid.Controls.Add(line);
            if (n.then != null && (!n.ok || n.old != "")) mid.Controls.Add(new Label { Text = n.then, ForeColor = Text2, AutoSize = true, Margin = new Padding(Px(18), 0, 0, 6), UseMnemonic = false, Tag = "wrap" });
        }

        var right = Stack(); right.Margin = new Padding(10, 0, 0, 0); row.Controls.Add(right, 2, 0);
        Action install = () =>
        {
            if (MessageBox.Show(this, "Install " + p.name + " " + zip.version + " from this file?\n\n" + zip.zip + "\n\nGo on only if you downloaded it from the port's own page: a mod is a program that runs on your PC.", Text, MessageBoxButtons.OKCancel) == DialogResult.OK)
                Do(p.name + " " + zip.version + " is installed.", m => m.Install(zip, p, guest), true);
        };
        if (here == null && zip == null) right.Controls.Add(MakeButton(p.page == "" ? "Not published yet" : "Open the download page", true, () => Browse(p.page), p.page != ""));
        if (here == null && zip != null) right.Controls.Add(MakeButton("Install", true, install, ready && !foreign));
        if (here != null && !active) right.Controls.Add(MakeButton("Play this one", true, () => Do(p.name + " is in the game now. Start GTA V in story mode.", m => m.Play(p.id)), ready));
        if (active) right.Controls.Add(MakeButton("Switch off", false, () => Do("No port is active. GTA V is as it was.", m => m.SwitchOff())));
        if (newer) right.Controls.Add(MakeButton("Update to " + zip.version, true, install, ready));
        if (outNow && page != "") right.Controls.Add(MakeButton("Get version " + latest.version, true, () => Browse(page)));
        if (here == null || newer || outNow) right.Controls.Add(MakeButton(zip != null && (here == null || newer) ? "Choose another zip" : Choose, here == null && zip == null, () => PickZip(p), !foreign));
        if (here != null) right.Controls.Add(MakeButton("Uninstall", false, () => { if (MessageBox.Show(this, "Take " + p.name + " out of the GTA folder? Your settings for it are kept for the next time.", Text, MessageBoxButtons.OKCancel) == DialogResult.OK) Do(p.name + " is uninstalled.", m => m.Uninstall(p.id)); }));
        if (!ready && (here != null || zip != null) && !active) right.Controls.Add(new Label { Text = hookFine && ivFine && libraryFine ? "First get what is\nmarked with ✗" : "First press \"Install\nrequirements\" at the top", ForeColor = Text2, AutoSize = true, Margin = new Padding(0, 4, 0, 0) });
        return row;
    }
    const string Choose = "Choose the zip";
    static FlowLayoutPanel Stack() { return new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0) }; }
    static Image Picture(Port p)
    {
        try { return Image.FromStream(new MemoryStream(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, p.picture)))); } catch (Exception) { return null; }  // a missing picture is no reason to stop
    }
    int Px(int v) { return (int)(v * CurrentAutoScaleDimensions.Width / 96); }
    void Fit()
    {
        var wide = list.ClientSize.Width - list.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
        foreach (TableLayoutPanel row in list.Controls)
        {
            row.MinimumSize = row.MaximumSize = new Size(wide, 0); var text = wide - Px(224 + 14 + 24 + 10 + 165);
            foreach (Control c in row.GetControlFromPosition(1, 0).Controls) if ((string)c.Tag == "wrap") c.MaximumSize = new Size(Math.Max(200, text), 0);
        }
    }
    Button MakeButton(string text, bool main, Action click, bool on = true)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(Px(150), Px(32)), FlatStyle = FlatStyle.Flat, BackColor = main && on ? Blue : Card, ForeColor = Text1, Margin = new Padding(0, 0, 0, 8), Enabled = on, UseMnemonic = false };
        b.FlatAppearance.BorderColor = main && on ? Blue : Line; b.Click += (o, e) => click();
        b.Paint += (o, e) =>  // Windows draws the text of a button that is off nearly black
        {
            if (b.Enabled) return;
            using (var brush = new SolidBrush(Card)) e.Graphics.FillRectangle(brush, 1, 1, b.Width - 2, b.Height - 2);
            TextRenderer.DrawText(e.Graphics, b.Text, b.Font, b.ClientRectangle, Text2);
        };
        return b;
    }
    static LinkLabel MakeLink(string text, Action click)
    {
        var l = new LinkLabel { Text = text, AutoSize = true, LinkColor = Link, ActiveLinkColor = Text1, Margin = new Padding(0), UseMnemonic = false }; l.LinkClicked += (o, e) => click(); return l;
    }
    static void Browse(string page) { Process.Start(page); }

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
                opened = "library"; Tell("CodeWalker.Core", "It is being downloaded."); Do("CodeWalker.Core is ready.", m => CodeWalker.Get(kept));
            }
            else if (!hookFine)
            {
                var zip = Finder.HookZip(downloads, hookOut);
                if (zip != null)
                {
                    if (opened == zip) { EndGuide(); return; }
                    opened = zip; busy = true; bool yes; Activate();
                    try { yes = MessageBox.Show(this, "Put Script Hook V from this file into your GTA V folder?\n\n" + zip + "\n\nGo on only if you downloaded it from dev-c.com, the page of its maker.", Text, MessageBoxButtons.OKCancel) == DialogResult.OK; } finally { busy = false; }
                    if (yes) Do("Script Hook V is in your GTA V folder.", m => m.PutHook(zip)); else EndGuide();
                    return;
                }
                Tell("Script Hook V: click \"Download\" on the page that opened", "Save the zip in your Downloads folder and leave it there. This program sees it and does the rest.");
                if (opened != "hook") { opened = "hook"; Browse(links.hook); }
            }
            else if (!ivFine)
            {
                var exe = Finder.OpenIv();
                if (exe == null || Process.GetProcessesByName("ovisetup").Length > 0)
                {
                    Tell("OpenIV: open the downloaded ovisetup.exe", "1.  Your browser is downloading it. Open ovisetup.exe in your Downloads folder.\n2.  If Windows warns you, go on only if the file came from openiv.com: \"More info\", then \"Run anyway\".\n3.  Click through until it is installed. This program sees that and shows what comes next.");
                    if (exe == null && opened != "setup") { opened = "setup"; Browse(links.openiv); }
                    return;
                }
                Tell("OpenIV.ASI: install it inside OpenIV", "1.  In OpenIV choose Grand Theft Auto V for Windows.\n2.  If it asks where the game is, press Browse... and choose this folder:  " + folders.gta + "\n3.  In the menu at the top click Tools, then ASI Manager.\n4.  Next to OpenIV.ASI press Install. Leave the other things in that list alone.\nThis program sees when it is done. You can close OpenIV then.");
                if (opened != "openiv") { opened = "openiv"; if (Process.GetProcessesByName("OpenIV").Length == 0) Process.Start(exe); }
            }
            else
            {
                guided = false; Tell("All requirements are there", "Now install the mod: download its zip, press \"" + Choose + "\" below and pick it, then press Install. If GTA V starts with BattlEye and the mod does not load, read the HOW_TO_INSTALL note in the zip of Script Hook V.");
            }
        }
        catch (Exception x) { EndGuide(); Fault(x); }
    }
    void EndGuide() { guided = false; Tell("", ""); }
    void Tell(string head, string text)
    {
        if (told == head) return;
        told = head; foreach (var c in guide.Controls.Cast<Control>().ToList()) c.Dispose();
        guide.Visible = head != ""; if (head == "") return;
        guide.Controls.Add(new Label { Text = head, Font = new Font("Segoe UI Semibold", 11f), AutoSize = true, Margin = new Padding(0, 0, 0, 2), UseMnemonic = false });
        guide.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(Px(780), 0), Margin = new Padding(0, 0, 0, 4), UseMnemonic = false });
        guide.Controls.Add(MakeLink(guided ? "Stop" : "Close", EndGuide));
    }

    // ---------------------------------------------------------------------------------------------------------- updates

    /// <summary>At the start, every hour, and when the player asks. No connection is no reason for a message box.</summary>
    async void AskForUpdates()
    {
        if (updates == "" || asking) return;
        asking = true; asked = DateTime.UtcNow; heard = "looking for updates"; ShowVersion();
        try { online = await Task.Run(() => Updates.Ask(updates)); heard = ""; } catch (Exception) { heard = "could not look for updates, is there a connection?"; }
        try { hookOut = await Task.Run(() => Updates.Hook((online ?? book).links.hook)); } catch (Exception) { }  // the link to the page is there all the same
        asking = false; if (IsDisposed) return;
        ShowVersion(); Reload(false);
    }
    void ShowVersion()
    {
        var latest = online == null ? null : online.manager; var old = latest != null && Zips.Compare(latest.version, Updates.Mine) > 0;
        version.Text = "Port Manager " + Updates.Mine + (updates == "" ? "" : "  ·  " + (heard != "" ? heard : "latest version " + latest.version + (old ? "" : ", you are up to date") + "  ·  checked " + DateTime.Now.ToString("HH:mm")));
        foreach (var c in news.Controls.Cast<Control>().ToList()) c.Dispose();
        news.Visible = old; if (!old) return;
        news.Controls.Add(new Label { Text = "Port Manager " + latest.version + " is out. You have " + Updates.Mine + ".", Font = new Font("Segoe UI Semibold", 11f), AutoSize = true, Margin = new Padding(0, 0, 0, 2) });
        foreach (var n in latest.news) news.Controls.Add(new Label { Text = "•  " + n, AutoSize = true, MaximumSize = new Size(Px(780), 0), Margin = new Padding(0, 0, 0, 2), UseMnemonic = false });
        var page = latest.page != "" ? latest.page : book.manager.page; var line = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 6, 0, 0) }; news.Controls.Add(line);
        if (latest.sha != "") line.Controls.Add(MakeButton("Update now", true, () => Renew(latest)));
        if (page != "") line.Controls.Add(MakeButton("Open the download page", latest.sha == "", () => Browse(page)));
        foreach (Control c in line.Controls) { c.Margin = new Padding(0, 0, 8, 0); c.Enabled = !busy; }
    }
    /// <summary>Replaces the program with the newest version, closes it, and Main starts the new one.</summary>
    void Renew(About latest)
    {
        Do("Updated.", m => { using (var zip = Updates.Get(latest)) Updates.Put(zip, Here); }, false, () => { again = true; Close(); }); say.Text = "Getting version " + latest.version + ". The program starts again by itself.";
    }

    // ------------------------------------------------------------------------------------------------------------- work

    static IEnumerable<Button> Buttons(Control c) { return c.Controls.OfType<Button>().Concat(c.Controls.Cast<Control>().SelectMany(Buttons)); }

    /// <summary>Runs one step beside the window. The buttons are off until it is done.</summary>
    async void Do(string done, Action<Manager> step, bool canStop = false, Action then = null)
    {
        busy = bar.Visible = true; stop.Visible = canStop; pick.Enabled = require.Enabled = false; foreach (var b in Buttons(list).Concat(Buttons(news))) b.Enabled = false; say.Text = "Working"; Exception fault = null; var m = manager;
        try { await Task.Run(() => step(m)); } catch (Exception x) { fault = x; }
        busy = bar.Visible = stop.Visible = false; pick.Enabled = require.Enabled = true; foreach (var b in Buttons(news)) b.Enabled = true; say.Text = fault == null ? done : "Not done."; Reload(true);
        if (fault != null) Fault(fault); else if (then != null) then();
    }
    void Fault(Exception x)
    {
        if (!(x is Refused) && manager != null) try { manager.Log(x.ToString()); } catch (Exception) { }  // the message below still shows
        var say = x is Refused ? x.Message : x is UnauthorizedAccessException ? "Windows does not let this program write there:\n" + x.Message + "\n\nClose it, then right-click PortManager.exe and choose \"Run as administrator\"."
            : x.Message + "\n\nIf a step was cut off, it is put back at the next start. Details are in " + Path.Combine(kept, "log.txt");
        MessageBox.Show(this, say, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    /// <summary>--gta, --downloads, --data and --updates name other places, to try the program on a pretend GTA folder and pretend updates.</summary>
    [STAThread]
    static void Main(string[] a)
    {
        Func<string, string> given = n => { var i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; };
        bool first; using (new Mutex(true, "PortManagerForGtaV", out first))
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if (!first) { MessageBox.Show("Port Manager is already open."); return; }
            try { Application.Run(new Window(given("--gta"), given("--downloads") ?? Finder.Downloads(), given("--data") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Port Manager"), given("--updates"))); }
            catch (Refused x) { MessageBox.Show(x.Message, "Port Manager"); }
        }
        if (again) Process.Start(new ProcessStartInfo(Path.Combine(Here, "PortManager.exe"), string.Join(" ", a.Select(x => "\"" + x + "\""))) { UseShellExecute = false, WorkingDirectory = Here });  // only now: two at once are refused
    }
}
