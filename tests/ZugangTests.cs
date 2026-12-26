// Größe, Kontrast und Bedienung ohne Maus. Die schnellen Prüfungen messen Farben und Merker, die Läufe „zugang-…“ gehen durch das ganze Fenster.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        // ---------- Schnelle Prüfungen ----------
        static void Zugaenge()
        {
            Ist(string.Join(" ", Zugang.Stufen) == "80 90 100 110 125 150 175 200", "Stufen von 80 bis 200 %");
            foreach (var w in new[] { null, "", "x", "0", "-100", "99", "300", "1e2" }) Ist(Zugang.LiesGroesse(w) == 100, "unbrauchbare Größe zählt als 100 %: " + w); foreach (var n in Zugang.Stufen) Ist(Zugang.LiesGroesse(n.ToString()) == n, "Größe gelesen: " + n);
            var hin = new List<int> { 80 }; while (Zugang.Naechste(hin.Last(), 1) != hin.Last() && hin.Count < 20) hin.Add(Zugang.Naechste(hin.Last(), 1)); Ist(hin.SequenceEqual(Zugang.Stufen), "Plus geht durch alle Stufen: " + string.Join(" ", hin));
            var her = new List<int> { 200 }; while (Zugang.Naechste(her.Last(), -1) != her.Last() && her.Count < 20) her.Add(Zugang.Naechste(her.Last(), -1)); Ist(her.SequenceEqual(Zugang.Stufen.Reverse()), "Minus geht durch alle Stufen: " + string.Join(" ", her));
            Action<Key, ModifierKeys, int?> taste = (k, m, soll) => Ist(Zugang.Richtung(k, m) == soll, "Kürzel " + m + " + " + k);
            foreach (var m in new[] { ModifierKeys.Control, ModifierKeys.Control | ModifierKeys.Shift }) { taste(Key.OemPlus, m, 1); taste(Key.Add, m, 1); taste(Key.OemMinus, m, -1); taste(Key.Subtract, m, -1); taste(Key.D0, m, 0); taste(Key.NumPad0, m, 0); taste(Key.A, m, null); }
            foreach (var m in new[] { ModifierKeys.None, ModifierKeys.Shift, ModifierKeys.Alt, ModifierKeys.Control | ModifierKeys.Alt /* AltGr */, ModifierKeys.Control | ModifierKeys.Windows }) foreach (var k in new[] { Key.OemPlus, Key.OemMinus, Key.D0 }) taste(k, m, null);
            // Bekannte Werte, damit die Messung selbst stimmt.
            Ist(Math.Abs(Zugang.Kontrast(Colors.White, Colors.Black) - 21) < .001 && Math.Abs(Zugang.Kontrast(Color.FromRgb(0x76, 0x76, 0x76), Colors.White) - 4.54) < .01 && Zugang.Kontrast(Colors.Red, Colors.Red) == 1, "Kontrast richtig gemessen");
            Farbwerte();
        }

        // Alle Farben aller Stile, hell und dunkel, mit jeder Akzentfarbe, dazu Kontrastdesigns von Windows.
        static void Farbwerte()
        {
            var echt = Zugang.Systemfarben; var kleinste = new Dictionary<string, double>();
            try
            {
                foreach (var hoch in new[] { false, true })
                {
                    Zugang.Systemfarben = () => null;
                    foreach (var s in Fenster.Stile.Keys) foreach (var dunkel in s == "technik" ? new[] { true } : new[] { false, true }) foreach (var a in Fenster.Akzente.Keys)
                    { var r = new ResourceDictionary(); Fenster.Faerbe(r, s, dunkel, a, hoch); var w = Werte(r, hoch, (hoch ? "hoher Kontrast, " : "") + s + (dunkel ? " dunkel " : " hell ") + a); var k = (hoch ? "hoher Kontrast" : s) + (dunkel ? " dunkel" : " hell"); double alt; kleinste[k] = kleinste.TryGetValue(k, out alt) ? Math.Min(alt, w) : w; }
                }
                // Die vier Kontrastdesigns von Windows 11 und eines mit unlesbarer Auswahl.
                foreach (var d in Kontrastdesigns)
                {
                    var c = d.Value.Split(' ').Select(x => (Color)ColorConverter.ConvertFromString(x)).ToArray(); Zugang.Systemfarben = () => c;
                    foreach (var s in Fenster.Stile.Keys) foreach (var hell in new[] { false, true })
                    {
                        var r = new ResourceDictionary(); Fenster.Faerbe(r, s, hell, "Rot"); Werte(r, true, "Windows-Design " + d.Key + ", " + s);
                        Ist(Farbton((Brush)r["Bg"]) == c[0] && Farbton((Brush)r["Text"]) == c[1] && Farbton((Brush)r["Leise"]) == c[1] && Farbton((Brush)r["Rand"]) == c[1], "Farben von Windows übernommen: " + d.Key + ", " + s);
                        Ist(r.Values.OfType<SolidColorBrush>().Select(b => b.Color).Where(x => x.A > 0 && x != Colors.White && x != Colors.Black).All(c.Contains), "keine eigenen Farben neben dem Kontrastdesign: " + d.Key + ", " + s);
                    }
                }
            }
            finally { Zugang.Systemfarben = echt; }
            if (!Sprache.Deutsch) Console.WriteLine("kleinster Textkontrast: " + string.Join(", ", kleinste.Select(k => k.Key + " " + k.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture))));
        }
        static readonly Dictionary<string, string> Kontrastdesigns = new Dictionary<string, string> { { "Wasser", "#202020 #ffffff #8ee3f0 #263b50" }, { "Dämmerung", "#2d3236 #ffffff #a1bfde #212d3b" }, { "Nachthimmel", "#000000 #ffffff #d6b4fd #2b2b2b" }, { "Wüste", "#fffaef #3d3d3d #903909 #fff5e3" }, { "schwache Auswahl", "#000000 #ffff00 #202020 #303030" } };
        // Text 4,5:1, mit hohem Kontrast 7:1. Rahmen und Zeichen 3:1. Liefert den kleinsten Textwert.
        static double Werte(ResourceDictionary r, bool hoch, string wo)
        {
            var soll = hoch ? 7.0 : 4.5; if (wo.StartsWith("Windows")) soll = 4.5; /* Wie kräftig ein Design ist, bestimmt Windows. */ var min = 99.0;
            Action<string, double, string> pruefe = (vorn, s, hinten) => { foreach (var h in hinten.Split(' ')) { var w = Zugang.Kontrast(Farbton((Brush)r[vorn]), Farbton((Brush)r[h])); if (s >= 4.5) min = Math.Min(min, w); Ist(w >= s, "Kontrast " + wo + ": " + vorn + " auf " + h + " " + w.ToString("0.00") + " statt " + s); } };
            pruefe("Text", soll, "Bg Fl Fl2 Hoch Kn KnHover KnDruck Hover Zart NavHier NavHover ZeFl RotZ RotZart"); pruefe("Leise", soll, "Bg Fl Hoch Kn KnHover KnDruck Hover Zart ZeFl RotZart NavHover");
            pruefe("Ak", soll, "Bg Fl Hoch Hover Zart NavHier NavHover ZeFl"); pruefe("AufAk", soll, "Ak AkHover"); pruefe("AufRot", soll, "Rot RotHover"); pruefe("Gelb", soll, "GelbZ"); pruefe("Rot", soll, "RotZ RotZart Hoch Bg Hover NavHover ZeFl"); pruefe("Rot", soll, "KnHover KnDruck");
            pruefe("Ak", 3, "Kn KnHover KnDruck RotZart"); pruefe("Leise", 3, "Fl Hoch Fl2"); pruefe("Fk", 3, "Bg Fl Hoch Kn Zart NavHier ZeFl"); pruefe("Zeichen", 3, "Bg NavHier NavHover");
            if (hoch) { pruefe("Rand", 3, "Bg Fl Hoch"); pruefe("KnRand", 3, "Bg Fl Hoch Kn ZeFl"); pruefe("KaRand", 3, "Bg Fl"); pruefe("AkRand", 3, "Hoch Bg"); pruefe("RotRand", 3, "Hoch Bg Fl"); pruefe("RandHover", 3, "Fl"); pruefe("Spur", 3, "Hoch Bg"); }
            return min;
        }

        // ---------- Leertaste ----------
        // WPF fragt bei der Leertaste nach der echten Maus und nach Alt. Hält hier gerade jemand eine Maustaste, bleibt der Klick zu Recht aus, das sagt nichts über den Knopf.
        // Deshalb zählt nur ein Versuch, bei dem davor und danach nichts gedrückt war. Bleibt der Klick dann aus, ist das ein echter Fehler.
        static void Leertaste(Window f, ButtonBase b)
        {
            Func<bool> frei = () => Mouse.PrimaryDevice.LeftButton == MouseButtonState.Released && (Keyboard.Modifiers & ModifierKeys.Alt) == 0;
            for (var v = 0; v < 100; v++)
            {
                if (!frei()) { Pumpe(100); continue; }
                b.Focus(); var klicks = 0; RoutedEventHandler zaehle = (o, e) => klicks++; b.Click += zaehle; Tastendruck(f, b, Key.Space, true); var unten = b.IsPressed; Tastendruck(f, b, Key.Space, false); b.Click -= zaehle;
                if (unten && klicks == 1) return; if (!frei() && klicks == 0) { Pumpe(100); continue; }
                Ist(false, "Leertaste löst genau einen Klick aus: " + AutomationProperties.GetName(b) + ", gedrückt " + unten + ", Klicks " + klicks); return;
            }
            Ist(false, "Maustaste oder Alt zehn Sekunden lang gedrückt, die Leertaste ließ sich nicht prüfen");
        }
        static void Tastendruck(Window f, UIElement e, Key k, bool ab) { e.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(f), 0, k) { RoutedEvent = ab ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent }); }
        // Der Weg einer echten Taste durch das Fenster, mit beliebigen Umschalttasten.
        static bool Kuerzel(Window f, Key k, ModifierKeys m)
        {
            var echt = Zugang.Tasten; Zugang.Tasten = () => m;
            try { var ziel = FocusManager.GetFocusedElement(f) as UIElement ?? f; var e = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(f), 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }; ziel.RaiseEvent(e); Pumpe(60); return e.Handled; } finally { Zugang.Tasten = echt; }
        }

        // ---------- Läufe durch das Fenster ----------
        static readonly string[] Kachelbilder = { "Übersicht", "Programme", "Tweaks", "Einstellungen" };
        static void Zugangslauf(Fenster f, string ordner, string stil)
        {
            var helligkeiten = stil == "technik" ? new[] { "dark" } : new[] { "light", "dark" }; f.Stelle(stil, "Türkis", helligkeiten[0], false); Func<string, string> datei = n => Path.Combine(ordner, n + ".png"); f.neueVersion = Rel("v9.0.0"); f.holeVersion = v => Rel(v); f.holeReleases = Erfunden; f.laufend = new Version(0, 11, 0);
            f.punkte = new List<Punkt> { new Punkt { Nummer = 2, Name = "Probe", Zeitpunkt = new DateTime(2026, 12, 25, 1, 2, 3) } }; f.OhneLadefehler();
            f.iso = new IsoInfo { Pfad = @"C:\ISO\Win11_25H2.iso", Groesse = 7730941133, Architektur = "amd64", Editionen = new[] { "Windows 11 Home", "Windows 11 Pro" } };
            Beispiele(f); f.AllesAuf();

            Merken(f); Kuerzelprobe(f); Farbwechsel(f, stil); Rundgang(f, stil);
            // Ab hier mit allen Optionen der Windows-Einrichtung, damit auch das Namensfeld überall geprüft wird. Dazu noch einmal der Rundgang und die Meldung bei einem falschen Namen.
            // Auch ein angehaltener Download steht auf der Seite.
            f.Oeffne("Windows-ISO"); f.isoStand = ProbeStand(2L << 30); f.Oeffne("Windows-ISO"); Pumpe(50); Ist(Da(f, T("Continue the Windows download", "Windows-Download fortsetzen")), "angehaltener Download zu sehen"); foreach (var x in Einrichtungsoptionen) Klick(f, x); Pumpe(50); Kontofehler(f, stil, helligkeiten, datei); Kontofeld(f).Text = "Max Muster"; Pumpe(50); Namen(f, "Windows-ISO mit Einrichtung"); Kreis(f, "Windows-ISO mit Einrichtung", false);
            Ist(Alle<TextBlock>(f).Count(x => x.IsVisible && AutomationProperties.GetHeadingLevel(x) == AutomationHeadingLevel.Level3) == 1, "Windows-Einrichtung ist eine Überschrift"); foreach (var x in Einrichtungsoptionen) Ist(AutomationProperties.GetHelpText(Haken(f, x)).Length > 30, "Folge für Vorleseprogramme: " + x);
            // Jede Seite in jeder Größe, im üblichen und im kleinsten Fenster auf einem kleinen Notebook.
            foreach (var g in new[] { 80, 100, 150, 200 }) foreach (var klein in new[] { false, true })
            {
                Bildschirm(f, klein ? new Size(1366, 728) : new Size(2560, 1400)); f.StelleGroesse(g, false); var s = g / 100.0; if (klein) { f.Width = f.MinWidth; f.Height = f.MinHeight; } else { f.Width = 1240 * Math.Max(1, s); f.Height = Math.Min(1400, 800 * Math.Max(1, s)); } Pumpe(80);
                var wo = g + (klein ? "-klein" : ""); var c = (FrameworkElement)f.Content; Ist(f.Width <= (klein ? 1366 : 2560) && f.Height <= (klein ? 728 : 1400) && f.MinWidth <= f.Width && f.MinHeight <= f.Height, "Fenster passt auf den Bildschirm, " + wo + ": " + f.Width + " x " + f.Height);
                Ist(Math.Abs(c.ActualWidth * s - f.ActualWidth) < 40, "Inhalt füllt das Fenster, " + wo + ": " + c.ActualWidth);
                foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(30); Lesbar(f, wo + "-" + n); Drin(f, wo + "-" + n); if (Kachelbilder.Contains(n) || klein && g == 200) KnipsGross(f, datei(stil + "-" + wo + "-" + n)); }
            }
            // Nachfragen, Menü und Popup auch bei größter Schrift auf kleinen Bildschirmen.
            foreach (var g in new[] { 100, 150, 200 }) foreach (var b in new[] { new Size(1366, 728), new Size(1280, 680) })
            {
                if (g == 100 && b.Width > 1300) continue; Bildschirm(f, b); f.StelleGroesse(g, false); f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(80);
                Dialoge(f, n => { var wo = g + "-" + b.Width + "-" + n; Lesbar(f, "dialog-" + wo); Drin(f, "dialog-" + wo); Knopfreihe(f, wo); if (b.Width < 1300) { KnipsGross(f, datei(stil + "-dialog-" + wo)); } if (g == 150 && b.Width < 1300) { Namen(f, "dialog-" + n); Kreis(f, "dialog-" + n, true); } });
            }
            Eigene(f, stil, datei); Scharf(f, stil);
            // Hoher Kontrast und die Farben von Windows, gemessen an dem, was wirklich dasteht.
            Bildschirm(f, new Size(2560, 1400)); f.StelleGroesse(100, false); f.Width = 1240; f.Height = 800;
            foreach (var h in helligkeiten)
            {
                f.Stelle(stil, "Türkis", h, false); foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(30); Textfarben(f, 4.5, stil + "-" + h + "-" + n); }
                f.StelleZugang(true, null, null, false); foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(30); Textfarben(f, 7, "kontrast-" + stil + "-" + h + "-" + n); if (Kachelbilder.Contains(n)) KnipsGross(f, datei("kontrast-" + stil + "-" + h + "-" + n)); }
                Dialoge(f, n => { Textfarben(f, 7, "kontrast-" + h + "-dialog-" + n); if (n == "nachfrage" || n == "popup") KnipsGross(f, datei("kontrast-" + stil + "-" + h + "-dialog-" + n)); }); f.StelleZugang(false, null, null, false);
            }
            foreach (var d in Kontrastdesigns.Where(x => x.Key == "Wüste" || x.Key == "Nachthimmel")) { var echt = Zugang.Systemfarben; var c = d.Value.Split(' ').Select(x => (Color)ColorConverter.ConvertFromString(x)).ToArray(); Zugang.Systemfarben = () => c; try { f.Stelle(null, null, null, false); foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(30); Textfarben(f, 4.5, "windows-" + d.Key + "-" + n); if (Kachelbilder.Contains(n)) KnipsGross(f, datei("windows-" + stil + "-" + d.Key + "-" + n)); } } finally { Zugang.Systemfarben = echt; } f.Stelle(null, null, null, false); }
        }

        // Beispiel statt der Programme dieses PCs. Nach jedem Neuladen wieder nötig.
        static void Beispiele(Fenster f) { f.installiert = new HashSet<string>(new[] { "Mozilla.Firefox", "VideoLAN.VLC", "7zip.7zip" }, StringComparer.OrdinalIgnoreCase); }
        static void Bildschirm(Fenster f, Size s) { f.arbeitsflaeche = () => new Rect(-6000, 0, s.Width, s.Height); f.PasseFenster(false, true); }

        // Gespeichert wird in der Registry und in der Datei der portablen Art. Ein neues Fenster beginnt damit.
        static void Merken(Fenster f)
        {
            var ort = Fenster.Einstellungen; var de = Sprache.Deutsch; var ordnerNeu = NeuerOrdner();
            try
            {
                foreach (var wo in new[] { ort, Merker.Vor + Path.Combine(ordnerNeu, "Einstellungen") })
                {
                    Fenster.Einstellungen = wo; f.StelleGroesse(150, true); f.StelleZugang(true, true, true, true);
                    Ist(Merker.Lies(wo, "Groesse") == "150" && Merker.Lies(wo, "Kontrast") == "an" && Merker.Lies(wo, "Animationen") == "aus" && Merker.Lies(wo, "Fokusrahmen") == "stark", "Wahl gespeichert: " + (Merker.InDatei(wo) ? "Datei" : "Registry"));
                    Zugang.Ruhig = false; var neu = new Fenster(); Ist(neu.Stufe == 150 && Zugang.Ruhig && new[] { "#FFC8C8C8", "#FF4A4A4A" }.Contains(Farbton((Brush)neu.Resources["KnRand"]).ToString()) && (double)neu.Resources["FkD"] == 4 && ((ScaleTransform)neu.Resources["Zoom"]).ScaleX == 1.5, "neues Fenster beginnt mit der gespeicherten Wahl"); Ist(neu.Width <= SystemParameters.WorkArea.Width && neu.Height <= SystemParameters.WorkArea.Height, "neues Fenster passt auf den Bildschirm"); neu.Close(); Sprache.Deutsch = de; // ein neues Fenster liest auch die Sprache
                    f.StelleGroesse(100, true); f.StelleZugang(false, false, false, true); Ist(Merker.Lies(wo, "Groesse") == "100" && Merker.Lies(wo, "Kontrast") == "aus" && Merker.Lies(wo, "Animationen") == "windows" && Merker.Lies(wo, "Fokusrahmen") == "normal", "Zurückstellen gespeichert");
                }
            }
            finally { Fenster.Einstellungen = ort; Directory.Delete(ordnerNeu, true); }
            // Ohne Animationen gehen auch Kurzinfo und Kontextmenü ohne Einblenden auf, sonst gilt Windows.
            var bewegung = Fenster.Bewegung; f.StelleZugang(null, true, null, false); Ist(f.Resources[SystemParameters.ToolTipPopupAnimationKey] is PopupAnimation && (PopupAnimation)f.Resources[SystemParameters.ToolTipPopupAnimationKey] == PopupAnimation.None, "Kurzinfo ohne Einblenden"); Ist(!Fenster.BewegungVorgabe(), "ausgeschaltet heißt immer aus"); f.StelleZugang(null, false, null, false); Ist(!f.Resources.Contains(SystemParameters.ToolTipPopupAnimationKey) && Fenster.BewegungVorgabe() == SystemParameters.ClientAreaAnimation, "sonst wie Windows"); Fenster.Bewegung = bewegung;
        }

        static void Kuerzelprobe(Fenster f)
        {
            Bildschirm(f, new Size(2560, 1400)); f.Oeffne("Tweaks"); f.StelleGroesse(100, false); Pumpe(80); const ModifierKeys strg = ModifierKeys.Control;
            Ist(Kuerzel(f, Key.OemPlus, strg) && f.Stufe == 110 && Steht(f, T("Size: 110%", "Größe: 110 %")), "Strg + Plus vergrößert und zeigt die Stufe"); Ist(Merker.Lies(Fenster.Einstellungen, "Groesse") == "110", "Kürzel speichert");
            Ist(Kuerzel(f, Key.Subtract, strg) && Kuerzel(f, Key.OemMinus, strg) && f.Stufe == 90, "Strg + Minus verkleinert"); for (var i = 0; i < 12; i++) Kuerzel(f, Key.Add, strg); Ist(f.Stufe == 200, "bei 200 % ist Schluss"); Ist(Steht(f, T("Ctrl + 0 goes back to 100%", "Strg + 0 stellt 100 % ein")), "Meldung nennt den Weg zurück");
            Ist(!Kuerzel(f, Key.OemPlus, ModifierKeys.None) && !Kuerzel(f, Key.D0, ModifierKeys.Control | ModifierKeys.Alt) && f.Stufe == 200, "ohne Strg und mit AltGr passiert nichts");
            // Der Weg zurück geht auch, wenn gerade eine Nachfrage offen ist.
            f.Oeffne("Programme"); Klick(f, T("Load profile", "Profil laden")); Pumpe(80); Ist(Kuerzel(f, Key.D0, strg) && f.Stufe == 100 && Raum(f) != f.Content, "Strg + 0 stellt 100 % ein, auch in einer Nachfrage"); f.Taste(Key.Escape, false); Pumpe(100);
            Ist(((FrameworkElement)f.Content).LayoutTransform.Value.IsIdentity && Merker.Lies(Fenster.Einstellungen, "Groesse") == "100", "100 % ganz ohne Umrechnung");
            f.Raddrehung(120); Ist(f.Stufe == 110, "Rad nach vorn vergrößert"); f.Raddrehung(-60); Ist(f.Stufe == 110, "halber Schritt wartet"); f.Raddrehung(-60); Ist(f.Stufe == 100, "zwei halbe Schritte zählen"); f.Raddrehung(-240); Ist(f.Stufe == 80, "schnelles Drehen: zwei Stufen"); f.StelleGroesse(100, true);
            var echt = Zugang.Tasten; Zugang.Tasten = () => strg; try { var e = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = Mouse.PreviewMouseWheelEvent }; ((UIElement)f.Content).RaiseEvent(e); Ist(e.Handled && f.Stufe == 110, "Strg + Mausrad"); Zugang.Tasten = () => ModifierKeys.None; e = new MouseWheelEventArgs(Mouse.PrimaryDevice, 0, 120) { RoutedEvent = Mouse.PreviewMouseWheelEvent }; ((UIElement)f.Content).RaiseEvent(e); Ist(!e.Handled && f.Stufe == 110, "ohne Strg rollt das Rad nur"); } finally { Zugang.Tasten = echt; }
            // Mit der Auswahl in den Einstellungen. Der Fokus bleibt dabei auf ihr.
            f.Oeffne("Einstellungen"); Pumpe(50); foreach (var n in Zugang.Stufen.Reverse()) { var name = T(n + "%", n + " %"); Klick(f, name); Ist(f.Stufe == n && Fokus(f) == name, "in den Einstellungen gewählt: " + n + ", Fokus " + Fokus(f)); }
            f.StelleGroesse(100, true); foreach (var x in new[] { T("High contrast", "Hoher Kontrast"), T("Always turn off animations", "Animationen immer ausschalten"), T("Strong focus frame", "Deutlicher Fokusrahmen") }) foreach (var an in new[] { true, false }) { Klick(f, x); Ist(Haken(f, x).IsChecked == an && Fokus(f) == x, "Schalter „" + x + "“ " + (an ? "an" : "aus") + ", Fokus " + Fokus(f)); if (an && x == T("Strong focus frame", "Deutlicher Fokusrahmen")) Ist((double)f.Resources["FkD"] == 4 && Farbton((Brush)f.Resources["Fk"]) == Farbton((Brush)f.Resources["Text"]), "deutlicher Fokusrahmen"); }
            Fenster.Bewegung = () => false;
            // F6 geht durch Menü, Seite und Auftrag und wieder zurück.
            f.Oeffne("Tweaks"); Pumpe(80); Klick(f, T("Block location", "Standort sperren")); Pumpe(80); Func<string> wo = () => { var e = FocusManager.GetFocusedElement(f) as Visual; foreach (var b in Alle<Bereich>(f).Where(x => x.IsVisible)) if (e != null && b.IsAncestorOf(e)) return AutomationProperties.GetName(b); return T("Page", "Seite"); };
            var weg = new List<string>(); for (var i = 0; i < 6; i++) { Ist(Kuerzel(f, Key.F6, ModifierKeys.None), "F6"); weg.Add(wo()); } Ist(string.Join("|", weg) == string.Join("|", Enumerable.Repeat(T("Queue|Menu|Page", "Auftrag|Menü|Seite"), 2)), "F6 geht reihum: " + string.Join("|", weg)); Kuerzel(f, Key.F6, ModifierKeys.Shift); Ist(wo() == T("Menu", "Menü"), "Umschalt + F6 geht zurück: " + wo()); Leere(f); Pumpe(100);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr f, int m, IntPtr w, IntPtr l);
        // Windows wechselt das Kontrastdesign, während WUT offen ist. Die Meldung geht nur an das eigene Fenster, die Farben sind erfunden.
        static void Farbwechsel(Window f, string stil)
        {
            var echt = Zugang.Systemfarben; var h = new System.Windows.Interop.WindowInteropHelper(f).Handle; Func<string, Color> c = k => Farbton((Brush)f.Resources[k]); var vorher = c("Bg"); var w = Kontrastdesigns["Wüste"].Split(' ').Select(x => (Color)ColorConverter.ConvertFromString(x)).ToArray();
            try
            {
                foreach (var m in new[] { 0x15, 0x1A, 0x31A })
                {
                    Zugang.Systemfarben = () => w; SendMessageW(h, m, IntPtr.Zero, IntPtr.Zero); Pumpe(150); Ist(c("Bg") == w[0] && c("Text") == w[1] && c("Ak") == w[2] && c("AufAk") == w[3], "Kontrastdesign im laufenden Betrieb übernommen, Meldung " + m.ToString("x"));
                    var g = f as Fenster; if (g != null && m == 0x15) { g.Oeffne("Einstellungen"); Pumpe(50); var s = Haken(g, T("High contrast", "Hoher Kontrast")); Ist(s.IsChecked == true && !s.IsEnabled && Steht(g, T("A contrast theme is on in Windows", "In Windows ist ein Kontrastdesign an")), "Einstellungen erklären das Design von Windows"); }
                    Zugang.Systemfarben = () => null; SendMessageW(h, m, IntPtr.Zero, IntPtr.Zero); Pumpe(150); Ist(c("Bg") == vorher, "eigene Farben zurück, Meldung " + m.ToString("x"));
                }
            }
            finally { Zugang.Systemfarben = echt; }
        }

        // ---------- Namen und Tastatur ----------
        // Jede Seite: Namen für Vorleseprogramme und ein ganzer Rundgang mit Tab, vor und zurück.
        static void Rundgang(Fenster f, string stil)
        {
            Bildschirm(f, new Size(2560, 1400)); f.StelleGroesse(100, false); f.Width = 1240; f.Height = 800;
            foreach (var n in f.SeitenNamen)
            {
                f.Oeffne(n); Pumpe(50); Namen(f, n); Kreis(f, n, false); var h = Alle<TextBlock>(f).Where(x => x.IsVisible && AutomationProperties.GetHeadingLevel(x) == AutomationHeadingLevel.Level1).ToList(); Ist(h.Count == 1, "eine Hauptüberschrift auf " + n + ": " + h.Count);
            }
        }
        // Die Meldung zum Kontonamen: Fokus bleibt im Feld, Leertaste schaltet, alles lesbar in jeder Größe und mit hohem Kontrast.
        static void Kontofehler(Fenster f, string stil, string[] helligkeiten, Func<string, string> datei)
        {
            var feld = Kontofeld(f); feld.Focus(); feld.Text = "Max%"; Pumpe(80); Ist(FocusManager.GetFocusedElement(f) == feld && feld.IsVisible, "Fokus bleibt beim Tippen im Feld"); Ist(AutomationProperties.GetIsRequiredForForm(feld) && AutomationProperties.GetHelpText(feld) != "", "Feld nennt den Fehler"); Namen(f, "Kontoname falsch");
            foreach (var g in new[] { 80, 100, 150, 200 }) { Bildschirm(f, new Size(1366, 728)); f.StelleGroesse(g, false); f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(80); Lesbar(f, "kontoname-" + g); Drin(f, "kontoname-" + g); Kontofeld(f).BringIntoView(); Pumpe(80); if (g == 200) KnipsGross(f, datei(stil + "-kontoname-200")); }
            Bildschirm(f, new Size(2560, 1400)); f.StelleGroesse(100, false); f.Width = 1240; f.Height = 800;
            foreach (var h in helligkeiten) { f.Stelle(stil, "Türkis", h, false); Pumpe(50); Textfarben(f, 4.5, "kontoname-" + stil + "-" + h); f.StelleZugang(true, null, null, false); Pumpe(50); Textfarben(f, 7, "kontoname-kontrast-" + stil + "-" + h); Kontofeld(f).BringIntoView(); Pumpe(80); KnipsGross(f, datei("kontrast-" + stil + "-" + h + "-kontoname")); f.StelleZugang(false, null, null, false); }
            f.Stelle(stil, "Türkis", helligkeiten[0], false); Pumpe(50);
        }
        // Was gerade bedienbar ist: Nachfrage, Versionsmenü oder das ganze Fenster.
        static FrameworkElement Raum(Fenster f)
        {
            return Alle<Bereich>(f).FirstOrDefault(x => x.IsVisible && AutomationProperties.GetIsDialog(x)) ?? Alle<Bereich>(f).FirstOrDefault(x => x.IsVisible && UIElementAutomationPeer.CreatePeerForElement(x).GetAutomationControlType() == AutomationControlType.Menu) ?? (FrameworkElement)f.Content;
        }
        static string Heisst(object o) { var e = o as FrameworkElement; if (e == null) return "nichts"; var p = UIElementAutomationPeer.CreatePeerForElement(e); return e.GetType().Name + " „" + (p == null ? "" : p.GetName()) + "“"; }
        static List<Control> Ziele(DependencyObject wo) { return Alle<Control>(wo).Where(x => x.IsVisible && x.IsEnabled && x.Focusable && x.IsTabStop).ToList(); }
        static void Kreis(Window f, string wo, bool nurHier)
        {
            var g = f as Fenster; var raum = g == null ? (FrameworkElement)f.Content : Raum(g); var ziele = Ziele(raum); if (ziele.Count == 0) { Ist(raum.IsKeyboardFocusWithin || raum.IsAncestorOf(FocusManager.GetFocusedElement(f) as Visual ?? f), "Fokus ohne Knöpfe, " + wo); return; }
            foreach (var richtung in new[] { FocusNavigationDirection.Next, FocusNavigationDirection.Previous })
            {
                ziele[0].Focus(); var gesehen = new List<IInputElement>(); var jetzt = FocusManager.GetFocusedElement(f);
                while (jetzt != null && !gesehen.Contains(jetzt) && gesehen.Count < ziele.Count + 20) { gesehen.Add(jetzt); ((UIElement)jetzt).MoveFocus(new TraversalRequest(richtung)); jetzt = FocusManager.GetFocusedElement(f); }
                var name = wo + (richtung == FocusNavigationDirection.Next ? ", Tab" : ", Umschalt + Tab"); var fehlt = ziele.Where(x => !gesehen.Contains(x)).ToList(); Ist(fehlt.Count == 0, "alles mit der Tastatur erreichbar, " + name + ": " + fehlt.Count + " von " + ziele.Count + " fehlen, z. B. " + string.Join(", ", fehlt.Take(3).Select(Heisst)));
                Ist(jetzt == gesehen[0], "Rundgang schließt sich, keine Falle, " + name + ": " + Heisst(jetzt)); Ist(gesehen.All(x => ziele.Contains(x as Control)), "Fokus bleibt, wo er hingehört, " + name + ": " + string.Join(", ", gesehen.Where(x => !ziele.Contains(x as Control)).Take(3).Select(Heisst)));
                foreach (Control x in gesehen.OfType<Control>()) Ist(x.FocusVisualStyle != null || x is TextBox, "sichtbarer Fokus, " + wo + ": " + Heisst(x));
                if (richtung == FocusNavigationDirection.Next && gesehen.Count > 1 && !nurHier && g != null)
                {
                    // Erst das Menü, dann die Seite von oben nach unten, zuletzt der Auftrag.
                    Func<IInputElement, int> teil = x => { var b = Alle<Bereich>(f).FirstOrDefault(y => y.IsVisible && y.IsAncestorOf((Visual)x)); return b == null ? 1 : AutomationProperties.GetName(b) == T("Menu", "Menü") ? 0 : 2; }; var t = gesehen.Select(teil).ToList(); Ist(t.SequenceEqual(t.OrderBy(x => x)), "Reihenfolge Menü, Seite, Auftrag, " + wo);
                    var titel = Alle<TextBlock>(f).First(y => y.IsVisible && AutomationProperties.GetHeadingLevel(y) == AutomationHeadingLevel.Level1); var seite = Alle<ScrollViewer>(f).First(x => x.IsAncestorOf(titel)); var drin = (Visual)((ScrollViewer)seite).Content;
                    var oben = gesehen.Where(x => x != seite && drin.IsAncestorOf((Visual)x)).Cast<FrameworkElement>().Select(x => new { x, r = x.TransformToAncestor(drin).TransformBounds(new Rect(x.RenderSize)) }).ToList(); for (var i = 1; i < oben.Count; i++) if (oben[i].r.Bottom < oben[i - 1].r.Top + 1) Ist(false, "von oben nach unten, " + wo + ": " + Heisst(oben[i].x) + " nach " + Heisst(oben[i - 1].x));
                }
            }
        }

        // Der Baum, den Vorleseprogramme sehen: alles Bedienbare hat Namen, Rolle und Zustand, und nichts heißt gleich.
        static void Namen(Window f, string wo)
        {
            var p = UIElementAutomationPeer.CreatePeerForElement(f); var da = new Dictionary<string, int>(); var g = f as Fenster; var raum = g == null ? (FrameworkElement)f.Content : Raum(g); var zahl = 0;
            Action<AutomationPeer> lauf = null; lauf = x =>
            {
                x.ResetChildrenCache(); foreach (var k in x.GetChildren() ?? new List<AutomationPeer>())
                {
                    var art = k.GetAutomationControlType(); if (art == AutomationControlType.ScrollBar || k.IsOffscreen() && !(k is ScrollViewerAutomationPeer) && !Im(raum, k)) continue; var e = k as UIElementAutomationPeer; var name = k.GetName();
                    if (e == null || raum == f.Content || raum == e.Owner || raum.IsAncestorOf(e.Owner))
                    {
                        zahl++; var bedienbar = new[] { AutomationControlType.Button, AutomationControlType.CheckBox, AutomationControlType.RadioButton, AutomationControlType.Edit, AutomationControlType.ProgressBar, AutomationControlType.Image, AutomationControlType.Window, AutomationControlType.Menu, AutomationControlType.MenuItem, AutomationControlType.Group, AutomationControlType.Hyperlink, AutomationControlType.ComboBox, AutomationControlType.ListItem }.Contains(art);
                        if (bedienbar) Ist(!string.IsNullOrWhiteSpace(name) && !name.StartsWith("System.") && !name.StartsWith("WinUtilityTools."), "Name für Vorleseprogramme, " + wo + ": " + art + " " + (e == null ? "" : e.Owner.GetType().Name) + " „" + name + "“");
                        Ist(art != AutomationControlType.Custom, "bekannte Rolle, " + wo + ": " + name); if (k.IsKeyboardFocusable() && !string.IsNullOrEmpty(name) && !(k is ScrollViewerAutomationPeer)) { var b = e == null ? null : Alle<Bereich>(f).FirstOrDefault(y => y.IsAncestorOf(e.Owner as Visual)); var s = art + " „" + name + "“ in " + (b == null ? wo : AutomationProperties.GetName(b)); /* Menü und Seite nennt das Vorleseprogramm dazu, dort darf „Werkzeuge“ je einmal stehen. */ int n; da[s] = da.TryGetValue(s, out n) ? n + 1 : 1; }
                        if (e != null && e.Owner is CheckBox) Ist(k.GetPattern(PatternInterface.Toggle) != null, "Zustand an oder aus, " + wo + ": " + name); if (e != null && (e.Owner is RadioButton || e.Owner is Seitenknopf)) Ist(k.GetPattern(PatternInterface.SelectionItem) != null, "Zustand ausgewählt, " + wo + ": " + name); if (e != null && e.Owner is Aufklapper) Ist(k.GetPattern(PatternInterface.ExpandCollapse) != null, "Zustand auf oder zu, " + wo + ": " + name);
                    }
                    lauf(k);
                }
            };
            lauf(p); Ist(zahl > 1, "Baum für Vorleseprogramme gefunden, " + wo); foreach (var d in da.Where(x => x.Value > 1)) Ist(false, "doppelter Name, " + wo + ": " + d.Key + " " + d.Value + "-mal");
            // Was mit Tab erreichbar ist, muss auch in diesem Baum stehen.
            foreach (var z in Ziele(raum).Where(x => !(x is ScrollViewer))) Ist(UIElementAutomationPeer.CreatePeerForElement(z) != null, "im Baum: " + z.GetType().Name + ", " + wo);
        }
        static bool Im(FrameworkElement raum, AutomationPeer p) { var e = p as UIElementAutomationPeer; return e == null || raum == e.Owner || raum.IsAncestorOf(e.Owner) && ((UIElement)e.Owner).IsVisible; }

        // Öffnet jede Nachfrage und schließt sie mit Escape. Alles ist erfunden, nichts wird ausgeführt.
        static void Dialoge(Fenster f, Action<string> pruefe)
        {
            Action<string, string, bool> auf = (knopf, n, zurueck) =>
            {
                Klick(f, knopf); Pumpe(n == "aeltere" ? 400 : 120); var raum = Raum(f); var fokus = FocusManager.GetFocusedElement(f) as Visual; Ist(raum != f.Content, "offen: " + n); if (raum == f.Content) return; Ist(fokus != null && (fokus == raum || raum.IsAncestorOf(fokus)), "Fokus geht hinein: " + n + ", " + Heisst(fokus)); pruefe(n);
                if (!zurueck) return; Ist(f.Taste(Key.Escape, false), "Escape schließt: " + n); Pumpe(120); Ist(Raum(f) == f.Content, "zu: " + n); Ist(Fokus(f) == knopf || AutomationName(f) == knopf, "Fokus zurück: " + n + ", " + Fokus(f) + " statt " + knopf);
            };
            f.Oeffne("Tweaks"); Pumpe(50); foreach (var t in new[] { T("Block location", "Standort sperren"), T("Turn off activity history", "Aktivitätsverlauf ausschalten") }) Klick(f, t);
            auf(T("Apply", "Anwenden"), "nachfrage", true); auf(T("Save as installation package", "Als Installationspaket speichern"), "paket", true); Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Pumpe(80); KlickDetails(f, T("Block location", "Standort sperren")); Pumpe(80); Ist(Details(f, T("Block location", "Standort sperren")).IsChecked == true, "Details im Popup offen"); pruefe("popup"); f.Taste(Key.Escape, false); Pumpe(80); Leere(f); Pumpe(80);
            f.Oeffne("Programme"); Pumpe(50); auf(T("Load profile", "Profil laden"), "profil", true); f.Oeffne("Werkzeuge"); Pumpe(50); auf(T("Check system files: Check", "Systemdateien prüfen: Prüfen"), "werkzeug", true);
            f.Oeffne("Wiederherstellung"); Pumpe(50); if (Da(f, T("Create restore point", "Punkt erstellen"))) auf(T("Create restore point", "Punkt erstellen"), "punkt", true); auf(T("Restore Probe from 25-12-2026 01:02:03", "Probe vom 25-12-2026 01:02:03 laden"), "laden", true); auf(T("Delete Probe from 25-12-2026 01:02:03", "Probe vom 25-12-2026 01:02:03 löschen"), "loeschen", true);
            f.Oeffne("Übersicht"); Pumpe(50); auf(T("Update now", "Jetzt aktualisieren"), "update", true); var version = Alle<Button>(f).Select(x => AutomationProperties.GetName(x)).First(x => x.StartsWith("WUT ")); auf(version, "menue", true); Klick(f, version); auf(T("Older version …", "Ältere Version …"), "aeltere", false); f.Taste(Key.Escape, false); Pumpe(150); Ist(Fokus(f) == version, "Fokus zurück auf der Version: " + Fokus(f));
            f.isoZiel = () => @"C:\ISO\Win11_25H2_WUT.iso"; f.Oeffne("Windows-ISO"); Pumpe(50); auf(T("Create ISO", "ISO erstellen"), "iso", true); f.isoZiel = null;
            var stand = f.isoStand; f.isoStand = null; f.holeKatalog = t => ProbeKatalog(); f.isoOrdner = () => @"C:\Windows"; f.Oeffne("Windows-ISO"); Pumpe(50); auf(T("Download Windows 11", "Windows 11 herunterladen"), "iso-laden", true); f.isoStand = stand;
            f.Oeffne("Windows-ISO"); Pumpe(50); auf(T("Discard the Windows download", "Windows-Download verwerfen"), "iso-verwerfen", true);
            using (var halt = new System.Threading.CancellationTokenSource()) { f.isoHalt = halt; f.Close(); Pumpe(150); Ist(f.IsVisible && Raum(f) != f.Content, "offen: iso-schliessen"); pruefe("iso-schliessen"); Ist(f.Taste(Key.Escape, false) && !halt.IsCancellationRequested, "Escape lädt weiter"); Pumpe(120); Ist(Raum(f) == f.Content, "zu: iso-schliessen"); f.isoHalt = null; }
            using (var weiter = new System.Threading.ManualResetEvent(false))
            {
                var t = f.Fuehre(new List<Posten> { new Posten { K = "x:1", Name = () => "Probe", Art = () => "Probe", Tun = z => { z("Probe"); weiter.WaitOne(20000); } }, new Posten { K = "x:2", Name = () => "Probe 2", Art = () => "Probe", Tun = z => { throw new InvalidOperationException("Probe 42."); } } }, false); Pumpe(150); Ist(!f.Taste(Key.Escape, false) && Raum(f) != f.Content, "Escape bricht eine laufende Änderung nicht ab"); pruefe("laeuft"); weiter.Set(); for (var i = 0; i < 100 && !Steht(f, "Probe 42."); i++) Pumpe(50); Pumpe(100); pruefe("ergebnis"); Klick(f, T("Close", "Schließen")); Pumpe(100);
            }
            for (var i = 0; i < 100 && !f.Bereit; i++) Pumpe(100); f.punkte = new List<Punkt> { new Punkt { Nummer = 2, Name = "Probe", Zeitpunkt = new DateTime(2026, 12, 25, 1, 2, 3) } }; f.OhneLadefehler(); Beispiele(f);
        }
        static string AutomationName(Fenster f) { var e = FocusManager.GetFocusedElement(f) as UIElement; var p = e == null ? null : UIElementAutomationPeer.CreatePeerForElement(e); return p == null ? "" : p.GetName(); }

        // ---------- Platz ----------
        // Nichts Bedienbares ragt aus dem Fenster oder seitlich aus einer Rolle. Was unten heraussteht, muss sich hervorrollen lassen.
        static void Drin(Fenster f, string wo)
        {
            var c = (FrameworkElement)f.Content; var raum = Raum(f);
            foreach (var e in Alle<FrameworkElement>(raum).Where(x => x.IsVisible && x.ActualWidth > 0 && (x is ButtonBase || x is TextBox || x is ComboBox || x is ProgressBar || x is TextBlock && ((TextBlock)x).Text.Trim() != "") && !(x is RepeatButton)))
            {
                FrameworkElement was = e; ScrollContentPresenter s = null; for (DependencyObject o = VisualTreeHelper.GetParent(e); o != null && o != c; o = VisualTreeHelper.GetParent(o)) if ((s = o as ScrollContentPresenter) != null) break;
                if (s != null) { var r = e.TransformToAncestor(s).TransformBounds(new Rect(e.RenderSize)); if (r.Left < -1 || r.Right > s.ActualWidth + 1 || r.Top + s.VerticalOffset < -1 || r.Bottom + s.VerticalOffset > s.ExtentHeight + 1) if (gemeldet.Add("drin" + wo + Heisst(e))) Ist(false, "seitlich oder unten unerreichbar, " + wo + ": " + Heisst(e) + (e is TextBlock ? ((TextBlock)e).Text : "") + " " + r + " in " + s.ActualWidth); if (s.ActualHeight < 24 && s.ExtentHeight > s.ActualHeight + 1 && gemeldet.Add("flach" + wo)) Ist(false, "Rolle zu flach, " + wo + ": " + s.ActualHeight); was = s; }
                var k = Ort(f, was); if ((k.Left < -1 || k.Top < -1 || k.Right > c.ActualWidth + 1 || k.Bottom > c.ActualHeight + 1) && gemeldet.Add("raus" + wo + Heisst(was))) Ist(false, "außerhalb des Fensters, " + wo + ": " + Heisst(was) + " " + k);
            }
        }
        // Die Knöpfe einer Nachfrage liegen frei und lassen sich anklicken.
        static void Knopfreihe(Fenster f, string wo)
        {
            var raum = Raum(f); if (raum == f.Content) return; var l = Alle<Button>(raum).Where(x => x.IsVisible && x.IsEnabled && !Hatrolle(x, raum)).ToList();
            foreach (var b in l) { var r = Ort(f, b); Ist(Oben(f, new Point(r.Left + r.Width / 2, r.Top + r.Height / 2)) == b, "Knopf der Nachfrage sichtbar und anklickbar, " + wo + ": " + Heisst(b) + " " + r); }
            Ist(l.Count > 0 || wo.EndsWith("menue"), "Nachfrage hat einen Knopf, " + wo);
        }
        static bool Hatrolle(DependencyObject x, DependencyObject bis) { for (; x != null && x != bis; x = VisualTreeHelper.GetParent(x)) if (x is ScrollViewer) return true; return false; }

        // Kurzinfo und Kontextmenü sind eigene Fenster und müssen die Größe selbst übernehmen.
        static void Eigene(Fenster f, string stil, Func<string, string> datei)
        {
            foreach (var g in new[] { 80, 100, 200 })
            {
                f.StelleGroesse(g, false); f.Oeffne("Programme"); Pumpe(80); var t = new ToolTip { Content = T("Check for updates", "Nach Updates suchen"), PlacementTarget = Suchknopf(f), IsOpen = true }; Pumpe(120); var b = Alle<Border>(t).First(); Ist(Math.Abs(b.LayoutTransform.Value.M11 - g / 100.0) < .001 && Farbton(b.Background) == Farbton((Brush)f.Resources["Hoch"]), "Kurzinfo in der Größe " + g + ": " + b.LayoutTransform.Value.M11); t.IsOpen = false;
                var feld = Alle<TextBox>(f).First(x => x.IsVisible); var m = feld.ContextMenu; Ist(m != null, "Suchfeld mit eigenem Kontextmenü"); if (m == null) continue; m.PlacementTarget = feld; m.IsOpen = true; Pumpe(150); b = Alle<Border>(m).First(); Ist(Math.Abs(b.LayoutTransform.Value.M11 - g / 100.0) < .001 && Farbton(b.Background) == Farbton((Brush)f.Resources["Hoch"]), "Kontextmenü in der Größe " + g);
                Ist(Alle<TextBlock>(m).Select(x => x.Text).SequenceEqual(new[] { T("Cut", "Ausschneiden"), T("Copy", "Kopieren"), T("Paste", "Einfügen"), T("Select all", "Alles auswählen") }), "Kontextmenü in der richtigen Sprache"); if (g == 200) { var r = new RenderTargetBitmap((int)m.ActualWidth, (int)m.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(m); Sichere(r, datei(stil + "-kontextmenue")); } m.IsOpen = false; Pumpe(50);
            }
            // Auch die aufgeklappte Auswahl ist ein eigenes Fenster.
            var stand = f.isoStand; f.isoStand = null; f.holeKatalog = t => ProbeKatalog(); f.isoOrdner = () => @"C:\Windows";
            foreach (var g in new[] { 80, 100, 200 })
            {
                f.StelleGroesse(g, false); f.Oeffne("Windows-ISO"); Pumpe(80); Klick(f, T("Download Windows 11", "Windows 11 herunterladen")); Pumpe(150); var l = Alle<ComboBox>(f).First(x => x.IsVisible); l.Focus(); l.IsDropDownOpen = true; Pumpe(200);
                var e = (ComboBoxItem)l.ItemContainerGenerator.ContainerFromIndex(l.SelectedIndex); Ist(e != null && e.IsVisible, "Auswahl aufgeklappt, " + g); if (e != null) { var hoch = e.PointToScreen(new Point(0, e.ActualHeight)).Y - e.PointToScreen(new Point()).Y; var soll = l.PointToScreen(new Point(0, e.ActualHeight)).Y - l.PointToScreen(new Point()).Y; Ist(Math.Abs(hoch - soll) < 1.5, "Auswahl in der Größe " + g + ": " + hoch + " statt " + soll); DependencyObject w = e; while (VisualTreeHelper.GetParent(w) != null) w = VisualTreeHelper.GetParent(w); var liste = (FrameworkElement)w; if (g != 80) { var r = new RenderTargetBitmap((int)liste.ActualWidth, (int)liste.ActualHeight, 96, 96, PixelFormats.Pbgra32); r.Render(liste); Sichere(r, datei(stil + "-auswahl-" + g)); } }
                Ist(f.Taste(Key.Escape, false) && !l.IsDropDownOpen, "Escape schließt die Auswahl"); Pumpe(80); f.Taste(Key.Escape, false); Pumpe(120);
            }
            f.isoStand = stand; f.StelleGroesse(100, false);
        }
        // Rahmen bleiben in jeder Größe scharf.
        static void Scharf(Fenster f, string stil)
        {
            Bildschirm(f, new Size(2560, 1400)); f.Oeffne("Wiederherstellung");
            foreach (var g in Zugang.Stufen)
            {
                f.StelleGroesse(g, false); f.Width = 1240 * Math.Max(1, g / 100.0); f.Height = 800 * Math.Max(1, g / 100.0); Pumpe(120); var bild = Rendere(f); var k = Alle<Button>(f).First(x => x.IsVisible && AutomationProperties.GetName(x) == T("Delete Probe from 25-12-2026 01:02:03", "Probe vom 25-12-2026 01:02:03 löschen"));
                var r = k.TransformToAncestor(f).TransformBounds(new Rect(k.RenderSize)); var o = ((Visual)f.Content).TransformToAncestor(f).Transform(new Point()); r.Offset(-o.X, -o.Y); var y = (int)(r.Top + r.Height / 2); var reihe = new List<string>(); for (var x = (int)Math.Round(r.Left) - 4; x < (int)Math.Round(r.Left) + 6; x++) { var p = new byte[4]; bild.CopyPixels(new Int32Rect(x, y, 1, 1), p, 4, 0); reihe.Add(p[2].ToString("x2") + p[1].ToString("x2") + p[0].ToString("x2")); }
                var rand = Farbton((Brush)f.Resources["KnRand"]).ToString().Substring(3).ToLower(); var aussen = reihe[0]; var innen = reihe.Last(); var i = reihe.FindIndex(x => x != aussen); var misch = reihe.Count(x => x != aussen && x != innen && x != rand); var voll = reihe.Count(x => x == rand);
                // Die Linie beginnt genau auf einem Pixel. Zwischenstufen (125 %) laufen innen in höchstens einem Pixel aus, unter 100 % ist sie ein Pixel breit und etwas schwächer.
                Ist(i >= 3 && i <= 5 && (g < 100 ? voll == 0 && misch == 1 : reihe[i] == rand && voll == g / 100 && misch <= (g % 100 == 0 ? 0 : 1)), "scharfer Rahmen bei " + g + " %: " + string.Join(" ", reihe) + ", Rahmen " + rand);
            }
            f.StelleGroesse(100, false); f.Width = 1240; f.Height = 800;
        }

        // ---------- Farben, wie sie wirklich dastehen ----------
        static void Textfarben(Fenster f, double soll, string wo) { Textfarben((FrameworkElement)Raum(f), f.Background, soll, wo); }
        static void Textfarben(FrameworkElement raum, Brush grundFenster, double soll, string wo)
        {
            raum.UpdateLayout();
            foreach (var e in Alle<FrameworkElement>(raum).Where(x => x.IsVisible && x.IsEnabled && x.ActualWidth > 0))
            {
                var t = e as TextBlock; var pfad = e as System.Windows.Shapes.Path; if (t == null && pfad == null || t != null && t.Text.Trim() == "") continue; var farbe = (t != null ? t.Foreground : pfad.StrokeThickness > 0 && pfad.Stroke != null ? pfad.Stroke : pfad.Fill) as SolidColorBrush; if (farbe == null) continue;
                double deckt = 1; Color? grund = null; for (DependencyObject o = e; o != null; o = VisualTreeHelper.GetParent(o)) { var u = o as UIElement; if (u != null && grund == null) deckt *= u.Opacity; var b = (o is Border ? ((Border)o).Background : o is Panel ? ((Panel)o).Background : null) as SolidColorBrush; if (b != null && b.Color.A == 255 && b.Opacity == 1) { grund = b.Color; break; } }
                var g = grund ?? Farbton(grundFenster); var v = farbe.Color; if (deckt < 1) v = Color.FromRgb((byte)(v.R * deckt + g.R * (1 - deckt)), (byte)(v.G * deckt + g.G * (1 - deckt)), (byte)(v.B * deckt + g.B * (1 - deckt)));
                var w = Zugang.Kontrast(v, g); var s = t == null ? 3 : t is StummerText ? 4.5 : soll; Ist(w >= s, "Kontrast im Fenster, " + wo + ": " + (t == null ? "Zeichen" : "„" + t.Text + "“") + " " + v + " auf " + g + " " + w.ToString("0.00"));
            }
        }

        static RenderTargetBitmap Rendere(Window f)
        {
            var c = (FrameworkElement)f.Content; var s = c.LayoutTransform.Value.M11; int b = (int)Math.Round(c.ActualWidth * s), h = (int)Math.Round(c.ActualHeight * s); var r = new RenderTargetBitmap(b, h, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var z = d.RenderOpen()) z.DrawRectangle(f.Background, null, new Rect(0, 0, b, h)); r.Render(d); r.Render(c); return r;
        }
        static void Sichere(BitmapSource b, string datei) { var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(datei)) p.Save(s); }
        static void KnipsGross(Window f, string datei) { Sichere(Rendere(f), datei); }

        // Das Setup: Namen, Tastatur, Farben und Fokus auf der Seite, die gerade offen ist.
        static void Setupzugang(SetupFenster f, string wo)
        {
            Namen(f, "setup-" + wo); Kreis(f, "setup-" + wo, true); Textfarben((FrameworkElement)f.Content, f.Background, 4.5, "setup-" + wo); var h = Alle<TextBlock>(f).Count(x => x.IsVisible && AutomationProperties.GetHeadingLevel(x) == AutomationHeadingLevel.Level1); Ist(h == 1, "eine Überschrift im Setup, " + wo + ": " + h);
        }
    }
}
