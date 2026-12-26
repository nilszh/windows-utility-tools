// Größe, Kontrast, Animationen, Fokus und was Vorleseprogramme brauchen.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace WinUtilityTools
{
    // Ein Teil des Fensters, den Vorleseprogramme mit Namen kennen: Menü, Auftrag, Dialog.
    public class Bereich : Grid
    {
        readonly AutomationControlType art;
        public Bereich(AutomationControlType art) { this.art = art; }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Vorleser(this); }
        class Vorleser : FrameworkElementAutomationPeer
        {
            public Vorleser(Bereich b) : base(b) { }
            protected override string GetClassNameCore() { return "Bereich"; }
            protected override AutomationControlType GetAutomationControlTypeCore() { return ((Bereich)Owner).art; }
            protected override bool IsControlElementCore() { return true; }
            protected override bool IsContentElementCore() { return true; }
        }
    }
    // Schmuck: Der Name steht daneben, Vorleseprogramme sollen ihn nicht doppelt nennen.
    public class StummesBild : Image { protected override AutomationPeer OnCreateAutomationPeer() { return null; } }
    public class StummerText : TextBlock { protected override AutomationPeer OnCreateAutomationPeer() { return null; } }

    public static class Zugang
    {
        internal static readonly int[] Stufen = { 80, 90, 100, 110, 125, 150, 175, 200 };
        internal static bool Ruhig; // Animationen immer aus
        internal static Func<ModifierKeys> Tasten = () => Keyboard.Modifiers; // Tests drücken hier Strg.
        // Farben des Kontrastdesigns von Windows: Grund, Text, Auswahl, Text auf der Auswahl. null, wenn keins aktiv ist. Tests setzen hier etwas anderes ein.
        internal static Func<Color[]> Systemfarben = () => SystemParameters.HighContrast ? new[] { SystemColors.WindowColor, SystemColors.WindowTextColor, SystemColors.HighlightColor, SystemColors.HighlightTextColor } : null;

        internal static int LiesGroesse(string s) { int n; return int.TryParse(s, out n) && Stufen.Contains(n) ? n : 100; }
        internal static int Naechste(int jetzt, int richtung) { return richtung > 0 ? Stufen.Where(s => s > jetzt).DefaultIfEmpty(Stufen.Last()).First() : Stufen.Where(s => s < jetzt).DefaultIfEmpty(Stufen[0]).Last(); }
        // Strg + Plus und Minus: 1 und -1, Strg + 0: 0, sonst null. Mit Alt nie, das ist AltGr.
        internal static int? Richtung(Key k, ModifierKeys m)
        {
            if ((m & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != ModifierKeys.Control) return null;
            return k == Key.OemPlus || k == Key.Add ? 1 : k == Key.OemMinus || k == Key.Subtract ? -1 : k == Key.D0 || k == Key.NumPad0 ? 0 : (int?)null;
        }

        static double Licht(byte b) { var x = b / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); }
        internal static double Helligkeit(Color c) { return .2126 * Licht(c.R) + .7152 * Licht(c.G) + .0722 * Licht(c.B); }
        internal static double Kontrast(Color a, Color b) { var x = Helligkeit(a); var y = Helligkeit(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }

        // ---------- Meldungen für Vorleseprogramme ----------
        internal static Action<string> Gesagt = s => { }; // Tests hören hier mit.
        // Setzt den Text eines Live-Bereichs und meldet ihn, wenn er sich geändert hat. WPF meldet das nicht von selbst.
        internal static void Sag(TextBlock t, string s) { if (t.Text == s) return; t.Text = s; Melde(t); }
        internal static void Melde(TextBlock t)
        {
            // Erst wenn der Text im Fenster steht, findet ihn das Vorleseprogramm.
            t.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!t.IsVisible || t.Text.Trim() == "") return;
                Gesagt(t.Text); if (!AutomationPeer.ListenerExists(AutomationEvents.LiveRegionChanged)) return;
                var p = UIElementAutomationPeer.CreatePeerForElement(t); if (p != null) p.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }), DispatcherPriority.Loaded);
        }
        // Für Ergebnisse, die nicht als eigener Text dastehen.
        internal static void Ansage(Window f, string s)
        {
            Gesagt(s); var p = UIElementAutomationPeer.CreatePeerForElement(f);
            if (p != null) p.RaiseNotificationEvent(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.MostRecent, s, "WUT");
        }

        // ---------- Windows ----------
        [StructLayout(LayoutKind.Sequential)] struct Flaeche { public int Links, Oben, Rechts, Unten; }
        [StructLayout(LayoutKind.Sequential)] struct Schirm { public int Laenge; public Flaeche Ganz, Arbeit; public int Art; }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr f, int art);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfoW(IntPtr m, ref Schirm s);

        // Der freie Platz auf dem Bildschirm, auf dem das Fenster liegt, ohne Taskleiste.
        internal static Rect Arbeitsflaeche(Window f)
        {
            var q = PresentationSource.FromVisual(f) as HwndSource; var s = new Schirm { Laenge = Marshal.SizeOf(typeof(Schirm)) };
            if (q == null || q.CompositionTarget == null || !GetMonitorInfoW(MonitorFromWindow(q.Handle, 2), ref s)) return SystemParameters.WorkArea;
            var m = q.CompositionTarget.TransformFromDevice; return new Rect(m.Transform(new Point(s.Arbeit.Links, s.Arbeit.Oben)), m.Transform(new Point(s.Arbeit.Rechts, s.Arbeit.Unten)));
        }

        // „farben“ nach einem Wechsel von Design oder Kontrast, „platz“ nach einem Wechsel des Bildschirms.
        internal static void Horche(Window f, Action farben, Action platz)
        {
            f.SourceInitialized += (o, e) => HwndSource.FromHwnd(new WindowInteropHelper(f).Handle).AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool fertig) =>
            {
                // WM_SYSCOLORCHANGE, WM_SETTINGCHANGE, WM_THEMECHANGED. WPF erneuert seine eigenen Werte bei denselben Nachrichten, deshalb erst danach.
                if (m == 0x15 || m == 0x1A || m == 0x31A) f.Dispatcher.BeginInvoke(farben, DispatcherPriority.Background);
                // WM_SETTINGCHANGE (Taskleiste), WM_DISPLAYCHANGE, WM_EXITSIZEMOVE, WM_DPICHANGED
                if (m == 0x1A || m == 0x7E || m == 0x232 || m == 0x2E0) f.Dispatcher.BeginInvoke(platz, DispatcherPriority.Background);
                return IntPtr.Zero;
            });
        }
    }

    public partial class Fenster
    {
        const double Breit = 1240, Hoch = 800, SchmalstesB = 820, NiedrigstesH = 520;
        int groesse = 100; bool kontrast, fokusStark; string systemfarben; int radRest;
        internal int Stufe { get { return groesse; } }
        internal Func<Rect> arbeitsflaeche = null; // Tests setzen hier kleine Bildschirme ein.
        // Neben dem Menü ist kaum Platz. Das gibt es nur, wenn die Größe den Bildschirm sprengen würde.
        bool Eng { get { return alles.ActualWidth > 0 && alles.ActualWidth < 790; } }

        internal static string Prozent(int n) { return Sprache.T(n + "%", n + " %"); }

        void LiesZugang()
        {
            groesse = Zugang.LiesGroesse(Merker.Lies(Einstellungen, "Groesse")); kontrast = Merker.Lies(Einstellungen, "Kontrast") == "an";
            Zugang.Ruhig = Merker.Lies(Einstellungen, "Animationen") == "aus"; fokusStark = Merker.Lies(Einstellungen, "Fokusrahmen") == "stark";
        }

        internal void StelleGroesse(int n, bool merken)
        {
            groesse = n; if (merken) Merker.Schreib(Einstellungen, "Groesse", n.ToString());
            Vergroessere(); PasseFenster(false);
            if (seite == "Einstellungen") Zeichne();
            if (merken) Melde(Sprache.T("Size: " + Prozent(n), "Größe: " + Prozent(n)) + (n == 100 ? "" : Sprache.T(". Ctrl + 0 goes back to 100%.", ". Strg + 0 stellt 100 % ein.")));
        }
        void Vergroessere()
        {
            var z = new ScaleTransform(groesse / 100.0, groesse / 100.0); z.Freeze(); Resources["Zoom"] = z; // Kurzinfos und das Kontextmenü sind eigene Fenster und holen es sich von hier.
            alles.LayoutTransform = groesse == 100 ? Transform.Identity : z;
            // Zwischen den Pixeln wären Linien und Schrift unscharf.
            alles.SnapsToDevicePixels = groesse != 100; TextOptions.SetTextFormattingMode(this, groesse == 100 ? TextFormattingMode.Display : TextFormattingMode.Ideal);
        }

        // Kleinste Größe und Lage richten sich nach dem Bildschirm. Ein Fenster außerhalb davon bleibt, wo es ist.
        internal void PasseFenster(bool start, bool kappen = false)
        {
            var a = arbeitsflaeche != null ? arbeitsflaeche() : Zugang.Arbeitsflaeche(this); var s = groesse / 100.0;
            MinWidth = Math.Min(SchmalstesB * s, a.Width); MinHeight = Math.Min(NiedrigstesH * s, a.Height);
            if (start) { Width = Math.Min(Breit * Math.Max(1, s), a.Width); Height = Math.Min(Hoch * Math.Max(1, s), a.Height); return; }
            if (WindowState != WindowState.Normal || !IsLoaded) return;
            var da = a.IntersectsWith(new Rect(Left, Top, ActualWidth, ActualHeight)); double b = Math.Max(Width, MinWidth), h = Math.Max(Height, MinHeight); if (kappen && da) { b = Math.Min(b, a.Width); h = Math.Min(h, a.Height); }
            if (b == Width && h == Height) return;
            // Nur wenn sich die Größe ändert, rückt es ganz auf den Bildschirm. Wer es über den Rand geschoben hat, meint das so.
            Width = b; Height = h; if (da) { Left = Math.Max(a.Left, Math.Min(Left, a.Right - b)); Top = Math.Max(a.Top, Math.Min(Top, a.Bottom - h)); }
        }

        // Wenn Windows ein Kontrastdesign ein- oder ausschaltet, zeichnet sich das Fenster neu.
        void SystemGeaendert() { var s = Systemstand(); if (s != systemfarben) StilAnwenden(); }
        static string Systemstand() { var s = Zugang.Systemfarben(); return s == null ? "" : string.Join(" ", s); }

        internal void StelleZugang(bool? neuerKontrast, bool? ruhig, bool? stark, bool merken)
        {
            kontrast = neuerKontrast ?? kontrast; Zugang.Ruhig = ruhig ?? Zugang.Ruhig; fokusStark = stark ?? fokusStark;
            if (merken) { Merker.Schreib(Einstellungen, "Kontrast", kontrast ? "an" : "aus"); Merker.Schreib(Einstellungen, "Animationen", Zugang.Ruhig ? "aus" : "windows"); Merker.Schreib(Einstellungen, "Fokusrahmen", fokusStark ? "stark" : "normal"); }
            Drehe(suchZeichen, false); StilAnwenden();
        }

        void Rad(MouseWheelEventArgs e)
        {
            if (Zugang.Tasten() != ModifierKeys.Control) return;
            e.Handled = true; Raddrehung(e.Delta);
        }
        // Feine Räder und Touchpads melden viele kleine Schritte.
        internal void Raddrehung(int d) { radRest += d; for (; Math.Abs(radRest) >= 120; radRest -= Math.Sign(radRest) * 120) Schritt(Math.Sign(radRest)); }
        internal void Schritt(int richtung) { StelleGroesse(richtung == 0 ? 100 : Zugang.Naechste(groesse, richtung), true); }

        // ---------- Fokus ----------
        // Dasselbe Bedienelement nach dem Neuzeichnen: gleiche Art und Kennung oder gleicher Name.
        static Control Finde(DependencyObject wo, Control alt)
        {
            if (alt == null) return null;
            return Steuerelemente(wo).FirstOrDefault(x => x.GetType() == alt.GetType() && x.IsEnabled && x.IsVisible && x.Focusable && (alt.Uid != "" ? x.Uid == alt.Uid : Benannt(x) == Benannt(alt)));
        }
        Control FokusIn(Visual wo) { var c = FocusManager.GetFocusedElement(this) as Control; return c != null && wo.IsAncestorOf(c) ? c : null; }

        // F6 wechselt zwischen Menü, Seite und Auftrag, wie in vielen Windows-Programmen.
        internal bool NaechsterBereich(bool zurueck)
        {
            if (decke.Visibility == Visibility.Visible || menue.Visibility == Visibility.Visible) return false;
            var orte = new List<FrameworkElement> { links, rolle }; if (schwebe.IsVisible && popup.IsEnabled) orte.Add(schwebe);
            var c = FocusManager.GetFocusedElement(this) as Visual; var hier = c == null ? -1 : orte.FindIndex(x => x == c || x.IsAncestorOf(c)); if (hier < 0 && zurueck) hier = 0;
            for (int i = 1; i <= orte.Count; i++)
            {
                var ziel = orte[((hier + (zurueck ? -i : i)) % orte.Count + orte.Count) % orte.Count];
                if (ziel == links ? navHier.Focus() || Hat(links) : ziel == schwebe ? popupKopf.Focus() || Hat(schwebe) : inhalt.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)) || rolle.Focus() || Hat(rolle)) return true;
            }
            return true;
        }
        bool Hat(FrameworkElement x) { var c = FocusManager.GetFocusedElement(this) as Visual; return c != null && (x == c || x.IsAncestorOf(c)); }

        // Eingabefeld mit eigenem Kontextmenü. Das von Windows folgt weder der Größe noch den Farben.
        internal static TextBox Feld(string text, string name)
        {
            var t = new TextBox { Text = text }; AutomationProperties.SetName(t, name); var m = new ContextMenu();
            foreach (var x in new[] { Tuple.Create(ApplicationCommands.Cut, Sprache.T("Cut", "Ausschneiden")), Tuple.Create(ApplicationCommands.Copy, Sprache.T("Copy", "Kopieren")), Tuple.Create(ApplicationCommands.Paste, Sprache.T("Paste", "Einfügen")), Tuple.Create(ApplicationCommands.SelectAll, Sprache.T("Select all", "Alles auswählen")) })
                m.Items.Add(new MenuItem { Command = x.Item1, Header = x.Item2, CommandTarget = t });
            t.ContextMenu = m; return t;
        }

        // ---------- Einstellungen ----------
        void Groessenwahl(Func<string, string, string, bool, FrameworkElement, Action, RadioButton> wahl, Func<string, UIElement> dazu)
        {
            var i = Abschnitt(inhalt, Sprache.T("Size", "Größe"));
            i.Children.Add(dazu(Sprache.T("Comes on top of the scaling in Windows. Also with Ctrl + plus, Ctrl + minus, or Ctrl + mouse wheel. Ctrl + 0 always goes back to 100%.", "Kommt zur Skalierung von Windows dazu. Geht auch mit Strg + Plus, Strg + Minus oder Strg + Mausrad. Strg + 0 stellt immer 100 % ein.")));
            i.Children.Add(Gitter(Zugang.Stufen.Select(n => (UIElement)wahl("groesse", Prozent(n), null, groesse == n, null, () => StelleGroesse(n, true))), 125));
        }
        void Zugangswahl()
        {
            var i = Abschnitt(inhalt, Sprache.T("Accessibility", "Barrierefreiheit")); var system = Zugang.Systemfarben() != null;
            Action<string, string, bool, bool, Action<bool>> dazu = (name, text, an, geht, tu) =>
            {
                var s = new CheckBox { Style = (Style)FindResource("Schalter"), IsChecked = an, IsEnabled = geht, Margin = new Thickness(10, 0, 0, 0) }; AutomationProperties.SetName(s, name); AutomationProperties.SetHelpText(s, text);
                s.Click += (o, e) => tu(s.IsChecked == true); i.Children.Add(Karte(Zeile(null, name, text, 0, false, s)));
            };
            dazu(Sprache.T("High contrast", "Hoher Kontrast"), system ? Sprache.T("A contrast theme is on in Windows. WUT uses its colors.", "In Windows ist ein Kontrastdesign an. WUT benutzt dessen Farben.") : Sprache.T("Stronger colors for text, borders, and icons", "Kräftigere Farben für Schrift, Rahmen und Symbole"), kontrast || system, !system, w => StelleZugang(w, null, null, true));
            dazu(Sprache.T("Always turn off animations", "Animationen immer ausschalten"), Sprache.T("Otherwise WUT follows the setting in Windows.", "Sonst richtet sich WUT nach der Einstellung in Windows."), Zugang.Ruhig, true, w => StelleZugang(null, w, null, true));
            dazu(Sprache.T("Strong focus frame", "Deutlicher Fokusrahmen"), Sprache.T("Shows more clearly where you are when you use the keyboard. F6 moves between menu, page, and queued changes.", "Zeigt beim Bedienen mit der Tastatur klarer, wo du bist. F6 wechselt zwischen Menü, Seite und vorgemerkten Änderungen."), fokusStark, true, w => StelleZugang(null, null, w, true));
        }
    }
}
