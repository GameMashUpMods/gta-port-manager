// How the program looks: the three themes, the animated button, and the film with photos of a port.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

public enum Kind { Harbour, Hearth, Moss }

public class Theme
{
    public Kind kind; public string say; public Color win, card, edge, ink, dim, acc, on, ok; public double r;
    public static readonly Theme[] All =
    {
        new Theme { kind = Kind.Harbour, say = "Calm blue. One row for each mod", win = C(0x17212a), card = C(0x1f2c37), edge = C(0x2c3c49), ink = C(0xe4ebef), dim = C(0x9fb1bd), acc = C(0x76aebd), on = C(0x0c1a20), ok = C(0x8cc3a6), r = 14 },
        new Theme { kind = Kind.Hearth, say = "Warm brown. A big cover for each mod", win = C(0x231b18), card = C(0x302621), edge = C(0x45372f), ink = C(0xf1e7dd), dim = C(0xbfad9e), acc = C(0xcf9873), on = C(0x26150b), ok = C(0xb0bf8f), r = 20 },
        new Theme { kind = Kind.Moss, say = "Quiet green. A list, and one mod large", win = C(0x1a211c), card = C(0x242d27), edge = C(0x37433a), ink = C(0xe7ece3), dim = C(0xa7b4a6), acc = C(0x9ab992), on = C(0x111b11), ok = C(0x9ab992), r = 10 },
    };
    public static readonly Color Amber = C(0xd9bd84), Red = C(0xe59c8f);
    public string Name { get { return kind.ToString(); } }

    public static Color C(int rgb) { return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }
    public static Color Mix(Color a, Color b, double t) { Func<byte, byte, byte> m = (x, y) => (byte)(x + (y - x) * t); return Color.FromRgb(m(a.R, b.R), m(a.G, b.G), m(a.B, b.B)); }
    public static SolidColorBrush Ink(Color c, double opacity = 1) { var b = new SolidColorBrush(Color.FromArgb((byte)(255 * opacity), c.R, c.G, c.B)); b.Freeze(); return b; }
}

public static class Look
{
    /// <summary>The player has switched animations off in Windows: then nothing moves by itself.</summary>
    public static bool Calm { get { return !SystemParameters.ClientAreaAnimation; } }

    public static void Move(DependencyObject o, DependencyProperty p, double to, int ms)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(Calm ? 0 : ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        var e = o as UIElement; if (e != null) e.BeginAnimation(p, a); else ((Animatable)o).BeginAnimation(p, a);
    }
    public static void Appear(FrameworkElement e) { e.Opacity = 0; Move(e, UIElement.OpacityProperty, 1, 350); }

    public static TextBlock Text(string s, Color c, double size = 14, bool bold = false)
    {
        return new TextBlock { Text = s, Foreground = Theme.Ink(c), FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
    }
    public static TextBlock Link(string s, Color c, Action click)
    {
        var h = new Hyperlink(new Run(s)) { Foreground = Theme.Ink(c), TextDecorations = null, FocusVisualStyle = Focus }; h.Click += (o, e) => click();
        h.MouseEnter += (o, e) => h.TextDecorations = TextDecorations.Underline; h.MouseLeave += (o, e) => h.TextDecorations = null;
        return new TextBlock(h) { TextWrapping = TextWrapping.Wrap };
    }
    /// <summary>A round button with one sign of Windows' own icon font.</summary>
    public static Button Round(string sign, string name, Color ink, Brush back, Action click)
    {
        var grid = new FrameworkElementFactory(typeof(Grid)); var disc = new FrameworkElementFactory(typeof(Ellipse)); disc.SetValue(Shape.FillProperty, back); grid.AppendChild(disc);
        var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center); p.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center); grid.AppendChild(p);
        var b = new Button { Template = new ControlTemplate(typeof(Button)) { VisualTree = grid }, Width = 34, Height = 34, Opacity = .8, Cursor = Cursors.Hand, FocusVisualStyle = Focus, ToolTip = name, Content = new TextBlock { Text = sign, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 14, Foreground = Theme.Ink(ink) } };
        b.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, name); b.Click += (o, e) => { if (click != null) click(); };
        b.MouseEnter += (o, e) => Move(b, UIElement.OpacityProperty, 1, 200); b.MouseLeave += (o, e) => Move(b, UIElement.OpacityProperty, .8, 200); return b;
    }
    public static readonly Style Focus = Ring();
    static Style Ring()
    {
        var f = new FrameworkElementFactory(typeof(Rectangle)); f.SetValue(Shape.StrokeProperty, Brushes.White); f.SetValue(Shape.StrokeThicknessProperty, 1.5); f.SetValue(FrameworkElement.MarginProperty, new Thickness(-3)); f.SetValue(Rectangle.RadiusXProperty, 6.0); f.SetValue(Rectangle.RadiusYProperty, 6.0);
        var s = new Style(); s.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate { VisualTree = f })); return s;
    }
    /// <summary>Rounded corners for everything inside.</summary>
    public static T Clip<T>(T e, double r) where T : FrameworkElement { e.SizeChanged += (o, a) => e.Clip = new RectangleGeometry(new Rect(a.NewSize), r, r); return e; }

    /// <summary>A thin scroll bar in the colours of the theme.</summary>
    public static Style Bar(Theme t)
    {
        return (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'><Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
<Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='" + t.edge + @"' CornerRadius='4' Margin='1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
    }
}

