// Fenster: Gerüst, Stil, Auftrag und Dialoge. Die einzelnen Seiten stehen in Seiten.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    // Eine vorgemerkte Änderung.
    public class Posten
    {
        public string K, Neustart, VerlaufSchluessel;
        public Func<string> Name, Art, VerlaufArt; // folgen der Sprache, auch wenn schon vorgemerkt
        // Was beim Anwenden passiert: „Was“ in ganzen, einfachen Sätzen, „Details“ das Technische dazu. Popup und Nachfrage zeigen beides über Fenster.Erklaerung.
        public Func<string> Was, Details;
        public int Risiko;
        public bool Weg { get { return Loescht || K.StartsWith("a:") || K.StartsWith("d:"); } } // entfernt eine App, ein Programm oder einen Autostart-Eintrag
        public bool Loescht; // löscht einen Autostart-Eintrag
        public AutostartEintrag Start; // so sah der Eintrag beim Vormerken aus
        public bool Ausfuhr; // gehört in eine exportierte Auswahl
        public Func<string> Seite; // offizielle Webseite des Programms, falls WUT es nicht laden kann
        public Action<Action<string>> Tun;
    }

    public partial class Fenster : Window
    {
        internal static string Einstellungen = @"HKCU\Software\" + Projekt.Name;
        // Hoch: Fläche von Popup, Menü, Dialog und Hinweis. Kn…: Knöpfe. Hover: Zeile unter der Maus.
        static readonly string[] Farben = { "Bg", "Fl", "Fl2", "Rand", "Text", "Leise", "Gelb", "GelbZ", "Rot", "RotZ", "Hoch", "Kn", "KnRand", "KnHover", "KnDruck", "Hover" };
        static readonly Dictionary<string, string> Paletten = new Dictionary<string, string>
        {
            { "technik-dark", "#0d0f12 #161a20 #242a33 #2a313a #edf0f3 #9da8b4 #ffd35c #382e13 #ff8d86 #411f20 #1a1f26 #232932 #2f3742 #2d3540 #1d222a #1e242c" },
            { "win-light", "#f3f3f3 #fdfdfd #eaeaea #dedede #1b1b1b #5d5d5d #835400 #fff1ce #b3261e #fde7e5 #ffffff #fdfdfd #d3d3d3 #f4f4f4 #eaeaea #f7f7f7" },
            { "win-dark", "#202020 #2b2b2b #363636 #3d3d3d #ffffff #c2c2c2 #fcd975 #433519 #ffa79f #4a2523 #2c2c2c #363636 #454545 #404040 #303030 #323232" },
            { "kompakt-light", "#ffffff #ffffff #efefef #dcdcdc #111111 #5c5c5c #835400 #fff1ce #b3261e #fde7e5 #ffffff #f7f7f7 #dcdcdc #eeeeee #e4e4e4 #f5f5f5" },
            { "kompakt-dark", "#181818 #181818 #2a2a2a #363636 #eeeeee #adadad #fcd975 #433519 #ffa79f #4a2523 #202020 #242424 #3a3a3a #2e2e2e #1e1e1e #212121" },
            // Hoher Kontrast, für alle Stile: Text mindestens 7:1, Rahmen und Symbole mindestens 3:1. Gemessen wird das in den Tests.
            { "kontrast-dark", "#000000 #000000 #1c1c1c #9a9a9a #ffffff #e6e6e6 #ffe27a #2b2200 #ffb8b2 #330d0b #000000 #0d0d0d #c8c8c8 #2a2a2a #333333 #1a1a1a" },
            { "kontrast-light", "#ffffff #ffffff #efefef #6b6b6b #000000 #2e2e2e #4f3200 #fff3d1 #7d0f0a #ffeceb #ffffff #ffffff #4a4a4a #ececec #dedede #f2f2f2" }
        };
        // Dieselben Akzentfarben, heller auf dunklem und dunkler auf hellem Grund.
        static readonly Dictionary<string, string[]> KontrastAkzente = new Dictionary<string, string[]>
        {
            { "Türkis", new[] { "#5eead4", "#00463f" } }, { "Blau", new[] { "#a3d0ff", "#003a75" } }, { "Grün", new[] { "#8cf0a4", "#0b4520" } }, { "Violett", new[] { "#d9caff", "#43248a" } }, { "Rot", new[] { "#ffbcc3", "#74101f" } }
        };
        public static readonly Dictionary<string, Func<string>> Stile = new Dictionary<string, Func<string>> { { "technik", () => Sprache.T("Dark and technical", "Dunkel und technisch") }, { "win", () => Sprache.T("Windows 11", "Windows 11") }, { "kompakt", () => Sprache.T("Compact", "Kompakt") } };
        // Gespeicherter Schlüssel: Farbe auf dunklem Grund, Farbe auf hellem Grund, Name englisch und deutsch
        public static readonly Dictionary<string, string[]> Akzente = new Dictionary<string, string[]>
        {
            { "Türkis", new[] { "#2dd4bf", "#0b736e", "Teal", "Türkis" } }, { "Blau", new[] { "#5aa9ff", "#005fb8", "Blue", "Blau" } }, { "Grün", new[] { "#5fd47a", "#1b703a", "Green", "Grün" } },
            { "Violett", new[] { "#b79cff", "#6b46c1", "Violet", "Violett" } }, { "Rot", new[] { "#ff7381", "#b4233a", "Red", "Rot" } }
        };

        string stil, hell, akzent, seite = "Übersicht", suche = "";
        bool Dunkel { get { var s = Zugang.Systemfarben(); return s != null ? Zugang.Helligkeit(s[0]) < .18 : stil == "technik" || hell == "dark"; } }
        bool Kompakt { get { return stil == "kompakt"; } }
        double Luft { get { return Abstand(stil); } } // Abstand zwischen zwei Boxen

        readonly Grid alles = new Grid(); // der ganze Inhalt, hier wirkt die eingestellte Größe
        readonly Bereich links = new Bereich(AutomationControlType.Group) { Width = Spalte };
        readonly StackPanel nav = new StackPanel { Margin = new Thickness(8, 10, 8, 12) };
        readonly StackPanel inhalt = new StackPanel { MaxWidth = 1120, HorizontalAlignment = HorizontalAlignment.Stretch };
        readonly ScrollViewer rolle = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
        readonly DockPanel flaeche = new DockPanel();
        readonly Grid decke = new Grid { Visibility = Visibility.Collapsed };
        readonly Grid meldung = new Grid { Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(Spalte + 16, 0, 16, 24), MaxWidth = 700 };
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
            LiesZugang(); PasseFenster(true);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;
            Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Json.Ressource("Stil.xaml")));

            BaueUnten();
            // Mit Tab kommt zuerst das Menü, dann die Version darunter.
            links.RowDefinitions.Add(new RowDefinition()); links.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); DockPanel.SetDock(links, Dock.Left);
            links.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }); Grid.SetRow(fuss, 1); links.Children.Add(fuss);
            var rahmen = new Border { Padding = new Thickness(26, 18, 26, 36), Child = inhalt };
            rolle.Content = rahmen;
            // Das Popup schwebt über der Seite. Sie bekommt unten so viel Platz dazu, dass sich alles darunter hervorrollen lässt.
            var rechts = new Grid(); rechts.Children.Add(rolle); rechts.Children.Add(schwebe);
            rechts.SizeChanged += (o, e) => { popupRolle.MaxHeight = e.NewSize.Height * .45; platzRechts = e.NewSize.Width; Platziere(); };
            // Auch Seiten ohne Knöpfe lassen sich mit den Pfeiltasten rollen.
            rolle.FocusVisualStyle = (Style)FindResource("FokusInnen"); rolle.ScrollChanged += (o, e) => rolle.Focusable = rolle.ScrollableHeight > 0;
            Action platz = () => { rahmen.Padding = new Thickness(Eng ? 14 : 26, 18, Eng ? 14 : 26, 36 + (schwebe.IsVisible ? schwebe.ActualHeight : 0)); Platziere(); };
            schwebe.SizeChanged += (o, e) => platz(); schwebe.IsVisibleChanged += (o, e) => platz();
            flaeche.Children.Add(links); flaeche.Children.Add(rechts);
            meldung.Children.Add(Schatten()); meldung.Children.Add(Schwebend(meldungText, new Thickness(16, 10, 16, 10), "AkRand"));
            AutomationProperties.SetLiveSetting(meldungText, AutomationLiveSetting.Polite);
            meldungUhr.Tick += (o, e) => { meldungUhr.Stop(); meldung.Visibility = Visibility.Collapsed; };
            decke.Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0));
            // Auch Pfeiltasten und Strg + Tab führen nicht aus dem Dialog.
            KeyboardNavigation.SetTabNavigation(decke, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetDirectionalNavigation(decke, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetControlTabNavigation(decke, KeyboardNavigationMode.Cycle);
            alles.SizeChanged += (o, e) => { platz(); PasseDialog(); };
            alles.Children.Add(flaeche); alles.Children.Add(menue); alles.Children.Add(decke); alles.Children.Add(meldung);
            Content = alles; Vergroessere();
            Farbe(this, BackgroundProperty, "Bg"); Farbe(this, ForegroundProperty, "Text");
            SetResourceReference(FontFamilyProperty, "Schrift"); SetResourceReference(FontSizeProperty, "Fs");
            Farbe(meldungText, TextBlock.ForegroundProperty, "Text");

            trefferUhr = new DispatcherTimer(TimeSpan.FromMilliseconds(700), DispatcherPriority.Background, (o, e) => SagTreffer(), Dispatcher); trefferUhr.Stop();
            stil = Gemerkt("Stil", "technik", Stile.Keys); akzent = Gemerkt("Akzent", "Türkis", Akzente.Keys);
            var l = Registrierung.Lies(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme");
            hell = Gemerkt("Helligkeit", l is int && (int)l == 1 ? "light" : "dark", new[] { "light", "dark" });
            SourceInitialized += (o, e) => Titelleiste();
            Closing += (o, e) => { if (beschaeftigt) { e.Cancel = true; Melde(Sprache.T("Please wait until the current change is finished.", "Bitte warte, bis die laufende Änderung fertig ist.")); } else if (isoHalt != null) { e.Cancel = true; var y = IsoSchliessen(); } };
            PreviewKeyDown += (o, e) =>
            {
                var r = Zugang.Richtung(e.Key, Zugang.Tasten()); if (r != null) { Schritt(r.Value); e.Handled = true; return; }
                e.Handled = (e.Key == Key.F6 && (Zugang.Tasten() & ~ModifierKeys.Shift) == 0 && NaechsterBereich(Zugang.Tasten() == ModifierKeys.Shift)) || Taste(e.Key, e.IsRepeat);
            };
            PreviewMouseWheel += (o, e) => Rad(e);
            Zugang.Horche(this, SystemGeaendert, () => PasseFenster(false));
            Loaded += (o, e) => { PasseFenster(false, true); LadeAlles(); };
            StilAnwenden();
        }

        static string Gemerkt(string name, string sonst, IEnumerable<string> erlaubt)
        {
            var v = Merker.Lies(Einstellungen, name);
            return v != null && erlaubt.Contains(v) ? v : sonst;
        }

        public void Stelle(string neuerStil, string neuerAkzent, string neueHelligkeit, bool merken)
        {
            stil = neuerStil ?? stil; akzent = neuerAkzent ?? akzent; hell = neueHelligkeit ?? hell;
            if (merken)
            {
                Merker.Schreib(Einstellungen, "Stil", stil);
                Merker.Schreib(Einstellungen, "Akzent", akzent);
                Merker.Schreib(Einstellungen, "Helligkeit", hell);
            }
            StilAnwenden();
        }

        // Wechselt die Sprache im laufenden Fenster. Seite, Auswahl und Auftrag bleiben.
        public void Sprich(bool deutsch, bool merken)
        {
            if (beschaeftigt) return;
            Sprache.Deutsch = deutsch; if (merken) Sprache.Merke();
            Ordne(); symbole.Children.RemoveAt(0); symbole.Children.Insert(0, Verweise()); meldungUhr.Stop(); meldung.Visibility = Visibility.Collapsed;
            Zeichne();
        }

        static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        static Color Misch(Color a, Color b, double t) { return Color.FromRgb((byte)(a.R * t + b.R * (1 - t)), (byte)(a.G * t + b.G * (1 - t)), (byte)(a.B * t + b.B * (1 - t))); }

        void StilAnwenden()
        {
            // Kurzinfo und Kontextmenü blendet Windows ein, außer hier steht etwas anderes.
            foreach (var k in new[] { SystemParameters.ToolTipPopupAnimationKey, SystemParameters.MenuPopupAnimationKey }) if (Zugang.Ruhig) Resources[k] = System.Windows.Controls.Primitives.PopupAnimation.None; else Resources.Remove(k);
            systemfarben = Systemstand(); Faerbe(Resources, stil, stil == "technik" || hell == "dark", akzent, kontrast, fokusStark); Titelleiste(); Zeichne();
        }
        static double Abstand(string stil) { return stil == "kompakt" ? 3 : stil == "technik" ? 6 : 4; }

        // Farben und Maße für Stil.xaml. Auch das Setup sieht so aus.
        internal static void Faerbe(ResourceDictionary r, string stil, bool dunkel, string akzent, bool kontrast = false, bool fokusStark = false)
        {
            // Ist in Windows ein Kontrastdesign an, gelten dessen Farben, immer als Paar: Text auf Grund und Text auf Auswahl.
            var s = Zugang.Systemfarben(); if (s != null) { kontrast = true; dunkel = Zugang.Helligkeit(s[0]) < .18; }
            var kompakt = stil == "kompakt";
            Action<string, Color> f = (k, c) => { var b = new SolidColorBrush(c); b.Freeze(); r[k] = b; };
            var p = Paletten[(kontrast ? "kontrast" : stil) + (dunkel ? "-dark" : "-light")].Split(' ').Select(C).ToArray();
            if (s != null) p = Farben.Select(k => new[] { "Rand", "Text", "Leise", "Gelb", "Rot", "KnRand" }.Contains(k) ? s[1] : s[0]).ToArray();
            for (int i = 0; i < Farben.Length; i++) f(Farben[i], p[i]);
            var ak = kompakt ? p[4] : C(kontrast ? KontrastAkzente[akzent][dunkel ? 0 : 1] : Akzente[akzent][dunkel ? 0 : 1]); var aufAk = kontrast ? p[0] : dunkel ? C("#0a1214") : Colors.White;
            // Hebt sich die Auswahlfarbe zu wenig vom Grund ab, gilt die Schriftfarbe.
            if (s != null) { var gut = Zugang.Kontrast(s[2], s[0]) >= 4.5 && Zugang.Kontrast(s[2], s[3]) >= 4.5; ak = gut ? s[2] : s[1]; aufAk = gut ? s[3] : s[0]; }
            // GitHub erlaubt sein Zeichen nur in reinem Schwarz oder Weiß, die beiden daneben passen sich an.
            f("Zeichen", dunkel ? Colors.White : Colors.Black);
            f("Ak", ak); f("AufAk", aufAk); f("AufRot", kontrast ? p[0] : aufAk); f("Zart", Misch(ak, p[1], s != null ? 0 : stil == "technik" ? .16 : .11));
            f("AkHover", Misch(ak, dunkel == kompakt ? Colors.Black : Colors.White, dunkel ? .84 : .82)); f("AkRand", kontrast ? ak : Misch(ak, p[10], .55));
            f("RotZart", Misch(p[8], p[1], s != null ? 0 : .15)); f("RotRand", kontrast ? p[8] : Misch(p[8], p[10], .5)); f("RotHover", Misch(p[8], dunkel == kompakt ? Colors.Black : Colors.White, dunkel ? .84 : .82)); f("RandHover", kontrast ? ak : Misch(p[5], p[3], .3)); f("KnRandHover", kontrast ? ak : p[12]);
            if (s != null) { f("AkHover", ak); f("RotHover", p[8]); }
            // Mit hohem Kontrast bleibt auch Gesperrtes lesbar. Deutlicher Fokus: doppelt so dick und in der Schriftfarbe.
            r["Matt"] = kontrast ? .75 : .45; r["Leiste"] = kontrast ? 1.0 : .4; f("Spur", kontrast ? p[4] : Colors.Transparent);
            f("Fk", fokusStark ? p[4] : ak); r["FkD"] = fokusStark ? 4.0 : 2.0; r["FkT"] = new Thickness(fokusStark ? 4 : 2); r["FkM"] = new Thickness(fokusStark ? -7 : -4);
            // Jede Zeile ist eine Box mit feinem Rahmen. „technik“: Boxen liegen zusammen auf einer runden Fläche. „win“: große, helle Karten. „kompakt“: flache Boxen, dicht beieinander.
            var t = stil == "technik"; var win = stil == "win";
            f("ZeFl", t && !kontrast ? C("#191e25") : p[1]); f("KaRand", t && !kontrast ? Colors.Transparent : p[3]);
            f("NavHier", t && s == null ? Misch(ak, p[1], .16) : p[2]); f("NavHover", win ? p[2] : p[15]); f("NavStrich", win || kontrast ? ak : Colors.Transparent); f("NavStrichWeg", win || kontrast ? p[8] : Colors.Transparent);
            // Die drei Stufen für runde Ecken: klein, mittel, groß.
            double r1 = t ? 5 : 4, r2 = t ? 8 : kompakt ? 5 : 7, r3 = t ? 13 : kompakt ? 8 : 10;
            r["R1"] = new CornerRadius(r1); r["R2"] = new CornerRadius(r2); r["R3"] = new CornerRadius(r3);
            r["Rz"] = new CornerRadius(win ? r3 : r2);
            r["Rf"] = r2 + 4; r["D2"] = r2; r["D3"] = r3; r["Dz"] = (win ? r3 : r2) - 2;
            r["Fs"] = kompakt ? 13.0 : 14.0; r["FsKlein"] = kompakt ? 12.0 : 13.0;
            r["FsPopup"] = kompakt ? 14.0 : 15.0; r["FsFein"] = kompakt ? 11.0 : 12.0; // Anzahl und Knopf im Popup, Technisches in den Details
            r["Pp"] = kompakt ? new Thickness(15, 10, 14, 10) : new Thickness(20, 15, 18, 15); r["Pk"] = kompakt ? new Thickness(5, 1, 8, 2) : new Thickness(7, 3, 11, 4);
            r["Kp"] = kompakt ? new Thickness(9, 3, 9, 4) : new Thickness(14, 6, 14, 7);
            r["KpH"] = kompakt ? new Thickness(10, 4, 10, 5) : new Thickness(15, 7, 15, 8);
            r["Np"] = kompakt ? new Thickness(12, 3, 12, 4) : new Thickness(12, 7, 12, 7);
            r["Zp"] = kompakt ? new Thickness(8, 3, 8, 3) : t ? new Thickness(12, 10, 12, 10) : new Thickness(16, 12, 16, 12);
            r["Zm"] = new Thickness(0, 0, 0, Abstand(stil));
            r["Schrift"] = new FontFamily(t ? "Bahnschrift, Segoe UI" : "Segoe UI Variable Text, Segoe UI");
        }

        void Titelleiste()
        {
            var h = new WindowInteropHelper(this).Handle; int an = Dunkel ? 1 : 0;
            if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref an, 4);
        }

        internal static void Farbe(FrameworkElement e, DependencyProperty p, string schluessel) { e.SetResourceReference(p, schluessel); }

        // ---------- Bausteine ----------
        internal static TextBlock Text(string s, string farbe = "Text", bool fett = false, string groesse = "Fs")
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
            Farbe(b, Border.BackgroundProperty, risiko == 2 ? "RotZ" : "GelbZ"); b.SetResourceReference(Border.CornerRadiusProperty, "R1");
            return b;
        }
        internal static string RisikoText(int r) { return r == 2 ? Sprache.T("Risky", "Riskant") : Sprache.T("Has side effects", "Mit Nebenwirkung"); }

        // Was über der Seite schwebt: Popup, Versionsmenü, Dialog und Hinweis. Der Schatten liegt auf einer eigenen Fläche dahinter, sonst würde die Schrift unscharf.
        static Border Schwebend(UIElement x, Thickness innen, string rand)
        {
            var b = new Border { Child = x, Padding = innen, BorderThickness = new Thickness(1) };
            Farbe(b, Border.BackgroundProperty, "Hoch"); Farbe(b, Border.BorderBrushProperty, rand); b.SetResourceReference(Border.CornerRadiusProperty, "R3");
            return b;
        }
        static Border Schatten()
        {
            var b = new Border { Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 24, ShadowDepth = 4, Direction = 270, Opacity = .35 } };
            Farbe(b, Border.BackgroundProperty, "Hoch"); b.SetResourceReference(Border.CornerRadiusProperty, "R3"); return b;
        }

        // Kurzes Einblenden. Wer Animationen in Windows oder in WUT ausgeschaltet hat, bekommt keine. Tests setzen hier etwas anderes ein.
        internal static bool BewegungVorgabe() { return !Zugang.Ruhig && SystemParameters.ClientAreaAnimation; }
        internal static Func<bool> Bewegung = BewegungVorgabe;
        internal static void Blende(UIElement e) { if (Bewegung()) e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)) { FillBehavior = FillBehavior.Stop }); }
        // Balken ohne bekanntes Ende: ruhiges Auf und Ab, ohne Animationen ein halb heller Balken.
        internal static void Endlos(ProgressBar b, bool an)
        {
            b.IsIndeterminate = an; b.BeginAnimation(OpacityProperty, null); b.Opacity = an ? .5 : 1;
            if (an && Bewegung()) b.BeginAnimation(OpacityProperty, new DoubleAnimation(1, .35, TimeSpan.FromMilliseconds(900)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }

        // Dreht ein Zeichen, solange etwas läuft. Ohne Animationen steht es still.
        internal static void Drehe(UIElement e, bool an)
        {
            var d = e.RenderTransform as RotateTransform; if (an == (d != null)) return;
            e.RenderTransform = an ? d = new RotateTransform() : null; e.RenderTransformOrigin = new Point(.5, .5);
            if (an && Bewegung()) d.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever });
        }

        static Path Bild(string daten, double groesse)
        {
            var p = new Path { Data = Geometry.Parse(daten), Width = groesse, Height = groesse, Stretch = Stretch.Uniform, StrokeThickness = 1.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, VerticalAlignment = VerticalAlignment.Center };
            return p;
        }

        // ---------- Zeichnen ----------
        void Gehe(string s) { seite = s; suche = ""; wartetAuf = null; Zeichne(); rolle.ScrollToTop(); navHier.BringIntoView(); } // auch im niedrigen Fenster zeigt das Menü, wo man ist

        void Zeichne()
        {
            Language = XmlLanguage.GetLanguage(Sprache.Kultur.Name); // für Vorleseprogramme
            ZeichneNav(); ZeichneUnten();
            var stand = rolle.VerticalOffset; var alt = FokusIn(inhalt); AutomationProperties.SetName(rolle, Seite(seite));
            inhalt.Children.Clear();
            Seiten[seite]();
            // Der Fokus bleibt auf demselben Knopf. Gibt es ihn nicht mehr, geht er ins Menü statt ins Leere.
            if (alt != null) { inhalt.UpdateLayout(); (Finde(inhalt, alt) ?? navHier).Focus(); }
            rolle.ScrollToVerticalOffset(stand);
        }

        void ZeichneNav()
        {
            var alt = FokusIn(nav); AutomationProperties.SetName(links, Sprache.T("Menu", "Menü"));
            nav.Children.Clear();
            nav.Children.Add(Kopf());
            nav.Children.Add(NavKnopf("Übersicht"));
            foreach (var g in Gruppen)
            {
                var t = Text(g.Item1(), "Leise", true); t.FontSize = 12; t.Margin = new Thickness(12, 14, 0, 4); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2);
                nav.Children.Add(t);
                foreach (var s in g.Item2) nav.Children.Add(NavKnopf(s));
            }
            if (alt != null) (Finde(nav, alt) ?? navHier).Focus();
        }

        // Zeichen und Kürzel über dem Menü. Die Pfade sind dieselben wie in marke/wut.svg.
        UIElement Kopf()
        {
            var g = Kompakt ? 24.0 : 32.0; // Rand im Zeichen: 2 von 16 Teilen
            var t = Text("WUT", "Text", true); t.FontSize = Kompakt ? 17 : 21; t.Margin = new Thickness(7, 0, 0, 0);
            var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12 - g / 8, 0, 0, Kompakt ? 6 : 10), ToolTip = Projekt.Name };
            s.Children.Add(Zeichen(g)); s.Children.Add(t);
            return s;
        }
        internal static UIElement Zeichen(double groesse)
        {
            var c = new Canvas { Width = 16, Height = 16 };
            foreach (var x in new[] { new[] { "M5 4H11M8 4V11", "Ak" }, new[] { "M3 3V10.5L4.5 12H6.5L8 10.5L9.5 12H11.5L13 10.5V3", "Text" } })
            {
                var p = new Path { Data = Geometry.Parse(x[0]), StrokeThickness = 2 };
                Farbe(p, Shape.StrokeProperty, x[1]); c.Children.Add(p);
            }
            return new Viewbox { Width = groesse, Height = groesse, Child = c };
        }

        Button NavKnopf(string s)
        {
            var hier = s == seite; var d = new DockPanel(); var weg = Entfernt(s);
            var farbe = !hier || stil != "technik" ? "Text" : weg ? "Rot" : "Ak";
            if (!Kompakt) { var i = Bild(Info[s].Icon, 17); i.Margin = new Thickness(0, 0, 11, 0); Farbe(i, Shape.StrokeProperty, farbe); d.Children.Add(i); }
            var n = auftrag.Count(p => Info[s].Kenn != null && p.K.StartsWith(Info[s].Kenn));
            if (n > 0) { var nurWeg = auftrag.Where(p => p.K.StartsWith(Info[s].Kenn)).All(p => p.Weg); var z = Text((nurWeg ? "−" : "") + n, nurWeg ? "Rot" : "Ak", true); /* nicht nur an der Farbe erkennbar */ DockPanel.SetDock(z, Dock.Right); d.Children.Add(z); }
            d.Children.Add(Text(Seite(s), farbe, hier));
            var b = new Seitenknopf { Content = d, Style = (Style)FindResource("Nav"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Offen = hier, Uid = s };
            if (hier) navHier = b;
            if (hier) b.Tag = weg ? "hierweg" : "hier";
            AutomationProperties.SetName(b, Seite(s) + (n > 0 ? ", " + n + Sprache.T(" queued", " vorgemerkt") : ""));
            b.Click += (o, e) => Gehe(s);
            return b;
        }

        // Auf diesen Seiten steht ein Haken für Entfernen.
        static bool Entfernt(string s) { return s == "Deinstallieren" || s == "Windows-Apps"; }

        static string Zahl(int n) { return Sprache.Anzahl(n, "change", "changes", "Änderung", "Änderungen"); }

        void Melde(string s)
        {
            if (meldung.Visibility != Visibility.Visible) Blende(meldung);
            meldungText.Text = s; meldung.Visibility = Visibility.Visible; meldungUhr.Stop(); meldungUhr.Start(); Zugang.Melde(meldungText);
        }

        // ---------- Auftrag ----------
        bool Vorgemerkt(string k) { return auftrag.Any(p => p.K == k); }
        internal void Merke(Posten p) { if (!Vorgemerkt(p.K)) auftrag.Add(p); ZeichneNav(); ZeichneUnten(); }
        internal void Entmerke(string k) { auftrag.RemoveAll(p => p.K == k); ZeichneNav(); ZeichneUnten(); }

        // ---------- Dialoge ----------
        void Decke(string titel, UIElement mitte, params UIElement[] knoepfe) { Decke(titel, mitte, null, knoepfe); }
        // „unten“ steht fest über den Knöpfen und scrollt nicht mit.
        void Decke(string titel, UIElement mitte, FrameworkElement unten, UIElement[] knoepfe)
        {
            MenueZu(); MerkeFokus();
            var s = new DockPanel();
            var t = Text(titel, "Text", true); t.FontSize = 19; t.Margin = new Thickness(0, 0, 0, 12); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1);
            DockPanel.SetDock(t, Dock.Top); s.Children.Add(t);
            var k = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) }; // Passen nicht alle Knöpfe nebeneinander, brechen sie um.
            foreach (var x in knoepfe) k.Children.Add(x);
            DockPanel.SetDock(k, Dock.Bottom); s.Children.Add(k);
            if (unten != null) { DockPanel.SetDock(unten, Dock.Bottom); s.Children.Add(unten); }
            // Was nicht ganz hineinpasst, lässt sich mit Tab ansteuern und mit den Pfeiltasten rollen.
            var r = new ScrollViewer { Content = mitte, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, FocusVisualStyle = (Style)FindResource("Fokus") };
            KeyboardNavigation.SetTabIndex(r, 0); KeyboardNavigation.SetTabNavigation(r, KeyboardNavigationMode.Local); AutomationProperties.SetName(r, titel); r.ScrollChanged += (o, e) => r.Focusable = r.ScrollableHeight > 0; s.Children.Add(r);
            var b = new Bereich(AutomationControlType.Window) { MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FocusVisualStyle = null }; AutomationProperties.SetName(b, titel); AutomationProperties.SetIsDialog(b, true);
            var m = mitte as FrameworkElement; dialogBreite = m != null && m.Tag is double ? (double)m.Tag + 50 : 460; dialog = b;
            b.Children.Add(Schatten()); b.Children.Add(Schwebend(s, new Thickness(24, 20, 24, 20), "KnRand")); if (decke.Visibility != Visibility.Visible) Blende(decke);
            decke.Children.Clear(); decke.Children.Add(b); decke.Visibility = Visibility.Visible; PasseDialog();
            KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.None);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (dialog != b || b.IsAncestorOf(FocusManager.GetFocusedElement(this) as Visual ?? this)) return;
                // Ohne Knopf bekommt der Dialog selbst den Fokus, sonst bliebe er auf der Seite dahinter.
                decke.MoveFocus(new TraversalRequest(FocusNavigationDirection.Last)); if (!Hat(decke)) { b.Focusable = true; b.Focus(); }
            }), DispatcherPriority.Input);
        }
        Bereich dialog; double dialogBreite;
        void PasseDialog()
        {
            if (dialog == null) return; double b = alles.ActualWidth, h = alles.ActualHeight; if (b <= 0) return;
            dialog.Margin = new Thickness(h < 440 || b < 560 ? 8 : 24); dialog.MinWidth = Math.Max(0, Math.Min(dialogBreite, b - 2 * dialog.Margin.Left));
        }
        void Weg() { decke.Visibility = Visibility.Collapsed; decke.Children.Clear(); dialog = null; abbrechen = null; KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.Continue); FokusZurueck(); }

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

        internal static UIElement Kasten(string s, string groesse = "FsKlein")
        {
            var t = Text(s, "Text", false, groesse); t.FontFamily = new FontFamily("Cascadia Mono, Consolas");
            var b = new Border { Child = t, Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 5, 0, 5) };
            Farbe(b, Border.BackgroundProperty, "Fl2"); b.SetResourceReference(Border.CornerRadiusProperty, "R2");
            return b;
        }

        async Task Anwenden()
        {
            if (auftrag.Count > 0 && decke.Visibility != Visibility.Visible) await Fuehre(auftrag.ToList(), true);
        }
        internal static UIElement Hinweis(string s) { var t = Text(s, "Leise", false, "FsKlein"); t.Margin = new Thickness(0, 8, 0, 0); return t; }

        Button SeitenKnopf(Posten p)
        {
            var b = Knopf(Sprache.T("Official website", "Offizielle Webseite"), () => oeffne(p.Seite())); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 3, 0, 12);
            AutomationProperties.SetName(b, p.Name() + Sprache.T(": open website", ": Webseite öffnen")); return b;
        }

        // In einfachen Worten, was beim Anwenden passiert. Leer nur bei Posten ohne eigene Erklärung.
        internal static string Folgen(Posten p)
        {
            var neu = p.Neustart == "pc" ? Sprache.T("Only takes effect after you restart your PC.", "Gilt erst nach einem Neustart des PCs.") : p.Neustart == "explorer" ? Sprache.T("May only show after File Explorer restarts. WUT offers that at the end.", "Zeigt sich eventuell erst, wenn der Explorer neu gestartet ist. Das bietet WUT am Ende an.") : null;
            return string.Join(" ", new[] { p.Was == null ? null : p.Was(), neu }.Where(s => !string.IsNullOrEmpty(s)));
        }
        // Dieselbe Erklärung im Popup und in der Nachfrage, damit beide nie Verschiedenes sagen.
        StackPanel Erklaerung(Posten p)
        {
            var s = new StackPanel(); var f = Folgen(p); if (f != "") s.Children.Add(Text(f, "Text", false, "FsKlein"));
            var d = p.Details == null ? null : p.Details(); if (!string.IsNullOrEmpty(d)) s.Children.Add(Kasten(d, "FsFein"));
            if (p.Seite != null) s.Children.Add(SeitenKnopf(p));
            return s;
        }

        // Die einzige Rückfrage vor jeder Änderung: 1 = mit Punkt, 0 = ohne, -1 = abbrechen. Der Haken ist jedes Mal neu gesetzt.
        Task<int> Bestaetige(List<Posten> l)
        {
            var t = new TaskCompletionSource<int>(); Action<int> fertig = w => { Weg(); t.TrySetResult(w); };
            var s = new StackPanel(); var werkzeug = l.All(p => p.K.StartsWith("w:"));
            foreach (var p in l)
            {
                var k = new StackPanel { Orientation = Orientation.Horizontal }; k.Children.Add(Text(p.Name(), "Text", true));
                if (p.Risiko > 0) k.Children.Add(Marke(RisikoText(p.Risiko), p.Risiko));
                s.Children.Add(k); if (!werkzeug) s.Children.Add(Text(p.Art(), "Leise", false, "FsKlein")); // Bei Werkzeugen steht das schon auf dem Knopf.
                var e = Erklaerung(p); e.Margin = new Thickness(0, 2, 0, 12); s.Children.Add(e);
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
        Task<bool> Warte(string titel, string text, Action<Action<string>> tu) { return Warte(titel, text, (z, a) => tu(z), null); }
        // Mit „stopp“ gibt es einen Knopf zum Abbrechen. „tu“ meldet Text und Anteil von 0 bis 1 und bricht mit OperationCanceledException ab.
        async Task<bool> Warte(string titel, string text, Action<Action<string>, Action<double>> tu, Action stopp)
        {
            if (beschaeftigt) return false;
            beschaeftigt = true; string fehler = null; var gestoppt = false;
            try
            {
                var t = Text(text); AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite);
                var s = new StackPanel { Tag = 480.0 }; var balken = new ProgressBar { Margin = new Thickness(0, 4, 0, 12) }; AutomationProperties.SetName(balken, titel); Endlos(balken, true); s.Children.Add(balken); s.Children.Add(t);
                Button halt = null; if (stopp != null) halt = Knopf(Sprache.T("Cancel", "Abbrechen"), () => { halt.IsEnabled = false; Zugang.Sag(t, Sprache.T("Cancelling …", "Wird abgebrochen …")); stopp(); });
                Decke(titel, s, halt == null ? new UIElement[0] : new UIElement[] { halt }); if (halt != null) abbrechen = () => { if (halt.IsEnabled) halt.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); };
                Action<Action> hier = a => Dispatcher.BeginInvoke(new Action(() => { if (halt == null || halt.IsEnabled) a(); }));
                await Task.Run(() => tu(z => hier(() => { Zugang.Sag(t, z); Endlos(balken, true); }), w => hier(() => { if (balken.IsIndeterminate) Endlos(balken, false); balken.Maximum = 1; balken.Value = w; })));
            }
            catch (OperationCanceledException) { gestoppt = true; }
            catch (Exception x) { Protokoll.Schreib(titel + ": " + x); fehler = x.Message; }
            finally { beschaeftigt = false; Weg(); Zeichne(); } // Was inzwischen geladen wurde, zeigt die Seite erst jetzt.
            if (fehler != null) await Frage(Sprache.T("That didn't work", "Das hat nicht geklappt"), Kasten(fehler), Sprache.T("Close", "Schließen"), null);
            return fehler == null && !gestoppt;
        }

        // Tests setzen hier etwas anderes ein, damit sie nie einen echten Punkt anlegen.
        internal Action<string> machePunkt = name => { if (!Wiederherstellung.SchutzAn) Wiederherstellung.SchutzEinschalten(); Wiederherstellung.Erstelle(name); };

        internal async Task Fuehre(List<Posten> l, bool fragen)
        {
            if (beschaeftigt) return;
            var mitPunkt = false;
            if (fragen) { var w = await Bestaetige(l); if (w < 0 || beschaeftigt) return; mitPunkt = w == 1; }
            beschaeftigt = true;
            var fehler = new List<KeyValuePair<Posten, string>>(); int fertig = 0; bool halt = false; var geschafft = new List<Posten>();
            try
            {
                var balken = new ProgressBar { Maximum = l.Count, Margin = new Thickness(0, 4, 0, 12) };
                var schritt = Text("", "Text"); var ausgabe = Text(" ", "Leise", false, "FsKlein"); ausgabe.TextWrapping = TextWrapping.NoWrap; ausgabe.TextTrimming = TextTrimming.CharacterEllipsis;
                AutomationProperties.SetLiveSetting(schritt, AutomationLiveSetting.Polite);
                AutomationProperties.SetName(balken, Sprache.T("Applying changes", "Wird angewendet")); var mitte = new StackPanel { Tag = 560.0 }; mitte.Children.Add(balken); mitte.Children.Add(schritt); mitte.Children.Add(ausgabe);
                Button stopp = null; stopp = Knopf(Sprache.T("Stop after this step", "Nach diesem Schritt anhalten"), () => { halt = true; stopp.IsEnabled = false; });
                stopp.Visibility = l.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
                Action<string> zeile = z => Dispatcher.BeginInvoke(new Action(() => ausgabe.Text = z));
                if (mitPunkt)
                {
                    Zugang.Sag(schritt, Sprache.T("Creating a restore point …", "Wiederherstellungspunkt wird erstellt …")); Endlos(balken, true);
                    Decke(Sprache.T("Applying changes", "Wird angewendet"), mitte);
                    string grund = null;
                    try { await Task.Run(() => machePunkt(Projekt.Name + Sprache.T(": before ", ": vor ") + (l.Count == 1 ? l[0].Name() : Zahl(l.Count)))); }
                    catch (Exception x) { grund = x.Message; Protokoll.Schreib(Sprache.T("Restore point: ", "Wiederherstellungspunkt: ") + grund); }
                    Endlos(balken, false);
                    if (grund != null && !await Frage(Sprache.T("No restore point", "Kein Wiederherstellungspunkt"), Text(Sprache.T("Windows could not create a restore point:\n", "Windows konnte keinen Wiederherstellungspunkt erstellen:\n") + grund + Sprache.T("\n\nYou can still undo tweaks from the history.", "\n\nTweaks lassen sich trotzdem über den Verlauf rückgängig machen.")), Sprache.T("Continue anyway", "Trotzdem fortfahren"))) return;
                    var eltern = mitte.Parent as ScrollViewer; if (eltern != null) eltern.Content = null;
                }
                Decke(Sprache.T("Applying changes", "Wird angewendet"), mitte, stopp);
                foreach (var p in l)
                {
                    if (halt) break;
                    var q = p; Zugang.Sag(schritt, Sprache.T("Step ", "Schritt ") + (fertig + 1) + Sprache.T(" of ", " von ") + l.Count + ": " + q.Name()); ausgabe.Text = " ";
                    try
                    {
                        await Task.Run(() => { q.Tun(zeile); if (q.VerlaufArt != null) Speicher.Vermerke(q.Name(), q.VerlaufArt(), q.VerlaufSchluessel); });
                        geschafft.Add(q); auftrag.RemoveAll(x => x.K == q.K);
                        Protokoll.Schreib(Sprache.T("Done: ", "Fertig: ") + q.Name() + ", " + q.Art());
                    }
                    catch (Exception x) { Protokoll.Schreib(Sprache.T("Error: ", "Fehler: ") + q.Name() + ": " + x); if (x is Veraltet) auftrag.RemoveAll(y => y.K == q.K); fehler.Add(new KeyValuePair<Posten, string>(q, q.Name() + "\n" + x.Message)); }
                    fertig++; balken.Value = fertig;
                }
            }
            finally { beschaeftigt = false; Weg(); LadeAlles(); }

            var e = new StackPanel();
            e.Children.Add(Text(l.Count == 1 && fehler.Count == 0 ? l[0].Name() + Sprache.T(": done.", ": erledigt.") : Sprache.T("Applied " + geschafft.Count + " of " + Zahl(l.Count) + ".", geschafft.Count + " von " + Zahl(l.Count) + " angewendet.")));
            foreach (var x in fehler) { e.Children.Add(Kasten(x.Value)); if (x.Key.Seite != null) e.Children.Add(SeitenKnopf(x.Key)); }
            if (fehler.Any(x => auftrag.Contains(x.Key))) e.Children.Add(Hinweis(Sprache.T("What didn't work stays queued. See the log for more details.", "Was nicht geklappt hat, bleibt vorgemerkt. Mehr Details stehen im Protokoll.")));
            if (geschafft.Any(p => p.Neustart == "pc")) e.Children.Add(Hinweis(Sprache.T("Some changes only take effect after you restart your PC.", "Einiges gilt erst nach einem Neustart des PCs.")));
            var explorer = geschafft.Any(p => p.Neustart == "explorer");
            if (explorer) e.Children.Add(Hinweis(Sprache.T("You will only see some tweaks after File Explorer restarts. Open folder windows will close.", "Einige Tweaks siehst du erst, wenn der Explorer neu gestartet ist. Offene Ordnerfenster schließen sich dabei.")));
            var titel = fehler.Count > 0 ? Sprache.T("Not everything worked", "Nicht alles hat geklappt") : fertig < l.Count ? Sprache.T("Stopped", "Angehalten") : Sprache.T("Done", "Fertig");
            if (await Frage(titel, e, explorer ? Sprache.T("Restart File Explorer", "Explorer neu starten") : Sprache.T("Close", "Schließen"), explorer ? Sprache.T("Close", "Schließen") : null) && explorer) await Task.Run(() => Ausfuehrer.ExplorerNeu());
        }
    }
}
