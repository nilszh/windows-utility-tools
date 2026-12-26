// Tests für den Start aus einer ZIP, für fehlende oder zu lange Zwischenordner und für die Meldung auf der Seite „Programme“.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        const string Zipordner = "96d94559-bfab-4ea3-9b5b-eda6e0b6ba45_WinUtilityTools-Portable.zip.a45"; // so gemessen unter Windows 11

        static void Zipstart()
        {
            var alt = Archivstart.Verlegte; var temp = @"C:\Users\Probe\AppData\Local\Temp\";
            try
            {
                Archivstart.Verlegte = () => new[] { @"D:\Tmp\", @"C:\Windows\Temp", null, "" };
                foreach (var x in new[] { Zipordner, Zipordner.ToUpperInvariant(), "Temp1_WinUtilityTools-Portable.zip", "Temp12_WUT (1).zip", "7zO4A8B2C1D", "7zO1234.tmp", "Rar$EXa3040.42090", "Rar$EXa3040.42090.rartemp", "Rar$EX00.123" })
                    foreach (var oben in new[] { temp, temp.ToUpperInvariant(), temp + @"2\", @"D:\Tmp\", @"d:\tmp\", @"C:\Windows\Temp\", @"\\?\" + temp, temp.Replace('\\', '/') })
                    {
                        Ist(Archivstart.Ordner(oben + x) != null, "Start aus dem Archiv: " + oben + x); Ist(Path.GetFileName(Archivstart.Ordner(oben + x + @"\WUT\bin\")) == x, "auch in einem Unterordner: " + oben + x);
                    }
                foreach (var x in new[] { @"C:\Users\Probe\Downloads\WinUtilityTools-Portable", @"C:\Users\Probe\Downloads\WinUtilityTools-Portable.zip", @"C:\Users\Probe\Downloads\Temp1_WUT.zip", @"C:\Users\Probe\Downloads\" + Zipordner, @"E:\7zO4A8B2C1D", @"E:\Rar$EXa3040.42090", @"E:\", @"C:\Program Files\Win Utility Tools",
                    temp, temp + "WUT", temp + "WinUtilityTools-Portable.zip", temp + "WinUtilityTools-Portable", temp + "wut-0123456789abcdef0123456789abcdef", temp + "96d94559-bfab-4ea3-9b5b-eda6e0b6ba45", temp + "Temp1_WUT", temp + "Temp_WUT.zip", temp + "7zOrdner", temp + "7-Zip", temp + "Rar$", temp + @"WUT\" + Zipordner, @"D:\Tmp\WUT", @"\\server\Temp\" + Zipordner, "", null })
                    Ist(Archivstart.Ordner(x) == null, "kein Fehlalarm: " + x);
            }
            finally { Archivstart.Verlegte = alt; }
            Ist(Archivstart.Verlegte().Any(x => Installation.Gleich(x, Path.GetTempPath())) && Archivstart.Ordner(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)) == null, "eigener Temp-Ordner bekannt, dieses Programm läuft normal");

            // Mit echten Ordnern: ohne und mit Marke, kurzer Name, alte Daten bleiben unberührt.
            var g = Guid.NewGuid().ToString(); var o = Path.Combine(Path.GetTempPath(), g + "_WUT-Test.zip.0ab"); Directory.CreateDirectory(o);
            try
            {
                var exe = Path.Combine(o, "WinUtilityTools.exe"); File.WriteAllText(exe, "x");
                Anderswo(exe, () =>
                {
                    Lage.Bestimme(); Ist(Lage.Art == Laufart.Einzeln && Archivstart.Ordner(Lage.Ordner) != null, "ohne Marke hält sich WUT für eine einzelne Datei, erkannt wird es trotzdem");
                    File.WriteAllText(Path.Combine(o, Lage.Marke), ""); Lage.Bestimme(); Ist(Lage.Art == Laufart.Portabel && Archivstart.Ordner(Lage.Ordner) != null, "mit Marke auch erkannt"); Sprache.Lies(); var de = Sprache.Deutsch;
                    Ist(!Directory.Exists(Path.Combine(o, Lage.DatenName)), "Erkennen legt nichts an"); Ist(!Archivstart.Daten(o).Any(x => x.Contains(g)) && Archivstart.Text(new List<string>()).IndexOf(Lage.DatenName) < 0, "ohne Daten kein Satz dazu");
                    var daten = Path.Combine(o, Lage.DatenName); Directory.CreateDirectory(daten); File.WriteAllText(Path.Combine(daten, "Settings.json"), "{}"); var zweiter = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + "_WUT-Test.zip.0ac"); Directory.CreateDirectory(zweiter);
                    try { var l = Archivstart.Daten(zweiter); var t = Archivstart.Text(l); Ist(l.Any(x => x.EndsWith(g + @"_WUT-Test.zip.0ab\WUT-Data")) && t.Contains(l[0]) && File.ReadAllText(Path.Combine(daten, "Settings.json")) == "{}", "Daten eines früheren Starts im Hinweis genannt und unberührt"); } finally { Directory.Delete(zweiter); }
                });
                var kurz = Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c for %I in (\"" + o + "\") do @echo %~sI", null).Text.Trim();
                if (kurz.Contains("~")) Ist(Archivstart.Ordner(kurz) != null, "kurzer Name: " + kurz); else Console.WriteLine("Kurze Namen gibt es auf diesem Laufwerk nicht.");
            }
            finally { Directory.Delete(o, true); }
            foreach (var de in new[] { false, true }) { var alteSprache = Sprache.Deutsch; Sprache.Deutsch = de; var t = Archivstart.Text(new List<string> { @"C:\x\WUT-Data" }); Sprache.Deutsch = alteSprache; Ist(t.Contains(de ? "Alle extrahieren" : "Extract All") && t.Contains(@"C:\x\WUT-Data"), "Hinweis in beiden Sprachen"); }
        }

        static void Zwischenordner()
        {
            var o = NeuerOrdner(); var temp = Lage.Temp; var basis = Lage.ErsatzBasis; var exe = Winget.Exe; var ersatz = Path.Combine(o, "Ersatz"); Directory.CreateDirectory(ersatz); Func<int> reste = () => Directory.GetFileSystemEntries(ersatz).Length;
            try
            {
                Ist(basis == Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"), "Ersatz liegt in Windows\\Temp"); Lage.ErsatzBasis = ersatz;
                // Ordner fehlt: Er entsteht neu.
                Lage.Temp = Path.Combine(o, @"WUT-Data\Temp"); using (var d = new Zwischendatei(".json")) { File.WriteAllText(d.Pfad, "x"); Ist(Path.GetDirectoryName(d.Pfad) == Lage.Temp && reste() == 0, "fehlender Ordner neu angelegt"); } Ist(Directory.GetFileSystemEntries(Lage.Temp).Length == 0, "nichts bleibt liegen");
                Directory.Delete(Path.Combine(o, "WUT-Data"), true); GitHub.ImOrdner(d => { File.WriteAllText(d, "x"); Ist(d.StartsWith(Lage.Temp), "Installer im neu angelegten Ordner"); }); Ist(Directory.GetFileSystemEntries(Lage.Temp).Length == 0 && reste() == 0, "Installer-Ordner weg");
                using (new Zwischendatei(".json")) Directory.Delete(Path.Combine(o, "WUT-Data"), true); Ist(true, "Ordner während der Nutzung verschwunden: Aufräumen scheitert nicht");

                // Pfad zu lang: genau an der Grenze von WinGet, 259 Zeichen gehen, 260 nicht. Der Name hat 41.
                foreach (var zuLang in new[] { false, true })
                {
                    var ziel = 259 - 41 - 1 + (zuLang ? 1 : 0); var lang = o; while (ziel - lang.Length > 101) lang += "\\" + new string('a', 60); lang += "\\" + new string('b', ziel - lang.Length - 1); Lage.Temp = lang; string p;
                    using (var d = new Zwischendatei(".json")) { p = d.Pfad; File.WriteAllText(p, "x"); Ist(p.StartsWith(zuLang ? ersatz : lang) && p.Length < 260 && (zuLang || p.Length == 259), "Länge " + p.Length + ", Ersatz: " + zuLang); }
                    Ist(!File.Exists(p) && reste() == 0, "danach aufgeräumt, Ersatz: " + zuLang);
                }
                GitHub.ImOrdner(d => { File.WriteAllText(d, "x"); Ist(d.StartsWith(ersatz) && Path.GetFileName(d) == "setup.exe", "Installer im Ersatzordner"); }); Ist(reste() == 0, "Installer-Ersatz weg");

                // Lässt sich nicht anlegen: An der Stelle liegt eine Datei.
                File.WriteAllText(Path.Combine(o, "Datei"), "x"); Lage.Temp = Path.Combine(o, @"Datei\Temp"); using (var d = new Zwischendatei(".json")) { Ist(d.Pfad.StartsWith(ersatz), "nicht anlegbar: Ersatz"); File.WriteAllText(d.Pfad, "x"); Zugesperrt(Path.GetDirectoryName(d.Pfad), Fenster.Admin()); } Ist(reste() == 0, "Ersatz weg");
                // Schreiben verboten.
                Lage.Temp = Path.Combine(o, "Zu"); Directory.CreateDirectory(Lage.Temp); var verbot = new FileSystemAccessRule(Ich, FileSystemRights.CreateFiles | FileSystemRights.CreateDirectories, AccessControlType.Deny); var recht = Directory.GetAccessControl(Lage.Temp); recht.AddAccessRule(verbot); Directory.SetAccessControl(Lage.Temp, recht);
                try { using (var d = new Zwischendatei(".json")) Ist(d.Pfad.StartsWith(ersatz), "schreibgeschützt: Ersatz"); } finally { recht.RemoveAccessRule(verbot); Directory.SetAccessControl(Lage.Temp, recht); }
                // Mit Adminrechten bleiben nur Administratoren und Windows. Geerbt wird nichts.
                Ist(Lage.Rechte(true).GetSecurityDescriptorSddlForm(AccessControlSections.Owner | AccessControlSections.Access) == "O:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)", "Rechte des Ersatzordners: " + Lage.Rechte(true).GetSecurityDescriptorSddlForm(AccessControlSections.Owner | AccessControlSections.Access));

                // Ein nachgestelltes WinGet: Beim ersten Versuch verschwindet WUT-Data. Es meldet dann denselben Code wie das echte.
                var falsch = Path.Combine(o, "winget.cmd"); File.WriteAllText(falsch, "@echo off\r\nif not \"%1\"==\"export\" exit /b 0\r\nif not exist \"%~dp0schon\" (echo x>\"%~dp0schon\"& rd /s /q \"%~dp0WUT-Data\")\r\nif not exist \"%~dp3\" (echo Pfad fehlt& exit /b -2147024893)\r\necho {\"PackageIdentifier\": \"Probe.App\"}>%3\r\n");
                Winget.Exe = falsch; Lage.Temp = Path.Combine(o, @"WUT-Data\Temp"); Ist(Winget.Installiert().SetEquals(new[] { "Probe.App" }) && File.Exists(Path.Combine(o, "schon")), "WUT-Data verschwindet im Lauf: Die Liste lädt trotzdem"); Ist(Directory.GetFileSystemEntries(Lage.Temp).Length == 0 && reste() == 0, "auch danach keine Reste");
                Lage.Temp = Path.Combine(o, @"Datei\Temp"); Ist(Winget.Installiert().SetEquals(new[] { "Probe.App" }) && reste() == 0, "Liste über den Ersatzordner");
            }
            finally { Lage.Temp = temp; Lage.ErsatzBasis = basis; Winget.Exe = exe; Directory.Delete(o, true); }
        }
        // Der echte Ordner hat genau die verlangten Rechte und erbt nichts.
        static void Zugesperrt(string ordner, bool admin)
        {
            var r = Directory.GetAccessControl(ordner); var ist = r.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToList(); var soll = Lage.Rechte(admin).GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().Select(x => x.IdentityReference.Value);
            Ist(r.AreAccessRulesProtected && ist.All(x => !x.IsInherited) && new HashSet<string>(soll).SetEquals(ist.Select(x => x.IdentityReference.Value)), "Ersatzordner erbt keine Rechte");
        }

        // Ohne gespeicherte Sicherung ändert WUT nichts, auch wenn WUT-Data im Lauf verschwindet.
        static void SicherungZuerst()
        {
            var o = NeuerOrdner(); var exe = Path.Combine(o, "WinUtilityTools.exe"); File.WriteAllText(exe, "x"); File.WriteAllText(Path.Combine(o, Lage.Marke), ""); var daten = Path.Combine(o, Lage.DatenName);
            try
            {
                Anderswo(exe, () =>
                {
                    Lage.Bestimme(); Ist(Lage.Gesperrt() == null, "portabel bereit"); var t = new Tweak { id = "zipweg", name = Paar("Probe"), reg = new[] { B + @"\Zip|Zahl|1|0" } }; Func<int> zahl = () => (int)Registrierung.Lies(B + @"\Zip", "Zahl"); Registrierung.Schreib(B + @"\Zip", "Zahl", 7, RegistryValueKind.DWord);
                    Directory.Delete(daten, true); TweakKern.Einschalten(t); Ist(zahl() == 1 && Speicher.Hole("zipweg").Registry[0].Wert == "7", "WUT-Data weg: Ordner und Sicherung entstehen neu, dann erst die Änderung"); Speicher.Vermerke("Probe", "an", "t:zipweg"); Ist(Speicher.Verlauf().Count == 1, "Verlauf auch"); TweakKern.Ausschalten(t); Ist(zahl() == 7, "rückgängig");
                    Directory.Delete(daten, true); File.WriteAllText(daten, "im Weg"); Ist(Fehltext(() => TweakKern.Einschalten(t)).Contains(T("can't save", "kann nicht")) && zahl() == 7, "keine Sicherung möglich: Tweak ändert nichts"); Ist(Fehltext(() => Merker.Schreib(Fenster.Einstellungen, "Stil", "win")) != "", "Einstellungen melden den Fehler");
                    var start = Path.Combine(o, "Autostart"); Directory.CreateDirectory(start); var bat = Path.Combine(start, "x.bat"); File.WriteAllText(bat, "rem"); var gescheitert = false; try { Autostart.Loesche(Autostart.Lies(ProbeOrte(B + @"\ZipStart", start)).Single(), "start-0123456789abcdef0123456789abcdef"); } catch (IOException) { gescheitert = true; } catch (Meldung) { gescheitert = true; } Ist(gescheitert && File.Exists(bat), "keine Sicherung möglich: Autostart-Datei bleibt");
                });
            }
            finally { Directory.Delete(o, true); }
        }

        // Die Seite „Programme“ behauptet nur, was stimmt: Installieren geht, wenn WinGet sonst arbeitet.
        static void Pruefungsmeldung()
        {
            var de = Sprache.Deutsch; Merker.Schreib(Fenster.Einstellungen, "Sprache", de ? "de" : "en"); var exe = Winget.Exe; var f = new Fenster { merkeGruppen = false }; var trotzdem = T("You can still install programs.", "Du kannst trotzdem Programme installieren."); var stumm = T("WinGet is not responding: ", "WinGet antwortet nicht: ");
            try
            {
                Winget.Exe = Ausfuehrer.System32("cmd.exe"); // nur „vorhanden“, wird nicht gestartet
                Action<string, bool, bool> pruefe = (was, geht, meldet) => { f.Oeffne("Programme"); Ist(Liest(f, trotzdem) == geht && Liest(f, stumm) == (meldet && !geht), "Meldung: " + was); var c = Wahl(f, "Brave"); Ist(c != null && c.IsEnabled == geht, "Brave wählbar: " + was); };
                f.installiert = null; f.vorhandeneApps = new HashSet<string>(); f.updates = null; pruefe("Prüfung läuft noch", false, false);
                f.ladefehler["Programme"] = new InvalidOperationException("Probe 0x80070003"); pruefe("Updates noch offen", false, true);
                f.updates = new List<ProgrammUpdate>(); pruefe("nur die Prüfung scheitert", true, true); Ist(Liest(f, "Probe 0x80070003"), "Grund steht dabei"); f.Vormerken(new[] { "p:Brave.Brave" }, "Probe"); Ist(f.Ausfuhr().SequenceEqual(new[] { "p:Brave.Brave" }), "auch ein Profil lässt sich laden"); f.Entmerke("p:Brave.Brave");
                Winget.Exe = @"C:\gibt es nicht\winget.exe"; pruefe("WinGet fehlt", false, true);
            }
            finally { Winget.Exe = exe; f.Close(); Sprache.Deutsch = de; }
        }
    }
}