/// <summary>The animated button. It draws itself, a little different in each theme; at work it shows how far it is.</summary>
public class Key : Button
{
    static DependencyProperty Number(string name) { return DependencyProperty.Register(name, typeof(double), typeof(Key), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); }
    static readonly DependencyProperty Warm = Number("Warm"), Turn = Number("Turn"), Part = Number("Part"), At = Number("At");  // under the mouse, turning round, done so far, where the mouse is
    public const string Down = "M12 4v11M7 11l5 5 5-5M5 20h14", Tick = "M5 13l5 5L20 7", Start = "M8 5l11 7-11 7z";

    readonly Theme t; readonly bool main; bool busy; readonly TextBlock text; readonly SolidColorBrush ink; readonly ScaleTransform press = new ScaleTransform(); readonly TranslateTransform lift = new TranslateTransform();
    static readonly ControlTemplate Bare = Make();
    static ControlTemplate Make()
    {
        var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(HorizontalAlignmentProperty, new TemplateBindingExtension(HorizontalContentAlignmentProperty)); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); p.SetValue(MarginProperty, new TemplateBindingExtension(PaddingProperty));
        return new ControlTemplate(typeof(Button)) { VisualTree = p };
    }

    public Key(Theme t, string say, bool main, string icon = null, bool draw = false)
    {
        this.t = t; this.main = main; Template = Bare; Padding = new Thickness(20, 0, 20, 0); MinHeight = 42; MinWidth = main ? 156 : 0; Cursor = Cursors.Hand; FocusVisualStyle = Look.Focus; HorizontalContentAlignment = HorizontalAlignment.Center;
        ink = new SolidColorBrush(main && t.kind != Kind.Moss ? t.on : t.ink); Foreground = ink; RenderTransformOrigin = new Point(.5, .5); RenderTransform = new TransformGroup { Children = { press, lift } };
        text = new TextBlock { Text = say, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }; SetValue(System.Windows.Automation.AutomationProperties.NameProperty, say);
        var line = new StackPanel { Orientation = Orientation.Horizontal }; Content = line;
        if (icon != null)
        {
            var path = new System.Windows.Shapes.Path { Data = Geometry.Parse(icon), Stroke = ink, StrokeThickness = 2.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            if (draw && !Look.Calm) { path.StrokeDashArray = new DoubleCollection { 11, 11 }; path.BeginAnimation(Shape.StrokeDashOffsetProperty, new DoubleAnimation(11, 0, TimeSpan.FromMilliseconds(650))); }
            line.Children.Add(new Viewbox { Width = 17, Height = 17, Margin = new Thickness(0, 0, 9, 0), Child = new Canvas { Width = 24, Height = 24, Children = { path } } });
        }
        line.Children.Add(text);
        if (main && icon == Down && t.kind == Kind.Hearth) Loop(3.6, 20);
        IsEnabledChanged += (o, e) => Opacity = IsEnabled || busy ? 1 : .45;
    }
    void Loop(double seconds, int rate)
    {
        if (Look.Calm) return;
        var a = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(seconds)) { RepeatBehavior = RepeatBehavior.Forever }; Timeline.SetDesiredFrameRate(a, rate); BeginAnimation(Turn, a);
    }

    protected override void OnMouseEnter(MouseEventArgs e) { base.OnMouseEnter(e); Hover(1); }
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Hover(0); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (main && t.kind == Kind.Harbour) SetValue(At, e.GetPosition(this).X); }
    void Hover(double to)
    {
        if (busy) return;
        Look.Move(this, Warm, to, t.kind == Kind.Moss ? 380 : 260); if (!main) return;
        if (t.kind == Kind.Hearth) Look.Move(lift, TranslateTransform.YProperty, -2 * to, 220);
        if (t.kind == Kind.Moss) ink.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(to > 0 ? t.on : t.ink, TimeSpan.FromMilliseconds(Look.Calm ? 0 : 260)));
    }
    protected override void OnIsPressedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsPressedChanged(e); foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Look.Move(press, p, IsPressed ? .97 : 1, 160);
    }

    /// <summary>From now on it shows work, not a button. How far it is, is not known at first.</summary>
    public void Work()
    {
        Hover(0); busy = true; IsHitTestVisible = Focusable = false; Opacity = 1; MinWidth = Math.Max(156, ActualWidth); if (text.Parent is Panel) foreach (UIElement c in ((Panel)text.Parent).Children) if (c != text) c.Visibility = Visibility.Collapsed;
        text.Text = "Working"; ink.BeginAnimation(SolidColorBrush.ColorProperty, null); ink.Color = t.ink; SetValue(Part, -1.0); Loop(6, 40); InvalidateVisual();
    }
    public void Done(double part) { if ((double)GetValue(Part) < 0) SetValue(Part, 0.0); Look.Move(this, Part, part, 600); text.Text = Math.Round(part * 100) + "%"; }

    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, r = Math.Min(h / 2, t.kind == Kind.Hearth ? h : t.r - 2), warm = (double)GetValue(Warm), turn = (double)GetValue(Turn), part = (double)GetValue(Part), full = Math.PI * 2;
        var box = new Rect(0, 0, w, h); if (w < 2 || h < 2) return;
        if (!main && !busy) { d.DrawRoundedRectangle(Theme.Ink(t.acc, .11 * warm), new Pen(Theme.Ink(Theme.Mix(t.edge, t.acc, warm)), 1), new Rect(.5, .5, w - 1, h - 1), r, r); return; }
        if (t.kind == Kind.Moss) { Moss(d, w, h, r, warm, turn, part); return; }

        var hearth = t.kind == Kind.Hearth;
        if (!busy)
        {
            if (hearth) { var glow = Math.Max(warm, .5 - .5 * Math.Cos(full * turn)); for (var i = 1; i < 7; i++) d.DrawRoundedRectangle(null, new Pen(Theme.Ink(t.acc, .16 * glow * (1 - i / 7.0)), 2.5), new Rect(-i * 2, -i * 2 + 2 * warm, w + i * 4, h + i * 4), r + i * 2, r + i * 2); }
            d.DrawRoundedRectangle(Theme.Ink(hearth ? Theme.Mix(t.acc, Colors.White, .16 * warm) : t.acc), null, box, r, r); if (hearth || warm == 0) return;
            var light = new RadialGradientBrush(Color.FromArgb((byte)(90 * warm), 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { MappingMode = BrushMappingMode.Absolute, Center = new Point((double)GetValue(At), h / 2), RadiusX = 90, RadiusY = 90 }; light.GradientOrigin = light.Center;
            d.DrawRoundedRectangle(light, null, box, r, r); return;
        }
        d.PushClip(new RectangleGeometry(box, r, r)); d.DrawRectangle(Theme.Ink(hearth ? Theme.C(0x46362d) : Theme.C(0x2b3f4c)), null, box);
        var edge = w * (part < 0 ? .5 - .38 * Math.Cos(full * turn) : part);
        if (hearth)
        {
            d.DrawRectangle(new LinearGradientBrush(Theme.C(0x7d543b), Theme.C(0xa8704d), 0), null, new Rect(0, 0, edge, h));
            d.DrawEllipse(new RadialGradientBrush(Color.FromArgb((byte)(175 + 45 * Math.Sin(full * turn * 6)), 255, 217, 176), Color.FromArgb(0, 255, 217, 176)), null, new Point(edge, h / 2), 15, h * .75);
        }
        else
        {
            var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(-8, h), true, true); c.LineTo(new Point(-8, 0), false, false); for (var y = 0.0; y <= h; y += 2) c.LineTo(new Point(edge + 5 * Math.Sin(full * (y / 42 + turn * 4)), y), false, true); c.LineTo(new Point(edge, h), false, false); }
            d.DrawGeometry(Theme.Ink(Theme.C(0x4a8292)), null, g);
        }
        d.Pop();
    }
    void Moss(DrawingContext d, double w, double h, double r, double warm, double turn, double part)
    {
        var line = new Rect(1.25, 1.25, w - 2.5, h - 2.5); var round = r - 1.25;
        if (!busy)
        {
            d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), r, r)); d.DrawRectangle(Theme.Ink(Theme.C(0x2c382f)), null, new Rect(0, 0, w, h)); d.DrawRectangle(Theme.Ink(t.acc), null, new Rect(0, 0, w * warm, h)); d.Pop();
            d.DrawRoundedRectangle(null, new Pen(Theme.Ink(t.acc), 1.5), new Rect(.75, .75, w - 1.5, h - 1.5), r - .75, r - .75); return;
        }
        d.DrawRoundedRectangle(Theme.Ink(Theme.C(0x263029)), new Pen(Theme.Ink(Theme.C(0x46564a)), 2.5), line, round, round);
        var way = (2 * (line.Width + line.Height) - 8 * round + 2 * Math.PI * round) / 2.5;
        d.DrawRoundedRectangle(null, new Pen(Theme.Ink(t.acc), 2.5) { DashCap = PenLineCap.Flat, DashStyle = part < 0 ? new DashStyle(new[] { way * .22, way * .78 }, -way * turn * 2) : new DashStyle(new[] { way * part, way * 2 }, 0) }, line, round, round);
    }
}

