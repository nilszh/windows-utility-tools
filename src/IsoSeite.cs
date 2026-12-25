// Die Seite „Windows-ISO“. Was dabei mit den Dateien passiert, steht in Iso.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public partial class Fenster
    {
        internal IsoInfo iso; bool isoApps = true, isoTreiber, isoTweaks;
        // Tests setzen hier feste Dateien ein.
        internal Func<string> isoQuelle = null, isoZiel = null;

        List<Tweak> IsoTweaks { get { return auftrag.Where(p => p.K.StartsWith("t:") && p.Ausfuhr).Select(p => AlleTweaks.First(t => "t:" + t.id == p.K)).ToList(); } }

        void SeiteIso()
        {
            Kopf(Seite("Windows-ISO"), Sprache.T("Create your own Windows 11 installation medium. Your original ISO is not changed.", "Erstelle ein eigenes Installationsmedium für Windows 11. Deine Original-ISO wird dabei nicht verändert."));
            var i = Abschnitt(inhalt, Sprache.T("1. Original ISO", "1. Original-ISO"));
            i.Children.Add(Karte(Zeile(null, iso == null ? Sprache.T("No file chosen", "Keine Datei gewählt") : Path.GetFileName(iso.Pfad), iso == null ? Sprache.T("You can get the ISO for free from Microsoft.", "Du bekommst die ISO kostenlos bei Microsoft.") : Groesse(iso.Groesse) + ", " + IsoEditionen(iso), 0, true,
                Knopf(Sprache.T("Get it from Microsoft", "Bei Microsoft laden"), () => oeffne(WindowsIso.Seite)), Knopf(iso == null ? Sprache.T("Choose file", "Datei wählen") : Sprache.T("Choose another", "Andere wählen"), () => { var y = IsoWaehlen(); }, iso == null ? "Haupt" : null)), true));
            if (iso == null) return;

            i = Abschnitt(inhalt, Sprache.T("2. Customize", "2. Anpassen")); var tw = IsoTweaks; Button los = null;
            Action pruefe = () => los.IsEnabled = isoApps || isoTreiber || isoTweaks && tw.Count > 0;
            Action<string, string, bool, bool, Action<bool>> dazu = (name, text, an, geht, setze) =>
            {
                var z = Zeile(null, name, text, 0, true); var c = new CheckBox { Content = z, IsChecked = an && geht, IsEnabled = geht, Style = (Style)FindResource("ZeileHaken") }; if (!geht) Graue(z);
                AutomationProperties.SetName(c, name); c.Click += (o, e) => { setze(c.IsChecked == true); pruefe(); }; i.Children.Add(c);
            };
            dazu(Sprache.T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), Sprache.T("All apps from the “Windows apps” page", "Alle Apps aus dem Bereich „Windows-Apps“"), isoApps, true, w => isoApps = w);
            dazu(Sprache.T("Include the drivers of this PC", "Treiber dieses PCs übernehmen"), Sprache.T("Useful if you reinstall Windows on the same PC", "Praktisch, wenn du denselben PC neu aufsetzt"), isoTreiber, true, w => isoTreiber = w);
            dazu(Sprache.T("Include queued tweaks", "Vorgemerkte Tweaks einbauen"), tw.Count == 0 ? Sprache.T("None are queued. Switch them on under “Tweaks” first, you don't have to apply them.", "Es sind keine vorgemerkt. Schalte sie zuerst unter „Tweaks“ ein, anwenden musst du sie nicht.") : Sprache.T("Apply right after the installation: ", "Gelten dann direkt nach der Installation: ") + string.Join(", ", tw.Select(t => t.Name)), isoTweaks, tw.Count > 0, w => isoTweaks = w);

            i = Abschnitt(inhalt, Sprache.T("3. Target", "3. Ziel"));
            los = Knopf(Sprache.T("Create ISO", "ISO erstellen"), () => { var y = IsoErstellen(); }, "Haupt"); pruefe();
            i.Children.Add(Karte(Zeile(null, Sprache.T("ISO file", "ISO-Datei"), Sprache.T("WUT doesn't write to USB drives. Use a tool of your choice to put the finished ISO on one. That erases the USB drive.", "Einen USB-Stick beschreibt WUT nicht. Bring die fertige ISO mit einem Werkzeug deiner Wahl darauf. Dabei wird der Stick gelöscht."), 0, true, los), true));
        }

        // „Windows 11“ steht nur einmal davor.
        internal static string IsoEditionen(IsoInfo i) { const string w = "Windows 11 "; return i.Editionen.All(e => e.StartsWith(w)) ? w + string.Join(", ", i.Editionen.Select(e => e.Substring(w.Length))) : string.Join(", ", i.Editionen); }

        string IsoDialog(FileDialog d, string titel) { d.Filter = "ISO (*.iso)|*.iso"; d.Title = titel; return d.ShowDialog(this) == true ? d.FileName : null; }
        async Task IsoWaehlen()
        {
            if (beschaeftigt) return;
            var p = isoQuelle != null ? isoQuelle() : IsoDialog(new OpenFileDialog(), Sprache.T("Choose the original ISO", "Original-ISO wählen")); if (p == null) return;
            IsoInfo neu = null; if (await Warte(Sprache.T("Original ISO", "Original-ISO"), Sprache.T("Checking the ISO …", "Die ISO wird geprüft …"), z => neu = WindowsIso.Pruefe(p))) { iso = neu; Zeichne(); }
        }

        async Task IsoErstellen()
        {
            if (beschaeftigt) return;
            var q = iso; var tw = isoTweaks ? IsoTweaks : new List<Tweak>(); var wahl = new IsoWahl { Apps = isoApps ? apps.Select(a => a[0]).ToArray() : new string[0], Tweaks = tw.ToArray(), Treiber = isoTreiber };
            var ziel = isoZiel != null ? isoZiel() : IsoDialog(new SaveFileDialog { FileName = Path.GetFileNameWithoutExtension(q.Pfad) + "_WUT.iso", InitialDirectory = Path.GetDirectoryName(q.Pfad), OverwritePrompt = false }, Sprache.T("Save the new ISO", "Neue ISO speichern")); if (ziel == null) return;
            var ersetzen = File.Exists(ziel); var s = new StackPanel();
            Action<string, string, int, string> dazu = (name, text, risiko, kasten) =>
            {
                var k = new StackPanel { Orientation = Orientation.Horizontal }; k.Children.Add(Text(name, "Text", true)); if (risiko > 0) k.Children.Add(Marke(RisikoText(risiko), risiko));
                s.Children.Add(k); s.Children.Add(Text(text, "Leise", false, "FsKlein")); s.Children.Add(kasten == null ? new Border { Height = 10 } : Kasten(kasten));
            };
            dazu(ersetzen ? Sprache.T("This file will be replaced", "Diese Datei wird ersetzt") : Sprache.T("New ISO", "Neue ISO"), ziel, ersetzen ? 1 : 0, null);
            if (wahl.Apps.Length > 0) dazu(Sprache.T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), Sprache.T("Removed during the installation for all users. You can get them back from the Microsoft Store.", "Werden bei der Installation für alle Benutzer entfernt. Über den Microsoft Store bekommst du sie zurück."), 0, string.Join(", ", apps.Select(Eintrag.AppName)));
            if (wahl.Treiber) dazu(Sprache.T("Include the drivers of this PC", "Treiber dieses PCs übernehmen"), Sprache.T("Windows Setup loads them already while it starts. Only use this ISO for this PC.", "Windows Setup lädt sie schon beim Start. Nimm diese ISO nur für diesen PC."), 0, null);
            foreach (var t in tw) dazu(t.Name, t.Text, t.risiko, null);
            if (tw.Any(t => t.befehl != null || (t.reg ?? new string[0]).Any(r => RegEintrag.Lies(r).Pfad.StartsWith("HKCU\\")))) s.Children.Add(Hinweis(Sprache.T("Personal settings apply to the account that signs in first.", "Persönliche Einstellungen gelten für das Konto, das sich zuerst anmeldet.")));
            if (tw.Count > 0) s.Children.Add(Hinweis(Sprache.T("Nothing changes on this PC. The tweaks stay queued here.", "An diesem PC ändert sich nichts. Die Tweaks bleiben hier vorgemerkt.")));
            s.Children.Add(Hinweis(Sprache.T("This takes a while and needs at least " + Groesse(q.Groesse) + " of free space. You choose the drive and the edition yourself in Windows Setup, as usual.", "Das dauert eine Weile und braucht mindestens " + Groesse(q.Groesse) + " freien Speicher. Laufwerk und Edition wählst du wie gewohnt selbst im Windows Setup.")));
            if (!await Frage(Sprache.T("Create ISO?", "ISO erstellen?"), s, Sprache.T("Create ISO", "ISO erstellen")) || beschaeftigt) return;

            var halt = false; var titel = Sprache.T("Creating ISO", "ISO wird erstellt"); var prozent = -1;
            if (!await Warte(titel, Sprache.T("Checking the ISO …", "Die ISO wird geprüft …"), (z, a) => WindowsIso.Erstelle(q.Pfad, ziel, ersetzen, wahl, z, w => { var n = (int)(w * 200); if (n != prozent) { prozent = n; a(w); } }, () => System.Threading.Volatile.Read(ref halt)), () => System.Threading.Volatile.Write(ref halt, true)))
            {
                if (halt) Melde(Sprache.T("Cancelled. The unfinished file has been deleted.", "Abgebrochen. Die unfertige Datei ist gelöscht.")); return;
            }
            Protokoll.Schreib(titel + ": " + ziel);
            var e = new StackPanel(); e.Children.Add(Text(Sprache.T("The new ISO is ready.", "Die neue ISO ist fertig."))); e.Children.Add(Kasten(ziel + "\n" + Groesse(new FileInfo(ziel).Length)));
            e.Children.Add(Hinweis(Sprache.T("Try it out before you need it, for example in a virtual machine. Back up your files before you reinstall Windows.", "Probier sie aus, bevor du sie brauchst, zum Beispiel in einer virtuellen Maschine. Sichere deine Dateien, bevor du Windows neu installierst.")));
            if (await Frage(Sprache.T("Done", "Fertig"), e, Sprache.T("Open folder", "Ordner öffnen"), Sprache.T("Close", "Schließen"))) oeffne(Path.GetDirectoryName(ziel));
        }
    }
}
