// Das Fenster von Setup und Deinstallation. Farben und Bausteine kommen aus WUT.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace WinUtilityTools
{
    public class SetupFenster : Window
    {
        readonly Angaben angaben; readonly StackPanel inhalt = new StackPanel(), knoepfe = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        readonly TextBlock unterzeile = Fenster.Text("", "Leise", false, "FsKlein"); readonly Button sprache; readonly Bereich flaeche = new Bereich(AutomationControlType.Group) { FocusVisualStyle = null };
        Action seite; string ordner, fertigIn; bool desktop, daten, starten = true, bleibt, laeuft; Exception fehler;
        internal int Ergebnis = Code.Abgebrochen;
        internal bool Beschaeftigt { get { return laeuft; } }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr f, int a, ref int w, int n);

        public static int Zeige(Angaben a)
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var f = new SetupFenster(a); app.Run(f); return f.Ergebnis;
        }

        public SetupFenster(Angaben a)
        {
            angaben = a; Width = Math.Min(640, SystemParameters.WorkArea.Width); Height = Math.Min(520, SystemParameters.WorkArea.Height); ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Json.Ressource("Stil.xaml"))); Faerbe();
            Fenster.Farbe(this, BackgroundProperty, "Bg"); Fenster.Farbe(this, ForegroundProperty, "Text"); SetResourceReference(FontFamilyProperty, "Schrift"); SetResourceReference(FontSizeProperty, "Fs");
            ordner = a.Ordner ?? Einrichtung.Vorhanden ?? Einrichtung.Standard; desktop = Einrichtung.DesktopVorwahl;

            var kopf = new DockPanel { Margin = new Thickness(28, 22, 28, 18), LastChildFill = false };
            sprache = new Button { Style = (Style)FindResource("Link"), VerticalAlignment = VerticalAlignment.Top }; DockPanel.SetDock(sprache, Dock.Right); sprache.Click += (o, e) => { Sprache.Deutsch = !Sprache.Deutsch; Zeichne(); }; kopf.Children.Add(sprache);
            kopf.Children.Add(Fenster.Zeichen(44)); var n = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; var name = Fenster.Text(Projekt.Name, "Text", true); name.FontSize = 19; n.Children.Add(name); n.Children.Add(unterzeile); kopf.Children.Add(n);
            var unten = new Border { Child = knoepfe, Padding = new Thickness(28, 14, 28, 16), BorderThickness = new Thickness(0, 1, 0, 0) }; Fenster.Farbe(unten, Border.BorderBrushProperty, "Rand"); Fenster.Farbe(unten, Border.BackgroundProperty, "Fl");
            var d = new DockPanel(); DockPanel.SetDock(kopf, Dock.Top); DockPanel.SetDock(unten, Dock.Bottom); d.Children.Add(kopf); d.Children.Add(unten);
            flaeche.Children.Add(inhalt); // hält den Fokus, solange es keinen Knopf gibt
            var rolle = new ScrollViewer { Content = flaeche, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, FocusVisualStyle = (Style)FindResource("FokusInnen"), Padding = new Thickness(28, 6, 28, 12) }; AutomationProperties.SetName(rolle, "Setup"); rolle.ScrollChanged += (o, e) => rolle.Focusable = rolle.ScrollableHeight > 0; // lässt sich dann mit den Pfeiltasten rollen
            d.Children.Add(rolle); Content = d;

            SourceInitialized += (o, e) => Titelleiste(); Zugang.Horche(this, Faerbe, () => { });
            Loaded += (o, e) => FokusSetzen();
            Closing += (o, e) => { if (laeuft) e.Cancel = true; }; // mitten im Kopieren nicht abbrechen
            if (a.Weg) { ordner = Einrichtung.Ziel(a.Ordner); seite = SeiteWeg; } else seite = SeiteStart;
            Zeichne();
        }

        // Immer dunkel, außer ein Kontrastdesign von Windows gibt etwas anderes vor.
        void Faerbe() { Fenster.Faerbe(Resources, "technik", true, "Türkis"); Titelleiste(); }
        void Titelleiste() { var h = new WindowInteropHelper(this).Handle; int an = Zugang.Helligkeit(((SolidColorBrush)Resources["Bg"]).Color) < .18 ? 1 : 0; if (h != IntPtr.Zero) DwmSetWindowAttribute(h, 20, ref an, 4); }

        // Mit der Seite verschwindet der Knopf, der den Fokus hatte. Er geht auf den wichtigsten neuen Knopf, aber nie auf einen, der etwas entfernt.
        void Gehe(Action s) { seite = s; Zeichne(); FokusSetzen(); Zugang.Ansage(this, titel); }
        void FokusSetzen()
        {
            if (!IsLoaded) return; var l = knoepfe.Children.OfType<Button>().ToList(); knoepfe.UpdateLayout();
            flaeche.Focusable = l.Count == 0; if (l.Count == 0) flaeche.Focus(); else (l.FirstOrDefault(b => b.IsDefault) ?? l[0]).Focus();
        }
        string titel = "";
        void Zeichne()
        {
            Language = XmlLanguage.GetLanguage(Sprache.Kultur.Name);
            Title = angaben.Weg ? Sprache.T("Uninstall " + Projekt.Name, Projekt.Name + " deinstallieren") : Projekt.Name + " Setup";
            unterzeile.Text = (angaben.Weg ? Sprache.T("Uninstall", "Deinstallieren") : "Setup, Version " + Einrichtung.Version);
            sprache.Content = Sprache.Deutsch ? "English" : "Deutsch"; sprache.Visibility = laeuft ? Visibility.Collapsed : Visibility.Visible;
            inhalt.Children.Clear(); knoepfe.Children.Clear(); seite();
        }

        // ---------- Bausteine ----------
        void Titel(string s) { titel = s; AutomationProperties.SetName(flaeche, s); var t = Fenster.Text(s, "Text", true); t.FontSize = 22; t.Margin = new Thickness(0, 0, 0, 8); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level1); inhalt.Children.Add(t); }
        void Absatz(string s) { var t = Fenster.Text(s); t.Margin = new Thickness(0, 0, 0, 12); inhalt.Children.Add(t); }
        void Leise(string s) { inhalt.Children.Add(Fenster.Hinweis(s)); }
        Button Knopf(string s, Action a, string art = null) { var b = new Button { Content = s, Margin = new Thickness(8, 0, 0, 0) }; if (art != null) b.Style = (Style)FindResource(art); b.Click += (o, e) => a(); return b; }
        // Der letzte ist der wichtigste, die Eingabetaste löst ihn aus, wenn er nichts entfernt. Escape schließt.
        void Knoepfe(Button nein, Button ja) { if (nein != null) { nein.IsCancel = true; knoepfe.Children.Add(nein); } ja.IsDefault = ja.Style != FindResource("HauptWeg"); if (nein == null) ja.IsCancel = true; knoepfe.Children.Add(ja); }
        CheckBox Haken(string s, bool an, Action<bool> tu, string art = "ZeileHaken")
        {
            var c = new CheckBox { Style = (Style)FindResource(art), IsChecked = an, Content = Fenster.Text(s) }; AutomationProperties.SetName(c, s);
            c.Click += (o, e) => tu(c.IsChecked == true); inhalt.Children.Add(c); return c;
        }

        // ---------- Installieren ----------
        void SeiteStart()
        {
            var da = Einrichtung.Vorhanden; Version alt = da == null ? null : Aktualisierung.LiesVersion(Einrichtung.VorhandeneVersion); var neu = Einrichtung.Version;
            Titel(da == null ? Sprache.T("Install WUT", "WUT installieren") : alt == null || alt == neu ? Sprache.T("Install WUT again", "WUT neu installieren") : alt < neu ? Sprache.T("Update WUT", "WUT aktualisieren") : Sprache.T("Go back to an older version", "Zu einer älteren Version wechseln"));
            Absatz(da == null ? Sprache.T("Programs, tweaks, and driver pages for Windows 11 in one window. WUT works with administrator rights, so its folder is protected against changes by others.", "Programme, Tweaks und Treiberseiten für Windows 11 in einem Fenster. WUT arbeitet mit Adminrechten, deshalb wird sein Ordner vor Änderungen durch andere geschützt.")
                : Sprache.T("Installed: ", "Installiert: ") + (alt == null ? "?" : alt.ToString()) + Sprache.T(". This setup: ", ". Dieses Setup: ") + neu + Sprache.T(". Your settings, history, and backups are kept.", ". Einstellungen, Verlauf und Sicherungen bleiben erhalten."));
            var l = Fenster.Text(Sprache.T("Folder", "Ordner"), "Text", true); l.Margin = new Thickness(0, 4, 0, 6); inhalt.Children.Add(l);
            var feld = Fenster.Feld(ordner, Sprache.T("Folder", "Ordner")); feld.IsEnabled = da == null; feld.TextChanged += (o, e) => ordner = feld.Text;
            var z = new DockPanel { Margin = new Thickness(0, 0, 0, 14) }; if (da == null) { var w = Knopf(Sprache.T("Browse …", "Durchsuchen …"), () => Waehle(feld)); DockPanel.SetDock(w, Dock.Right); z.Children.Add(w); } z.Children.Add(feld); inhalt.Children.Add(z);
            Haken(Sprache.T("Create a desktop icon", "Symbol auf dem Desktop anlegen"), desktop, w => desktop = w);
            var einzeln = Einrichtung.Einzelne; if (da == null && einzeln != null) Leise(Sprache.T("There is also a WUT that you started through PowerShell, in " + einzeln + ". It stays there, and both use the same settings.", "Es gibt schon eine WUT, die du über PowerShell gestartet hast, in " + einzeln + ". Sie bleibt dort, und beide benutzen dieselben Einstellungen."));
            Knoepfe(Knopf(Sprache.T("Cancel", "Abbrechen"), Close), Knopf(da == null ? Sprache.T("Install", "Installieren") : alt != null && alt < neu ? Sprache.T("Update", "Aktualisieren") : Sprache.T("Replace", "Ersetzen"), () => { var x = Arbeite(SeiteStart, m => fertigIn = Einrichtung.Installiere(ordner, desktop, m), SeiteFertig); }, "Haupt"));
        }
        void Waehle(TextBox feld)
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = Sprache.T("Where should WUT be installed? A folder for it is created there.", "Wo soll WUT installiert werden? Dort entsteht ein eigener Ordner."), SelectedPath = Directory.Exists(ordner) ? ordner : Path.GetDirectoryName(Einrichtung.Standard) })
                if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) feld.Text = Darin(d.SelectedPath);
        }
        // Wer einen vorhandenen Ordner wählt, meint meist den Ort dafür.
        internal static string Darin(string gewaehlt) { return Path.GetFileName(gewaehlt).Equals(Projekt.Name, StringComparison.OrdinalIgnoreCase) ? gewaehlt : Path.Combine(gewaehlt, Projekt.Name); }

        void SeiteFertig()
        {
            Titel(Sprache.T("WUT is installed", "WUT ist installiert")); Absatz(Sprache.T("You can find it in the Start menu. New versions are offered in WUT itself, so you don't need this setup again.", "Du findest es im Startmenü. Neue Versionen bietet WUT selbst an, dieses Setup brauchst du dafür nicht mehr."));
            Haken(Sprache.T("Start WUT now", "WUT jetzt starten"), starten, w => starten = w);
            Leise(Sprache.T("To remove WUT, open “Installed apps” in Windows Settings.", "Entfernen kannst du WUT in Windows unter „Installierte Apps“."));
            Knoepfe(null, Knopf(Sprache.T("Finish", "Fertig"), () => { if (starten) Starte(Path.Combine(fertigIn, Installation.ExeName)); Close(); }, "Haupt"));
        }
        // Das Setup hat schon Adminrechte, deshalb fragt Windows hier nicht noch einmal.
        internal Action<string> Starte = exe => { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) })) { } };

        // ---------- Deinstallieren ----------
        void SeiteWeg()
        {
            Titel(Sprache.T("Uninstall WUT?", "WUT deinstallieren?")); Absatz(Sprache.T("WUT is removed from this folder, along with its shortcuts:", "WUT wird mit seinen Verknüpfungen aus diesem Ordner entfernt:"));
            var k = (FrameworkElement)Fenster.Kasten(ordner); k.Margin = new Thickness(0, 0, 0, 14); inhalt.Children.Add(k); Absatz(Sprache.T("Changes you made to Windows with WUT stay as they are.", "Was du mit WUT an Windows geändert hast, bleibt so."));
            var c = Haken(Sprache.T("Also delete settings, logs, and backups", "Auch Einstellungen, Protokolle und Sicherungen löschen"), daten, w => daten = w); c.Tag = "weg";
            Leise(Sprache.T("Without the backups, you can no longer undo tweaks or bring back deleted startup entries. This also applies to a WUT that you use as a single file.", "Ohne die Sicherungen kannst du Tweaks nicht mehr rückgängig machen und gelöschte Autostart-Einträge nicht zurückholen. Das gilt auch für eine WUT, die du als einzelne Datei benutzt."));
            Knoepfe(Knopf(Sprache.T("Cancel", "Abbrechen"), Close), Knopf(Sprache.T("Uninstall", "Deinstallieren"), () => { var x = Arbeite(SeiteWeg, m => bleibt = Einrichtung.Entferne(ordner, daten, m), SeiteWegFertig); }, "HauptWeg"));
        }
        void SeiteWegFertig()
        {
            Titel(Sprache.T("WUT is uninstalled", "WUT ist deinstalliert")); Absatz(daten ? Sprache.T("Settings, logs, and backups are deleted too.", "Einstellungen, Protokolle und Sicherungen sind auch gelöscht.") : Sprache.T("Your settings, logs, and backups are still there. WUT uses them again if you install it later.", "Einstellungen, Protokolle und Sicherungen sind noch da. WUT benutzt sie wieder, falls du es später installierst."));
            if (bleibt) Leise(Sprache.T("The folder contains files that are not part of WUT, so it was kept: ", "In dem Ordner liegen Dateien, die nicht zu WUT gehören. Er ist deshalb noch da: ") + ordner);
            Knoepfe(null, Knopf(Sprache.T("Close", "Schließen"), Close, "Haupt"));
        }

        // ---------- Ablauf ----------
        internal string Stand = "";
        async Task Arbeite(Action zurueck, Action<Action<string>> tu, Action danach)
        {
            if (laeuft) return;
            laeuft = true; TextBlock text = null; Stand = Sprache.T("One moment …", "Einen Moment …");
            Gehe(() =>
            {
                Titel(angaben.Weg ? Sprache.T("Uninstalling WUT", "WUT wird deinstalliert") : Sprache.T("Installing WUT", "WUT wird installiert")); var b = new ProgressBar { Margin = new Thickness(0, 10, 0, 12) }; AutomationProperties.SetName(b, titel); Fenster.Endlos(b, true); inhalt.Children.Add(b);
                text = Fenster.Text(Stand); AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite); inhalt.Children.Add(text);
            });
            fehler = null;
            try { await Task.Run(() => tu(s => Dispatcher.BeginInvoke(new Action(() => { Stand = s; Zugang.Sag(text, s); })))); }
            catch (Exception x) { fehler = x; }
            laeuft = false;
            if (fehler == null) { Ergebnis = Code.Gut; if (!angaben.Weg) Einrichtung.MerkeSprache(); Gehe(danach); return; }
            Protokoll.Schreib("Setup: " + fehler); Ergebnis = fehler is Fehlschlag ? ((Fehlschlag)fehler).Wert : Code.Fehler;
            Gehe(() =>
            {
                Titel(Ergebnis == Code.Laeuft ? Sprache.T("Please close WUT first", "Bitte schließe zuerst WUT") : Sprache.T("That didn't work", "Das hat nicht geklappt"));
                if (fehler is Fehlschlag) Absatz(fehler.Message); else { Absatz(angaben.Weg ? Sprache.T("WUT could not be removed completely. You can try again.", "WUT ließ sich nicht ganz entfernen. Du kannst es noch einmal versuchen.") : Sprache.T("Nothing was changed, everything is as it was before.", "Es wurde nichts geändert, alles ist wie vorher.")); inhalt.Children.Add(Fenster.Kasten(fehler.Message)); }
                Knoepfe(Knopf(Sprache.T("Close", "Schließen"), Close), Ergebnis == Code.Laeuft ? Knopf(Sprache.T("Try again", "Erneut versuchen"), () => { var y = Arbeite(zurueck, tu, danach); }, "Haupt") : Knopf(Sprache.T("Back", "Zurück"), () => Gehe(zurueck), "Haupt"));
            });
        }
    }
}
