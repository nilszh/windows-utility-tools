// Macht aus einer Auswahl ein Installationspaket: eine einzelne .bat, die ohne WUT auf einem anderen PC läuft.
// Dasselbe Skript kommt auch in die Windows-ISO. Der Ablauf steht in Paket.ps1, hier entstehen nur die Daten dafür.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static class Paket
    {
        internal const string Ordner = @"%ProgramFiles%\WUT Package", Datei = "WUT-Package.bat"; // stehen auch in Paket.ps1
        // Nur Tests setzen hier etwas ein. Es steht im Skript hinter den Funktionen und kann sie ersetzen.
        internal static string Vorspann = "";

        // ---------- Auswahl ----------
        // Warum ein Eintrag nicht ins Paket kommt. null = er kommt hinein.
        public static string Grund(Posten p)
        {
            var art = p.K.Substring(0, 2); var id = p.K.Substring(2);
            if (art == "p:") return GitHub.Ist(id) || Direkt.Ist(id) ? Sprache.T("Comes straight from the developer. WUT checks the download and signature itself, a package can't do that as strictly.", "Kommt direkt vom Hersteller. Download und Signatur prüft WUT selbst, so streng kann es ein Paket nicht.") : null;
            if (art == "a:") return null;
            if (art == "t:") return p.Ausfuhr ? null : Sprache.T("Undoing a tweak needs the backup on this PC.", "Zum Rückgängigmachen braucht es die Sicherung auf diesem PC.");
            if (art == "u:") return id != "standard" ? null : Sprache.T("Switches this PC back to the default. A new PC already has it.", "Stellt diesen PC auf den Standard zurück. Ein neuer PC hat ihn schon.");
            if (art == "s:" || art == "r:") return Sprache.T("Startup entries only exist on this PC.", "Autostart-Einträge gibt es so nur auf diesem PC.");
            if (art == "v:") return Sprache.T("Updates are for programs on this PC. The package always installs the latest version.", "Updates gelten Programmen auf diesem PC. Das Paket installiert immer die neueste Version.");
            if (art == "d:") return Sprache.T("Uninstalls a program from this PC.", "Deinstalliert ein Programm von diesem PC.");
            return Sprache.T("Only makes sense on this PC.", "Ergibt nur auf diesem PC Sinn.");
        }

        // ---------- Skript ----------
        // Nimmt nur Kennungen an und schlägt alles andere in den eingebauten Listen nach. Eine veränderte Auswahl kann deshalb nichts einschleusen.
        public static string Skript(IEnumerable<string> kennungen, Version version, bool iso)
        {
            var programme = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).ToList(); var apps = Json.Lade<string[][]>("windows-apps.json");
            var gruppen = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var modi = gruppen["Windows Update"]; var tweaks = gruppen.Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToList();
            var reparatur = Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json").Values.SelectMany(x => x).First(w => w.id == "winget").befehl;
            var zeilen = new List<string>(); var inhalt = new List<string>();
            foreach (var k in kennungen)
            {
                var id = k.Length > 2 ? k.Substring(2) : ""; string name = null, zeile = null, art = null;
                if (k.StartsWith("p:")) { var p = programme.FirstOrDefault(x => x[0] == id); if (p != null && !GitHub.Ist(id) && !Direkt.Ist(id)) { name = p[1]; zeile = Programm(p); art = Sprache.T("Install", "Installieren"); } }
                else if (k.StartsWith("a:")) { var a = apps.FirstOrDefault(x => x[0] == id); if (a != null) { name = Eintrag.AppName(a); zeile = App(a); art = Sprache.T("Remove Windows app", "Windows-App entfernen"); } }
                else if (k.StartsWith("t:") || k.StartsWith("u:")) { var l = k[0] == 't' ? (IEnumerable<Tweak>)tweaks : modi; var t = l.FirstOrDefault(x => x.id == id); if (t != null) { name = t.Name; zeile = Einstellung(t, k[0] == 't' ? new Tweak[0] : modi.Where(x => x != t).ToArray()); art = k[0] == 't' ? "Tweak" : "Windows Update"; } }
                if (zeile == null) throw new ArgumentException(Sprache.T("Invalid ID: ", "Ungültige Kennung: ") + k);
                zeilen.Add(zeile); inhalt.Add("::   " + Sauber(art + ": " + name));
            }
            if (zeilen.Count == 0) throw new ArgumentException(Sprache.T("Nothing to save.", "Nichts zum Speichern."));
            var werte = new Dictionary<string, string>
            {
                { "KOPF", "::   " + version.ToString(3) + ", " + Zeit.Jetzt() + "\n::\n" + string.Join("\n", inhalt) }, { "VERSION", Text(version.ToString(3)) }, { "ISO", iso ? "$true" : "$false" },
                { "FERTIG", "@(" + string.Join(", ", Winget.Fertig.Concat(new[] { Winget.NeustartFehlt })) + ")" }, { "NEUSTART", Winget.NeustartFehlt.ToString() }, { "WINGET", Text(reparatur) }, { "OHNERECHTE", Winget.NurOhneRechte.ToString() }, { "QUELLE", Quelle },
                { "INHALT", string.Join("\n", zeilen.Select(z => "    " + z)) }, { "VORSPANN", Vorspann }
            };
            // In einem Durchgang ersetzt: Eingesetztes wird nicht noch einmal durchsucht.
            var s = Regex.Replace(Sprache.Setze(Json.Ressource("Paket.ps1").TrimStart('\uFEFF')), "##([A-Z]+)##", m => werte[m.Groups[1].Value]);
            return s.Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        // Derselbe Code, mit dem WUT ein Programm ohne Adminrechte startet. Die Kommentare gibt es nur auf Deutsch, deshalb bleiben sie weg.
        static string Quelle { get { return Regex.Replace(Json.Ressource("OhneRechte.cs").TrimStart('\uFEFF').Replace("\r", ""), @"^[ \t]*//.*\n|[ \t]+//.*$", "", RegexOptions.Multiline).Trim(); } }
        static string Programm(string[] p) { return "@{ Art = 'Programm'; Name = " + Text(p[1]) + "; Suche = " + Text(Winget.Suche(p[0])) + "; Befehl = " + Text(Winget.Installation(p[0])) + " }"; }
        static string App(string[] a) { return "@{ Art = 'App'; Name = " + Text(Eintrag.AppName(a)) + "; Id = " + Text(a[0]) + "; Befehl = " + Text(WindowsApps.Skript(a[0]).Replace("\n", "; ")) + " }"; }
        // „vorher“ sind die anderen Modi von Windows Update. Ihre Werte kommen weg, wenn sie gesetzt sind.
        static string Einstellung(Tweak t, Tweak[] vorher)
        {
            Func<Tweak, IEnumerable<RegEintrag>> reg = x => (x.reg ?? new string[0]).Select(RegEintrag.Lies).Select(Pruefe);
            var teile = new List<string> { "Art = 'Tweak'", "Name = " + Text(t.Name) };
            Action<string, IEnumerable<string>> liste = (n, l) => { var x = l.ToList(); if (x.Count > 0) teile.Add(n + " = @(" + string.Join(", ", x.Select(Text)) + ")"); };
            Action<string, string> wert = (n, x) => { if (!string.IsNullOrEmpty(x)) teile.Add(n + " = " + Text(Sprache.Setze(x))); };
            liste("Werte", reg(t).Select(e => e.Pfad + "|" + e.Name + "|" + e.Wert + "|" + (e.Text ? "REG_SZ" : "REG_DWORD")));
            liste("Vorher", vorher.SelectMany(reg).Where(e => !reg(t).Any(x => x.Pfad == e.Pfad && x.Name == e.Name)).Select(e => e.Pfad + "|" + e.Name + "|" + e.Wert));
            liste("Dienste", (t.dienste ?? new string[0]).Select(d => d.Split('|')).Select(d => d[0] + "|" + Dienste.Nummer(d[1]) + "|" + Dienste.Argumente(d[0], d[1])));
            if (t.pruefen != null) liste("Pruefen", new[] { Pruefe(RegEintrag.Lies(t.pruefen)) }.Select(e => e.Pfad + "|" + e.Name + "|" + e.Wert));
            wert("Befehl", t.befehl); wert("Rueck", t.rueck); wert("Neustart", t.neustart);
            return "@{ " + string.Join("; ", teile) + " }";
        }
        static RegEintrag Pruefe(RegEintrag e)
        {
            uint n; if (!Regex.IsMatch(e.Pfad, @"^(HKCU|HKLM|HKU)\\[^\\]") || !e.Text && !uint.TryParse(e.Wert, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out n)) throw new FormatException(e.Pfad);
            return e;
        }

        static string Sauber(string s) { if (s.Any(c => char.IsControl(c) || c == '\u2028' || c == '\u2029')) throw new FormatException(Sprache.T("Invalid character in the package.", "Ungültiges Zeichen im Paket.")); return s; }
        // Text in einfachen Anführungszeichen. Darin hat für PowerShell nur das Anführungszeichen selbst eine Bedeutung, auch in seinen typografischen Formen.
        internal static string Text(string s) { return "'" + Regex.Replace(Sauber(s), "['\u2018-\u201B]", "$0$0") + "'"; }

        // ---------- In der ISO ----------
        // Eine Antwortdatei kann keine Dateien mitbringen. Deshalb legen kurze Befehle das gepackte Skript Stück für Stück ab, der letzte packt es aus.
        // GZip prüft dabei selbst, ob alles heil angekommen ist. In diesen Ordner können nur Administratoren schreiben.
        internal static List<string> Ablage(string skript)
        {
            var b = new MemoryStream(); using (var z = new GZipStream(b, CompressionLevel.Optimal)) { var t = new UTF8Encoding(false).GetBytes(skript); z.Write(t, 0, t.Length); }
            var s = Convert.ToBase64String(b.ToArray()); var l = new List<string> { "cmd.exe /c md \"" + Ordner + "\"" };
            for (int i = 0; i < s.Length; i += 196) l.Add("cmd.exe /c >>\"" + Ordner + "\\p\" echo " + s.Substring(i, Math.Min(196, s.Length - i)));
            l.Add("powershell -NoP -C \"cd $env:ProgramFiles'\\WUT Package';$f=[IO.File]::Create($pwd.Path+'\\" + Datei + "');(New-Object IO.Compression.GZipStream([IO.MemoryStream][Convert]::FromBase64String((gc p)),[IO.Compression.CompressionMode]0)).CopyTo($f);$f.Close()\""); l.Add("cmd.exe /c del \"" + Ordner + "\\p\"");
            return l;
        }
        // Läuft in einem eigenen Fenster weiter. So wartet die erste Anmeldung nicht darauf.
        internal static string Start { get { var d = Ordner + "\\" + Datei; return "cmd.exe /c if exist \"" + d + "\" start \"WUT\" cmd.exe /c \"\"" + d + "\" /ISO\""; } }
    }

    public partial class Fenster
    {
        // Tests setzen hier eine feste Datei ein.
        internal Func<string> paketZiel = null;

        void SeitePaket()
        {
            Kopf(Seite("Installationspaket"), Sprache.T("Choose programs, tweaks, and Windows apps for another PC with Windows 11. WUT puts them into one file that runs there without WUT. It doesn't matter what is already installed or active here.", "Wähle Programme, Tweaks und Windows-Apps für einen anderen PC mit Windows 11. WUT packt sie in eine Datei, die dort auch ohne WUT läuft. Was hier schon installiert oder aktiv ist, spielt keine Rolle."));
            var los = Knopf(Sprache.T("Save package", "Paket speichern"), () => { var x = PaketSpeichern(); }, "Haupt"); los.IsEnabled = fuerPaket.K.Count > 0;
            var zeile = Zeile(null, Sprache.T("Your selection", "Deine Auswahl"), Wahlstand(fuerPaket), 0, los); Liste(inhalt).Children.Add(Karte(zeile, true)); var stand = Zeigstand((TextBlock)zeile.Tag, fuerPaket);
            Auswahlliste(fuerPaket, () => { stand(); los.IsEnabled = fuerPaket.K.Count > 0; });
        }

        async Task PaketSpeichern()
        {
            var rein = Gewaehlt(fuerPaket); if (beschaeftigt || rein.Count == 0 || decke.Visibility == Visibility.Visible) return;
            var titel = Sprache.T("Save installation package", "Installationspaket speichern"); var s = new StackPanel(); s.Children.Add(Text(Sprache.T("WUT saves a file that you can run on another PC with Windows 11, without WUT. Nothing changes on this PC.", "WUT speichert eine Datei, die du auf einem anderen PC mit Windows 11 ausführen kannst, auch ohne WUT. An diesem PC ändert sich nichts.")));
            var h = Text(Sprache.T("Included", "Kommt hinein") + " (" + rein.Count + ")", "Text", true, "FsPopup"); h.Margin = new Thickness(0, 8, 0, 8); System.Windows.Automation.AutomationProperties.SetHeadingLevel(h, System.Windows.Automation.AutomationHeadingLevel.Level3); s.Children.Add(h);
            foreach (var p in rein)
            {
                var k = new StackPanel { Orientation = Orientation.Horizontal }; k.Children.Add(Text(p.Name(), "Text", true)); if (p.Risiko > 0) k.Children.Add(Marke(RisikoText(p.Risiko), p.Risiko));
                var a = Text(p.Art(), "Leise", false, "FsKlein"); a.Margin = new Thickness(0, 0, 0, 8); s.Children.Add(k); s.Children.Add(a);
            }
            s.Children.Add(Hinweis(Sprache.T("The package asks for administrator rights and never restarts the PC by itself.", "Das Paket fragt selbst nach Adminrechten und startet den PC nie von allein neu.")
                + (rein.Any(p => p.K[0] == 'p') ? Sprache.T(" Programs need the internet. By installing, you accept their license terms.", " Programme brauchen Internet. Beim Installieren stimmst du ihren Lizenzbedingungen zu.") : "")
                + (rein.Any(p => p.K[0] == 't' || p.K[0] == 'u') ? Sprache.T(" Previous registry values are saved in a file first. Personal settings apply to the account that runs the package.", " Bisherige Registry-Werte werden vorher in einer Datei gesichert. Persönliche Einstellungen gelten für das Konto, das das Paket ausführt.") : "")));
            if (!await Frage(titel, s, Sprache.T("Choose location", "Speicherort wählen")) || beschaeftigt) return;

            string ziel;
            if (paketZiel != null) ziel = paketZiel();
            else { var d = new SaveFileDialog { Filter = Sprache.T("Installation package (*.bat)|*.bat", "Installationspaket (*.bat)|*.bat"), FileName = Sprache.T("WUT package ", "WUT-Paket ") + Zeit.Datum(DateTime.Now) + ".bat", Title = titel }; ziel = d.ShowDialog(this) == true ? d.FileName : null; }
            if (ziel == null) return;
            string fehler = null;
            try { File.WriteAllText(ziel, Paket.Skript(rein.Select(p => p.K), laufend, false), new UTF8Encoding(false)); } catch (Exception x) { Protokoll.Schreib(titel + ": " + x); fehler = x.Message; }
            if (fehler != null) { await Frage(Sprache.T("That didn't work", "Das hat nicht geklappt"), Kasten(fehler), Sprache.T("Close", "Schließen"), null); return; }
            var f = new StackPanel(); f.Children.Add(Text(Sprache.T("The installation package is ready.", "Das Installationspaket ist fertig."))); f.Children.Add(Kasten(ziel));
            f.Children.Add(Hinweis(Sprache.T("Double-click it on the other PC. It first shows what it does and asks once. If you download it or send it by email, Windows may show a warning, because the file isn't signed.", "Starte es auf dem anderen PC mit einem Doppelklick. Es zeigt zuerst, was es tut, und fragt einmal nach. Lädst du es herunter oder verschickst es per E-Mail, warnt Windows eventuell, weil die Datei nicht signiert ist.")));
            if (await Frage(Sprache.T("Saved", "Gespeichert"), f, Sprache.T("Open folder", "Ordner öffnen"), Sprache.T("Close", "Schließen"))) oeffne(Path.GetDirectoryName(ziel));
        }
    }
}
