// Prüft Setup, portable Art und Selbst-Update. Alle Orte sind nachgestellt: ein eigener Temp-Ordner und HKCU\Software\WUT-Test…
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        static string NeuerOrdner() { var o = Path.Combine(Path.GetTempPath(), "wut-" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(o); return o; }
        static readonly SecurityIdentifier Ich = WindowsIdentity.GetCurrent().User;
        static byte[] Inhalt(string text, int laenge) { return Encoding.UTF8.GetBytes(text.PadRight(laenge, '.')); }

        // Lenkt das Setup in einen Probe-Ordner und unter einen Probe-Schlüssel um.
        static void StelleSetup(string o, string schluessel, string sperre)
        {
            foreach (var x in new[] { "Programme", "Start", "Desktop", "Lokal" }) Directory.CreateDirectory(Path.Combine(o, x));
            Installation.Schluessel = schluessel + @"\Uninstall\WinUtilityTools"; Einrichtung.Standard = Path.Combine(o, "Programme", Projekt.Name); Einrichtung.Startmenue = Path.Combine(o, "Start"); Einrichtung.Desktop = Path.Combine(o, "Desktop"); Einrichtung.Lokal = Path.Combine(o, "Lokal");
            using (Registry.CurrentUser.CreateSubKey(schluessel.Substring(5) + @"\Uninstall")) { } // In Windows gibt es den Schlüssel darüber immer.
            Einrichtung.Sperren = new[] { sperre + "-1", sperre + "-2" }; Einrichtung.Datenorte = new[] { "Einstellungen", "EinstellungenAlt", "Speicher", "SpeicherAlt" }.Select(x => schluessel + @"\Daten\" + x).ToArray();
            Einrichtung.Schwachstelle = x => null; Einrichtung.LegeOrdner = x => Directory.CreateDirectory(x); Einrichtung.Programm = () => Inhalt("WUT 1", 5000); Einrichtung.Version = new Version(0, 7, 0);
        }
        // Läuft in einem eigenen Prozess: Tests.exe --setup-probe <Ordner> <Sperre> <Angaben fürs Setup>
        static int SetupProbe(string[] a)
        {
            StelleSetup(a[1], B + @"\Setup", a[2]); return Einrichtung.Main(a.Skip(3).ToArray());
        }

        // Alles, was das Setup ändern könnte: Dateien mit Inhalt, leere Ordner und die Registry.
        static string Stand(string o)
        {
            return string.Join("\n", Directory.GetFileSystemEntries(o, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal).Select(x => x.Substring(o.Length) + (File.Exists(x) ? " " + Summe(File.ReadAllBytes(x)) : ""))) + "\n" + Inhalt(B + @"\Setup");
        }
        static int Fehlwert(Action a) { try { a(); return 0; } catch (Fehlschlag x) { return x.Wert; } }

        static void Setuptests()
        {
            var o = NeuerOrdner(); var sperre = @"Local\WUT-Test-" + Guid.NewGuid().ToString("N"); var hier = Environment.CurrentDirectory; Action<string> still = z => { }; var echt = Einrichtung.vorSchritt;
            StelleSetup(o, B + @"\Setup", sperre); Einrichtung.Eigene = Path.Combine(o, "WinUtilityTools-Setup.exe"); File.WriteAllBytes(Einrichtung.Eigene, Inhalt("Setup 1", 3000));
            var ziel = Einrichtung.Standard; var exe = Path.Combine(ziel, "WinUtilityTools.exe"); var weg = Path.Combine(ziel, "Uninstall.exe"); Func<string, string> reg = n => Registrierung.AlsText(Registrierung.Lies(Installation.Schluessel, n)); var dir = Path.Combine(o, "Programme");
            // Bricht vor jeder einzelnen Änderung ab. Danach muss der Stand derselbe sein wie vorher.
            Func<Action, string, int> abbrechen = (tu, was) =>
            {
                var soll = Stand(o); int n = 0, i = 0; 
                for (i = 1; i < 100; i++)
                {
                    n = 0; Einrichtung.vorSchritt = () => { if (++n == i) throw new InvalidOperationException("Absicht"); }; var kam = false;
                    try { tu(); } catch (InvalidOperationException x) { kam = x.Message == "Absicht"; } finally { Einrichtung.vorSchritt = echt; }
                    if (!kam) break; var ist = Stand(o); Ist(ist == soll, was + ", Abbruch " + i + ": voriger Stand" + (ist == soll ? "" : "\n" + soll + "\n---\n" + ist));
                }
                return i - 1; // Zuletzt lief es durch.
            };
            try
            {
                // Installieren, auch in einen leeren vorhandenen Ordner.
                Ist(Einrichtung.Vorhanden == null && Einrichtung.DesktopVorwahl, "noch nichts installiert"); Directory.CreateDirectory(ziel);
                var schritte = abbrechen(() => Einrichtung.Installiere(ziel, true, still), "Installieren"); Ist(schritte > 20, "Schritte beim Installieren: " + schritte);
                Ist(File.ReadAllBytes(exe).SequenceEqual(Inhalt("WUT 1", 5000)) && File.ReadAllBytes(weg).SequenceEqual(Inhalt("Setup 1", 3000)) && Directory.GetFiles(ziel).Length == 2, "genau zwei Dateien installiert");
                Ist(Verknuepfung.Zeigt(Einrichtung.LinkStart, exe) && Verknuepfung.Zeigt(Einrichtung.LinkDesktop, exe), "Startmenü und Desktop zeigen auf WUT");
                Ist(reg("DisplayName") == "Win Utility Tools" && reg("DisplayVersion") == "0.7.0" && reg("Publisher") == "nilszh" && reg("DisplayIcon") == exe && reg("EstimatedSize") == "7" && reg("UninstallString") == "\"" + weg + "\"" && reg("QuietUninstallString") == "\"" + weg + "\" /S" && reg("InstallLocation") == ziel, "Eintrag unter „Installierte Apps“");
                using (var k = Registry.CurrentUser.OpenSubKey(Installation.Schluessel.Substring(5))) { var e = Installierte.Lies(k, @"ARP\User\X64\WinUtilityTools"); Ist(e.Name == Projekt.Name && e.Icon == exe && !e.Fest && !e.Versteckt, "Windows kann es anzeigen und entfernen"); }
                Ist(Fehlwert(() => Einrichtung.Installiere(Path.Combine(dir, "Anders"), true, still)) == Code.Angaben && !Directory.Exists(Path.Combine(dir, "Anders")), "anderer Ordner abgelehnt, solange WUT installiert ist");

                // Aktualisieren: Fremdes bleibt, ein gelöschtes Desktop-Symbol kommt nicht wieder, ein Fehler stellt alles zurück.
                File.WriteAllText(Path.Combine(ziel, "eigenes.txt"), "fremd"); File.Delete(Einrichtung.LinkDesktop); Einrichtung.Programm = () => Inhalt("WUT 2", 9000); File.WriteAllBytes(Einrichtung.Eigene, Inhalt("Setup 2", 3000)); Einrichtung.Version = new Version(0, 8, 0);
                Ist(!Einrichtung.DesktopVorwahl && Einrichtung.Vorhanden == ziel, "vorhandene Installation erkannt"); schritte = abbrechen(() => Einrichtung.Installiere(ziel, Einrichtung.DesktopVorwahl, still), "Aktualisieren"); Ist(schritte > 20, "Schritte beim Aktualisieren: " + schritte);
                Ist(File.ReadAllBytes(exe).SequenceEqual(Inhalt("WUT 2", 9000)) && File.ReadAllBytes(weg).SequenceEqual(Inhalt("Setup 2", 3000)) && reg("DisplayVersion") == "0.8.0" && Directory.GetFiles(ziel).Length == 3 && !File.Exists(Einrichtung.LinkDesktop), "aktualisiert, Fremdes noch da");
                Einrichtung.Installiere(ziel, true, still); Ist(File.Exists(Einrichtung.LinkDesktop), "Symbol auf Wunsch"); Einrichtung.Installiere(ziel, false, still); Ist(!File.Exists(Einrichtung.LinkDesktop) && File.Exists(Einrichtung.LinkStart), "Symbol abgewählt");
                // Eine Datei ist in Benutzung: Das Setup scheitert und lässt alles stehen.
                var soll2 = Stand(o); using (new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.Read)) { var nein = false; try { Einrichtung.Installiere(ziel, false, still); } catch (IOException) { nein = true; } Ist(nein, "gesperrte Datei: gemeldet"); } Ist(Stand(o) == soll2, "gesperrte Datei: voriger Stand");
                // Absturz zwischen den beiden Umbenennungen.
                File.Move(exe, exe + ".alt"); Einrichtung.Installiere(ziel, false, still); Ist(File.Exists(exe) && !File.Exists(exe + ".alt"), "nach einem Absturz repariert");

                // WUT läuft: nichts passiert, die Meldung bittet ums Schließen.
                bool frei; foreach (var n in Einrichtung.Sperren) using (new System.Threading.Mutex(true, n, out frei))
                {
                    soll2 = Stand(o); var m = Fehltext(() => Einrichtung.Installiere(ziel, false, still)); Ist(m.Contains(T("Please close it", "Bitte schließe es")) && Fehlwert(() => Einrichtung.Entferne(ziel, true, still)) == Code.Laeuft, "läuft noch: " + m);
                    Ist(Einrichtung.Lauf(new[] { "/S" }) == Code.Laeuft && Einrichtung.Lauf(new[] { "/uninstall", "/S" }) == Code.Laeuft && Stand(o) == soll2, "läuft noch, still: Rückgabewert und nichts geändert");
                }

                // Deinstallieren mit fremder Datei. Ein Abbruch lässt sich an jeder Stelle fortsetzen.
                var daten = Einrichtung.Datenorte; Action legeDaten = () =>
                {
                    Registrierung.Schreib(daten[0], "Stil", "win", RegistryValueKind.String); Registrierung.Schreib(daten[0] + @"\GitHub", "Limit", "1", RegistryValueKind.String); Registrierung.Schreib(daten[1], "Stil", "win", RegistryValueKind.String);
                    foreach (var d in daten.Skip(2)) { Registrierung.Schreib(d + @"\Sicherung\" + Ich.Value, "Verlauf", "[]", RegistryValueKind.String); Registrierung.Schreib(d + @"\Sicherung\S-1-5-21-9", "Verlauf", "[]", RegistryValueKind.String); }
                    foreach (var f in new[] { @"Logs\24-12-2026_10-11-12.log", @"Logs\meins.log", @"Icons\" + new string('a', 32) + ".img", @"Startup\start-" + new string('b', 32) }) { var p = Path.Combine(o, "Lokal", Projekt.Name, f); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, "x"); }
                };
                legeDaten(); var datenStand = Inhalt(B + @"\Setup\Daten"); int schritt = 0, stelle = 0; Action<bool> entferne = mit => { for (stelle = 1; stelle < 60; stelle++) { schritt = 0; Einrichtung.vorSchritt = () => { if (++schritt == stelle) throw new InvalidOperationException("Absicht"); }; try { Ist(Einrichtung.Entferne(ziel, mit, still), "Ordner bleibt wegen fremder Datei"); break; } catch (InvalidOperationException x) { if (x.Message != "Absicht") throw; Ist(Einrichtung.Ziel(null) == ziel, "nach Abbruch " + stelle + " noch einmal möglich"); } } Einrichtung.vorSchritt = echt; };
                Directory.CreateDirectory(Path.Combine(ziel, "Unterordner")); File.WriteAllText(Path.Combine(ziel, "Unterordner", "auch.txt"), "fremd"); Einrichtung.Installiere(ziel, true, still); File.Delete(Einrichtung.LinkDesktop); Verknuepfung.Schreib(Einrichtung.LinkDesktop, Path.Combine(ziel, "eigenes.txt"));
                entferne(false); Ist(stelle > 5 && Directory.GetFileSystemEntries(ziel).Length == 2 && File.ReadAllText(Path.Combine(ziel, "eigenes.txt")) == "fremd" && File.Exists(Path.Combine(ziel, "Unterordner", "auch.txt")), "fremde Dateien bleiben");
                Ist(!Registrierung.Gibt(Installation.Schluessel) && !File.Exists(Einrichtung.LinkStart) && File.Exists(Einrichtung.LinkDesktop), "Eintrag und eigene Verknüpfung weg, umgebogene bleibt"); File.Delete(Einrichtung.LinkDesktop);
                Ist(Inhalt(B + @"\Setup\Daten") == datenStand && Directory.GetFiles(Path.Combine(o, "Lokal"), "*", SearchOption.AllDirectories).Length == 4, "Einstellungen und Sicherungen behalten");

                // Fremde Dateien im Zielordner: Installieren abgelehnt. Leer: Der Ordner verschwindet beim Entfernen ganz, auch der dafür angelegte darüber.
                Ist(Fehlwert(() => Einrichtung.Installiere(ziel, true, still)) == Code.Angaben, "Ordner mit fremden Dateien abgelehnt"); Directory.Delete(ziel, true); var tief = Path.Combine(dir, "Neu", "Darin");
                Ist(Einrichtung.Lauf(new[] { "/S", "/D=" + tief }) == Code.Gut && Einrichtung.Vorhanden == tief, "still in einen neuen Ordner"); Ist(!Einrichtung.Entferne(tief, true, still) && !Directory.Exists(Path.Combine(dir, "Neu")) && Directory.Exists(dir), "angelegte Ordner weg, vorhandene bleiben");
                Ist(!Registrierung.Gibt(daten[0]) && !Registrierung.Gibt(daten[1]) && !Registrierung.Gibt(daten[2] + @"\Sicherung\" + Ich.Value) && Registrierung.Gibt(daten[2] + @"\Sicherung\S-1-5-21-9") && Registrierung.Gibt(daten[3] + @"\Sicherung\S-1-5-21-9"), "eigene Daten gelöscht, die anderer Konten nicht");
                var rest = Directory.GetFiles(Path.Combine(o, "Lokal"), "*", SearchOption.AllDirectories); Ist(rest.Length == 1 && rest[0].EndsWith("meins.log"), "in den Datenordnern nur Eigenes gelöscht: " + string.Join("|", rest));
                // Ein untergeschobener Ordner wird nicht betreten.
                var fern = Path.Combine(o, "Fern"); Directory.CreateDirectory(fern); File.WriteAllText(Path.Combine(fern, "24-12-2026_10-11-12.log"), "x"); Directory.Delete(Path.Combine(o, "Lokal", Projekt.Name), true); Directory.CreateDirectory(Path.Combine(o, "Lokal", Projekt.Name)); var gabel = Path.Combine(o, "Lokal", Projekt.Name, "Logs");
                Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c mklink /J \"" + gabel + "\" \"" + fern + "\"", null).Code == 0, "Verknüpfung angelegt"); Einrichtung.Installiere(ziel, true, still); Einrichtung.Entferne(ziel, true, still); Ist(File.Exists(Path.Combine(fern, "24-12-2026_10-11-12.log")) && !Directory.Exists(ziel), "verknüpfter Datenordner nicht betreten"); Directory.Delete(gabel);

                // Still, mit Rückgabewerten.
                Func<string, int> lauf = s => Einrichtung.Lauf(s.Split('~')); Ist(lauf("/S~/uninstall") == Code.NichtDa && lauf("/S~/x") == Code.Angaben && lauf("/S~/D=Ordner") == Code.Angaben && lauf(@"/S~/D=C:\") == Code.Angaben && lauf("/S~/D=" + Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\WUT") == Code.Angaben, "still: falsche Angaben");
                Ist(lauf("/s") == Code.Gut && File.Exists(exe) && File.Exists(Einrichtung.LinkDesktop), "still am üblichen Ort"); Ist(lauf("/S~/uninstall~/D=" + dir) == Code.Angaben && File.Exists(exe), "Deinstallation im falschen Ordner abgelehnt"); Ist(lauf("/S~/uninstall~/D=" + ziel) == Code.Gut && !Directory.Exists(ziel), "still deinstalliert");
                Einrichtung.Programm = () => { throw new IOException("Absicht"); }; Ist(lauf("/S") == Code.Fehler && !Directory.Exists(ziel), "still: Fehler gemeldet, nichts übrig"); Einrichtung.Programm = () => Inhalt("WUT 1", 5000);
                Func<string, string> an = s => { var x = Angaben.Lies(s.Split(' '), @"C:\x\setup.exe"); return x.Still + "," + x.Weg + "," + x.Ordner; }; Ist(an(@"/S /D=C:\Program Files\Win Utility Tools") == @"True,False,C:\Program Files\Win Utility Tools" && an("/uninstall") == "False,True," && Angaben.Lies(new string[0], @"C:\x\uninstall.EXE").Weg, "Angaben gelesen, auch ohne Anführungszeichen");

                // Echte Prozesse: Uninstall.exe liegt im Ordner und räumt sich am Ende selbst weg.
                File.Copy(typeof(Tests).Assembly.Location, Einrichtung.Eigene, true); var probe = "--setup-probe \"" + o + "\" \"" + sperre + "\" ";
                Ist(Prozess(Einrichtung.Eigene, probe + "/S") == 0 && File.Exists(weg), "Setup als Prozess"); Ist(Prozess(Einrichtung.Eigene, probe + "/S /D=" + Path.Combine(dir, "Anders")) == Code.Angaben, "Rückgabewert kommt an");
                Ist(Prozess(weg, probe + "/S") == 0 && !Registrierung.Gibt(Installation.Schluessel), "Deinstallation als Prozess"); for (int i = 0; i < 100 && Directory.Exists(ziel); i++) System.Threading.Thread.Sleep(200); Ist(!Directory.Exists(ziel) && Directory.Exists(dir), "Uninstall.exe und Ordner sind danach weg");
                File.WriteAllBytes(Einrichtung.Eigene, Inhalt("Setup 1", 3000));

                // Sprache: Windows gibt sie vor, beim Deinstallieren die Wahl in WUT. Eine vorhandene Wahl ändert das Setup nie.
                var ort = daten[0]; Ist(Einrichtung.Deutsch(false, "de") && !Einrichtung.Deutsch(false, "en") && !Einrichtung.Deutsch(false, "fr") && Einrichtung.Deutsch(true, "de"), "Vorauswahl nach Windows");
                Einrichtung.MerkeSprache(); Ist(Merker.Lies(ort, "Sprache") == T("en", "de") && Einrichtung.Deutsch(true, "en") == Sprache.Deutsch, "Wahl an eine frische WUT weitergegeben"); Merker.Schreib(ort, "Sprache", "xx"); Einrichtung.MerkeSprache(); Ist(Merker.Lies(ort, "Sprache") == "xx", "vorhandene Wahl bleibt");
                using (var k = Registry.CurrentUser.OpenSubKey(ort.Substring(5, ort.LastIndexOf('\\') - 5), true)) k.DeleteSubKeyTree("Einstellungen"); Registrierung.Schreib(daten[1], "Stil", "win", RegistryValueKind.String); Einrichtung.MerkeSprache(); Ist(!Registrierung.Gibt(ort), "Übernahme vom früheren Namen nicht gestört");
                Ist(SetupFenster.Darin(@"D:\") == @"D:\Win Utility Tools" && SetupFenster.Darin(@"D:\win utility tools") == @"D:\win utility tools", "gewählter Ordner bekommt einen eigenen Unterordner");
                Ordnerrechte(o);
            }
            finally { Einrichtung.vorSchritt = echt; Environment.CurrentDirectory = hier; Directory.Delete(o, true); Installation.Schluessel = B + @"\Uninstall"; }
        }
        static int Prozess(string exe, string angaben) { using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, angaben) { UseShellExecute = false, CreateNoWindow = true })) { if (!p.WaitForExit(60000)) { p.Kill(); return -1; } return p.ExitCode; } }

        // Nur Administratoren dürfen den Ordner ändern oder austauschen.
        static void Ordnerrechte(string o)
        {
            Func<string, int, bool> offen = (s, g) => { var x = new DirectorySecurity(); x.SetSecurityDescriptorSddlForm(s); return Rechte.Offen(x, g); }; const string gut = "O:BAD:(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)";
            Ist(!offen(gut + "(A;OICI;0x1200a9;;;BU)", Rechte.Selbst), "Lesen für alle ist erlaubt"); Ist(!offen("O:S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464D:(A;;FA;;;S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464)(A;OICIIO;FA;;;CO)", Rechte.Selbst), "Program Files gilt als sicher");
            foreach (var r in new[] { "FA", "0x1301bf", "0x2", "0x4", "0x100", "GW", "GA", "0x40000", "0x80000" }) Ist(offen(gut + "(A;OICI;" + r + ";;;AU)", Rechte.Selbst), "Schreiben für andere erkannt: " + r);
            Ist(offen("O:" + Ich.Value + "D:(A;OICI;FA;;;SY)", Rechte.Selbst), "fremder Besitzer erkannt"); Ist(!offen(gut + "(A;OICIIO;0x1301bf;;;AU)(A;;0x4;;;AU)", Rechte.Darueber), "Laufwerk mit üblichen Rechten geht als Ort"); foreach (var r in new[] { "0x1301bf", "0x40", "FA" }) Ist(offen(gut + "(A;;" + r + ";;;AU)", Rechte.Darueber), "austauschbarer Ordner darüber erkannt: " + r);
            Ist(Rechte.Schwachstelle(Path.Combine(o, "Neu")) != null, "Temp-Ordner abgelehnt"); var admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            if (!admin) Ist(Rechte.Schwachstelle(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WUT-Test-gibts-nicht")) == null, "Program Files auf diesem PC ist sicher");
            var echt = Einrichtung.Schwachstelle; try { Einrichtung.Schwachstelle = Rechte.Schwachstelle; var m = Fehltext(() => Einrichtung.Pruefe(Path.Combine(o, "Neu"))); Ist(m.Contains(T("only administrators", "nur Administratoren")), "Ablehnung ist verständlich: " + m); } finally { Einrichtung.Schwachstelle = echt; }
            // Die Rechte, die das Setup setzt. Besitzer ist hier das eigene Konto, denn Administratoren einzutragen geht nur mit Adminrechten.
            Ist(!Rechte.Offen(Rechte.Streng(new SecurityIdentifier("S-1-5-32-544")), Rechte.Selbst), "gesetzte Rechte sind streng"); var d = Path.Combine(o, "Streng"); Directory.CreateDirectory(d, Rechte.Streng(Ich));
            try { if (!admin) { var zu = false; try { File.WriteAllText(Path.Combine(d, "x"), "x"); } catch (UnauthorizedAccessException) { zu = true; } Ist(zu && Directory.GetFiles(d).Length == 0, "ohne Adminrechte: lesen ja, schreiben nein"); } }
            finally { var s = new DirectorySecurity(); s.AddAccessRule(new FileSystemAccessRule(Ich, FileSystemRights.FullControl, AccessControlType.Allow)); Directory.SetAccessControl(d, s); }
        }

        // ---------- Portable Art ----------
        // Stellt eine .exe an einen anderen Ort und danach alles zurück.
        static void Anderswo(string exe, Action tu)
        {
            var alt = new { Lage.Exe, Lage.Pc, Lage.Art, Lage.Daten, Lage.JePc, Lage.Temp, Fenster.Einstellungen, Speicher.Basis, Autostart.Ablage, Installation.Schluessel };
            try { Lage.Exe = exe; Installation.Schluessel = B + @"\Uninstall"; tu(); }
            finally { Lage.Exe = alt.Exe; Lage.Pc = alt.Pc; Lage.Art = alt.Art; Lage.Daten = alt.Daten; Lage.JePc = alt.JePc; Lage.Temp = alt.Temp; Fenster.Einstellungen = alt.Einstellungen; Speicher.Basis = alt.Basis; Autostart.Ablage = alt.Ablage; Installation.Schluessel = alt.Schluessel; }
        }

        static void Portabel()
        {
            var o = NeuerOrdner(); var exe = Path.Combine(o, "WinUtilityTools.exe"); var daten = Path.Combine(o, "WUT-Data");
            try
            {
                File.WriteAllText(exe, "x"); Anderswo(exe, () => { Lage.Bestimme(); Ist(Lage.Art == Laufart.Einzeln && !Merker.InDatei(Fenster.Einstellungen) && !Directory.Exists(daten), "ohne Markierung: einzelne Datei"); Registrierung.Schreib(Installation.Schluessel, "InstallLocation", o.ToUpperInvariant() + "\\", RegistryValueKind.String); Lage.Bestimme(); Ist(Lage.Art == Laufart.Installiert, "installiert erkannt"); });
                File.WriteAllText(Path.Combine(o, Lage.Marke), "");
                Anderswo(exe, () =>
                {
                    // Einstellungen dieses PCs, wie von einer installierten WUT. Sie dürfen weder gelten noch sich ändern.
                    var wert = Sprache.Deutsch; Sprache.Deutsch = !wert; Sprache.Merke(); Sprache.Deutsch = wert; Merker.Schreib(Fenster.Einstellungen, "Stil", "kompakt"); Speicher.Vermerke("vom PC", "x", null); Registrierung.Schreib(B + @"\Tweak", "Zahl", 7, RegistryValueKind.DWord);
                    Func<string> pc = () => Inhalt(B + @"\Einstellungen") + Inhalt(B + @"\Speicher"); var vorher = pc(); Action<string> an = k => { Lage.Pc = () => k; Lage.Bestimme(); };
                    an("GUID-EINS|S-1-5-21-111"); Ist(Lage.Art == Laufart.Portabel && Lage.Gesperrt() == null && Lage.Daten == daten, "portabel erkannt, Ordner beschreibbar");
                    Ist(Merker.Lies(Fenster.Einstellungen, "Stil") == null && Speicher.Verlauf().Count == 0, "nichts vom PC übernommen"); Sprache.Lies(); Ist(!Sprache.Deutsch, "Sprache des PCs gilt nicht"); Sprache.Deutsch = wert; Sprache.Merke();
                    Merker.Schreib(Fenster.Einstellungen, "Stil", "win"); Merker.Schreib(GitHub.Merkort, "a/b", "1|v1"); var t = new Tweak { id = "tragbar", name = Paar("Tragbar"), reg = new[] { B + @"\Tweak|Zahl|1|0" } }; TweakKern.Einschalten(t); Speicher.Vermerke("Tragbar", "an", "t:tragbar");
                    var start = Path.Combine(o, "Autostart"); Directory.CreateDirectory(start); File.WriteAllText(Path.Combine(start, "x.bat"), "rem"); const string id = "start-0123456789abcdef0123456789abcdef"; Autostart.Loesche(Autostart.Lies(ProbeOrte(B + @"\TragbarStart", start)).Single(), id); Ist(File.Exists(Path.Combine(Lage.JePc, "Startup", id)), "gelöschte Autostart-Datei liegt beim PC");

                    // Zweiter PC: gleiche Einstellungen, aber nichts zum Rückgängigmachen.
                    var eins = Lage.JePc; an("GUID-ZWEI|S-1-5-21-111"); Ist(Lage.JePc != eins && Merker.Lies(Fenster.Einstellungen, "Stil") == "win" && Merker.Lies(GitHub.Merkort, "a/b") == "1|v1", "zweiter PC: Einstellungen gelten");
                    Ist(Speicher.Hole("tragbar") == null && Speicher.Verlauf().Count == 0 && Autostart.Gesichert(id) == null, "zweiter PC: kein fremder Verlauf, keine fremde Sicherung"); Speicher.Vermerke("Zweiter", "x", null);
                    an("GUID-EINS|S-1-5-21-222"); Ist(Speicher.Verlauf().Count == 0, "anderes Konto am ersten PC: auch getrennt");
                    an("GUID-EINS|S-1-5-21-111"); Ist(Speicher.Verlauf().Count == 1 && Speicher.Verlauf()[0].Name == "Tragbar", "erster PC: Verlauf wieder da"); TweakKern.Ausschalten(t); Ist((int)Registrierung.Lies(B + @"\Tweak", "Zahl") == 7, "erster PC: rückgängig holt den alten Wert"); Autostart.Hole(id); Ist(File.Exists(Path.Combine(start, "x.bat")), "erster PC: Autostart-Datei zurück");
                    Ist(pc() == vorher, "Registry des PCs unverändert"); var alle = Directory.GetFileSystemEntries(daten, "*", SearchOption.AllDirectories); Ist(!alle.Any(x => Regex.IsMatch(x + (File.Exists(x) ? File.ReadAllText(x) : ""), "GUID|S-1-5-21")), "Kennung des PCs nirgends lesbar");
                    Ist(Directory.GetDirectories(Path.Combine(daten, "PCs")).All(x => Regex.IsMatch(Path.GetFileName(x), "^[0-9a-f]{32}$")) && !alle.Any(x => x.EndsWith(".neu") || x.EndsWith(".tmp")), "keine Reste"); Ist(Lage.Pc().Contains("|") && Protokoll.Ordner == Path.Combine(daten, "Logs") && Symbolordner() == Path.Combine(daten, "Icons") && Lage.Temp.StartsWith(daten), "Protokolle, Symbole und Zwischendateien daneben");

                    // Beschädigte Datei: Es gelten die Vorgaben, vor dem Überschreiben bleibt eine Kopie.
                    var datei = Merker.Datei(Fenster.Einstellungen); File.WriteAllText(datei, "{kaputt"); Ist(Merker.Lies(Fenster.Einstellungen, "Stil") == null && File.ReadAllText(datei) == "{kaputt", "beschädigt: Vorgaben, Lesen ändert nichts"); Merker.Schreib(Fenster.Einstellungen, "Stil", "win"); Ist(Merker.Lies(Fenster.Einstellungen, "Stil") == "win" && File.ReadAllText(datei + ".damaged") == "{kaputt", "beschädigt: Kopie bleibt");
                    File.SetAttributes(datei, FileAttributes.ReadOnly); Merker.Schreib(Fenster.Einstellungen, "Stil", "kompakt"); Ist(Merker.Lies(Fenster.Einstellungen, "Stil") == "kompakt", "von einer CD kopiert: schreibgeschützte Datei"); Merker.Loesche(Fenster.Einstellungen, "Stil"); Ist(Merker.Lies(Fenster.Einstellungen, "Stil") == null, "Wert gelöscht"); AlteStile("portabel"); Ist(Merker.InDatei(Fenster.Einstellungen) && pc() == vorher, "alter Stil nur in der Datei");

                    // Schreibgeschützter Ordner: verständliche Meldung statt Absturz.
                    var verbot = new FileSystemAccessRule(Ich, FileSystemRights.Write | FileSystemRights.Delete, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Deny); var recht = Directory.GetAccessControl(o); recht.AddAccessRule(verbot); Directory.SetAccessControl(o, recht);
                    try { var g = Lage.Gesperrt(); var m = Lage.GesperrtText(g); Ist(g != null && m.Contains(o) && m.Contains(T("write-protected", "schreibgeschützten")), "schreibgeschützt erkannt"); Ist(Fehltext(() => Merker.Schreib(Fenster.Einstellungen, "Stil", "win")).Contains(T("can't save", "kann nicht")), "Speichern meldet den Grund"); }
                    finally { recht.RemoveAccessRule(verbot); Directory.SetAccessControl(o, recht); }
                    Ist(Lage.Gesperrt() == null, "danach wieder beschreibbar");
                });
            }
            finally { Directory.Delete(o, true); }
        }
        static string Symbolordner() { return Symbole.Zwischenspeicher; }

        // ---------- Selbst-Update der drei Arten ----------
        static void Selbstupdate()
        {
            var o = NeuerOrdner(); var api = GitHub.Umleitung; var neustart = Aktualisierung.Neustart; var exe = Path.Combine(o, "WinUtilityTools.exe"); var neu = Inhalt("neue WUT", 4096);
            Func<string, string, GitHub.Release> rel = (tag, summe) => new GitHub.Release { tag_name = tag, assets = new[] { "SHA256.txt", "WinUtilityTools-Portable.zip", "WinUtilityTools-Setup.exe", "WinUtilityTools.exe" }.Select(n => new GitHub.Datei { name = n, browser_download_url = "https://github.com/nilszh/win-utility-tools/releases/download/" + tag + "/" + n, digest = "sha256:" + (n == "WinUtilityTools.exe" ? summe : new string('0', 64)) }).ToArray() };
            try
            {
                GitHub.Umleitung = u => GitHub.Api + new Uri(u).AbsolutePath.TrimStart('/'); Ersatz.Roh = p => p.EndsWith("/WinUtilityTools.exe") ? Binaer(neu) : null;
                foreach (Laufart art in Enum.GetValues(typeof(Laufart))) Anderswo(exe, () =>
                {
                    Weg(); File.WriteAllText(exe, "alte WUT"); File.Delete(exe + ".alt"); if (art == Laufart.Portabel) File.WriteAllText(Path.Combine(o, Lage.Marke), ""); if (art == Laufart.Installiert) { Registrierung.Schreib(Installation.Schluessel, "InstallLocation", o, RegistryValueKind.String); Registrierung.Schreib(Installation.Schluessel, "DisplayVersion", "0.7.0", RegistryValueKind.String); }
                    Lage.Pc = () => "probe"; Lage.Bestimme(); Ist(Lage.Art == art, "Art: " + art); Merker.Schreib(Fenster.Einstellungen, "Stil", "win"); Func<string> version = () => Registrierung.Lies(Installation.Schluessel, "DisplayVersion") as string; string gestartet = null; Aktualisierung.Neustart = x => gestartet = x;
                    Aktualisierung.Installiere(rel("v0.9.0", Summe(neu)), z => { }); Ist(gestartet == exe && File.ReadAllBytes(exe).SequenceEqual(neu) && File.ReadAllText(exe + ".alt") == "alte WUT" && !File.Exists(exe + ".neu"), art + ": getauscht und neu gestartet");
                    Ist(version() == (art == Laufart.Installiert ? "0.9.0" : null), art + ": Version unter „Installierte Apps“: " + version()); if (art == Laufart.Installiert) Ist((int)Registrierung.Lies(Installation.Schluessel, "EstimatedSize") == 4 && (int)Registrierung.Lies(Installation.Schluessel, "VersionMinor") == 9, "Größe und Nummer dazu");
                    Aktualisierung.RaeumeAuf(); Ist(!File.Exists(exe + ".alt"), art + ": alte Datei weg"); Lage.Bestimme(); Ist(Lage.Art == art && Merker.Lies(Fenster.Einstellungen, "Stil") == "win", art + ": Art und Daten bleiben");

                    // Falsche Prüfsumme und misslungener Start lassen alles beim Alten.
                    var stand = File.ReadAllBytes(exe); gestartet = null; Ist(Fehltext(() => Aktualisierung.Installiere(rel("v0.9.1", new string('1', 64)), z => { })) != "" && gestartet == null && File.ReadAllBytes(exe).SequenceEqual(stand) && !File.Exists(exe + ".neu"), art + ": falsche Prüfsumme");
                    File.WriteAllText(exe, "läuft"); Aktualisierung.Neustart = x => { throw new IOException("Absicht"); }; var kam = false; try { Aktualisierung.Installiere(rel("v0.9.1", Summe(neu)), z => { }); } catch (IOException) { kam = true; } Ist(kam && File.ReadAllText(exe) == "läuft" && version() == (art == Laufart.Installiert ? Aktualisierung.Jetzige.ToString() : null), art + ": Start misslungen, zurückgestellt");

                    // Ältere Version: Die portable Art darf nicht hinter 0.7.0 zurück.
                    Aktualisierung.Neustart = x => gestartet = x; var liste = string.Join("|", Aktualisierung.Aeltere(new[] { "v0.6.0", "v0.7.0", "v0.3.0", "v0.8.0" }.Select(x => rel(x, Summe(neu))), new Version(0, 8, 0)).Select(r => r.tag_name)); Ist(liste == (art == Laufart.Portabel ? "v0.7.0" : "v0.7.0|v0.6.0"), art + ": ältere Versionen " + liste);
                    var m = Fehltext(() => Aktualisierung.Installiere(rel("v0.6.0", Summe(neu)), z => { })); Ist((m != "") == (art == Laufart.Portabel) && File.ReadAllBytes(exe).SequenceEqual(neu) == (art != Laufart.Portabel) && version() == (art == Laufart.Installiert ? "0.6.0" : null), art + ": Wechsel zu 0.6.0");
                    // 0.6.0 trägt sich nach einem eigenen Update nicht ein. Das holt der nächste Start nach.
                    Installation.Vermerke(new Version(0, 7, 1)); Ist(version() == (art == Laufart.Installiert ? "0.7.1" : null), art + ": Version beim Start nachgetragen");
                });
                // Der Installierte Ordner zählt, nicht die bloße Existenz des Eintrags.
                Anderswo(Path.Combine(o, "anderswo", "WinUtilityTools.exe"), () => { Weg(); Registrierung.Schreib(Installation.Schluessel, "InstallLocation", o, RegistryValueKind.String); Lage.Bestimme(); Installation.Vermerke(new Version(9, 9, 9)); Ist(Lage.Art == Laufart.Einzeln && Registrierung.Lies(Installation.Schluessel, "DisplayVersion") == null, "einzelne Datei neben einer Installation ändert deren Eintrag nicht"); });
            }
            finally { GitHub.Umleitung = api; Aktualisierung.Neustart = neustart; Ersatz.Roh = null; Directory.Delete(o, true); }
        }

        // ---------- Fenster des Setups ----------
        static void KnipsSetup(SetupFenster f, string datei)
        {
            f.UpdateLayout(); var name = Path.GetFileNameWithoutExtension(datei);
            foreach (var t in Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible && x.Text.Trim() != ""))
            {
                if (t.Text != "English" && t.Text != "Deutsch") Ist(!Falsch(Regex.Replace(t.Text, @"[A-Za-z]:\\[^""]*?(?=\. |$)", " "), Sprache.Deutsch), "falsche Sprache, " + name + ": " + t.Text);
                var r = t.TransformToAncestor(f).TransformBounds(new Rect(0, 0, t.ActualWidth, t.ActualHeight)); Ist(r.Left >= 0 && r.Right <= f.ActualWidth, "abgeschnitten, " + name + ": " + t.Text);
                if (System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(t) != null) Ist(false, "abgeschnitten, " + name + ": " + t.Text);
            }
            var rolle = Alle<System.Windows.Controls.ScrollViewer>(f).First(x => x.Content is Bereich); Ist(rolle.ScrollableHeight == 0, "Seite passt ohne Rollen, " + name + ": " + rolle.ScrollableHeight);
            var c = (FrameworkElement)f.Content; var b = new RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual();
            using (var z = d.RenderOpen()) { var r = new Rect(0, 0, c.ActualWidth, c.ActualHeight); z.DrawRectangle(f.Background, null, r); z.DrawRectangle(new VisualBrush(c) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = r }, null, r); }
            b.Render(d); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(datei)) p.Save(s);
        }

        static void Setupbilder(string ordner, string lauf)
        {
            var de = lauf.EndsWith("-de"); Sprache.Deutsch = de; Directory.CreateDirectory(ordner); new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext()); Fenster.Bewegung = () => false;
            var o = NeuerOrdner(); StelleSetup(o, @"HKCU\Software\" + wurzel, @"Local\WUT-Test-" + Guid.NewGuid().ToString("N")); Einrichtung.Eigene = Path.Combine(o, "WinUtilityTools-Setup.exe"); File.WriteAllText(Einrichtung.Eigene, "Setup"); var zeigt = 0; var gestartet = "";
            Func<string, SetupFenster> neu = a => { var f = new SetupFenster(Angaben.Lies(a == "" ? new string[0] : a.Split('~'), Einrichtung.Eigene)) { Left = -6000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; f.Starte = x => gestartet = x; f.Show(); Pumpe(150); return f; };
            Action<SetupFenster, string> knips = (f, n) => { Setupzugang(f, n); KnipsSetup(f, Path.Combine(ordner, lauf + "-" + (++zeigt) + "-" + n + ".png")); };
            Action<SetupFenster, string> klick = (f, n) => { var b = Alle<System.Windows.Controls.Primitives.ButtonBase>(f).FirstOrDefault(x => x.IsVisible && x.IsEnabled && ((x.Content as string) == n || System.Windows.Automation.AutomationProperties.GetName(x) == n)); Ist(b != null, "Knopf im Setup: " + n); if (b == null) return; var h = b as System.Windows.Controls.CheckBox; if (h != null) h.IsChecked = h.IsChecked != true; b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(50); };
            Action<SetupFenster> warte = f => { var ende = DateTime.Now.AddSeconds(20); do Pumpe(50); while (f.Beschaeftigt && DateTime.Now < ende); Pumpe(100); }; Func<SetupFenster, string, bool> steht = (f, s) => Alle<System.Windows.Controls.TextBlock>(f).Any(x => x.IsVisible && x.Text.Contains(s));
            try
            {
                var f = neu(""); f.Close(); Ist(f.Ergebnis == Code.Abgebrochen && !Directory.Exists(Einrichtung.Standard), "Abbrechen ändert nichts");
                // Auf den Bildern steht der übliche Ort, installiert wird in den Probe-Ordner.
                var probe = Einrichtung.Standard; Einrichtung.Standard = @"C:\Program Files\Win Utility Tools"; f = neu(""); Einrichtung.Standard = probe; Ist(steht(f, T("Install WUT", "WUT installieren")), "Startseite"); knips(f, "start"); Farbwechsel(f); Ist(f.Height <= SystemParameters.WorkArea.Height, "Setup passt auf den Bildschirm");
                klick(f, de ? "English" : "Deutsch"); Ist(Sprache.Deutsch == !de && steht(f, T("Install WUT", "WUT installieren")), "Sprache umgeschaltet"); klick(f, de ? "Deutsch" : "English"); Ist(Sprache.Deutsch == de, "Sprache zurück");
                var feld = Alle<System.Windows.Controls.TextBox>(f).Single(); feld.Text = "Unsinn"; klick(f, T("Install", "Installieren")); warte(f); Ist(f.Ergebnis == Code.Angaben && steht(f, T("That didn't work", "Das hat nicht geklappt")), "falscher Ordner gemeldet"); knips(f, "fehler"); klick(f, T("Back", "Zurück")); feld = Alle<System.Windows.Controls.TextBox>(f).Single(); feld.Text = probe;
                bool frei; using (new System.Threading.Mutex(true, Einrichtung.Sperren[1], out frei)) { klick(f, T("Install", "Installieren")); warte(f); Ist(f.Ergebnis == Code.Laeuft && steht(f, T("Please close WUT first", "Bitte schließe zuerst WUT")), "Bitte ums Schließen"); knips(f, "laeuft"); }
                // Mitten in der Arbeit anhalten, damit das Bild sie zeigt.
                var weiter = new System.Threading.ManualResetEvent(false); Einrichtung.vorSchritt = () => weiter.WaitOne(20000); klick(f, T("Try again", "Erneut versuchen")); Pumpe(150); knips(f, "arbeit"); f.Close(); Ist(f.IsVisible && f.Beschaeftigt, "Schließen wartet auf das Setup"); weiter.Set(); warte(f); Einrichtung.vorSchritt = () => { };
                Ist(f.Ergebnis == Code.Gut && steht(f, T("WUT is installed", "WUT ist installiert")) && Merker.Lies(Einrichtung.Datenorte[0], "Sprache") == T("en", "de"), "installiert, Sprache weitergegeben"); knips(f, "fertig"); klick(f, T("Finish", "Fertig")); Ist(gestartet == Path.Combine(probe, "WinUtilityTools.exe"), "WUT gestartet: " + gestartet);
                gestartet = ""; Einrichtung.Version = new Version(0, 8, 0); f = neu(""); Ist(steht(f, T("Update WUT", "WUT aktualisieren")), "Update erkannt"); knips(f, "update"); klick(f, T("Create a desktop icon", "Symbol auf dem Desktop anlegen")); klick(f, T("Update", "Aktualisieren")); warte(f); Ist(!File.Exists(Einrichtung.LinkDesktop) && Einrichtung.VorhandeneVersion == "0.8.0", "aktualisiert ohne Symbol");
                klick(f, T("Start WUT now", "WUT jetzt starten")); klick(f, T("Finish", "Fertig")); Ist(gestartet == "", "auf Wunsch nicht gestartet"); Einrichtung.Version = new Version(0, 7, 0); f = neu(""); Ist(steht(f, T("Go back to an older version", "Zu einer älteren Version wechseln")), "ältere Version klar benannt"); f.Close();
                Einrichtung.Programm = () => { throw new IOException(T("The disk is full.", "Der Datenträger ist voll.")); }; f = neu(""); klick(f, T("Replace", "Ersetzen")); warte(f); Ist(f.Ergebnis == Code.Fehler && steht(f, T("Nothing was changed", "Es wurde nichts geändert")), "Fehler auf halbem Weg gemeldet"); f.Close();
                File.WriteAllText(Path.Combine(probe, "eigenes.txt"), "fremd"); f = neu("/uninstall"); Ist(Alle<System.Windows.Controls.CheckBox>(f).Single().IsChecked == false, "Vorgabe: Daten behalten"); knips(f, "weg"); klick(f, T("Uninstall", "Deinstallieren")); warte(f); Ist(f.Ergebnis == Code.Gut && steht(f, T("not part of WUT", "nicht zu WUT gehören")) && Registrierung.Gibt(Einrichtung.Datenorte[0]), "deinstalliert, Daten und fremde Datei da"); knips(f, "weg-fertig"); f.Close();
            }
            finally { Einrichtung.vorSchritt = () => { }; Directory.Delete(o, true); }
        }
    }
}