/// <summary>The film of a port, then its photos, to slide through. media\(id)\film.mp4 and 1.jpg, 2.jpg ... with the names from ports.json.
/// The standard for a film: 10 moves of 3 seconds, no sound, no text. It plays only while the player looks at this window, not beside the game.</summary>
public class Gallery : Grid
{
    static bool live; static event Action Turned = () => { };
    public static bool Live { get { return live; } set { live = value; Turned(); } }

    readonly Canvas place = new Canvas { Background = Brushes.Transparent, ClipToBounds = true }; readonly StackPanel strip = new StackPanel { Orientation = Orientation.Horizontal }; readonly TranslateTransform slide = new TranslateTransform();
    readonly List<string> names = new List<string>(); readonly TextBlock label = Look.Text("", Theme.C(0xf3f3ef), 12.5); readonly Button hold; readonly Rectangle shade = new Rectangle { IsHitTestVisible = false }; MediaElement film; int at; bool held = Look.Calm; double from = double.NaN;

    public Gallery(string dir, string port, string[] shots)
    {
        var film = Path.Combine(dir, "film.mp4"); ClipToBounds = true; Focusable = true; FocusVisualStyle = Look.Focus; SetValue(System.Windows.Automation.AutomationProperties.NameProperty, "Film and photos of " + port);
        strip.RenderTransform = slide; place.Children.Add(strip); Children.Add(place); Children.Add(shade); var photos = shots.Select((s, i) => new { s, brush = Photo(Path.Combine(dir, i + 1 + ".jpg")) }).Where(p => p.brush != null).ToList();
        if (File.Exists(film))
        {
            this.film = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, IsMuted = true, Volume = 0, Opacity = 0, Stretch = Stretch.UniformToFill, Source = new Uri(film), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            this.film.MediaOpened += (o, e) => Play();
            this.film.MediaEnded += (o, e) => { this.film.Position = TimeSpan.Zero; Play(); }; this.film.MediaFailed += (o, e) => NoFilm();  // Windows N has no video: then there are the photos
            Add("Film", new Grid { ClipToBounds = true, Background = photos.Count > 0 ? photos[0].brush : (Brush)Brushes.Black, Children = { this.film } });
        }
        First = photos.Count > 0 ? photos[0].brush : null; foreach (var p in photos) Add(p.s, new Border { Background = p.brush });
        var dark = Theme.Ink(Theme.C(0x0b0e10), .65); Func<Button, HorizontalAlignment, VerticalAlignment, Button> put = (b, x, y) => { b.HorizontalAlignment = x; b.VerticalAlignment = y; b.Margin = new Thickness(10); Children.Add(b); return b; };
        if (names.Count > 1) { put(Look.Round("\uE76B", "Previous picture", Colors.White, dark, () => Go(-1)), HorizontalAlignment.Left, VerticalAlignment.Center); put(Look.Round("\uE76C", "Next picture", Colors.White, dark, () => Go(1)), HorizontalAlignment.Right, VerticalAlignment.Center); }
        hold = put(Look.Round("", "Pause the film", Colors.White, dark, () => { held = !held; Play(); }), HorizontalAlignment.Right, VerticalAlignment.Top);
        Children.Add(new Border { Background = dark, CornerRadius = new CornerRadius(13), Padding = new Thickness(12, 4, 12, 5), Margin = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Child = label });
        Visibility = names.Count == 0 ? Visibility.Collapsed : Visibility.Visible; Go(0);
        SizeChanged += (o, e) => { foreach (FrameworkElement c in strip.Children) { c.Width = ActualWidth; c.Height = ActualHeight; } place.Width = ActualWidth; Settle(0); };
        Loaded += (o, e) => Play(); Unloaded += (o, e) => Play(); Turned += Play;

        place.MouseLeftButtonDown += (o, e) => { Focus(); from = e.GetPosition(this).X; place.CaptureMouse(); };
        place.MouseMove += (o, e) => { if (double.IsNaN(from)) return; slide.BeginAnimation(TranslateTransform.XProperty, null); slide.X = -at * ActualWidth + e.GetPosition(this).X - from; };
        place.MouseLeftButtonUp += (o, e) => place.ReleaseMouseCapture();
        place.LostMouseCapture += (o, e) => { if (double.IsNaN(from)) return; var x = slide.X + at * ActualWidth; from = double.NaN; if (Math.Abs(x) < ActualWidth / 6) Settle(250); else Go(x < 0 ? 1 : -1); };
    }
    /// <summary>The first photo, for a small picture in a list.</summary>
    public Brush First { get; private set; }
    /// <summary>Lets the picture run out into this colour, to the right or downwards.</summary>
    public void Fade(Color c, bool side, double from)
    {
        shade.Fill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = side ? new Point(1, 0) : new Point(0, 1), GradientStops = { new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), from), new GradientStop(c, 1) } };
    }
    void Add(string name, FrameworkElement e) { names.Add(name); strip.Children.Add(e); }
    static ImageBrush Photo(string file)
    {
        try
        {
            var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.UriSource = new Uri(file); i.EndInit(); i.Freeze();
            return new ImageBrush(i) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top };
        }
        catch (Exception) { return null; }  // a missing picture is no reason to stop
    }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Left || e.Key == System.Windows.Input.Key.Right) { Go(e.Key == System.Windows.Input.Key.Left ? -1 : 1); e.Handled = true; } base.OnKeyDown(e); }

    void Go(int by)
    {
        if (names.Count == 0) return;
        at = (at + by + names.Count) % names.Count; label.Text = names[at] + "  ·  " + (at + 1) + " of " + names.Count; Settle(420); Play();
    }
    void Settle(int ms) { Look.Move(slide, TranslateTransform.XProperty, -at * ActualWidth, ms); }
    void Play()
    {
        hold.Visibility = film != null && at == 0 ? Visibility.Visible : Visibility.Collapsed; if (film == null) return;
        ((TextBlock)hold.Content).Text = held ? "\uE768" : "\uE769"; hold.ToolTip = held ? "Play the film" : "Pause the film"; hold.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, hold.ToolTip);
        if (!live || !IsLoaded || held || at != 0) { film.Pause(); return; }
        film.Play(); if (film.HasVideo && film.Opacity == 0) film.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(300)) { BeginTime = TimeSpan.FromMilliseconds(150) });  // a film that has not played yet is black: until then the first photo shows
    }
    void NoFilm() { if (film == null) return; film = null; names.RemoveAt(0); strip.Children.RemoveAt(0); if (at > 0) at--; Go(0); Settle(0); }
    /// <summary>Lets go of the file, so that an update can replace it.</summary>
    public void Close() { if (film == null) return; film.Close(); film.Source = null; NoFilm(); }
}
