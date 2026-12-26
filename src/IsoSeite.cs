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
        internal IsoInfo iso; bool isoApps = true, isoTreiber, isoTweaks, isoProgramme;
        // Windows-Einrichtung. Der Name gilt nur, solange WUT läuft. Er steht in keiner Einstellung, keinem Protokoll und keiner exportierten Auswahl.
        bool isoKonto, isoOffline, isoDatenschutz, isoKlartext, isoHardware; string isoName = "";
        // Tests setzen hier feste Dateien ein.
        internal Func<string> isoQuelle = null, isoZiel = null;

        List<Tweak> IsoTweaks { get { return auftrag.Where(p => p.K.StartsWith("t:") && p.Ausfuhr).Select(p => AlleTweaks.First(t => "t:" + t.id == p.K)).ToList(); } }

        List<Posten> IsoProgramme { get { return auftrag.Where(p => p.K.StartsWith("p:") && Paket.Grund(p) == null).ToList(); } }
        List<Posten> IsoOhne { get { return auftrag.Where(p => p.K.StartsWith("p:") && Paket.Grund(p) != null).ToList(); } }
        static string IsoProgrammeName { get { return Sprache.T("Install queued programs", "Vorgemerkte Programme installieren"); } }

        void SeiteIso()
        {
            Kopf(Seite("Windows-ISO"), Sprache.T("Create your own Windows 11 installation medium. Your original ISO is not changed.", "Erstelle ein eigenes Installationsmedium für Windows 11. Deine Original-ISO wird dabei nicht verändert."));
            LiesIsoStand(); var i = Abschnitt(inhalt, Sprache.T("1. Original ISO", "1. Original-ISO"));
            var waehlen = Knopf(iso == null ? Sprache.T("Choose file", "Datei wählen") : Sprache.T("Choose another", "Andere wählen"), () => { var y = IsoWaehlen(); }, iso == null && isoStand == null && isoFehler == null ? "Haupt" : null);
            var laden = isoStand != null || isoHalt != null ? null : Knopf(Sprache.T("Download", "Herunterladen"), () => { var y = IsoHerunterladen(); }); if (laden != null) AutomationProperties.SetName(laden, Sprache.T("Download Windows 11", "Windows 11 herunterladen"));
            i.Children.Add(Karte(Zeile(null, iso == null ? Sprache.T("No file chosen", "Keine Datei gewählt") : Path.GetFileName(iso.Pfad), iso == null ? Sprache.T("Choose an ISO you already have, or let WUT download Windows 11 from Microsoft for free.", "Wähle eine ISO, die du schon hast, oder lass WUT Windows 11 kostenlos bei Microsoft laden.") : Groesse(iso.Groesse) + ", " + IsoEditionen(iso), 0, true, laden, waehlen)));
            ZeichneIsoLaden(i);
            i.Children.Add(Karte(Zeile(null, Sprache.T("Get it yourself", "Selbst laden"), Sprache.T("Microsoft also offers the finished ISO on its website.", "Microsoft bietet die fertige ISO auch auf seiner Webseite an."), 0, true, Knopf(Sprache.T("Microsoft website", "Webseite von Microsoft"), () => oeffne(WindowsIso.Seite)))));
            if (iso == null) return;

            i = Abschnitt(inhalt, Sprache.T("2. Customize", "2. Anpassen")); var tw = IsoTweaks; var pr = IsoProgramme; var ohne = IsoOhne; Button los = null;
            Action pruefe = () => los.IsEnabled = (isoApps || isoTreiber || isoTweaks && tw.Count > 0 || isoProgramme && pr.Count > 0 || isoKonto || isoOffline || isoDatenschutz || isoKlartext || isoHardware) && (!isoKonto || WindowsIso.KontoFehler(isoName) == null);
            Action<string, string, int, bool, bool, Action<bool>> dazuMit = (name, text, risiko, an, geht, setze) =>
            {
                var z = Zeile(null, name, text, risiko, true); var c = new CheckBox { Content = z, IsChecked = an && geht, IsEnabled = geht, Style = (Style)FindResource("ZeileHaken") }; if (!geht) Graue(z);
                AutomationProperties.SetName(c, name); AutomationProperties.SetHelpText(c, (risiko > 0 ? RisikoText(risiko) + ". " : "") + text); c.Click += (o, e) => { setze(c.IsChecked == true); pruefe(); }; i.Children.Add(c);
            };
            Action<string, string, bool, bool, Action<bool>> dazu = (name, text, an, geht, setze) => dazuMit(name, text, 0, an, geht, setze);
            dazu(Sprache.T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), Sprache.T("All apps from the “Windows apps” page", "Alle Apps aus dem Bereich „Windows-Apps“"), isoApps, true, w => isoApps = w);
            dazu(Sprache.T("Include the drivers of this PC", "Treiber dieses PCs übernehmen"), Sprache.T("Useful if you reinstall Windows on the same PC", "Praktisch, wenn du denselben PC neu aufsetzt"), isoTreiber, true, w => isoTreiber = w);
            dazu(Sprache.T("Include queued tweaks", "Vorgemerkte Tweaks einbauen"), tw.Count == 0 ? Sprache.T("None are queued. Switch them on under “Tweaks” first, you don't have to apply them.", "Es sind keine vorgemerkt. Schalte sie zuerst unter „Tweaks“ ein, anwenden musst du sie nicht.") : Sprache.T("Apply right after the installation: ", "Gelten dann direkt nach der Installation: ") + string.Join(", ", tw.Select(t => t.Name)), isoTweaks, tw.Count > 0, w => isoTweaks = w);
            var fehlt = ohne.Count == 0 ? "" : Sprache.T(" Not possible in the ISO: ", " In der ISO nicht möglich: ") + string.Join(", ", ohne.Select(p => p.Name())) + ".";
            dazu(IsoProgrammeName, (pr.Count > 0 ? Sprache.T("At the first sign-in, needs the internet: ", "Bei der ersten Anmeldung, braucht Internet: ") + string.Join(", ", pr.Select(p => p.Name())) + "." : ohne.Count > 0 ? Sprache.T("None that fit are queued.", "Es sind keine passenden vorgemerkt.") : Sprache.T("None are queued. Check them under “Programs” first, you don't have to apply them.", "Es sind keine vorgemerkt. Hake sie zuerst unter „Programme“ an, anwenden musst du sie nicht.")) + fehlt, isoProgramme, pr.Count > 0, w => isoProgramme = w);

            var u = Text(Sprache.T("Windows setup", "Windows-Einrichtung"), "Text", true); u.Margin = new Thickness(stil == "technik" ? 6 : 0, 10, 0, 9); AutomationProperties.SetHeadingLevel(u, AutomationHeadingLevel.Level3); i.Children.Add(u);
            FrameworkElement feld = null;
            dazu(IsoKontoName, Sprache.T("Windows creates it during setup, with administrator rights. The page for the Microsoft account is skipped.", "Windows legt es bei der Einrichtung an, mit Administratorrechten. Die Seite für das Microsoft-Konto entfällt."), isoKonto, true, w => { isoKonto = w; feld.Visibility = w ? Visibility.Visible : Visibility.Collapsed; });
            i.Children.Add(feld = IsoNamensfeld(() => pruefe())); feld.Visibility = isoKonto ? Visibility.Visible : Visibility.Collapsed;
            dazu(IsoOfflineName, IsoOfflineText + IsoOhneKontoText, isoOffline, true, w => isoOffline = w);
            dazu(IsoDatenschutzName, IsoDatenschutzText, isoDatenschutz, true, w => isoDatenschutz = w);
            dazuMit(IsoKlartextName, IsoKlartextText, 2, isoKlartext, true, w => isoKlartext = w);
            dazuMit(IsoHardwareName, IsoHardwareText, 2, isoHardware, true, w => isoHardware = w);

            i = Abschnitt(inhalt, Sprache.T("3. Target", "3. Ziel"));
            los = Knopf(Sprache.T("Create ISO", "ISO erstellen"), () => { var y = IsoErstellen(); }, "Haupt"); pruefe();
            i.Children.Add(Karte(Zeile(null, Sprache.T("ISO file", "ISO-Datei"), Sprache.T("WUT doesn't write to USB drives. Use a tool of your choice to put the finished ISO on one. That erases the USB drive.", "Einen USB-Stick beschreibt WUT nicht. Bring die fertige ISO mit einem Werkzeug deiner Wahl darauf. Dabei wird der Stick gelöscht."), 0, true, los), true));
        }

        // ---------- Windows-Einrichtung ----------
        // Dieselben Texte stehen auf der Seite und in der Nachfrage.
        static string IsoKontoName { get { return Sprache.T("Create a local account", "Lokales Konto anlegen"); } }
        static string IsoOfflineName { get { return Sprache.T("Set up without internet", "Ohne Internet einrichten"); } }
        static string IsoOfflineText { get { return Sprache.T("The network page can still appear. Choose “I don't have internet” there.", "Die Netzwerkseite kann trotzdem erscheinen. Klicke dort auf „Ich habe kein Internet“."); } }
        static string IsoOhneKontoText { get { return Sprache.T(" Without a local account from WUT, Windows then asks for a name itself.", " Ohne lokales Konto von WUT fragt Windows danach selbst nach einem Namen."); } }
        static string IsoDatenschutzName { get { return Sprache.T("Skip privacy questions", "Datenschutzfragen überspringen"); } }
        static string IsoDatenschutzText { get { return Sprache.T("WUT answers no to location, advertising ID, tailored experiences, speech, typing, and inking data, and optional reports to Microsoft. Windows always sends required diagnostic data.", "WUT antwortet mit Nein: Standort, Werbe-ID, angepasste Angebote, Sprach-, Eingabe- und Freihanddaten, freiwillige Berichte an Microsoft. Erforderliche Diagnosedaten sendet Windows immer."); } }
        static string IsoKlartextName { get { return Sprache.T("Prevent automatic device encryption", "Automatische Geräteverschlüsselung verhindern"); } }
        static string IsoKlartextText { get { return Sprache.T("If the PC is stolen, your data is less protected. You can turn on BitLocker or device encryption yourself later.", "Bei Diebstahl sind deine Daten weniger geschützt. BitLocker oder die Geräteverschlüsselung kannst du später selbst einschalten."); } }
        static string IsoHardwareName { get { return Sprache.T("Bypass the hardware check", "Hardwareprüfung umgehen"); } }
        static string IsoHardwareText { get { return Sprache.T("Skips TPM, Secure Boot, processor, memory, and storage. Microsoft doesn't support this. Updates, including security updates, may not arrive.", "Überspringt TPM, Secure Boot, Prozessor, Arbeitsspeicher und Speicherplatz. Microsoft unterstützt das nicht. Updates können ausbleiben, auch für die Sicherheit."); } }
        static string IsoKennwortText { get { return Sprache.T("WUT doesn't ask for a password, because anyone could read it in the ISO. The first time, Windows signs you in without one. Restart your PC after that, and Windows asks for a new password. Leave the field for the old one empty.", "WUT fragt kein Kennwort ab, denn in der ISO könnte es jeder lesen. Beim ersten Mal meldet dich Windows ohne Kennwort an. Starte den PC danach neu, dann verlangt Windows ein neues. Das Feld für das alte bleibt leer."); } }

        static string IsoProgrammeText { get { return Sprache.T("After the first sign-in, a window opens and installs them one after another. It needs the internet and waits up to 10 minutes for it. If something is missing, you can start it again with the shortcut “WUT finish setup” on the desktop. By installing, you accept the license terms of the programs.", "Nach der ersten Anmeldung öffnet sich ein Fenster und installiert sie nacheinander. Das braucht Internet und wartet bis zu 10 Minuten darauf. Fehlt danach etwas, startest du es mit der Verknüpfung „WUT Einrichtung fortsetzen“ auf dem Desktop noch einmal. Beim Installieren stimmst du den Lizenzbedingungen der Programme zu."); } }

        // Eingabe des Kontonamens mit sofortiger Prüfung. Leerzeichen am Rand fallen einfach weg, sonst käme bei jedem Vor- und Nachnamen kurz eine Meldung.
        FrameworkElement IsoNamensfeld(Action danach)
        {
            var s = new StackPanel(); var name = Sprache.T("Account name", "Kontoname"); s.Children.Add(Text(name, "Text", true));
            var t = Feld(isoName, name); t.MaxWidth = 340; t.HorizontalAlignment = HorizontalAlignment.Left; t.Width = 340; t.Margin = new Thickness(0, 6, 0, 0); AutomationProperties.SetIsRequiredForForm(t, true);
            var m = Text("", "Rot", true, "FsKlein"); m.Margin = new Thickness(0, 6, 0, 0); AutomationProperties.SetLiveSetting(m, AutomationLiveSetting.Polite);
            Action zeig = () => { var f = WindowsIso.KontoFehler(isoName); m.Visibility = f == null ? Visibility.Collapsed : Visibility.Visible; Zugang.Sag(m, f ?? ""); AutomationProperties.SetHelpText(t, f ?? ""); };
            t.TextChanged += (o, e) => { isoName = t.Text.Trim(); zeig(); danach(); }; zeig();
            s.Children.Add(t); s.Children.Add(m); s.Children.Add(Hinweis(IsoKennwortText)); return Karte(s);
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
            var q = iso; var tw = isoTweaks ? IsoTweaks : new List<Tweak>(); var wahl = new IsoWahl { Apps = isoApps ? apps.Select(a => a[0]).ToArray() : new string[0], Tweaks = tw.ToArray(), Treiber = isoTreiber, Konto = isoKonto ? isoName : null, OhneInternet = isoOffline, Datenschutz = isoDatenschutz, OhneVerschluesselung = isoKlartext, OhnePruefung = isoHardware };
            var pr = isoProgramme ? IsoProgramme : new List<Posten>(); var ohne = isoProgramme ? IsoOhne : new List<Posten>(); if (pr.Count > 0) wahl.Paket = Paket.Skript(pr.Select(p => p.K), laufend, true);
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
            if (wahl.Konto != null) dazu(IsoKontoName, Sprache.T("An administrator, no Microsoft account needed. ", "Ein Administrator, ein Microsoft-Konto ist nicht nötig. ") + IsoKennwortText + " " + Sprache.T("Until then, anyone can use the PC. Passwords on this Windows don't expire.", "Bis dahin kommt jeder an den PC. Kennwörter laufen in diesem Windows nicht ab."), 1, wahl.Konto);
            if (wahl.OhneInternet) dazu(IsoOfflineName, IsoOfflineText + (wahl.Konto == null ? IsoOhneKontoText : ""), 0, null);
            if (wahl.Datenschutz) dazu(IsoDatenschutzName, IsoDatenschutzText + " " + Sprache.T("According to Microsoft, this can also turn off the protection against malicious websites. Check SmartScreen in Windows Security afterwards. Accounts you add later aren't asked either.", "Laut Microsoft kann das auch den Schutz vor schädlichen Webseiten ausschalten. Prüfe danach SmartScreen in der Windows-Sicherheit. Auch später angelegte Konten werden nicht gefragt."), 1, null);
            if (wahl.OhneVerschluesselung) dazu(IsoKlartextName, IsoKlartextText, 2, null);
            if (wahl.OhnePruefung) dazu(IsoHardwareName, IsoHardwareText, 2, null);
            if (pr.Count > 0) dazu(IsoProgrammeName, IsoProgrammeText, 0, string.Join(", ", pr.Select(p => p.Name())));
            if (pr.Count > 0 && ohne.Count > 0) { s.Children.Add(Text(Sprache.T("Programs that are not included", "Programme, die nicht hineinkommen"), "Text", true)); ZeigWeggelassen(s, ohne); }
            foreach (var t in tw) dazu(t.Name, t.Text, t.risiko, null);
            if (wahl.Konto == null && (wahl.Datenschutz || tw.Any(t => t.befehl != null || (t.reg ?? new string[0]).Any(r => RegEintrag.Lies(r).Pfad.StartsWith("HKCU\\"))))) s.Children.Add(Hinweis(Sprache.T("Personal settings apply to the account that signs in first.", "Persönliche Einstellungen gelten für das Konto, das sich zuerst anmeldet.")));
            if (tw.Count + pr.Count > 0) s.Children.Add(Hinweis(pr.Count == 0 ? Sprache.T("Nothing changes on this PC. The tweaks stay queued here.", "An diesem PC ändert sich nichts. Die Tweaks bleiben hier vorgemerkt.") : Sprache.T("Nothing changes on this PC. Your selection stays queued here.", "An diesem PC ändert sich nichts. Deine Auswahl bleibt hier vorgemerkt.")));
            s.Children.Add(Hinweis(Sprache.T("This takes a while and needs at least " + Groesse(q.Groesse) + " of free space. You choose the drive and the edition yourself in Windows Setup, as usual.", "Das dauert eine Weile und braucht mindestens " + Groesse(q.Groesse) + " freien Speicher. Laufwerk und Edition wählst du wie gewohnt selbst im Windows Setup.")));
            if (!await Frage(Sprache.T("Create ISO?", "ISO erstellen?"), s, Sprache.T("Create ISO", "ISO erstellen")) || beschaeftigt) return;

            var halt = false; var titel = Sprache.T("Creating ISO", "ISO wird erstellt"); var prozent = -1;
            if (!await Warte(titel, Sprache.T("Checking the ISO …", "Die ISO wird geprüft …"), (z, a) => WindowsIso.Erstelle(q.Pfad, ziel, ersetzen, wahl, z, w => { var n = (int)(w * 200); if (n != prozent) { prozent = n; a(w); } }, () => System.Threading.Volatile.Read(ref halt)), () => System.Threading.Volatile.Write(ref halt, true)))
            {
                if (halt) Melde(Sprache.T("Cancelled. The unfinished file has been deleted.", "Abgebrochen. Die unfertige Datei ist gelöscht.")); return;
            }
            Protokoll.Schreib(titel + ": " + ziel);
            var e = new StackPanel(); e.Children.Add(Text(Sprache.T("The new ISO is ready.", "Die neue ISO ist fertig."))); e.Children.Add(Kasten(ziel + "\n" + Groesse(new FileInfo(ziel).Length)));
            if (pr.Count > 0) e.Children.Add(Hinweis(Sprache.T("After the installation, connect the PC to the internet so that your programs can be installed.", "Verbinde den PC nach der Installation mit dem Internet, damit deine Programme installiert werden können.")));
            e.Children.Add(Hinweis(Sprache.T("Try it out before you need it, for example in a virtual machine. Back up your files before you reinstall Windows.", "Probier sie aus, bevor du sie brauchst, zum Beispiel in einer virtuellen Maschine. Sichere deine Dateien, bevor du Windows neu installierst.")));
            if (await Frage(Sprache.T("Done", "Fertig"), e, Sprache.T("Open folder", "Ordner öffnen"), Sprache.T("Close", "Schließen"))) oeffne(Path.GetDirectoryName(ziel));
        }
    }
}
