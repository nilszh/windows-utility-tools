// Fenster: Gerüst, Stil, Auftrag und Dialoge. Die einzelnen Seiten stehen in Seiten.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    // Eine vorgemerkte Änderung.
    public class Posten
    {
        public string K, Neustart, VerlaufSchluessel;
        public Func<string> Name, Art, Text, VerlaufArt; // folgen der Sprache, auch wenn schon vorgemerkt
        public int Risiko;
        public bool Ausfuhr; // gehört in eine exportierte Auswahl
        public Func<string> Details;
        public Action<Action<string>> Tun;
    }

    public partial class Fenster : Window
    {
        internal static string Einstellungen = @"HKCU\Software\" + Projekt.Name;
        static readonly string[] Farben = { "Bg", "Fl", "Fl2", "Rand", "Text", "Leise", "Gelb", "GelbZ", "Rot", "RotZ" };
        static readonly Dictionary<string, string> Paletten = new Dictionary<string, string>
        {
            { "technik-dark", "#0d0f12 #15181d #20252c #2b313a #edf0f3 #9da8b4 #ffd35c #382e13 #ff8d86 #411f20" },
            { "win-light", "#f3f3f3 #fdfdfd #eaeaea #dedede #1b1b1b #5d5d5d #835400 #fff1ce #b3261e #fde7e5" },
            { "win-dark", "#202020 #2b2b2b #383838 #3d3d3d #ffffff #c2c2c2 #fcd975 #433519 #ffa79f #4a2523" },
            { "kompakt-light", "#ffffff #ffffff #efefef #dcdcdc #111111 #5c5c5c #835400 #fff1ce #b3261e #fde7e5" },
            { "kompakt-dark", "#181818 #181818 #2a2a2a #363636 #eeeeee #adadad #fcd975 #433519 #ffa79f #4a2523" }
        };
        public static readonly Dictionary<string, Func<string>> Stile = new Dictionary<string, Func<string>> { { "technik", () => Sprache.T("Dark and technical", "Dunkel und technisch") }, { "win", () => Sprache.T("Windows 11", "Windows 11") }, { "kompakt", () => Sprache.T("Compact", "Kompakt") } };
        // Gespeicherter Schlüssel: Farbe auf dunklem Grund, Farbe auf hellem Grund, Name englisch und deutsch
        public static readonly Dictionary<string, string[]> Akzente = new Dictionary<string, string[]>
        {
            { "Türkis", new[] { "#2dd4bf", "#0b736e", "Teal", "Türkis" } }, { "Blau", new[] { "#5aa9ff", "#005fb8", "Blue", "Blau" } }, { "Grün", new[] { "#5fd47a", "#1b703a", "Green", "Grün" } },
            { "Violett", new[] { "#b79cff", "#6b46c1", "Violet", "Violett" } }, { "Rot", new[] { "#ff7381", "#b4233a", "Red", "Rot" } }
        };

        string stil, hell, akzent, seite = "Übersicht", suche = "";
        bool Dunkel { get { return stil == "technik" || hell == "dark"; } }
        bool Kompakt { get { return stil == "kompakt"; } }

        readonly StackPanel nav = new StackPanel { Margin = new Thickness(8, 10, 8, 12) };
        readonly StackPanel inhalt = new StackPanel { MaxWidth = 1120, HorizontalAlignment = HorizontalAlignment.Stretch };
        readonly ScrollViewer rolle = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
        readonly DockPanel flaeche = new DockPanel();
        readonly Grid decke = new Grid { Visibility = Visibility.Collapsed };
        readonly Border meldung = new Border { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(Spalte + 16, 0, 16, 24), Padding = new Thickness(16, 9, 16, 9), MaxWidth = 700 };
        readonly TextBlock meldungText = new TextBlock { TextWrapping = TextWrapping.Wrap };
        readonly DispatcherTimer meldungUhr = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        readonly List<Posten> auftrag = new List<Posten>();
        bool laeuft;
        // Während etwas läuft, sind Versionsmenü und Auftrag gesperrt.
        bool beschaeftigt { get { return laeuft; } set { laeuft = value; ZeichneUnten(); } }
        Action abbrechen; // Escape im offenen Dialog

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr f, int a, ref int w, int n);

        public Fenster()
        {
            Sprache.Lies(); Ordne();
            Title = "WUT – " + Projekt.Name;
            Width = 1240; Height = 800; MinWidth = 820; MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Json.Ressource("Stil.xaml")));

            BaueUnten();
            var n = new DockPanel { Width = Spalte }; DockPanel.SetDock(n, Dock.Left);
            DockPanel.SetDock(fuss, Dock.Bottom); n.Children.Add(fuss);
            n.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            var rahmen = new Border { Padding = new Thickness(26, 18, 26, 36), Child = inhalt };
            rolle.Content = rahmen;
            // Das Popup schwebt über der Seite. Sie bekommt unten so viel Platz dazu, dass sich alles darunter hervorrollen lässt.
            var rechts = new Grid(); rechts.Children.Add(rolle); rechts.Children.Add(schwebe);
            rechts.SizeChanged += (o, e) => popupRolle.MaxHeight = e.NewSize.Height * .4;
            Action platz = () => rahmen.Padding = new Thickness(26, 18, 26, 36 + (schwebe.IsVisible ? schwebe.ActualHeight : 0));
            schwebe.SizeChanged += (o, e) => platz(); schwebe.IsVisibleChanged += (o, e) => platz();
            flaeche.Children.Add(n); flaeche.Children.Add(rechts);
            meldung.Child = meldungText;
            AutomationProperties.SetLiveSetting(meldungText, AutomationLiveSetting.Polite);
            meldungUhr.Tick += (o, e) => { meldungUhr.Stop(); meldung.Visibility = Visibility.Collapsed; };
            decke.Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0));
            KeyboardNavigation.SetTabNavigation(decke, KeyboardNavigationMode.Cycle);
            var alles = new Grid(); alles.Children.Add(flaeche); alles.Children.Add(menue); alles.Children.Add(decke); alles.Children.Add(meldung);
            Content = alles;
            Farbe(this, BackgroundProperty, "Bg"); Farbe(this, ForegroundProperty, "Text");
            SetResourceReference(FontFamilyProperty, "Schrift"); SetResourceReference(FontSizeProperty, "Fs");
            Farbe(meldung, Border.BackgroundProperty, "Text"); Farbe(meldungText, TextBlock.ForegroundProperty, "Bg"); meldung.SetResourceReference(Border.CornerRadiusProperty, "R");

            stil = Gemerkt("Stil", "technik", Stile.Keys); akzent = Gemerkt("Akzent", "Türkis", Akzente.Keys);
            var l = Registrierung.Lies(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme");
            hell = Gemerkt("Helligkeit", l is int && (int)l == 1 ? "light" : "dark", new[] { "light", "dark" });
            SourceInitialized += (o, e) => Titelleiste();
            Closing += (o, e) => { if (beschaeftigt) { e.Cancel = true; Melde(Sprache.T("Please wait until the current change is finished.", "Bitte warte, bis die laufende Änderung fertig ist.")); } };
            PreviewKeyDown += (o, e) => e.Handled = Taste(e.Key, e.IsRepeat);
            Loaded += (o, e) => LadeAlles();
            StilAnwenden();
        }

        static string Gemerkt(string name, string sonst, IEnumerable<string> erlaubt)
        {
            var v = Registrierung.Lies(Einstellungen, name) as string;
            return v != null && erlaubt.Contains(v) ? v : sonst;
        }

        public void Stelle(string neuerStil, string neuerAkzent, string neueHelligkeit, bool merken)
        {
            stil = neuerStil ?? stil; akzent = neuerAkzent ?? akzent; hell = neueHelligkeit ?? hell;
            if (merken)
            {
                Registrierung.Schreib(Einstellungen, "Stil", stil, RegistryValueKind.String);
                Registrierung.Schreib(Einstellungen, "Akzent", akzent, RegistryValueKind.String);
                Registrierung.Schreib(Einstellungen, "Helligkeit", hell, RegistryValueKind.String);
            }
            StilAnwenden();
        }

        // Wechselt die Sprache im laufenden Fenster. Seite, Auswahl und Auftrag bleiben.
        public void Sprich(bool deutsch, bool merken)
        {
            if (beschaeftigt) return;
            Sprache.Deutsch = deutsch; if (merken) Sprache.Merke();
            Ordne(); fuss.Children.RemoveAt(1); fuss.Children.Add(Verweise()); meldungUhr.Stop(); meldung.Visibility = Visibility.Collapsed;
            Zeichne();
        }

        static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        static Color Misch(Color a, Color b, double t) { return Color.FromRgb((byte)(a.R * t + b.R * (1 - t)), (byte)(a.G * t + b.G * (1 - t)), (byte)(a.B * t + b.B * (1 - t))); }

        void StilAnwenden()
        {
            Action<string, Color> f = (k, c) => { var b = new SolidColorBrush(c); b.Freeze(); Resources[k] = b; };
            var p = Paletten[stil + (Dunkel ? "-dark" : "-light")].Split(' ').Select(C).ToArray();
            for (int i = 0; i < Farben.Length; i++) f(Farben[i], p[i]);
            var ak = Kompakt ? p[4] : C(Akzente[akzent][Dunkel ? 0 : 1]);
            // GitHub erlaubt sein Zeichen nur in reinem Schwarz oder Weiß, die beiden daneben passen sich an.
            f("Zeichen", Dunkel ? Colors.White : Colors.Black);
            f("Ak", ak); f("AufAk", Dunkel ? C("#0a1214") : Colors.White); f("Zart", Misch(ak, p[1], Dunkel ? .16 : .11));
            var t = stil == "technik"; double r = t ? 2 : Kompakt ? 3 : 7;
            Resources["R"] = new CornerRadius(r);
            Resources["Rz"] = new CornerRadius(stil == "win" ? 7 : 0);
            Resources["Rs"] = new CornerRadius(t ? 2 : 10.5); Resources["Rk"] = new CornerRadius(t ? 1 : 5.5);
            Resources["Fs"] = Kompakt ? 13.0 : 14.0; Resources["FsKlein"] = Kompakt ? 12.0 : 13.0;
            Resources["Kp"] = Kompakt ? new Thickness(9, 3, 9, 4) : new Thickness(14, 6, 14, 7);
            Resources["Np"] = Kompakt ? new Thickness(12, 3, 12, 4) : new Thickness(12, 7, 12, 7);
            Resources["Zp"] = Kompakt ? new Thickness(2, 5, 2, 5) : t ? new Thickness(14, 10, 14, 10) : new Thickness(16, 12, 16, 12);
            Resources["Zr"] = Kompakt ? new Thickness(0, 0, 0, 1) : new Thickness(1);
            Resources["Zm"] = Kompakt ? new Thickness(0) : t ? new Thickness(0, 0, 0, -1) : new Thickness(0, 0, 0, 4);
            Resources["Schrift"] = new FontFamily(t ? "Bahnschrift, Segoe UI" : "Segoe UI Variable Text, Segoe UI");
            Titelleiste(); Zeichne();
        }

        void Titelleiste()
        {
            var h = new WindowInteropHelper(this).Handle; int an = Dunkel ? 1 : 0;
            if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref an, 4);
        }

        static void Farbe(FrameworkElement e, DependencyProperty p, string schluessel) { e.SetResourceReference(p, schluessel); }

        // ---------- Bausteine ----------
        static TextBlock Text(string s, string farbe = "Text", bool fett = false, string groesse = "Fs")
        {
            var t = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, FontWeight = fett ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
            Farbe(t, TextBlock.ForegroundProperty, farbe); t.SetResourceReference(TextBlock.FontSizeProperty, groesse);
            return t;
        }

        Button Knopf(string s, Action a, string art = null)
        {
            var b = new Button { Content = s, Margin = new Thickness(8, 0, 0, 0) };
            if (art != null) b.Style = (Style)FindResource(art);
            b.Click += (o, e) => a();
            return b;
        }

        static Border Marke(string s, int risiko)
        {
            var t = Text(s, risiko == 2 ? "Rot" : "Gelb", true); t.FontSize = 12;
            var b = new Border { Child = t, Padding = new Thickness(7, 0, 7, 1), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            Farbe(b, Border.BackgroundProperty, risiko == 2 ? "RotZ" : "GelbZ"); b.SetResourceReference(Border.CornerRadiusProperty, "R");
            return b;
        }
        static string RisikoText(int r) { return r == 2 ? Sprache.T("Risky", "Riskant") : Sprache.T("Has side effects", "Mit Nebenwirkung"); }

        static Path Bild(string daten, double groesse)
        {
            var p = new Path { Data = Geometry.Parse(daten), Width = groesse, Height = groesse, Stretch = Stretch.Uniform, StrokeThickness = 1.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center };
            return p;
        }

        // ---------- Zeichnen ----------
        void Gehe(string s) { seite = s; suche = ""; Zeichne(); rolle.ScrollToTop(); }

        void Zeichne()
        {
            Language = XmlLanguage.GetLanguage(Sprache.Kultur.Name); // für Vorleseprogramme
            ZeichneNav(); ZeichneUnten();
            var stand = rolle.VerticalOffset;
            inhalt.Children.Clear();
            Seiten[seite]();
            rolle.ScrollToVerticalOffset(stand);
        }

        void ZeichneNav()
        {
            nav.Children.Clear();
            nav.Children.Add(Kopf());
            nav.Children.Add(NavKnopf("Übersicht"));
            foreach (var g in Gruppen)
            {
                var t = Text(g.Item1(), "Leise", true); t.FontSize = 12; t.Margin = new Thickness(12, 14, 0, 4);
                nav.Children.Add(t);
                foreach (var s in g.Item2) nav.Children.Add(NavKnopf(s));
            }
        }

        // Zeichen und Kürzel über dem Menü. Die Pfade sind dieselben wie in marke/wut.svg.
        UIElement Kopf()
        {
            var c = new Canvas { Width = 16, Height = 16 };
            foreach (var x in new[] { new[] { "M5 4H11M8 4V11", "Ak" }, new[] { "M3 3V10.5L4.5 12H6.5L8 10.5L9.5 12H11.5L13 10.5V3", "Text" } })
            {
                var p = new Path { Data = Geometry.Parse(x[0]), StrokeThickness = 2 };
                Farbe(p, Shape.StrokeProperty, x[1]); c.Children.Add(p);
            }
            var g = Kompakt ? 24.0 : 32.0; // Rand im Zeichen: 2 von 16 Teilen
            var t = Text("WUT", "Text", true); t.FontSize = Kompakt ? 17 : 21; t.Margin = new Thickness(7, 0, 0, 0);
            var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12 - g / 8, 0, 0, Kompakt ? 6 : 10), ToolTip = Projekt.Name };
            s.Children.Add(new Viewbox { Width = g, Height = g, Child = c }); s.Children.Add(t);
            return s;
        }

        Button NavKnopf(string s)
        {
            var hier = s == seite; var d = new DockPanel();
            var farbe = hier && stil == "technik" ? "Ak" : "Text";
            if (!Kompakt) { var i = Bild(Info[s].Icon, 17); i.Margin = new Thickness(0, 0, 11, 0); Farbe(i, Shape.StrokeProperty, farbe); d.Children.Add(i); }
            var n = auftrag.Count(p => Info[s].Kenn != null && p.K.StartsWith(Info[s].Kenn));
            if (n > 0) { var z = Text(n.ToString(), "Ak", true); DockPanel.SetDock(z, Dock.Right); d.Children.Add(z); }
            d.Children.Add(Text(Seite(s), farbe, hier));
            var b = new Button { Content = d, Style = (Style)FindResource("Nav"), HorizontalContentAlignment = HorizontalAlignment.Stretch };
            if (hier) navHier = b;
            if (hier) Farbe(b, BackgroundProperty, stil == "technik" ? "Zart" : "Fl2");
            AutomationProperties.SetName(b, Seite(s) + (n > 0 ? ", " + n + Sprache.T(" queued", " vorgemerkt") : ""));
            b.Click += (o, e) => Gehe(s);
            return b;
        }

        static string Zahl(int n) { return Sprache.Anzahl(n, "change", "changes", "Änderung", "Änderungen"); }

        void Melde(string s)
        {
            meldungText.Text = s; meldung.Visibility = Visibility.Visible; meldungUhr.Stop(); meldungUhr.Start();
        }

        // ---------- Auftrag ----------
        bool Vorgemerkt(string k) { return auftrag.Any(p => p.K == k); }
        void Merke(Posten p) { if (!Vorgemerkt(p.K)) auftrag.Add(p); ZeichneNav(); ZeichneUnten(); }
        void Entmerke(string k) { auftrag.RemoveAll(p => p.K == k); ZeichneNav(); ZeichneUnten(); }

        // ---------- Dialoge ----------
        void Decke(string titel, UIElement mitte, params UIElement[] knoepfe) { Decke(titel, mitte, null, knoepfe); }
        // „unten“ steht fest über den Knöpfen und scrollt nicht mit.
        void Decke(string titel, UIElement mitte, FrameworkElement unten, UIElement[] knoepfe)
        {
            MenueZu(); MerkeFokus();
            var s = new DockPanel();
            var t = Text(titel, "Text", true); t.FontSize = 19; t.Margin = new Thickness(0, 0, 0, 12);
            DockPanel.SetDock(t, Dock.Top); s.Children.Add(t);
            var k = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
            foreach (var x in knoepfe) k.Children.Add(x);
            DockPanel.SetDock(k, Dock.Bottom); s.Children.Add(k);
            if (unten != null) { DockPanel.SetDock(unten, Dock.Bottom); s.Children.Add(unten); }
            // Was nicht ganz hineinpasst, lässt sich mit Tab ansteuern und mit den Pfeiltasten rollen.
            var r = new ScrollViewer { Content = mitte, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, FocusVisualStyle = (Style)FindResource("Fokus") };
            KeyboardNavigation.SetTabIndex(r, 0); r.ScrollChanged += (o, e) => r.Focusable = r.ScrollableHeight > 0; s.Children.Add(r);
            var b = new Border { Child = s, Padding = new Thickness(24, 20, 24, 20), BorderThickness = new Thickness(1), MaxWidth = 680, Margin = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MinWidth = 460 };
            Farbe(b, Border.BackgroundProperty, "Fl"); Farbe(b, Border.BorderBrushProperty, "Rand"); b.SetResourceReference(Border.CornerRadiusProperty, "R");
            decke.Children.Clear(); decke.Children.Add(b); decke.Visibility = Visibility.Visible;
            KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.None);
            Dispatcher.BeginInvoke(new Action(() => decke.MoveFocus(new TraversalRequest(FocusNavigationDirection.Last))), DispatcherPriority.Input);
        }
        void Weg() { decke.Visibility = Visibility.Collapsed; decke.Children.Clear(); abbrechen = null; KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.Continue); FokusZurueck(); }

        Task<bool> Frage(string titel, UIElement mitte, string ja) { return Frage(titel, mitte, ja, Sprache.T("Cancel", "Abbrechen")); }
        Task<bool> Frage(string titel, UIElement mitte, string ja, string nein)
        {
            var t = new TaskCompletionSource<bool>();
            Action<bool> fertig = w => { Weg(); t.TrySetResult(w); };
            var l = new List<UIElement>();
            if (nein != null) l.Add(Knopf(nein, () => fertig(false)));
            if (ja != null) l.Add(Knopf(ja, () => fertig(true), "Haupt"));
            Decke(titel, mitte, l.ToArray());
            abbrechen = () => fertig(false);
            return t.Task;
        }

        static UIElement Kasten(string s)
        {
            var t = Text(s, "Text", false, "FsKlein"); t.FontFamily = new FontFamily("Cascadia Mono, Consolas");
            var b = new Border { Child = t, Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 5, 0, 5) };
            Farbe(b, Border.BackgroundProperty, "Fl2"); b.SetResourceReference(Border.CornerRadiusProperty, "R");
            return b;
        }

        async Task Anwenden()
        {
            if (auftrag.Count > 0 && decke.Visibility != Visibility.Visible) await Fuehre(auftrag.ToList(), true);
        }
        static UIElement Hinweis(string s) { var t = Text(s, "Leise", false, "FsKlein"); t.Margin = new Thickness(0, 8, 0, 0); return t; }

        // Die einzige Rückfrage vor jeder Änderung: 1 = mit Punkt, 0 = ohne, -1 = abbrechen. Der Haken ist jedes Mal neu gesetzt.
        Task<int> Bestaetige(List<Posten> l)
        {
            var t = new TaskCompletionSource<int>(); Action<int> fertig = w => { Weg(); t.TrySetResult(w); };
            var s = new StackPanel(); var werkzeug = l.All(p => p.K.StartsWith("w:"));
            foreach (var p in l)
            {
                var k = new StackPanel { Orientation = Orientation.Horizontal }; k.Children.Add(Text(p.Name(), "Text", true));
                if (p.Risiko > 0) k.Children.Add(Marke(RisikoText(p.Risiko), p.Risiko));
                s.Children.Add(k); s.Children.Add(Text((p.Text ?? p.Art)(), "Leise", false, "FsKlein"));
                var d = p.Details == null ? null : p.Details();
                s.Children.Add(string.IsNullOrEmpty(d) ? new Border { Height = 10 } : Kasten(d));
            }
            if (l.Any(p => p.K.StartsWith("p:") || p.K.StartsWith("v:"))) s.Children.Add(Hinweis(Sprache.T("By installing, you accept the license terms of the programs.", "Beim Installieren stimmst du den Lizenzbedingungen der Programme zu.")));
            var punkt = new CheckBox { IsChecked = true, Content = Text(Sprache.T("Create a restore point", "Wiederherstellungspunkt erstellen"), "Text", true), HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(punkt, Sprache.T("Create a restore point", "Wiederherstellungspunkt erstellen")); KeyboardNavigation.SetTabIndex(punkt, 1);
            var u = new StackPanel { Margin = new Thickness(0, 14, 0, 0) }; u.Children.Add(punkt);
            u.Children.Add(Hinweis(Sprache.T("It lets you return Windows to its current state. This usually takes less than a minute.", "Damit kannst du Windows auf den jetzigen Stand zurücksetzen. Das dauert meist unter einer Minute.")
                + (Wiederherstellung.SchutzAn ? "" : Sprache.T(" System protection is turned off. It is turned on for the restore point and stays on.", " Der Systemschutz ist ausgeschaltet. Für den Punkt wird er eingeschaltet und bleibt an."))
                + (l.Any(p => p.K.StartsWith("c:")) ? Sprache.T(" Even the restore point can't bring back deleted files.", " Gelöschte Dateien holt auch der Punkt nicht zurück.") : "")));
            Decke(werkzeug ? Sprache.T("This will be run", "Das wird ausgeführt") : Sprache.T("This will be changed", "Das wird geändert"), s, u, new UIElement[] { Knopf(Sprache.T("Cancel", "Abbrechen"), () => fertig(-1)), Knopf(werkzeug ? l[0].Art() : Sprache.T("Apply now", "Jetzt anwenden"), () => fertig(punkt.IsChecked == true ? 1 : 0), "Haupt") });
            abbrechen = () => fertig(-1);
            return t.Task;
        }

        // Zeigt einen Vorgang mit laufendem Balken. Liefert false und eine Meldung, wenn er scheitert.
        async Task<bool> Warte(string titel, string text, Action<Action<string>> tu)
        {
            if (beschaeftigt) return false;
            beschaeftigt = true; string fehler = null;
            try
            {
                var t = Text(text); AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite);
                var s = new StackPanel { Width = 480 }; s.Children.Add(new ProgressBar { IsIndeterminate = true, Margin = new Thickness(0, 4, 0, 12) }); s.Children.Add(t);
                Decke(titel, s);
                await Task.Run(() => tu(z => Dispatcher.BeginInvoke(new Action(() => t.Text = z))));
            }
            catch (Exception x) { Protokoll.Schreib(titel + ": " + x); fehler = x.Message; }
            finally { beschaeftigt = false; Weg(); Zeichne(); } // Was inzwischen geladen wurde, zeigt die Seite erst jetzt.
            if (fehler != null) await Frage(Sprache.T("That didn't work", "Das hat nicht geklappt"), Kasten(fehler), Sprache.T("Close", "Schließen"), null);
            return fehler == null;
        }

        // Tests setzen hier etwas anderes ein, damit sie nie einen echten Punkt anlegen.
        internal Action<string> machePunkt = name => { if (!Wiederherstellung.SchutzAn) Wiederherstellung.SchutzEinschalten(); Wiederherstellung.Erstelle(name); };

        internal async Task Fuehre(List<Posten> l, bool fragen)
        {
            if (beschaeftigt) return;
            var mitPunkt = false;
            if (fragen) { var w = await Bestaetige(l); if (w < 0 || beschaeftigt) return; mitPunkt = w == 1; }
            beschaeftigt = true;
            var fehler = new List<string>(); int fertig = 0; bool halt = false; var geschafft = new List<Posten>();
            try
            {
                var balken = new ProgressBar { Maximum = l.Count, Margin = new Thickness(0, 4, 0, 12) };
                var schritt = Text("", "Text"); var ausgabe = Text(" ", "Leise", false, "FsKlein"); ausgabe.TextWrapping = TextWrapping.NoWrap; ausgabe.TextTrimming = TextTrimming.CharacterEllipsis;
                AutomationProperties.SetLiveSetting(schritt, AutomationLiveSetting.Polite);
                var mitte = new StackPanel { Width = 560 }; mitte.Children.Add(balken); mitte.Children.Add(schritt); mitte.Children.Add(ausgabe);
                Button stopp = null; stopp = Knopf(Sprache.T("Stop after this step", "Nach diesem Schritt anhalten"), () => { halt = true; stopp.IsEnabled = false; });
                stopp.Visibility = l.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
                Action<string> zeile = z => Dispatcher.BeginInvoke(new Action(() => ausgabe.Text = z));
                if (mitPunkt)
                {
                    schritt.Text = Sprache.T("Creating a restore point …", "Wiederherstellungspunkt wird erstellt …"); balken.IsIndeterminate = true;
                    Decke(Sprache.T("Applying changes", "Wird angewendet"), mitte);
                    string grund = null;
                    try { await Task.Run(() => machePunkt(Projekt.Name + Sprache.T(": before ", ": vor ") + (l.Count == 1 ? l[0].Name() : Zahl(l.Count)))); }
                    catch (Exception x) { grund = x.Message; Protokoll.Schreib(Sprache.T("Restore point: ", "Wiederherstellungspunkt: ") + grund); }
                    balken.IsIndeterminate = false;
                    if (grund != null && !await Frage(Sprache.T("No restore point", "Kein Wiederherstellungspunkt"), Text(Sprache.T("Windows could not create a restore point:\n", "Windows konnte keinen Wiederherstellungspunkt erstellen:\n") + grund + Sprache.T("\n\nYou can still undo tweaks from the history.", "\n\nTweaks lassen sich trotzdem über den Verlauf rückgängig machen.")), Sprache.T("Continue anyway", "Trotzdem fortfahren"))) return;
                    var eltern = mitte.Parent as ScrollViewer; if (eltern != null) eltern.Content = null;
                }
                Decke(Sprache.T("Applying changes", "Wird angewendet"), mitte, stopp);
                foreach (var p in l)
                {
                    if (halt) break;
                    var q = p; schritt.Text = Sprache.T("Step ", "Schritt ") + (fertig + 1) + Sprache.T(" of ", " von ") + l.Count + ": " + q.Name(); ausgabe.Text = " ";
                    try
                    {
                        await Task.Run(() => { q.Tun(zeile); if (q.VerlaufArt != null) Speicher.Vermerke(q.Name(), q.VerlaufArt(), q.VerlaufSchluessel); });
                        geschafft.Add(q); auftrag.RemoveAll(x => x.K == q.K);
                        Protokoll.Schreib(Sprache.T("Done: ", "Fertig: ") + q.Name() + ", " + q.Art());
                    }
                    catch (Exception x) { Protokoll.Schreib(Sprache.T("Error: ", "Fehler: ") + q.Name() + ": " + x); fehler.Add(q.Name() + "\n" + x.Message); }
                    fertig++; balken.Value = fertig;
                }
            }
            finally { beschaeftigt = false; Weg(); LadeAlles(); }

            var e = new StackPanel();
            e.Children.Add(Text(l.Count == 1 && fehler.Count == 0 ? l[0].Name() + Sprache.T(": done.", ": erledigt.") : Sprache.T("Applied " + geschafft.Count + " of " + Zahl(l.Count) + ".", geschafft.Count + " von " + Zahl(l.Count) + " angewendet.")));
            foreach (var x in fehler) e.Children.Add(Kasten(x));
            if (fehler.Count > 0) e.Children.Add(Hinweis(Sprache.T("What didn't work stays queued. See the log for more details.", "Was nicht geklappt hat, bleibt vorgemerkt. Mehr Details stehen im Protokoll.")));
            if (geschafft.Any(p => p.Neustart == "pc")) e.Children.Add(Hinweis(Sprache.T("Some changes only take effect after you restart your PC.", "Einiges gilt erst nach einem Neustart des PCs.")));
            var explorer = geschafft.Any(p => p.Neustart == "explorer");
            if (explorer) e.Children.Add(Hinweis(Sprache.T("You will only see some tweaks after File Explorer restarts. Open folder windows will close.", "Einige Tweaks siehst du erst, wenn der Explorer neu gestartet ist. Offene Ordnerfenster schließen sich dabei.")));
            var titel = fehler.Count > 0 ? Sprache.T("Not everything worked", "Nicht alles hat geklappt") : fertig < l.Count ? Sprache.T("Stopped", "Angehalten") : Sprache.T("Done", "Fertig");
            if (await Frage(titel, e, explorer ? Sprache.T("Restart File Explorer", "Explorer neu starten") : Sprache.T("Close", "Schließen"), explorer ? Sprache.T("Close", "Schließen") : null) && explorer) await Task.Run(() => Ausfuehrer.ExplorerNeu());
        }
    }
}
