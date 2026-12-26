// Restesuche nach dem Deinstallieren. Alles liegt in einem eigenen Temp-Ordner und unter HKCU\Software\WUT-Test, die Programme sind erfunden.
// Dienste und Firewall-Regeln sind nur Probe-Schlüssel, der Wiederherstellungspunkt ist nachgestellt, Aufgaben werden nicht angelegt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        const string RB = B + @"\Reste";
        static Restorte ProbeOrte(string o)
        {
            Func<string, bool, bool, Restorte.Ort> ort = (p, b, g) => new Restorte.Ort { Pfad = p, Benutzer = b, Programme = g };
            return new Restorte
            {
                Ordner = new[] { ort(o + @"\PF", false, true), ort(o + @"\Daten", false, false), ort(o + @"\Local", true, false), ort(o + @"\Roaming", true, false) }, Verweise = new[] { o + @"\Start" },
                Software = new[] { ort(RB + @"\HKCU", true, false), ort(RB + @"\HKLM", false, false) }, AppPaths = new[] { RB + @"\AppPaths" }, Dienste = RB + @"\Dienste", Regeln = RB + @"\Regeln",
                Autostart = new[] { new AutostartOrt { Pfad = RB + @"\Run", Freigabe = RB + @"\Frei", Quelle = () => "Probe" }, new AutostartOrt { Ordner = o + @"\Start\Autostart", Freigabe = RB + @"\Frei", Quelle = () => "Probe" } }
            };
        }
        static ArpEintrag Arp(string schluessel, string name, string firma = "", string ort = "", string weg = "", string icon = null, bool benutzer = false) { return new ArpEintrag { Arp = (benutzer ? @"ARP\User\X64\" : @"ARP\Machine\X64\") + schluessel, Name = name, Version = "1.0", Hersteller = firma, Ort = ort, Weg = weg, Icon = icon }; }
        static Spur Gemerkt(params ArpEintrag[] e) { return Reste.Merke(Installierte.Liste(e)[0], e); }
        static void Datei(string p, string inhalt = "x") { Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, inhalt); }
        static void Kreuzung(string link, string ziel) { Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c mklink /J \"" + link + "\" \"" + ziel + "\"", null).Code == 0, "Junction angelegt"); }
        static string Wirft(Action a) { try { a(); return null; } catch (OperationCanceledException) { return "abgebrochen"; } catch (Exception x) { return x.Message; } }

        static void Restesuche()
        {
            var o = Path.Combine(Reste.Normal(Path.GetTempPath()), "wut-reste-" + Guid.NewGuid().ToString("N").Substring(0, 8)); foreach (var x in new[] { "PF", "Daten", "Local", "Roaming", @"Start\Autostart" }) Directory.CreateDirectory(o + "\\" + x);
            var dienst = Reste.dienstWeg; var regel = Reste.regelWeg; var alle = Reste.alle; var korb = Reste.inDenKorb; var ablage = Autostart.Ablage; Autostart.Ablage = o + @"\Ablage";
            Reste.dienstWeg = n => { using (var k = Registry.CurrentUser.OpenSubKey(RB.Substring(5) + @"\Dienste", true)) k.DeleteSubKeyTree(n); }; Reste.regelWeg = n => Registrierung.LoescheWert(RB + @"\Regeln", n); Reste.alle = () => new List<ArpEintrag>(); Reste.inDenKorb = p => { throw new InvalidOperationException("Kein Papierkorb im Test."); };
            try { Restnamen(); Restsperren(); Resttreffer(o); Restnachbarn(o); Restverknuepft(o); Restsicherung(o); Restabbruch(o); Restloeschen(o); Restaufgaben(); Restkorb(o); Restfenster(); }
            finally
            {
                Reste.dienstWeg = dienst; Reste.regelWeg = regel; Reste.alle = alle; Reste.inDenKorb = korb; Autostart.Ablage = ablage;
                foreach (var l in new[] { @"\Local\Kreuzfirma", @"\PF\Kreuzprobe", @"\Halt\Link" }) if (Directory.Exists(o + l) && (File.GetAttributes(o + l) & FileAttributes.ReparsePoint) != 0) Directory.Delete(o + l); // nur die Verknüpfung
                Directory.Delete(o, true);
            }
        }

        static void Restnamen()
        {
            Func<string, bool, string> w = (s, v) => Reste.Kern(string.Concat(Reste.Woerter(s, v)));
            Ist(w("Probe Studio 5.0.1", false) == "probestudio" && w("Notepad++ (64-bit x64)", false) == "notepad++" && w("7-Zip 24.09 (x64)", false) == "7zip" && w("Paint.NET", false) == "paintnet" && w("2048 Probe", false) == "2048probe" && w("Probe 4.2", true) == "probe4.2", "Name ohne Version und Bauart");
            Ist(string.Join(" ", Reste.Hersteller("Probe Werke GmbH")) == "Probe Werke" && string.Concat(Reste.Hersteller("Probe, Inc.")).Trim(',') == "Probe", "Hersteller ohne Rechtsform");
            foreach (var x in new[] { "Update", "Player", "App", "VLC", "Git", "123456", "", "Launcher", "Microsoft" }) Ist(!Reste.Brauchbar(Reste.Kern(x)), "zu kurz oder zu allgemein: " + x); Ist(Reste.Brauchbar("probestudio"), "brauchbarer Name");
            Ist(Reste.Programmdatei("\"C:\\P a\\x.exe\" /S") == @"C:\P a\x.exe" && Reste.Programmdatei(@"C:\P a\x.exe /S") == @"C:\P a\x.exe" && Reste.Programmdatei(@"C:\P a\x.exe") == @"C:\P a\x.exe", "Datei am Anfang eines Befehls");
        }

        static void Restsperren()
        {
            Func<Environment.SpecialFolder, string> f = Restorte.Pfad; var s = new Sperrliste(); var win = f(Environment.SpecialFolder.Windows); var c = Path.GetPathRoot(win); var pf = f(Environment.SpecialFolder.ProgramFiles); var pf32 = f(Environment.SpecialFolder.ProgramFilesX86); var pd = f(Environment.SpecialFolder.CommonApplicationData); var ich = f(Environment.SpecialFolder.UserProfile); var lokal = f(Environment.SpecialFolder.LocalApplicationData); var roam = f(Environment.SpecialFolder.ApplicationData);
            var zu = new List<string> { null, "", "C:", c, "\"" + c + "\"", @"\\server\freigabe\x", "relativ", @"C:x", win, win + @"\System32", win.ToUpperInvariant() + @"\Temp\x", pf, pf + "\\", pf.ToLowerInvariant(), pf.Replace('\\', '/'), pf + @"\Probe\..", pf + @"\Probe\..\..\Windows", pf + @"\.", @"\\?\" + pf, pf32, pf + @"\Common Files", pf + @"\Common Files\Probe", pf32 + @"\Common Files\Probe", pf + @"\Windows Defender", pf + @"\WindowsApps\x", pf + @"\Microsoft Office", pf32 + @"\Microsoft\Edge", pd, pd + @"\Microsoft\x", pd + @"\Package Cache\{x}", ich, Path.GetDirectoryName(ich), Path.GetDirectoryName(ich) + @"\Public\x", Path.GetDirectoryName(ich) + @"\wut-anderer\AppData\Local\Probe", ich + @"\Documents\Probe", ich + @"\Desktop", ich + @"\Downloads\Probe", ich + @"\Saved Games\Probe", ich + @"\AppData", lokal, lokal + @"\Programs", lokal + @"\Temp", lokal + @"\Microsoft\x", lokal + @"\Packages\x", Restorte.LocalLow, roam, roam + @"\Microsoft\Windows", f(Environment.SpecialFolder.StartMenu), f(Environment.SpecialFolder.Programs), f(Environment.SpecialFolder.Startup), f(Environment.SpecialFolder.CommonDesktopDirectory), c + "$Recycle.Bin\\x", c + "System Volume Information", c + "Windows.old\\x", Lage.Daten, Lage.JePc, Lage.Ordner, "%ProgramFiles%", "%windir%\\x" };
            foreach (var x in zu) Ist(s.Zu(Reste.Normal(x)), "gesperrt: " + (x ?? "null"));
            var kurz = Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c for %I in (\"" + pf + "\") do @echo %~sI", null).Text.Trim(); Ist(Reste.Normal(kurz).Equals(pf, StringComparison.OrdinalIgnoreCase) && s.Zu(Reste.Normal(kurz)) && s.Zu(Reste.Normal(kurz + @"\Common Files")), "kurzer Name: " + kurz);
            foreach (var x in new[] { pf + @"\Probe Studio", pf32 + @"\Probe\Studio", pd + @"\Probe Studio", lokal + @"\Probe Studio", lokal + @"\Programs\Probe Studio", roam + @"\Probe Studio", c + "ProbeStudio" }) Ist(!s.Zu(Reste.Normal(x)), "nicht gesperrt: " + x);
            var o = Restorte.Echt(); const string h = @"HKLM\SOFTWARE", u = @"HKCU\Software";
            foreach (var x in new[] { "", null, "Microsoft", @"Microsoft\Windows", "Classes", @"Classes\CLSID", "Policies", "WOW6432Node", @"wow6432node\Probe", "Win Utility Tools", "Windows Probe", @"Probe\a\b", @"Probe\", @"\Probe", "RegisteredApplications" }) Ist(Sperrliste.SchluesselZu(h, x, o) && Sperrliste.SchluesselZu(u, x, o), "Schlüssel gesperrt: " + x);
            Ist(Sperrliste.SchluesselZu(@"HKLM\SYSTEM", "Probe", o) && Sperrliste.SchluesselZu("HKLM", "SOFTWARE", o), "fremde Wurzel gesperrt"); Ist(!Sperrliste.SchluesselZu(h, "Probe", o) && !Sperrliste.SchluesselZu(u, @"Probe\Studio", o) && !Sperrliste.SchluesselZu(o.AppPaths[1], "probe.exe", o) && Sperrliste.SchluesselZu(o.AppPaths[1], @"probe.exe\x", o), "Schlüssel erlaubt");
            // Ein Eintrag mit so einem Ort führt zu nichts, auch wenn sein Name passt.
            foreach (var x in new[] { c, pf, win, ich, pf + @"\Common Files" }) { var l = Reste.Suche(new[] { Gemerkt(Arp("a", Path.GetFileName(x) == "" ? "Laufwerk C" : Path.GetFileName(x), "", x)) }, new Restorte(), new List<ArpEintrag>(), () => { }); Ist(l.Count == 0, "Installationsordner " + x + " ist kein Treffer"); }
        }

        static string Zeig(List<Rest> l, string o) { return string.Join("; ", l.Select(r => r.Art + (r.Sicher ? "! " : "? ") + r.Pfad.Replace(o, "").Replace(RB, "")).OrderBy(x => x, StringComparer.Ordinal)); }
        static List<Rest> Such(string o, Spur s, params ArpEintrag[] andere) { return Reste.Suche(new[] { s }, ProbeOrte(o), andere.ToList(), () => { }); }

        static void Resttreffer(string o)
        {
            var ziel = o + @"\PF\Probewerk\Probe Studio"; Datei(ziel + @"\studio.exe"); Datei(ziel + @"\unins000.exe"); Datei(o + @"\Roaming\Probe Studio\einstellung.txt"); Datei(o + @"\Local\Probewerk\Probe Studio\x"); Datei(o + @"\Local\Probe Studio Plus\x"); Datei(o + @"\Daten\Mein Probe Studio\x"); Datei(o + @"\Local\Update\x");
            var e = Arp("ps", "Probe Studio 5.0.1", "Probewerk GmbH", ziel + "\\", "\"" + ziel + "\\unins000.exe\"", ziel + @"\studio.exe"); var s = Gemerkt(e);
            Ist(s.Ordner.SequenceEqual(new[] { ziel }) && s.Exen.Contains("studio") && !s.NurBenutzer, "vorher gemerkt"); Ist(Such(o, s, e).Count == 0, "Eintrag noch da: keine Suche");
            Registrierung.Schreib(RB + @"\HKCU\Probe Studio", "a", 1, RegistryValueKind.DWord); Registrierung.Schreib(RB + @"\HKLM\Probewerk\Probe Studio", "a", 1, RegistryValueKind.DWord); Registrierung.Schreib(RB + @"\HKLM\Probe Studio Plus", "a", 1, RegistryValueKind.DWord);
            Registrierung.Schreib(RB + @"\AppPaths\studio.exe", "", ziel + @"\studio.exe", RegistryValueKind.String); Registrierung.Schreib(RB + @"\AppPaths\fremd.exe", "", o + @"\PF\Fremd\fremd.exe", RegistryValueKind.String);
            Registrierung.Schreib(RB + @"\Run", "Studio", "\"" + ziel + "\\studio.exe\" -auto", RegistryValueKind.String); Registrierung.Schreib(RB + @"\Run", "Fremd", "\"" + ziel + "\\..\\..\\Fremd\\x.exe\"", RegistryValueKind.String); Registrierung.Schreib(RB + @"\Run", "Aehnlich", "\"" + ziel + " Plus\\x.exe\"", RegistryValueKind.String);
            Registrierung.Schreib(RB + @"\Dienste\StudioDienst", "ImagePath", ziel + @"\dienst.exe -k", RegistryValueKind.ExpandString); Registrierung.Schreib(RB + @"\Dienste\StudioDienst", "Type", 16, RegistryValueKind.DWord); Registrierung.Schreib(RB + @"\Dienste\StudioDienst", "ObjectName", "LocalSystem", RegistryValueKind.String);
            Registrierung.Schreib(RB + @"\Dienste\StudioTreiber", "ImagePath", @"\??\" + ziel + @"\t.sys", RegistryValueKind.ExpandString); Registrierung.Schreib(RB + @"\Dienste\StudioTreiber", "Type", 1, RegistryValueKind.DWord); Registrierung.Schreib(RB + @"\Dienste\Fremd", "ImagePath", @"C:\Windows\System32\svchost.exe -k x", RegistryValueKind.ExpandString);
            Registrierung.Schreib(RB + @"\Regeln", "{11111111-1111-1111-1111-111111111111}", "v2.31|Action=Allow|App=" + ziel + @"\studio.exe|Name=Probe|", RegistryValueKind.String); Registrierung.Schreib(RB + @"\Regeln", "{2}", @"v2.31|Action=Allow|App=System|Name=Probe|", RegistryValueKind.String);
            Directory.CreateDirectory(o + @"\Start\Probe"); File.WriteAllBytes(o + @"\Start\Probe\Studio.lnk", Link(0, null, ziel + @"\studio.exe")); File.WriteAllBytes(o + @"\Start\Fremd.lnk", Link(0, null, o + @"\PF\Fremd\x.exe")); File.WriteAllBytes(o + @"\Start\Autostart\Studio.lnk", Link(0, null, ziel + @"\studio.exe"));
            var l = Such(o, s); var soll = @"Autostart! \Run\Studio; Autostart! \Start\Autostart\Studio.lnk; Dienst! \Dienste\StudioDienst; Dienst! \Dienste\StudioTreiber; Ordner! \PF\Probewerk\Probe Studio; Ordner? \Local\Probewerk; Ordner? \Local\Probewerk\Probe Studio; Ordner? \PF\Probewerk; Ordner? \Roaming\Probe Studio; Regel! {11111111-1111-1111-1111-111111111111} → \PF\Probewerk\Probe Studio\studio.exe; Schluessel! \AppPaths\studio.exe; Schluessel? \HKCU\Probe Studio; Schluessel? \HKLM\Probewerk; Schluessel? \HKLM\Probewerk\Probe Studio; Verknuepfung! \Start\Probe\Studio.lnk";
            Ist(Zeig(l, o) == soll, "Treffer: " + Zeig(l, o)); Ist(l.Where(r => r.NurZeigen != null).Select(r => r.Unter).SequenceEqual(new[] { "StudioTreiber" }), "Treiber werden nur angezeigt"); Ist(l.All(r => !string.IsNullOrEmpty(r.Grund()) && r.ArtName != ""), "jeder Fund mit Grund");
            Ist(Wirft(() => Reste.Suche(new[] { s }, ProbeOrte(o), new List<ArpEintrag>(), () => { throw new OperationCanceledException(); })) == "abgebrochen", "Suche lässt sich abbrechen");
            // In der portablen Art liegt die Sicherung in einer Datei, die jeder ändern kann.
            var basis = Speicher.Basis; try { Speicher.Basis = Merker.Vor + o + @"\p"; Ist(Such(o, s).Where(r => r.Art == RestArt.Dienst || r.Art == RestArt.Regel).All(r => r.NurZeigen != null), "portabel: Dienste und Regeln nur anzeigen"); } finally { Speicher.Basis = basis; }
            // Ein Eintrag nur unter HKCU führt nie zu geschützten Orten.
            var b = Gemerkt(Arp("ps", "Probe Studio 5.0.1", "Probewerk GmbH", ziel, "", null, true)); Ist(b.NurBenutzer && Zeig(Such(o, b), o) == @"Ordner? \Local\Probewerk; Ordner? \Local\Probewerk\Probe Studio; Ordner? \Roaming\Probe Studio; Schluessel? \HKCU\Probe Studio", "Benutzereintrag bleibt beim Benutzer: " + Zeig(Such(o, b), o));
            var pf = Restorte.Pfad(Environment.SpecialFolder.ProgramFiles) + @"\WUT Probeopfer"; var beide = Gemerkt(Arp("m", "Doppelt", "", ziel), Arp("b", "Doppelt", "", pf, "\"" + pf + "\\weg.exe\"", pf + @"\x.exe", true)); Ist(!beide.NurBenutzer && beide.Ordner.SequenceEqual(new[] { ziel }) && beide.Nebenbei.Count == 0, "der Benutzereintrag daneben nennt keinen geschützten Ordner: " + string.Join("|", beide.Ordner.Concat(beide.Nebenbei)));
            // Allgemeine Namen und Sammelordner
            Ist(Such(o, Gemerkt(Arp("u", "Update", "")) ).Count == 0, "allgemeiner Name ergibt nichts"); Datei(o + @"\Sammlung\anderes\y.exe"); Datei(o + @"\Sammlung\x.exe"); File.WriteAllBytes(o + @"\Start\Sammlung.lnk", Link(0, null, o + @"\Sammlung\anderes\y.exe"));
            Ist(Zeig(Such(o, Gemerkt(Arp("z", "Zauberding", "", o + @"\Sammlung"))), o) == @"Ordner? \Sammlung; Verknuepfung? \Start\Sammlung.lnk", "Sammelordner ist unsicher");
            // Auch wenn das Programm oder seine Datei so heißt wie der Sammelordner: Allgemeine und zu kurze Namen sind nie sicher.
            foreach (var n in new[] { "Tools", "Games", "Abc" })
            {
                Datei(o + @"\Sammel\" + n + @"\" + n.ToLowerInvariant() + ".exe"); Datei(o + @"\Sammel\" + n + @"\Fremdes\portabel.exe"); var ort = o + @"\Sammel\" + n; var exe = ort + @"\" + n.ToLowerInvariant() + ".exe";
                foreach (var name in new[] { n, "Zauberding" }) { var funde = Such(o, Gemerkt(Arp("t", name, "", ort, "\"" + exe + "\" /weg", exe))); Ist(funde.Count(r => r.Pfad == ort) == 1 && funde.All(r => !r.Sicher), "allgemeiner Ordnername ist nie sicher: " + n + ", " + name + ": " + Zeig(funde, o)); }
            }
            Datei(o + @"\Sammel\Zauberding\z.exe"); Ist(Such(o, Gemerkt(Arp("t", "Zauberding", "", o + @"\Sammel\Zauberding"))).Any(r => r.Sicher && r.Pfad == o + @"\Sammel\Zauberding"), "eigener Name bleibt sicher"); Directory.Delete(o + @"\Sammel", true);
        }

        static void Restnachbarn(string o)
        {
            var ziel = o + @"\PF\Probewerk\Probe Studio"; var s = Gemerkt(Arp("ps", "Probe Studio 5.0.1", "Probewerk GmbH", ziel)); Func<ArpEintrag, string> mit = a => Zeig(Such(o, s, a), o);
            var firma = mit(Arp("n", "Ganz Anderes", "Probewerk Inc.")); Ist(!firma.Contains(@"\Probewerk;") && !firma.EndsWith(@"\Probewerk") && firma.Contains(@"\Local\Probewerk\Probe Studio") && firma.Contains(@"Ordner! \PF\Probewerk\Probe Studio"), "gleicher Hersteller: nur das eigene, nie der Ordner darüber: " + firma);
            var ohne = mit(Arp("n", "Probewerk Maler", "")); Ist(!(ohne + ";").Contains(@"\Probewerk;"), "Hersteller nur im Namen des anderen");
            Datei(o + @"\Local\Probewerk\Maler\x"); Ist(!(mit(Arp("n", "Maler", "Jemand")) + ";").Contains(@"\Local\Probewerk;"), "im Herstellerordner liegt ein anderes Programm"); Directory.Delete(o + @"\Local\Probewerk\Maler", true);
            Ist(!(mit(Arp("n", "Nachbar", "", o + @"\PF\Probewerk\Nachbar")) + ";").Contains(@"\PF\Probewerk;"), "anderes Programm liegt darin");
            foreach (var a in new[] { Arp("n", "Nachbar", "", ziel), Arp("n", "Nachbar", "", ziel + @"\plugin"), Arp("n", "Nachbar", "", "", "\"" + ziel + "\\weg.exe\" /x"), Arp("n", "Nachbar", "", "", "rundll32.exe \"" + ziel + "\\a.dll\",Weg"), Arp("n", "Nachbar", "", "", "", ziel + @"\n.exe"), Arp("n", "Nachbar", "", o + @"\PF\Probewerk") })
                Ist(!mit(a).Contains("!"), "Ordner wird noch gebraucht: " + a.Ort + a.Weg + a.Icon + ": " + mit(a));
            Ist(mit(Arp("n", "Nachbar", "", Path.GetPathRoot(o))).Contains(@"Ordner! \PF\Probewerk\Probe Studio"), "ein unsinniger Ort des Nachbarn sperrt nicht alles");
            var name = mit(Arp("n", "Probe Studio 4.9", "Probewerk GmbH")); Ist(!name.Contains("?"), "andere Version noch da: keine Namenstreffer: " + name); Ist(mit(Arp("neu", "Probe Studio 5.0.1", "x")) == "", "unter anderem Schlüssel wieder installiert");
        }

        static void Restverknuepft(string o)
        {
            var fern = o + @"\Fern"; Datei(fern + @"\Kreuzding\wichtig.txt"); Kreuzung(o + @"\Local\Kreuzfirma", fern); Kreuzung(o + @"\PF\Kreuzprobe", fern + @"\Kreuzding");
            Ist(Such(o, Gemerkt(Arp("k", "Kreuzding", "Kreuzfirma"))).Count == 0, "Junction wird nicht betreten"); Ist(Such(o, Gemerkt(Arp("k", "Kreuzprobe", "", o + @"\PF\Kreuzprobe"))).Count == 0 && Such(o, Gemerkt(Arp("k", "Kreuzding", "", o + @"\Local\Kreuzfirma\Kreuzding"))).Count == 0, "Installationsordner ist oder liegt hinter einer Junction");
            Ist(Reste.Messe(o + @"\Local", () => { }) < 100 && Reste.HatLink(o + @"\Local\Kreuzfirma\Kreuzding") && !Reste.HatLink(fern), "Junction erkannt");
            foreach (var p in new[] { o + @"\Local\Kreuzfirma\Kreuzding", o + @"\PF\Kreuzprobe", Restorte.Pfad(Environment.SpecialFolder.ProgramFiles), Path.GetPathRoot(o) }.Where(x => Reste.In(x, o) || new Sperrliste().Zu(Reste.Normal(x)))) Ist(Wirft(() => Papierkorb.Lege(p)) != null, "Papierkorb lehnt ab: " + p); Ist(File.Exists(fern + @"\Kreuzding\wichtig.txt"), "Ziel der Junction unversehrt");
            // Solange WUT löscht, lässt sich der Weg nicht austauschen.
            Datei(o + @"\Halt\a\b\x.txt"); using (new Papierkorb.Halt(o + @"\Halt\a\b"))
            {
                Ist(Wirft(() => Directory.Move(o + @"\Halt\a", o + @"\Halt\c")) != null && Wirft(() => Directory.Move(o + @"\Halt", o + @"\Halt2")) != null, "Ordner darüber sind festgehalten"); Directory.Move(o + @"\Halt\a\b", o + @"\Halt\b"); Ist(Wirft(() => Directory.Delete(o + @"\Halt\a", true)) != null && Directory.Exists(o + @"\Halt\a"), "der innerste lässt sich nicht leeren");
            }
            Ist(Directory.GetFiles(o + @"\Halt\a").Length == 0, "eigene Datei ist wieder weg"); Kreuzung(o + @"\Halt\Link", fern); Ist(Wirft(() => { using (new Papierkorb.Halt(o + @"\Halt\Link\Kreuzding")) { } }) != null, "Festhalten bemerkt die Junction");
        }

        // Jede Wertart, auch unbekannte und fehlerhafte, dazu leere Namen und Unterschlüssel.
        static string Abbild(string pfad)
        {
            string rest; var z = new List<string>(); using (var w = Registrierung.Wurzel(pfad, out rest)) using (var k = w.OpenSubKey(rest))
            {
                if (k == null) return null; foreach (var n in k.GetValueNames().OrderBy(x => x, StringComparer.Ordinal)) z.Add(n + "=" + Registrierung.LiesRoh(pfad, n).Stempel);
                foreach (var n in k.GetSubKeyNames().OrderBy(x => x, StringComparer.Ordinal)) z.Add("[" + n + "]" + Abbild(pfad + "\\" + n));
            }
            return string.Join("\n", z);
        }
        static void Restsicherung(string o)
        {
            var p = RB + @"\HKCU\Sicherprobe"; var orte = ProbeOrte(o); var alles = Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
            for (int art = 0; art <= 11; art++) if (art != 6) Registrierung.SchreibRoh(p + @"\Arten", "Art " + art, new RohWert { Art = art, Daten = alles.Take(art * 7 + 1).ToArray() }); Registrierung.SchreibRoh(p, "", new RohWert { Art = 1, Daten = new byte[] { 65, 0, 66 } }); Registrierung.SchreibRoh(p, "ohne Daten", new RohWert { Art = 3, Daten = new byte[0] }); Registrierung.SchreibRoh(p, "eigene Art", new RohWert { Art = 0x12345, Daten = alles }); Registrierung.SchreibRoh(p + @"\tief\ä ß 漢", "Text\"\\<>", new RohWert { Art = 2, Daten = System.Text.Encoding.Unicode.GetBytes("%TEMP%\\ü\0\0rest") });
            string rest; using (var w = Registrierung.Wurzel(p + @"\leer", out rest)) w.CreateSubKey(rest).Dispose();
            using (var k = Registry.CurrentUser.CreateSubKey(p.Substring(5) + @"\Rechte")) { var r = k.GetAccessControl(); r.AddAccessRule(new System.Security.AccessControl.RegistryAccessRule(new System.Security.Principal.SecurityIdentifier("S-1-1-0"), System.Security.AccessControl.RegistryRights.ReadKey, System.Security.AccessControl.AccessControlType.Allow)); k.SetAccessControl(r); }
            Func<string> rechte = () => { using (var k = Registry.CurrentUser.OpenSubKey(p.Substring(5) + @"\Rechte")) return k.GetAccessControl().GetSecurityDescriptorSddlForm(System.Security.AccessControl.AccessControlSections.Access); };
            var vorher = Abbild(p); var recht = rechte(); var s = Gemerkt(Arp("s", "Sicherprobe", "")); var l = Such(o, s); Ist(Zeig(l, o) == @"Schluessel? \HKCU\Sicherprobe", "Probe-Schlüssel gefunden: " + Zeig(l, o)); string name = null;
            var e = Reste.Loesche(new List<Spur> { s }, l, orte, n => { name = n; Ist(Abbild(p) == vorher, "Punkt kommt vor dem Löschen"); }, z => { }); Ist(e.Weg == 1 && e.Fehler.Count == 0 && !Registrierung.Gibt(p) && name.Contains("Sicherprobe"), "Schlüssel gelöscht: " + string.Join("|", e.Fehler));
            var v = Speicher.Verlauf()[0]; var id = v.Schluessel.Substring(2); Ist(v.Name == p && v.Schluessel.StartsWith(Reste.Kenn) && v.Art == T("Leftover deleted", "Rest gelöscht"), "steht im Verlauf"); Registrierung.Schreib(p, "ohne Daten", 1, RegistryValueKind.DWord); Ist(Wirft(() => Reste.Hole(id, orte)) != null && Convert.ToInt32(Registrierung.Lies(p, "ohne Daten")) == 1 && Abbild(p + @"\Arten") != null && Reste.Gesichert(id) != null, "Vorhandenes wird nicht überschrieben"); using (var k = Registry.CurrentUser.OpenSubKey(RB.Substring(5) + @"\HKCU", true)) k.DeleteSubKeyTree("Sicherprobe");
            Ist(Fenster.PostenRestZurueck(id, v.Name, Reste.Gesichert(id)).Neustart == null, "Posten zum Zurückholen"); Reste.Hole(id, orte); Ist(Abbild(p) == vorher && rechte() == recht, "alle Wertarten und Rechte genau zurückgeholt"); Ist(Reste.Gesichert(id) == null && Wirft(() => Reste.Hole(id, orte)) != null, "Sicherung ist verbraucht");

            // Eine veränderte Sicherung schreibt nirgendwo anders hin.
            foreach (var x in new[] { new RestSicherung { Art = "Schluessel", Wurzel = B, Unter = "Woanders" }, new RestSicherung { Art = "Schluessel", Wurzel = RB + @"\HKCU", Unter = @"Microsoft\x" }, new RestSicherung { Art = "Dienst", Wurzel = B, Unter = "Woanders" }, new RestSicherung { Art = "Schluessel", Wurzel = RB + @"\HKCU", Unter = "Gut" } }) { x.Schluessel = new List<SchluesselAlt> { new SchluesselAlt { Unter = x.Unter == "Gut" ? "Woanders" : x.Unter } }; Speicher.Lege("rest-boese", x); Ist(Wirft(() => Reste.Hole("rest-boese", orte)) != null && !Registrierung.Gibt(B + @"\Woanders") && !Registrierung.Gibt(RB + @"\HKCU\Woanders") && !Registrierung.Gibt(RB + @"\HKCU\Microsoft"), "ungültige Sicherung abgelehnt: " + x.Art + " " + x.Unter); } Speicher.Loesche("rest-boese");

            // Lässt sich etwas nicht sichern, bleibt es: zu groß, oder ein Verweis auf einen anderen Schlüssel.
            Registrierung.SchreibRoh(p, "gross", new RohWert { Art = 3, Daten = new byte[2200000] }); e = Reste.Loesche(new List<Spur> { s }, l, orte, n => { }, z => { }); Ist(e.Weg == 0 && e.Fehler.Count == 1 && Registrierung.LiesRoh(p, "gross").Daten.Length == 2200000, "zu groß für die Sicherung: bleibt"); Registrierung.LoescheWert(p, "gross");
            Registrierung.Schreib(p + @"\tief", "SymbolicLinkValue", "x", RegistryValueKind.String); e = Reste.Loesche(new List<Spur> { s }, l, orte, n => { }, z => { }); Ist(e.Weg == 0 && e.Fehler.Count == 1 && Registrierung.Gibt(p + @"\tief\ä ß 漢"), "Verweis im Schlüssel: bleibt"); using (var k = Registry.CurrentUser.OpenSubKey(RB.Substring(5) + @"\HKCU", true)) k.DeleteSubKeyTree("Sicherprobe");
        }

        // Das Löschen bricht mittendrin ab, einmal lässt es sich zurückschreiben, einmal nicht.
        static void Restabbruch(string o)
        {
            var p = RB + @"\HKCU\Abbruchprobe"; var orte = ProbeOrte(o); foreach (var u in new[] { "a", @"a\innen", "b", "c" }) Registrierung.Schreib(p + "\\" + u, "Wert", u, RegistryValueKind.String); Registrierung.Schreib(p, "oben", 1, RegistryValueKind.DWord);
            var ich = System.Security.Principal.WindowsIdentity.GetCurrent().User; Action<string, System.Security.AccessControl.RegistryRights, bool> verbot = (pfad, was, an) =>
            {
                using (var k = Registry.CurrentUser.OpenSubKey(pfad.Substring(5), RegistryKeyPermissionCheck.ReadWriteSubTree, System.Security.AccessControl.RegistryRights.ReadPermissions | System.Security.AccessControl.RegistryRights.ChangePermissions))
                { var r = k.GetAccessControl(System.Security.AccessControl.AccessControlSections.Access); var regel = new System.Security.AccessControl.RegistryAccessRule(ich, was, System.Security.AccessControl.AccessControlType.Deny); if (an) r.AddAccessRule(regel); else r.RemoveAccessRuleSpecific(regel); k.SetAccessControl(r); }
            };
            var s = Gemerkt(Arp("a", "Abbruchprobe", "")); var spuren = new List<Spur> { s }; var l = Such(o, s); Ist(l.Count == 1, "Probe-Schlüssel gefunden"); var verlauf = Speicher.Verlauf().Count; RestErgebnis e; string vorher;
            // „b“ lässt sich nicht löschen, „a“ ist da schon weg und kommt sofort zurück.
            verbot(p + @"\b", System.Security.AccessControl.RegistryRights.Delete, true);
            try { vorher = Abbild(p); e = Reste.Loesche(spuren, l, orte, n => { }, z => { }); } finally { verbot(p + @"\b", System.Security.AccessControl.RegistryRights.Delete, false); }
            Ist(e.Weg == 0 && e.Fehler.Count == 1 && Abbild(p) == vorher && Speicher.Verlauf().Count == verlauf, "abgebrochen und ganz zurückgeschrieben: keine Sicherung bleibt: " + string.Join("|", e.Fehler));
            // Auch das Zurückschreiben scheitert: „a“ fehlt, die Sicherung muss bleiben.
            var alt = Reste.baumWeg; Reste.baumWeg = (w, u) => { using (var k = Registry.CurrentUser.OpenSubKey(p.Substring(5), true)) k.DeleteSubKeyTree("a"); verbot(p, System.Security.AccessControl.RegistryRights.CreateSubKey, true); throw new InvalidOperationException("Probe 44."); };
            try { e = Reste.Loesche(spuren, l, orte, n => { }, z => { }); } finally { Reste.baumWeg = alt; verbot(p, System.Security.AccessControl.RegistryRights.CreateSubKey, false); }
            var v = Speicher.Verlauf()[0]; var id = (v.Schluessel ?? "x:").Substring(2); Ist(e.Weg == 0 && !Registrierung.Gibt(p + @"\a") && Registrierung.Gibt(p + @"\b") && Speicher.Verlauf().Count == verlauf + 1 && v.Name == p && v.Schluessel.StartsWith(Reste.Kenn) && Reste.Gesichert(id) != null, "halb gelöscht: Sicherung bleibt und steht im Verlauf");
            Ist(e.Fehler.Single().Contains("Probe 44.") && e.Fehler.Single().Contains(T("could not be put back completely", "nicht ganz zurückschreiben")) && e.Fehler.Single().Contains(T("in the history", "im Verlauf")), "beide Fehler werden genannt: " + e.Fehler.Single());
            // Ergänzen überschreibt nichts, was inzwischen anders ist, und behält dann die Sicherung.
            Registrierung.Schreib(p + @"\b", "Wert", "anders", RegistryValueKind.String); Registrierung.Schreib(p, "neu", 2, RegistryValueKind.DWord); var grund = Wirft(() => Reste.Hole(id, orte));
            Ist(grund != null && (string)Registrierung.Lies(p + @"\a\innen", "Wert") == @"a\innen" && (string)Registrierung.Lies(p + @"\b", "Wert") == "anders" && Registrierung.Lies(p, "neu") != null && Reste.Gesichert(id) != null, "Fehlendes ergänzt, Abweichendes bleibt: " + grund);
            var mitte = Abbild(p); Ist(Wirft(() => Reste.Hole(id, orte)) != null && Abbild(p) == mitte && Reste.Gesichert(id) != null, "nichts mehr zu ergänzen: nichts ändert sich");
            // Weicht nichts ab, ist danach alles wieder da und die Sicherung verbraucht.
            Registrierung.Schreib(p + @"\b", "Wert", "b", RegistryValueKind.String); Registrierung.LoescheWert(p, "neu"); Registrierung.LoescheWert(p + @"\c", "Wert"); using (var k = Registry.CurrentUser.OpenSubKey(p.Substring(5), true)) k.DeleteSubKeyTree("a");
            Reste.Hole(id, orte); Ist(Abbild(p) == vorher && Reste.Gesichert(id) == null, "teilweise vorhandener Schlüssel ganz ergänzt"); using (var k = Registry.CurrentUser.OpenSubKey(RB.Substring(5) + @"\HKCU", true)) k.DeleteSubKeyTree("Abbruchprobe");
        }

        static void Restloeschen(string o)
        {
            var ziel = o + @"\PF\Probewerk\Probe Studio"; var orte = ProbeOrte(o); var s = Gemerkt(Arp("ps", "Probe Studio 5.0.1", "Probewerk GmbH", ziel)); var spuren = new List<Spur> { s }; var l = Such(o, s); var vorher = Abbild(RB); var verlauf = Speicher.Verlauf().Count; var weg = new List<string>(); Func<string, string> korb = x => { weg.Add(x); Directory.Move(x, o + @"\korb" + weg.Count); return ""; };
            Func<string> dateien = () => string.Join("|", Directory.GetFiles(o, "*", SearchOption.AllDirectories)); var platte = dateien();
            // Ohne Punkt passiert nichts.
            var grund = Wirft(() => Reste.Loesche(spuren, l, orte, n => { throw new InvalidOperationException("Probe 42."); }, z => { })); Ist(grund != null && grund.Contains("Probe 42.") && grund.Contains(T("Nothing was deleted", "nichts gelöscht")) && Abbild(RB) == vorher && dateien() == platte && Speicher.Verlauf().Count == verlauf, "Punkt gescheitert: nichts gelöscht: " + grund);
            var punkte = 0; var leer = Reste.Loesche(spuren, new List<Rest>(), orte, n => punkte++, z => { }); Ist(leer.Weg == 0 && punkte == 0 && Abbild(RB) == vorher, "ohne Auswahl passiert nichts");
            // Während der Punkt entsteht, wird das Programm wieder installiert oder ein Nachbar kommt dazu.
            Reste.alle = () => new List<ArpEintrag> { Arp("ps", "Probe Studio 5.0.1", "Probewerk GmbH", ziel) }; var e = Reste.Loesche(spuren, l, orte, n => { }, z => { }); Ist(e.Weg == 0 && e.Fehler.Count > 0 && Abbild(RB) == vorher && dateien() == platte, "wieder installiert: nichts gelöscht");
            Reste.alle = () => new List<ArpEintrag> { Arp("n", "Nachbar", "", ziel) }; e = Reste.Loesche(spuren, l.Where(r => r.Sicher).ToList(), orte, n => { }, z => { }); Ist(e.Weg == 0 && Abbild(RB) == vorher && dateien() == platte, "Ordner gehört inzwischen einem anderen: nichts gelöscht"); Reste.alle = () => new List<ArpEintrag>();
            // Der Papierkorb nimmt nichts an: Die Ordner bleiben, der Rest wird gelöscht und lässt sich zurückholen.
            e = Reste.Loesche(spuren, l.Where(r => r.Sicher).ToList(), orte, n => { }, z => { }); Ist(e.Weg == 5 && !e.Korb && e.Fehler.Count == 3 && Directory.Exists(ziel) && File.Exists(o + @"\Start\Probe\Studio.lnk"), "ohne Papierkorb bleiben Ordner, Verknüpfung und Treiber liegen: " + e.Weg + ", " + string.Join("|", e.Fehler));
            Ist(!Registrierung.Gibt(RB + @"\Dienste\StudioDienst") && Registrierung.Gibt(RB + @"\Dienste\StudioTreiber") && Registrierung.LiesRoh(RB + @"\Regeln", "{11111111-1111-1111-1111-111111111111}") == null && Registrierung.LiesRoh(RB + @"\Run", "Studio") == null && Registrierung.LiesRoh(RB + @"\Run", "Fremd") != null && !Registrierung.Gibt(RB + @"\AppPaths\studio.exe") && !File.Exists(o + @"\Start\Autostart\Studio.lnk"), "genau die Auswahl ist weg");
            foreach (var v in Speicher.Verlauf().Take(5)) { var id = v.Schluessel.Substring(2); if (v.Schluessel.StartsWith("l:")) Autostart.Hole(id); else { Ist(Reste.BrauchtNeustart(Reste.Gesichert(id)) == !v.Name.Contains("AppPaths"), "Neustart nur für Dienst und Regel"); Reste.Hole(id, orte); } } Ist(Abbild(RB) == vorher && dateien() == platte, "alles über den Verlauf zurückgeholt");
            // Scheitert das Löschen, bleibt der Eintrag und keine Sicherung zurück.
            var dienst = Reste.dienstWeg; Reste.dienstWeg = n => { throw new InvalidOperationException("Probe 43."); }; verlauf = Speicher.Verlauf().Count; e = Reste.Loesche(spuren, l.Where(r => r.Unter == "StudioDienst").ToList(), orte, n => { }, z => { }); Reste.dienstWeg = dienst; Ist(e.Weg == 0 && e.Fehler.Single().Contains("Probe 43.") && Abbild(RB) == vorher && Speicher.Verlauf().Count == verlauf, "Löschen gescheitert: alles bleibt");
            // Äußerer und innerer Ordner gewählt: Nur der äußere wird verschoben.
            var alt = Reste.inDenKorb; Reste.inDenKorb = korb; e = Reste.Loesche(spuren, l.Where(r => r.Art == RestArt.Ordner && r.Pfad.Contains("Probewerk")).ToList(), orte, n => { }, z => { }); Reste.inDenKorb = alt; Ist(e.Weg == 2 && e.Korb && string.Join("|", weg.OrderBy(x => x, StringComparer.Ordinal)) == o + @"\Local\Probewerk|" + o + @"\PF\Probewerk" && Speicher.Verlauf()[0].Schluessel == null, "Ordner samt Inhalt nur einmal: " + string.Join("|", weg));
            // Fällt der Eintrag aus dem Verlauf, geht auch die Sicherung.
            Speicher.Lege("rest-alt", new RestSicherung()); Speicher.Vermerke("Probe", "Probe", Reste.Kenn + "rest-alt"); for (int i = 0; i < 200; i++) Speicher.Vermerke("Probe", "Probe", null); Ist(Reste.Gesichert("rest-alt") == null, "alte Sicherung wird weggeräumt");
        }

        static string AufgabeXml(string wer, string tun) { return "<?xml version=\"1.0\" encoding=\"UTF-16\"?><Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Principals><Principal id=\"A\">" + wer + "</Principal></Principals><Actions Context=\"A\">" + tun + "</Actions></Task>"; }
        static void Restaufgaben()
        {
            const string exec = "<Exec><Command>\"C:\\Probe\\a.exe\"</Command><Arguments>-x</Arguments></Exec>"; Func<string, string, Aufgabe> a = (w, t) => Aufgabe.Lies(@"\Probe", AufgabeXml(w, t));
            var i = a("<UserId>S-1-5-21-1-2-3-1001</UserId><LogonType>InteractiveToken</LogonType>", exec); Ist(i.Anmeldung == 3 && i.Fest == null && Reste.Programmdatei(i.Befehle.Single()) == @"C:\Probe\a.exe", "Aufgabe des Benutzers"); Ist(a("<UserId>S-1-5-18</UserId>", exec).Anmeldung == 5 && a("<GroupId>S-1-5-32-545</GroupId>", exec).Anmeldung == 4, "Aufgabe von System und Gruppe");
            foreach (var x in new[] { "Password", "S4U", "InteractiveTokenOrPassword" }) Ist(a("<UserId>S-1-5-21-1-2-3-1001</UserId><LogonType>" + x + "</LogonType>", exec).Fest != null, "nur anzeigen: " + x); Ist(a("<UserId>S-1-5-18</UserId>", exec + "<ComHandler><ClassId>{00000000-0000-0000-0000-000000000000}</ClassId></ComHandler>").Befehle.Count == 0, "Aufgabe mit anderem Inhalt zählt nicht");
            // Windows prüft nur, angelegt wird nichts.
            var ich = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; var name = "WUT-Test-" + Guid.NewGuid().ToString("N"); var gut = new RestSicherung { Unter = "\\" + name, Anmeldung = 3, Xml = AufgabeXml("<UserId>" + ich + "</UserId><LogonType>InteractiveToken</LogonType>", exec) };
            var f = Wirft(() => Aufgabe.Pruefe(gut)); Ist(f == null, "Windows nähme die Sicherung an: " + f); gut.Xml = gut.Xml.Replace("<Exec>", "<Falsch>").Replace("</Exec>", "</Falsch>"); Ist(Wirft(() => Aufgabe.Pruefe(gut)) != null && !Aufgabe.Gibt(gut.Unter) && !Aufgabe.Gibt(@"\WUT-Test-gibt-es-nicht\x"), "fehlerhafte Sicherung fällt vorher auf");
            Ist(Reste.DienstFest("Probe", 16, "LocalSystem") == null && Reste.DienstFest("Probe", 32, @"NT AUTHORITY\LocalService") == null && Reste.DienstFest("Probe", 16, @".\jemand") != null && Reste.DienstFest("Probe", 2, null) != null && Reste.DienstFest("a\" & b", 16, null) != null, "welche Dienste sich zurückholen lassen"); Ist(Reste.RegelGueltig(@"TCP Query User{1}C:\p\a.exe") && !Reste.RegelGueltig("a' ; b") && !Reste.RegelGueltig("*") && !Reste.RegelGueltig("a’b"), "Namen von Firewall-Regeln");
        }

        // Verschiebt nur eigene Probe-Dateien in den echten Papierkorb und nimmt sie dort gleich wieder heraus.
        static void Restkorb(string o)
        {
            var h = new Papierkorb.Horcher(); Ist(h.PreDeleteItem(0, null) < 0 && h.Endgueltig, "endgültiges Löschen wird abgebrochen"); h = new Papierkorb.Horcher(); Ist(h.PreDeleteItem(0x80, null) == 0 && !h.Endgueltig, "Papierkorb ist erlaubt");
            var p = o + @"\Korbprobe\Unter"; Datei(p + @"\a\b.txt", "Probe"); string ort = null; var f = Wirft(() => ort = Papierkorb.Lege(p));
            if (f != null) { Console.WriteLine("Papierkorb hier nicht nutzbar: " + f); Ist(File.Exists(p + @"\a\b.txt"), "ohne Papierkorb bleibt alles liegen"); return; }
            Ist(!Directory.Exists(p) && ort.IndexOf(@"\$Recycle.Bin\", StringComparison.OrdinalIgnoreCase) > 0 && File.ReadAllText(ort + @"\a\b.txt") == "Probe", "Ordner liegt vollständig im Papierkorb"); Korbleeren(ort); Ist(Directory.GetFileSystemEntries(o + @"\Korbprobe").Length == 0, "nichts Eigenes bleibt daneben");
            Datei(p + @"\a\b.txt", "Probe"); using (new FileStream(p + @"\a\b.txt", FileMode.Open, FileAccess.Read, FileShare.Read)) { f = Wirft(() => ort = Papierkorb.Lege(p)); Ist(f != null && File.Exists(p + @"\a\b.txt"), "Datei in Benutzung: bleibt und wird gemeldet"); }
        }
        static void Korbleeren(string ort)
        {
            var n = Path.GetFileName(ort); Ist(n.StartsWith("$R") && File.Exists(ort + @"\a\b.txt"), "eigene Probe im Papierkorb"); if (!n.StartsWith("$R")) return;
            Directory.Delete(ort, true); File.Delete(Path.Combine(Path.GetDirectoryName(ort), "$I" + n.Substring(2)));
        }

        // Das Fenster wird nicht gezeigt.
        static void Restfenster()
        {
            System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext()); var de = Sprache.Deutsch; Merker.Schreib(Fenster.Einstellungen, "Sprache", de ? "de" : "en"); var f = new Fenster(); var sp = new List<Spur> { new Spur { Name = "Probe", Arp = new[] { "x" } } }; Func<string> g = () => "Probegrund."; List<Rest> gewaehlt = null; var loeschen = 0;
            f.loescheReste = (l, w, z) => { loeschen++; gewaehlt = w; return new RestErgebnis { Weg = w.Count - 1, Korb = true, Fehler = new List<string> { "Probefehler 44" } }; };
            Func<List<Rest>> drei = () => new List<Rest> { new Rest { Art = RestArt.Ordner, Pfad = @"C:\Probe\sicher", Sicher = true, Grund = g, Programm = "Probe" }, new Rest { Art = RestArt.Dienst, Pfad = "Treiber", Sicher = true, Grund = g, NurZeigen = g, Programm = "Probe" }, new Rest { Art = RestArt.Schluessel, Pfad = @"HKCU\Software\unsicher", Grund = g, Programm = "Probe" } };
            Func<List<System.Windows.UIElement>, string> text = l => string.Join(" ", l.SelectMany(x => x is TextBlock ? new[] { ((TextBlock)x).Text } : new[] { ((TextBlock)((Border)x).Child).Text }));
            Func<System.Threading.Tasks.Task, bool> ende = t => { for (int i = 0; i < 100 && !t.IsCompleted; i++) Pumpe(20); return t.IsCompleted; }; Action<string> warte = n => { for (int i = 0; i < 100 && Suchknopf(f, n) == null; i++) Pumpe(20); };
            try
            {
                f.sucheReste = (l, p) => new List<Rest>(); var a = f.SucheReste(sp); Ist(ende(a) && text(a.Result) == T("No leftovers found.", "Keine Reste gefunden."), "ohne Funde ein kurzer Satz");
                f.sucheReste = (l, p) => { while (true) { p(); System.Threading.Thread.Sleep(5); } }; a = f.SucheReste(sp); warte(T("Cancel", "Abbrechen")); Druecke(f, T("Cancel", "Abbrechen")); Ist(ende(a) && text(a.Result).Contains(T("not completed", "nicht beendet")) && loeschen == 0, "Suche abgebrochen");
                f.sucheReste = (l, p) => drei(); a = f.SucheReste(sp); var behalten = T("Keep all", "Alle behalten"); warte(behalten); Lege(f); var h = new[] { @"C:\Probe\sicher", "Treiber", @"HKCU\Software\unsicher" }.Select(n => Wahl(f, n)).ToArray();
                Ist(h.All(x => x != null) && h[0].IsChecked == true && h[1].IsChecked == false && !h[1].IsEnabled && h[2].IsChecked == false && h[2].IsEnabled, "nur Sicheres ist vorausgewählt"); Ist(h.All(x => AutomationProperties.GetHelpText(x).Contains("Probegrund.")) && Liest(f, T("saved games", "Spielstände")) && Liest(f, T("under 1 MB", "unter 1 MB")), "Grund, Größe und Hinweis"); Druecke(f, behalten); Ist(ende(a) && loeschen == 0 && text(a.Result).Contains(T("were kept", "wurden behalten")), "Alle behalten löscht nichts");
                a = f.SucheReste(sp); warte(behalten); Druecke(f, @"C:\Probe\sicher"); var los = Suchknopf(f, T("Delete selected (0)", "Ausgewählte löschen (0)")); Ist(los != null && !los.IsEnabled, "ohne Auswahl gesperrt"); Druecke(f, @"C:\Probe\sicher"); Druecke(f, @"HKCU\Software\unsicher"); Druecke(f, T("Delete selected (2)", "Ausgewählte löschen (2)"));
                Ist(ende(a) && loeschen == 1 && gewaehlt.Count == 2 && gewaehlt.All(r => r.NurZeigen == null) && text(a.Result).Contains(T("Recycle Bin", "Papierkorb")) && text(a.Result).Contains("Probefehler 44"), "gelöscht wird genau die Auswahl, Fehler werden gemeldet");
                f.loescheReste = (l, w, z) => { throw new Meldung("Probe 45.", "Probe 45."); }; a = f.SucheReste(sp); warte(behalten); Druecke(f, T("Delete selected (1)", "Ausgewählte löschen (1)")); warte(T("Close", "Schließen")); Ist(Liest(f, "Probe 45."), "gescheiterter Punkt wird gemeldet"); Druecke(f, T("Close", "Schließen")); Ist(ende(a) && text(a.Result).Contains(T("No leftovers were deleted", "keine Reste gelöscht")), "danach geht es zum Schlussdialog");
            }
            finally { f.Close(); Sprache.Deutsch = de; }
        }
    }
}
