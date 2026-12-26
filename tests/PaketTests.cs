// Das Installationspaket. Die erzeugte .bat läuft hier wirklich, aber nur nachgestellt: WinGet ist eine Attrappe, die Registry liegt unter HKCU\Software\WUT-Test,
// Dienste, Apps und Energieeinstellung sind ersetzt. Adminrechte werden nie angefordert.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        class Paketlauf { public int Code; public string Text; }

        // Ein Arbeitsordner mit nachgestelltem WinGet. „da“ = installiert, „code“ = Rückgabewert beim Installieren.
        class Paketprobe : IDisposable
        {
            public readonly string Ort = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-pakettest-" + Guid.NewGuid().ToString("N")); public string Zusatz = "";
            public string Ablage { get { return Ort + "\\WUT Package"; } } public string Winget { get { return Ort + "\\winget.cmd"; } }
            public const string Baum = @"Software\WUT-Test\Paket";
            public Paketprobe(bool winget = true) { Directory.CreateDirectory(Ort + "\\Desktop"); if (winget) File.WriteAllText(Winget, Attrappe, Encoding.ASCII); }
            const string Attrappe = "@echo off\r\necho %*>>\"%~dp0rufe.txt\"\r\nif \"%1\"==\"source\" exit /b 0\r\nif not \"%1\"==\"list\" goto rein\r\nif exist \"%~dp0%3.da\" exit /b 0\r\nexit /b -1978335212\r\n:rein\r\necho Installiert %4\r\nset C=0\r\nif exist \"%~dp0%4.code\" set /p C=<\"%~dp0%4.code\"\r\nif \"%C%\"==\"0\" echo x>\"%~dp0%4.da\"\r\nexit /b %C%\r\n";
            public string[] Rufe { get { return File.Exists(Ort + "\\rufe.txt") ? File.ReadAllLines(Ort + "\\rufe.txt") : new string[0]; } }
            public string[] Installiert { get { return Rufe.Where(r => r.StartsWith("install ")).Select(r => r.Split(' ')[3]).ToArray(); } }
            public void VergissRufe() { File.Delete(Ort + "\\rufe.txt"); }
            string Zeile(string name) { return File.Exists(Ort + "\\" + name) ? File.ReadAllText(Ort + "\\" + name) : ""; }
            public string Dienste { get { return Zeile("dienste.txt"); } } public string Weg { get { return Zeile("weg.txt"); } } public string Energie { get { return Zeile("energie.txt"); } }
            // Alles, was den PC berühren könnte, ist hier ersetzt. Greift ein Ersatz nicht, bricht der Lauf sofort ab.
            string Vorspann { get { return @"
$Probe = '" + Ort.Replace("'", "''") + @"'; $Ordner = ""$Probe\WUT Package""; $WingetExe = ""$Probe\winget.cmd""; $WingetEinrichten = ''; $Pause = 0; $WarteNetz = 0; $WarteWinget = 0; $WarteOberflaeche = 0
function Test-Admin { $true }
function Test-Windows11 { $true }
function Test-Netz { $true }
function Halte-Wach { }
function Hole-Rechte { throw 'Tests fordern keine Rechte an.' }
function Hole-Desktop { ""$Probe\Desktop"" }
function Oeffne-Zweig([string]$Pfad) { [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('" + Baum + @"\' + $Pfad.Split('\')[0]) }
function Rufe-Dienststeuerung([string]$A) { Add-Content ""$Probe\dienste.txt"" $A; $n = $A.Split('""')[1]; $k = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey(""" + Baum + @"\HKLM\SYSTEM\CurrentControlSet\Services\$n""); $k.SetValue('Start', 4, 'DWord'); $k.Close(); 0 }
function Halte-An([string]$D) { Add-Content ""$Probe\dienste.txt"" ""halt $D"" }
function powercfg.exe { Add-Content ""$Probe\energie.txt"" ""$args""; $k = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('" + Baum + @"\HKLM\SYSTEM\CurrentControlSet\Control\Power'); $k.SetValue('HibernateEnabled', 0, 'DWord'); $k.Close(); $global:LASTEXITCODE = 0 }
function Get-AppxPackage([switch]$AllUsers, $Name) { if (Test-Path ""$Probe\$Name.app"") { [pscustomobject]@{ Name = $Name } } }
function Remove-AppxPackage([switch]$AllUsers) { process { Add-Content ""$Probe\weg.txt"" $_.Name; Remove-Item ""$Probe\$($_.Name).app"" } }
function Get-AppxProvisionedPackage([switch]$Online) { }
function Remove-AppxProvisionedPackage([switch]$Online, [switch]$AllUsers) { process { } }
function Add-AppxPackage { throw 'Tests richten nichts ein.' }
foreach ($f in 'powercfg.exe', 'Get-AppxPackage', 'Remove-AppxPackage', 'Get-AppxProvisionedPackage', 'Remove-AppxProvisionedPackage', 'Add-AppxPackage', 'Stop-Computer', 'Restart-Computer', 'shutdown.exe') { if ($f -match 'Computer|shutdown') { Set-Item ""function:$f"" { throw 'Neustart' } }; if ((Get-Command $f).CommandType -ne 'Function') { exit 99 } }
" + Zusatz + "\r\n"; } }
            public string Skript(bool iso, params string[] k) { Paket.Vorspann = Vorspann; try { return Paket.Skript(k, new Version(0, 7, 0), iso); } finally { Paket.Vorspann = ""; } }
            public Paketlauf Laufe(string skript, string argumente = "/S", string eingabe = null, string ordner = "Paket", string name = "Paket.bat")
            {
                var o = Directory.CreateDirectory(System.IO.Path.Combine(Ort, ordner)).FullName; var d = System.IO.Path.Combine(o, name); File.WriteAllText(d, skript, new UTF8Encoding(false));
                return Starte("/d /s /c \"\"" + d + "\" " + argumente + "\"", eingabe);
            }
            public static Paketlauf Starte(string argumente, string eingabe)
            {
                // In einer UTF-8-Konsole stellt .NET der Eingabe sonst ein unsichtbares Zeichen voran, das niemand tippt.
                if (Console.InputEncoding.GetPreamble().Length > 0) Console.InputEncoding = new UTF8Encoding(false);
                var i = new ProcessStartInfo(Ausfuehrer.System32("cmd.exe"), argumente) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = System.IO.Path.GetTempPath() };
                using (var p = Process.Start(i))
                {
                    var a = p.StandardOutput.ReadToEndAsync(); var b = p.StandardError.ReadToEndAsync(); if (eingabe != null) p.StandardInput.WriteLine(eingabe); p.StandardInput.Close();
                    if (!p.WaitForExit(180000)) { p.Kill(); return new Paketlauf { Code = -1, Text = "Zeit abgelaufen" }; } Task.WaitAll(a, b); return new Paketlauf { Code = p.ExitCode, Text = a.Result + b.Result };
                }
            }
            public void Leere() { Registry.CurrentUser.DeleteSubKeyTree(Baum, false); }
            public void Dispose() { Leere(); for (int i = 0; ; i++) try { Directory.Delete(Ort, true); return; } catch (IOException) { if (i > 20) throw; System.Threading.Thread.Sleep(200); } catch (UnauthorizedAccessException) { if (i > 20) throw; System.Threading.Thread.Sleep(200); } }
        }
        static object Probewert(string pfad, string name) { using (var k = Registry.CurrentUser.OpenSubKey(Paketprobe.Baum + "\\" + pfad)) return k == null ? null : k.GetValue(name); }
        static void Probewert(string pfad, string name, object wert) { using (var k = Registry.CurrentUser.CreateSubKey(Paketprobe.Baum + "\\" + pfad)) k.SetValue(name, wert); }

        static readonly string[] Paketmodi = { "u:update-sicherheit", "u:update-aus" };
        static void Pakete() { Paketinhalt(); Paketablauf(); OhneAdminrechte(); Paketfehler(); Paketrechte(); Paketzeichen(); PaketIso(); }

        // ---------- Was hineinkommt ----------
        static void Paketinhalt()
        {
            var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).ToList(); var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToList(); var ap = Json.Lade<string[][]>("windows-apps.json");
            Func<string, bool, Posten> posten = (k, aus) => new Posten { K = k, Ausfuhr = aus }; var geht = pr.Where(p => !GitHub.Ist(p[0]) && !Direkt.Ist(p[0])).Select(p => "p:" + p[0]).ToList();
            Ist(pr.All(p => (Paket.Grund(posten("p:" + p[0], true)) == null) == geht.Contains("p:" + p[0])) && geht.Count < pr.Count, "Programme direkt vom Hersteller bleiben draußen"); Ist(ap.All(a => Paket.Grund(posten("a:" + a[0], true)) == null) && tw.All(t => Paket.Grund(posten("t:" + t.id, true)) == null) && Paketmodi.All(m => Paket.Grund(posten(m, false)) == null), "Apps, Tweaks und Update-Modi kommen hinein");
            foreach (var k in new[] { "t:standort", "u:standard", "s:x", "r:x", "d:x", "v:Brave.Brave", "c:x", "w:winget" }) Ist(!string.IsNullOrWhiteSpace(Paket.Grund(posten(k, false))), "mit Grund weggelassen: " + k);

            var alle = geht.Concat(ap.Select(a => "a:" + a[0])).Concat(tw.Select(t => "t:" + t.id)).Concat(Paketmodi).ToArray(); var s = Paket.Skript(alle, new Version(1, 2, 3), false);
            foreach (var p in pr.Where(p => geht.Contains("p:" + p[0]))) Ist(s.Contains("'" + Winget.Installation(p[0]) + "'") && s.Contains("'" + Winget.Suche(p[0]) + "'"), "Programm im Paket: " + p[0]);
            Ist(Winget.Installation("Brave.Brave") == "install --accept-package-agreements --id Brave.Brave --exact --silent --accept-source-agreements --disable-interactivity --source winget" && Winget.Suche("9MV0B5HZVK9Z") == "list --id 9MV0B5HZVK9Z --exact --accept-source-agreements --disable-interactivity --source msstore", "Befehle für WinGet");
            Ist(s.StartsWith("@echo off & goto :wut\r\n:: ") && !Regex.IsMatch(s, "(?<!\r)\n|\r(?!\n)") && !s.Contains("\uFEFF") && !Regex.IsMatch(s, "##[A-Z]+##|[«»]"), "Aufbau der Datei"); Ist(s.Contains("::   1.2.3, " + Zeit.Datum(DateTime.Now)), "Version und Datum im Kopf");
            var batch = s.Substring(s.IndexOf("\r\n:wut\r\n"), s.IndexOf("#::: WUT") - s.IndexOf("\r\n:wut\r\n")); Ist(batch.All(c => c < 128), "der Batch-Teil ist reines ASCII"); Ist(s.Substring(0, s.IndexOf("\r\n:wut\r\n")).Split('\n').Skip(1).All(z => z.StartsWith("::")), "der Kopf besteht nur aus Kommentaren");
            Ist(!Regex.IsMatch(s, @"RenameKey|RegSaveKey|RegRestoreKey|RegLoadKey|RegReplaceKey|reg(\.exe)? (load|save|restore|unload)|Rename-Item|Mount-|EncodedCommand|Invoke-Expression|\biex\b|Restart-Computer|shutdown", RegexOptions.IgnoreCase), "nichts Verbotenes im Skript");
            foreach (var x in new[] { Environment.UserName, Environment.MachineName, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) }) Ist(!Regex.IsMatch(s, @"\b" + Regex.Escape(x) + @"\b", RegexOptions.IgnoreCase), "nichts über diesen PC im Skript");
            Ist(Ausfuehrer.PowerShell("$f = $null; $null = [Management.Automation.Language.Parser]::ParseInput([Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes('" + Schreibe(s) + "')).Substring(" + s.IndexOf("#::: WUT") + "), [ref]$null, [ref]$f); \"Fehler $($f.Count)\"", null).Contains("Fehler 0"), "PowerShell versteht das Skript"); File.Delete(Schreibe(null));

            // Erfundene, veränderte und unpassende Kennungen lehnt der Erzeuger ab, statt sie zu übernehmen.
            var schlecht = new[] { "", "p", "p:", "p:x'; calc; '", "p:Brave.Brave\n", "p:Brave.Brave & calc", "P:Brave.Brave", "a:Fremd.App", "a:' ; calc", "t:gibtsnicht", "t:update-aus", "u:standard", "u:standort", "s:x", "r:x", "d:x", "v:Brave.Brave", "c:temp", "w:winget", "w:dns-google", "x:y" }.Concat(pr.Where(p => !geht.Contains("p:" + p[0])).Select(p => "p:" + p[0]));
            foreach (var k in schlecht) { var zu = false; try { Paket.Skript(new[] { "t:standort", k }, new Version(1, 0, 0), false); } catch (ArgumentException) { zu = true; } Ist(zu, "Kennung abgelehnt: " + k); } { var zu = false; try { Paket.Skript(new string[0], new Version(1, 0, 0), false); } catch (ArgumentException) { zu = true; } Ist(zu, "leeres Paket abgelehnt"); }
            foreach (var x in new[] { "a\nb", "a\rb", "a\0b", "a\u2028b", "a\u0085b" }) { var zu = false; try { Paket.Text(x); } catch (FormatException) { zu = true; } Ist(zu, "Steuerzeichen abgelehnt"); }
            foreach (var x in new[] { "Brave.Brave\n", "a b", "a&b", "-x", "" }) Ist(!Winget.Gueltig(x), "Kennung für WinGet ungültig: " + x);
        }
        static string Schreibe(string s) { var d = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-paket-syntax.txt"); if (s != null) File.WriteAllText(d, s, new UTF8Encoding(false)); return d; }

        // ---------- Ein ganzer Lauf ----------
        static void Paketablauf()
        {
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var tweaks = tw.Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToList(); var app = Json.Lade<string[][]>("windows-apps.json").Take(2).ToArray();
            using (var o = new Paketprobe())
            {
                o.Leere(); foreach (var d in new[] { "DiagTrack", "WSearch" }) Probewert(@"HKLM\SYSTEM\CurrentControlSet\Services\" + d, "Start", 2);
                var sicher = tw["Windows Update"].Single(t => t.id == "update-sicherheit").reg.Select(RegEintrag.Lies).ToList(); foreach (var e in sicher) Probewert(e.Pfad, e.Name, int.Parse(e.Wert)); Probewert(sicher[0].Pfad, "Fremd", 7);
                var erster = tweaks.SelectMany(t => t.reg ?? new string[0]).Select(RegEintrag.Lies).First(e => !e.Text && e.Pfad.StartsWith("HKCU") && e.Name != ""); Probewert(erster.Pfad, erster.Name, 77);
                File.WriteAllText(o.Ort + "\\Brave.Brave.da", ""); File.WriteAllText(o.Ort + "\\Google.Chrome.code", "-1978335189"); File.WriteAllText(o.Ort + "\\Mozilla.Firefox.code", "-1978334967"); File.WriteAllText(o.Ort + "\\Valve.Steam.code", "1603"); File.WriteAllText(o.Ort + "\\" + app[0][0] + ".app", "");
                var k = new[] { "p:Brave.Brave", "p:Google.Chrome", "p:Valve.Steam", "p:Mozilla.Firefox", "p:OpenWhisperSystems.Signal" }.Concat(app.Select(a => "a:" + a[0])).Concat(tweaks.Select(t => "t:" + t.id)).Concat(new[] { "u:update-aus" }).ToArray(); var skript = o.Skript(false, k);
                // Ein Ordner mit allem, was in Batch und PowerShell eine Bedeutung hat.
                const string ordner = "Ä ö (1) & 100% ^ !PATH! [a] 'x' ’y’ $z `n; {0}"; var r = o.Laufe(skript, "/S", null, ordner, "Mein Päckchen (2) & Co.bat");
                Ist(r.Code == 1, "ein Fehler ergibt den Rückgabewert 1: " + r.Code + "\n" + (r.Code == 1 ? "" : r.Text)); Ist(o.Installiert.SequenceEqual(new[] { "Google.Chrome", "Valve.Steam", "Mozilla.Firefox", "OpenWhisperSystems.Signal" }), "der Reihe nach, Vorhandenes übersprungen, nach dem Fehler geht es weiter: " + string.Join("|", o.Installiert) + (o.Installiert.Length == 4 ? "" : r.Text)); if (o.Installiert.Length == 0) return;
                Ist(o.Rufe.Where(z => z.StartsWith("install")).First() == Winget.Installation("Google.Chrome") && o.Rufe.Contains(Winget.Suche("Brave.Brave")), "Befehle kommen unverändert bei WinGet an");
                foreach (var t in tweaks) foreach (var e in (t.reg ?? new string[0]).Select(RegEintrag.Lies)) { var w = Probewert(e.Pfad, e.Name); Ist(w != null && w.Equals(e.AlsWert(e.Wert)), "Tweak gesetzt wie in WUT: " + t.id + " " + e.Pfad + "|" + e.Name + ": " + w); }
                Ist(sicher.All(e => Probewert(e.Pfad, e.Name) == null) && (int)Probewert(sicher[0].Pfad, "Fremd") == 7 && (int)Probewert(sicher[0].Pfad + "\\AU", "NoAutoUpdate") == 1, "Windows Update: der andere Modus ist weg, Fremdes bleibt");
                foreach (var d in tweaks.SelectMany(t => t.dienste ?? new string[0]).Select(d => d.Split('|'))) Ist(o.Dienste.Contains(Dienste.Argumente(d[0], d[1])) && o.Dienste.Contains("halt " + d[0]), "Dienst umgestellt und angehalten: " + d[0]);
                Ist(o.Energie.Trim() == "/hibernate off" && o.Weg.Trim() == app[0][0], "Befehl und App: " + o.Energie + o.Weg);
                Ist(r.Text.Contains(T("failed: 1", "nicht geklappt: 1")) && r.Text.Contains("- Steam: ") && r.Text.Contains("0x00000643") && r.Text.Contains("[1/" + k.Length + "] Brave") && r.Text.Contains("[" + k.Length + "/" + k.Length + "]"), "Fortschritt und Zusammenfassung"); Ist(r.Text.Contains(T("after you restart the PC", "wenn du den PC neu startest")) && r.Text.Contains(T("start the package again", "noch einmal starten")), "Hinweise auf Neustart und neuen Versuch");
                Ist(r.Text.Contains(T("Already in place, skipped.", "Ist schon so, übersprungen.")), "Umlaute kommen richtig an");
                var reg = Directory.GetFiles(o.Ablage, "Backup_*.reg"); var log = Directory.GetFiles(o.Ablage, "Log_*.log"); Ist(reg.Length == 1 && log.Length == 1 && Regex.IsMatch(System.IO.Path.GetFileName(log[0]), @"^Log_\d\d-\d\d-\d{4}_\d\d-\d\d-\d\d\.log$"), "Log und Sicherung"); var alt = File.ReadAllText(reg[0]);
                Ist(File.ReadAllLines(log[0]).All(z => Regex.IsMatch(z, @"^\d\d-\d\d-\d{4} \d\d:\d\d:\d\d  ")) && File.ReadAllText(log[0]).Contains("powercfg.exe /hibernate on"), "Zeitformat im Log, Rückweg für den Befehl");
                Ist(alt.StartsWith("Windows Registry Editor Version 5.00\r\n") && alt.Contains("[HKEY_CURRENT_USER\\" + erster.Pfad.Substring(5) + "]\r\n\"" + erster.Name + "\"=dword:0000004d"), "alter Wert gesichert"); Ist(alt.Contains(@"[HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\DiagTrack]" + "\r\n\"Start\"=dword:00000002") && alt.Contains("\"DeferQualityUpdates\"=dword:00000001"), "Dienst und Update-Modus gesichert");
                Ist(!alt.Contains("WUT-Test") && Regex.IsMatch(alt, @"\[-HKEY_CURRENT_USER\\[^\]]*\\CLSID\\") && alt.Contains("=-\r\n"), "Neues wird beim Zurückstellen entfernt");
                foreach (var e in tweaks.SelectMany(t => t.reg ?? new string[0]).Select(RegEintrag.Lies)) Ist(alt.Contains("\\" + e.Pfad.Split(new[] { '\\' }, 2)[1] + "]\r\n"), "gesichert: " + e.Pfad);

                // Zweiter Start: nur was fehlt.
                o.VergissRufe(); File.Delete(o.Ort + "\\Valve.Steam.code"); var dienste = o.Dienste; foreach (var x in new[] { "Google.Chrome", "Mozilla.Firefox" }) File.WriteAllText(o.Ort + "\\" + x + ".da", ""); r = o.Laufe(skript, "/s", null, ordner);
                Ist(r.Code == 0 && o.Installiert.SequenceEqual(new[] { "Valve.Steam" }) && o.Dienste == dienste, "zweiter Start holt nur das Fehlende nach: " + r.Code + " " + string.Join("|", o.Installiert)); Ist(r.Text.Contains(T("Done: 1, already in place: " + (k.Length - 1) + ", failed: 0", "Fertig: 1, war schon so: " + (k.Length - 1) + ", nicht geklappt: 0")), "Zusammenfassung beim zweiten Start"); Ist(Directory.GetFiles(o.Ablage, "Backup_*.reg").Length == 1, "ohne Änderung keine neue Sicherung");
            }
        }

        // ---------- Installer, die keine Adminrechte erlauben ----------
        // Der erste Lauf ist die Attrappe, der zweite ohne Adminrechte ist nachgestellt. Es wird nie etwas installiert.
        static void OhneAdminrechte()
        {
            var verboten = Winget.NurOhneRechte.ToString(); Ist(Winget.NurOhneRechte.ToString("X8") == "8A150056", "der richtige Code"); const string id = "Spotify.Spotify"; string konto = T("wrong account", "falschen Konto"), uac = "(UAC)", desktop = T("the Windows desktop", "den Windows-Desktop"), hinweis = T("starts again without", "startet noch einmal ohne");

            // In WUT: Installieren, Aktualisieren und Entfernen.
            var exe = Winget.Exe; var echt = Winget.ohneRechte; var anders = Winget.anderesKonto;
            using (var o = new Paketprobe()) try
            {
                Winget.Exe = o.Winget; var zweite = new List<string>(); var zeilen = new List<string>(); OhneRechte.Ergebnis erg = null; Exception wirf = null; Winget.anderesKonto = () => false;
                Winget.ohneRechte = (x, a, z, w) => { Ist(x == o.Winget && w > 0, "startet nur WinGet"); zweite.Add(a); if (wirf != null) throw wirf; z("Zeile ohne Rechte"); return erg; };
                var u = new ProgrammUpdate { Id = id, Name = "Spotify", Alt = "1", Neu = "2" };
                Func<string, OhneRechte.Ergebnis, Action, string> lauf = (code, e, tu) => { o.VergissRufe(); zweite.Clear(); zeilen.Clear(); erg = e; File.WriteAllText(o.Ort + "\\" + id + ".code", code); try { tu(); return "ok"; } catch (InvalidOperationException x) { return x.Message; } };
                Func<int, OhneRechte.Ergebnis> mit = c => new OhneRechte.Ergebnis { Code = c, Text = "Text vom zweiten Lauf\n" }; Action rein = () => Winget.Installiere(id, zeilen.Add), neu = () => Winget.Aktualisiere(u, zeilen.Add);
                foreach (var tu in new[] { rein, neu })
                {
                    var r = lauf(verboten, mit(0), tu); Ist(r == "ok" && o.Rufe.Length == 1 && zweite.Count == 1 && zweite[0] == o.Rufe[0] && zeilen.Any(z => z.Contains(hinweis)) && zeilen.Contains("Zeile ohne Rechte"), "genau einmal derselbe Befehl ohne Adminrechte: " + r + " " + string.Join("|", o.Rufe) + " / " + string.Join("|", zweite));
                    r = lauf(verboten, mit(1603), tu); Ist(r.Contains("0x00000643") && r.Contains("Text vom zweiten Lauf") && zweite.Count == 1, "das Ergebnis des zweiten Laufs zählt: " + r); r = lauf(verboten, mit(Winget.NurOhneRechte), tu); Ist(r.Contains("0x8A150056") && zweite.Count == 1, "kein dritter Versuch: " + r);
                    foreach (var f in Winget.Fertig) Ist(lauf(verboten, mit(f), tu) == "ok", "auch hier ist schon aktuell kein Fehler: " + f.ToString("X8"));
                    foreach (var c in new[] { "0", "-1978335189", "1603", "5", "-1978335145", "-1978335147" }) { lauf(c, mit(0), tu); Ist(zweite.Count == 0 && o.Rufe.Length == 1 && !zeilen.Any(z => z.Contains(hinweis)), "anderer Code, kein zweiter Weg: " + c); }
                    foreach (var g in new[] { new[] { "account", konto }, new[] { "elevated", uac }, new[] { "shell", desktop } }) { r = lauf(verboten, new OhneRechte.Ergebnis { Grund = g[0] }, tu); Ist(r.Contains(g[1]) && !r.Contains("0x"), "verständliche Meldung, " + g[0] + ": " + r); }
                    wirf = new System.ComponentModel.Win32Exception(1058); r = lauf(verboten, null, tu); wirf = null; Ist(r.Contains(new System.ComponentModel.Win32Exception(1058).Message) && r.Contains(T("could not be started", "nicht starten")), "der Start selbst scheitert: " + r);
                    Winget.anderesKonto = () => true; r = lauf(verboten, mit(0), tu); Winget.anderesKonto = () => false; Ist(r.Contains(konto) && zweite.Count == 0, "anderes Konto: nichts gestartet: " + r);
                }
                bool nein = false; try { Winget.Installiere("a & calc", zeilen.Add); } catch (ArgumentException) { nein = true; } Ist(nein, "ungültige Kennung kommt gar nicht so weit");
            }
            finally { Winget.Exe = exe; Winget.ohneRechte = echt; Winget.anderesKonto = anders; }

            // Befehlszeile und Pipe wie beim echten zweiten Lauf, nur mit den Rechten dieses Tests.
            Func<string, string, List<string>, Lauf> roh = (x, a, z) =>
            {
                using (var p = Process.Start(new ProcessStartInfo(Ausfuehrer.System32("cmd.exe"), OhneRechte.Befehl(x, a)) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }))
                { var t = OhneRechte.Lies(((FileStream)p.StandardOutput.BaseStream).SafeFileHandle.DangerousGetHandle(), p.Handle, z.Add); return new Lauf { Code = p.ExitCode, Text = t }; }
            };
            using (var o = new Paketprobe())
            {
                var ordner = Directory.CreateDirectory(o.Ort + "\\Ä b & (c) ^ 'd'").FullName; var x = ordner + "\\winget.cmd"; File.Copy(o.Winget, x); File.WriteAllText(ordner + "\\" + id + ".code", verboten); var z = new List<string>();
                var r = roh(x, Winget.Installation(id), z); Ist(r.Code == Winget.NurOhneRechte && File.ReadAllText(ordner + "\\rufe.txt").Trim() == Winget.Installation(id) && z.SequenceEqual(new[] { "Installiert " + id }), "Befehl, Rückgabewert und Zeilen kommen richtig an: " + r.Code + r.Text);
                var arp = "upgrade --id \"ARP\\User\\X64\\A & b! (c)\" --exact"; roh(x, arp, z); Ist(File.ReadAllLines(ordner + "\\rufe.txt").Last().Trim() == arp, "auch mit Sonderzeichen im Namen");
                File.WriteAllText(o.Ort + "\\viel.cmd", "@echo off\r\nfor /l %%i in (1,1,6) do type \"%~dp0viel.txt\"\r\nexit /b 7\r\n", Encoding.ASCII); File.WriteAllText(o.Ort + "\\viel.txt", new string('x', 5000) + "\u001b[31m Ä\u0007\r\n12 %\r" + "Zeile ü\n" + string.Concat(Enumerable.Repeat(new string('y', 1000) + "\n", 250)), new UTF8Encoding(false)); z.Clear();
                r = roh(o.Ort + "\\viel.cmd", "", z); Ist(r.Code == 7 && r.Text.Length <= (1 << 20) + 5000 && r.Text.Length > 1000000 && z.All(q => q.Length <= 2000) && z[0] == new string('x', 2000) && z[1] == "Zeile ü" && r.Text.Contains("12 %") && !r.Text.Any(c => char.IsControl(c) && c != '\r' && c != '\n'), "Ausgabe ist begrenzt und ohne Steuerzeichen: " + r.Code + " " + r.Text.Length);
                // Ein Programm, das der Installer offen lässt, hält die Pipe noch fest.
                File.WriteAllText(o.Ort + "\\offen.cmd", "@echo off\r\nstart \"\" /b ping.exe -n 6 127.0.0.1\r\necho Fertig\r\nexit /b 0\r\n", Encoding.ASCII); var uhr = Stopwatch.StartNew(); r = roh(o.Ort + "\\offen.cmd", "", z); Ist(r.Code == 0 && r.Text.Contains("Fertig") && uhr.ElapsedMilliseconds < 4000, "wartet nicht auf ein Programm, das offen bleibt: " + uhr.ElapsedMilliseconds);
                // Der Verweis auf die App, nur mit der Frage nach der Version.
                if (Winget.Da) { r = roh(Winget.Exe, "--version", z); Ist(r.Code == 0 && Regex.IsMatch(r.Text, @"v\d+\.\d+"), "WinGet startet auf diesem Weg: " + r.Code + r.Text); }
            }

            // Im Paket. „zweiter“ ist, was der zweite Lauf ergibt.
            Func<string, string> ersatz = zweiter => "function Starte-OhneRechte($Exe, $A) { if ($Exe -ne $WingetExe) { exit 98 }; Add-Content \"$Probe\\zweite.txt\" $A; " + zweiter + " }\n";
            using (var o = new Paketprobe())
            {
                Func<string, string, string, Paketlauf> lauf = (code, zweiter, zusatz) => { o.Leere(); o.VergissRufe(); File.Delete(o.Ort + "\\zweite.txt"); File.WriteAllText(o.Ort + "\\" + id + ".code", code); o.Zusatz = ersatz(zweiter) + zusatz; return o.Laufe(o.Skript(false, "p:" + id, "p:Valve.Steam")); };
                Func<string[]> zweite = () => File.Exists(o.Ort + "\\zweite.txt") ? File.ReadAllLines(o.Ort + "\\zweite.txt") : new string[0]; Action weg = () => { foreach (var d in Directory.GetFiles(o.Ort, "*.da")) File.Delete(d); };
                var r = lauf(verboten, "@{ Code = 0 }", ""); Ist(r.Code == 0 && zweite().SequenceEqual(new[] { Winget.Installation(id) }) && o.Installiert.SequenceEqual(new[] { id, "Valve.Steam" }) && r.Text.Contains(hinweis), "Paket: genau einmal derselbe Befehl ohne Adminrechte, danach geht es weiter: " + r.Code + r.Text); weg();
                r = lauf(verboten, "@{ Code = 1603 }", ""); Ist(r.Code == 1 && r.Text.Contains("0x00000643") && zweite().Length == 1, "Paket: das Ergebnis des zweiten Laufs zählt: " + r.Code + r.Text); weg();
                r = lauf(verboten, "@{ Code = $NeustartFehlt }", ""); Ist(r.Code == 0 && r.Text.Contains(T("after you restart the PC", "wenn du den PC neu startest")), "Paket: Neustart nach dem zweiten Lauf: " + r.Code + r.Text); weg();
                r = lauf("1603", "@{ Code = 0 }", ""); Ist(r.Code == 1 && zweite().Length == 0 && r.Text.Contains("0x00000643"), "Paket: anderer Code, kein zweiter Weg: " + r.Code + r.Text); weg();
                r = lauf(verboten, "@{ Code = 0 }", "$WutSid = 'S-1-5-18'"); Ist(r.Code == 1 && zweite().Length == 0 && r.Text.Contains(konto) && r.Text.Contains(T("failed: 1", "nicht geklappt: 1")), "Paket: anderes Konto, nichts gestartet: " + r.Code + r.Text); weg();
                foreach (var g in new[] { new[] { "account", konto }, new[] { "elevated", uac }, new[] { "shell", desktop } }) { r = lauf(verboten, "@{ Grund = '" + g[0] + "' }", ""); Ist(r.Code == 1 && r.Text.Contains(g[1]) && !r.Text.Contains("0x8A150056"), "Paket: verständliche Meldung, " + g[0] + ": " + r.Code + r.Text); weg(); }
                // Der echte Code aus dem Paket, nur mit „whoami“. Ohne Adminrechte darf dieser Test keinen Prozess mit fremdem Token starten, dann zählt die Meldung von Windows.
                o.Leere(); o.Zusatz = "$Schritte = @(@{ Art = 'Probe'; Name = 'x' })\nfunction Mach-Probe($s) { try { $e = Starte-OhneRechte (Join-Path $env:SystemRoot 'System32\\whoami.exe') '/groups' } catch { $x = $_.Exception.GetBaseException(); $e = @{ Grund = $x.GetType().Name + $x.NativeErrorCode } }; Write-Host \"<$($e.Grund)|$($e.Code)|$($e.Text -match 'S-1-16-8192')>\"; 'fertig' }"; r = o.Laufe(o.Skript(false, "p:" + id));
                Ist(Regex.IsMatch(r.Text, @"<(\|0\|True|(shell|account|elevated)\|0\|False|Win32Exception1314\|\|False)>"), "Paket: der echte Code läuft: " + r.Code + r.Text); Ist(Directory.GetFiles(o.Ablage).All(d => d.EndsWith(".log")), "und lässt nichts zurück: " + string.Join("|", Directory.GetFiles(o.Ablage)));
            }
            var skript = Paket.Skript(new[] { "p:" + id }, new Version(1, 0, 0), false); var kern = skript.Substring(skript.IndexOf("$OhneRechteCode = @'")); kern = kern.Substring(0, kern.IndexOf("\r\n'@\r\n")); Ist(kern.Contains("CreateProcessWithTokenW(token") && !kern.Contains("//"), "derselbe Code wie in WUT, ohne Kommentare");
        }

        // ---------- Wenn etwas fehlt ----------
        static void Paketfehler()
        {
            var t = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(x => x).First(x => x.id == "standort"); var e = RegEintrag.Lies(t.reg[0]); Func<bool> gesetzt = () => { var w = Probewert(e.Pfad, e.Name); return w != null && w.Equals(e.AlsWert(e.Wert)); }; var k = new[] { "p:Brave.Brave", "p:Valve.Steam", "t:standort" };
            using (var o = new Paketprobe { Zusatz = "function Test-Netz { $false }" }) { o.Leere(); var r = o.Laufe(o.Skript(false, k)); Ist(r.Code == 1 && o.Rufe.Length == 0 && gesetzt() && r.Text.Contains(T("There is no internet connection.", "Es gibt keine Internetverbindung.")) && r.Text.Contains(T("failed: 2", "nicht geklappt: 2")), "ohne Internet: Programme fehlen, der Tweak klappt: " + r.Code + r.Text); }
            using (var o = new Paketprobe(false)) { o.Leere(); var r = o.Laufe(o.Skript(false, k)); Ist(r.Code == 1 && gesetzt() && r.Text.Contains(T("WinGet is missing.", "WinGet fehlt.")) && r.Text.Contains(T("App Installer", "App-Installer")), "ohne WinGet: erklärt, was fehlt: " + r.Code + r.Text); }
            using (var o = new Paketprobe(false)) { o.Leere(); File.WriteAllText(o.Ort + "\\spaeter.txt", ""); var a = new Paketprobe(); File.Copy(a.Winget, o.Ort + "\\spaeter.txt", true); a.Dispose(); o.Zusatz = "$WarteWinget = 60; $WingetEinrichten = 'if ($global:n++ -ge 2) { Copy-Item \"$Probe\\spaeter.txt\" $WingetExe }'"; var r = o.Laufe(o.Skript(false, k)); Ist(r.Code == 0 && o.Installiert.Length == 2 && r.Text.Contains(T("Waiting for WinGet", "Es wird auf WinGet gewartet")), "wartet, bis WinGet da ist: " + r.Code + r.Text); }
            using (var o = new Paketprobe { Zusatz = "function Test-Windows11 { $false }" }) { o.Leere(); var r = o.Laufe(o.Skript(false, k)); Ist(r.Code == 3 && !gesetzt() && o.Rufe.Length == 0 && !Directory.Exists(o.Ablage), "ohne Windows 11 passiert nichts: " + r.Code); }
            using (var o = new Paketprobe())
            {
                o.Leere(); var s = o.Skript(false, k); foreach (var nein in new[] { "n", "", null }) { var r = o.Laufe(s, "", nein); Ist(r.Code == 2 && !gesetzt() && o.Rufe.Length == 0 && !Directory.Exists(o.Ablage), "ohne Zustimmung passiert nichts: " + r.Code); Ist(r.Text.Contains("- Brave") && r.Text.Contains("- " + t.Name) && r.Text.Contains(T("does not restart by itself", "startet nicht von selbst neu")), "zeigt vorher, was es tut"); }
                var ja = o.Laufe(s, "", T("y", "J")); Ist(ja.Code == 0 && gesetzt() && o.Installiert.Length == 2, "eine Zustimmung genügt: " + ja.Code + ja.Text);
            }
            // Die Sicherung lässt sich nicht schreiben: Dann bleibt der Tweak aus.
            using (var o = new Paketprobe { Zusatz = "$Ordner = \"$Probe\\winget.cmd\\gehtnicht\"" }) { o.Leere(); var r = o.Laufe(o.Skript(false, k)); Ist(r.Code == 1 && !gesetzt() && o.Installiert.Length == 2, "ohne Sicherung keine Änderung an der Registry: " + r.Code + r.Text); }
        }

        // ---------- Adminrechte, nachgestellt ohne Rückfrage von Windows ----------
        static void Paketrechte()
        {
            // „Start-Process“ startet hier dieselbe Befehlszeile ohne „RunAs“. Der zweite Teil hält sich dann für erhöht.
            const string ohne = "Remove-Item function:Hole-Rechte; function Test-Admin { [bool]$WutJa }\nfunction Start-Process($A, $B, $Verb, [switch]$PassThru, [switch]$NoNewWindow) { if ($Verb) { Add-Content \"$Probe\\verb.txt\" $Verb; $env:TEMP_WUT = 1; if ($Probe_Tausch) { Get-ChildItem ([IO.Path]::GetTempPath()) -Filter 'wut-*.txt' | Where-Object { $_.Name -match '^wut-[0-9a-f]{32}\\.txt$' -and $_.LastWriteTime -gt (Get-Date).AddMinutes(-1) } | ForEach-Object { Add-Content $_.FullName 'x' } } }; Microsoft.PowerShell.Management\\Start-Process $A $B -NoNewWindow -PassThru }\n";
            var echt = Paket.Skript(new[] { "p:Brave.Brave" }, new Version(1, 0, 0), false); var i = echt.IndexOf("function Hole-Rechte"); var rechte = echt.Substring(i, echt.IndexOf("\r\n}\r\n", i) + 5 - i); Ist(rechte.Contains("-Verb RunAs"), "holt Adminrechte über Windows");
            Func<string> reste = () => string.Join("|", Directory.GetFiles(System.IO.Path.GetTempPath(), "wut-*.txt").Where(x => Regex.IsMatch(x, @"\\wut-[0-9a-f]{32}\.txt$")).OrderBy(x => x)); var vorher = reste();
            using (var o = new Paketprobe { Zusatz = ohne + rechte }) { o.Leere(); File.WriteAllText(o.Ort + "\\Valve.Steam.code", "5"); var r = o.Laufe(o.Skript(false, "p:Brave.Brave", "p:Valve.Steam"), "/S", null, "Bär & Söhne (x) 'q'"); Ist(r.Code == 1 && o.Installiert.Length == 2 && File.ReadAllText(o.Ort + "\\verb.txt").Trim() == "RunAs", "läuft mit Rechten weiter, der Rückgabewert kommt zurück: " + r.Code + r.Text); }
            using (var o = new Paketprobe { Zusatz = "$Probe_Tausch = $true\n" + ohne + rechte }) { o.Leere(); var r = o.Laufe(o.Skript(false, "p:Brave.Brave")); Ist(r.Code == 1 && o.Rufe.Length == 0, "eine ausgetauschte Kopie wird nicht ausgeführt: " + r.Code + r.Text); }
            using (var o = new Paketprobe { Zusatz = ohne + rechte + "function Start-Process { throw 'abgelehnt' }" }) { o.Leere(); var r = o.Laufe(o.Skript(false, "p:Brave.Brave")); Ist(r.Code == 2 && o.Rufe.Length == 0 && r.Text.Contains(T("Without administrator rights", "Ohne Adminrechte")), "Rückfrage von Windows abgelehnt: " + r.Code + r.Text); }
            Ist(reste() == vorher, "keine Kopie bleibt liegen");
            using (var o = new Paketprobe { Zusatz = "$WutSid = 'S-1-5-18'" }) { o.Leere(); var r = o.Laufe(o.Skript(false, "p:Brave.Brave")); Ist(r.Text.Contains(T("a different account", "einem anderen Konto")), "warnt bei einem anderen Konto"); }
        }

        // ---------- Sonderzeichen ----------
        static void Paketzeichen()
        {
            var boese = new[] { "'; exit 77; '", "’; exit 77; ’", "‘‚‛'", "$(exit 77)", "`$x \"; exit 77", "%PATH% ^& calc !x!", "Ä ö ü ß € 日本 😀", "#::: WUT", "##KOPF##", "a|b", "'@", "@'", "<# #>", "-x --id y", "«a|b»" };
            using (var o = new Paketprobe())
            {
                o.Zusatz = "$Schritte = @(" + string.Join(", ", boese.Select(x => "@{ Art = 'Probe'; Name = " + Paket.Text(x) + " }")) + ")\nfunction Mach-Probe($s) { [IO.File]::AppendAllText(\"$Probe\\namen.txt\", $s.Name + \"`n\"); 'fertig' }"; o.Leere(); var r = o.Laufe(o.Skript(false, "p:Brave.Brave"));
                Ist(r.Code == 0 && File.ReadAllText(o.Ort + "\\namen.txt") == string.Join("\n", boese) + "\n", "jeder Text kommt unverändert an und nichts wird ausgeführt: " + r.Code + r.Text); Ist(boese.All(x => r.Text.Contains(x)), "und steht richtig in der Konsole");
                // Schwierige Werte in der Registry: gleiche Regeln für Schreiben, Lesen und Sichern.
                o.Zusatz = "$Schritte = @(@{ Art = 'Tweak'; Name = 'x'; Werte = @(" + string.Join(", ", boese.Where(x => !x.Contains("|")).Select((x, i) => Paket.Text(@"HKCU\Software\Probe '1' & {a}|Name " + i + " \"\\|" + x + "|REG_SZ"))) + ", 'HKLM\\Zahl|n|4294967295|REG_DWORD') })"; Probewert(@"HKLM\Zahl", "n", new byte[] { 1, 255 }); Probewert(@"HKCU\Software\Probe '1' & {a}", "Name 0 \"\\", "alt Ä"); r = o.Laufe(o.Skript(false, "p:Brave.Brave"));
                Ist(r.Code == 0 && boese.Where(x => !x.Contains("|")).Select((x, i) => (string)Probewert(@"HKCU\Software\Probe '1' & {a}", "Name " + i + " \"\\") == x).All(x => x) && (int)Probewert(@"HKLM\Zahl", "n") == -1, "Werte mit Sonderzeichen: " + r.Code + r.Text);
                var alt = File.ReadAllText(Directory.GetFiles(o.Ablage, "Backup_*.reg").Single()); Ist(alt.Contains("\"n\"=hex(3):01,ff\r\n") && alt.Contains("\"Name 0 \\\"\\\\\"=hex(1):61,00,6c,00,74,00,20,00,c4,00,00,00\r\n"), "Sicherung mit Typ und Sonderzeichen: " + alt);
            }
        }

        // ---------- In der ISO ----------
        static void PaketIso()
        {
            System.Xml.Linq.XNamespace n = "urn:schemas-microsoft-com:unattend"; Func<IsoWahl, System.Xml.Linq.XElement> lies = w => System.Xml.Linq.XDocument.Parse(WindowsIso.Antwortdatei(w, "amd64").Substring(WindowsIso.Antwortdatei(w, "amd64").IndexOf("<unattend"))).Root; Func<System.Xml.Linq.XElement, string, List<string>> befehle = (x, feld) => x.Descendants(n + feld).Select(e => e.Value).ToList();
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToArray(); var ap = Json.Lade<string[][]>("windows-apps.json").Select(a => a[0]).ToArray(); var alle = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).Select(p => p[0]).Where(p => !GitHub.Ist(p) && !Direkt.Ist(p)).Select(p => "p:" + p).ToArray(); var gross = Paket.Skript(alle, new Version(0, 7, 0), true);
            foreach (var konto in new[] { null, "Max Muster" }) foreach (var rest in new[] { false, true })
            {
                var wo = (konto == null ? "ohne Konto" : "mit Konto") + (rest ? ", mit allem" : ""); Func<string, IsoWahl> w = p => new IsoWahl { Paket = p, Konto = konto, Apps = rest ? ap : new string[0], Tweaks = rest ? tw : new Tweak[0], OhneInternet = rest, Datenschutz = rest, OhneVerschluesselung = rest, OhnePruefung = rest }; Ist(w(gross).Antwort, "braucht eine Antwortdatei");
                var mit = lies(w(gross)); var ohne = lies(w(null)); var s = befehle(mit, "Path"); var a = befehle(mit, "CommandLine"); var teile = Paket.Ablage(gross);
                Ist(s.SequenceEqual(befehle(ohne, "Path").Concat(teile)) && a.SequenceEqual(befehle(ohne, "CommandLine").Concat(new[] { Paket.Start })), "das Paket kommt zuletzt, alles andere bleibt gleich, " + wo); Ist(s.All(b => b.Length <= 259) && a.All(b => b.Length <= 1024) && s.Count <= 500, "Grenzen von Microsoft, " + wo + ": " + s.Count + " Befehle, höchstens " + s.Max(b => b.Length));
                foreach (var l in new[] { "RunSynchronousCommand", "SynchronousCommand" }) { var nr = mit.Descendants(n + l).Select(e => (int)e.Element(n + "Order")).ToList(); Ist(nr.SequenceEqual(mit.Elements().SelectMany(e => Enumerable.Range(1, e.Descendants(n + l).Count()))), "Reihenfolge " + l + ", " + wo); }
            }
            Ist(!new IsoWahl().Antwort && !gross.Contains("Art = 'Tweak'; Name") && !gross.Contains("Art = 'App'; Name"), "ohne Paket keine Antwortdatei, Tweaks und Apps nicht doppelt");

            // Die Befehle wirklich ausführen, nur mit einem anderen Ordner statt „Programme“.
            using (var o = new Paketprobe { Zusatz = "function Warte-AufEnde { [IO.File]::WriteAllText(\"$Probe\\ende.txt\", \"$WutArt $WarteNetz $($Stand.Code)\") }" })
            {
                o.Leere(); var skript = o.Skript(true, "p:Brave.Brave", "p:Valve.Steam"); Func<string, int> los = b => { b = b.Replace("%ProgramFiles%", o.Ort).Replace("cd $env:ProgramFiles", "cd " + o.Ort); var c = "cmd.exe "; if (!b.StartsWith(c)) b = c + "/d /s /c \"" + b + "\""; Ist(!b.Contains("ProgramFiles"), "schreibt im Test nur in den Testordner"); return Paketprobe.Starte(b.Substring(c.Length), null).Code; };
                Ist(Paket.Ablage(skript).All(b => los(b) == 0), "Ablegen klappt"); var d = o.Ablage + "\\" + Paket.Datei; Ist(File.Exists(d) && File.ReadAllBytes(d).SequenceEqual(new UTF8Encoding(false).GetBytes(skript)) && !File.Exists(o.Ablage + "\\p"), "das Skript kommt Byte für Byte an");
                var ende = o.Ort + "\\ende.txt"; Func<string> laufe = () => { File.Delete(ende); var uhr = Stopwatch.StartNew(); los(Paket.Start); var sofort = uhr.ElapsedMilliseconds; while (!File.Exists(ende) && uhr.ElapsedMilliseconds < 30000) System.Threading.Thread.Sleep(100); System.Threading.Thread.Sleep(300); return File.Exists(ende) ? File.ReadAllText(ende) : "nichts"; };
                var knopf = o.Ort + "\\Desktop\\" + T("WUT finish setup", "WUT Einrichtung fortsetzen") + ".lnk"; File.WriteAllText(o.Ort + "\\Valve.Steam.code", "5"); var e1 = laufe(); Ist(e1 == "ISO 0 1" && o.Installiert.Length == 2 && File.Exists(knopf), "erste Anmeldung ohne Nachfrage, bei einem Fehler bleibt die Verknüpfung: " + e1);
                File.Delete(o.Ort + "\\Valve.Steam.code"); o.VergissRufe(); var e2 = laufe(); Ist(e2 == "ISO 0 0" && o.Installiert.SequenceEqual(new[] { "Valve.Steam" }) && !File.Exists(knopf) && File.Exists(d), "zweiter Versuch: nur das Fehlende, danach ist die Verknüpfung weg: " + e2);
                File.Delete(d); Ist(los(Paket.Start) == 0, "fehlt das Skript, geht die Anmeldung trotzdem weiter"); Ist(Directory.GetFiles(o.Ort + "\\Desktop").Length == 0, "das Paket aus dem Popup legt keine Verknüpfung an");
            }
            Ist(Regex.IsMatch(gross, @"'ISO'\) \{ 600 \}") && gross.Contains("$AusIso = $true") && Paket.Skript(alle.Take(1), new Version(1, 0, 0), false).Contains("$AusIso = $false"), "in der ISO wartet es bis zu 10 Minuten");
        }

        // ---------- Oberfläche ----------
        static Posten Programmposten(string id) { return Fenster.PostenProgramm(Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).First(x => x[0] == id)); }
        static string Paketknopf { get { return T("Add to installation package", "Ins Installationspaket übernehmen"); } }

        // Vom Popup auf die Seite, die Übersicht davor und das Speichern in einen Testordner.
        static void Paketdialog(Fenster f, string bild)
        {
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-paketdialog-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(o); var datei = System.IO.Path.Combine(o, "Paket.bat"); var alt = f.oeffne; var ziele = new List<string>(); f.oeffne = ziele.Add;
            string speichern = T("Save package", "Paket speichern"), weiter = T("Choose location", "Speicherort wählen"), abbrechen = T("Cancel", "Abbrechen"), rein = T("Included", "Kommt hinein"), raus = T("Not everything fits", "Nicht alles passt hinein"), anwenden = T("Apply", "Anwenden");
            try
            {
                f.fuerPaket.K.Clear(); f.Oeffne("Werkzeuge"); Pumpe(100); Ist(!Da(f, Paketknopf), "ohne Auftrag kein Knopf"); f.Merke(Programmposten("Brave.Brave")); f.Merke(Programmposten("Valve.Steam")); f.Merke(Fenster.PostenApp(Json.Lade<string[][]>("windows-apps.json")[0])); f.Merke(Fenster.PostenModus(tw["Windows Update"][1], tw["Windows Update"])); f.Merke(Programmposten("direkt:nvidia-app")); f.Merke(Fenster.PostenUpdate(new ProgrammUpdate { Id = "Probe.A", Name = "Probe A", Alt = "1.0", Neu = "2.0" })); Pumpe(150);
                Ist(Da(f, Paketknopf) && Da(f, anwenden), "Knopf neben Anwenden"); var k = Alle<Button>(f).Single(x => x.IsVisible && x.Content as string == Paketknopf); var an = Alle<Button>(f).Single(x => x.IsVisible && x.Content as string == anwenden); Ist(k.TabIndex > an.TabIndex && k.Focusable && k.FocusVisualStyle != null && Ort(f, k).Top >= Ort(f, an).Bottom - 1, "steht unter Anwenden und kommt mit Tab danach");
                Klick(f, Paketknopf); Ist(Steht(f, raus) && Steht(f, "NVIDIA App") && Steht(f, "Probe A") && Steht(f, T("Comes straight from the developer", "Kommt direkt vom Hersteller")) && Steht(f, T("Updates are for programs on this PC", "Updates gelten Programmen auf diesem PC")), "nennt alles, was nicht passt, mit Grund"); Knips(f, bild + "-raus.png"); Klick(f, T("Close", "Schließen"));
                Ist(Steht(f, T("Selected: 2 programs, 1 Windows app to remove, 1 tweak", "Ausgewählt: 2 Programme, 1 Windows-App zum Entfernen, 1 Tweak")) && Da(f, speichern), "die Seite ist offen und hat den Rest übernommen");
                f.paketZiel = () => null; Klick(f, speichern); Ist(Steht(f, rein + " (4)") && Steht(f, T("Nothing changes on this PC", "An diesem PC ändert sich nichts")) && Steht(f, T("Risky", "Riskant")), "Übersicht nennt alles"); Knips(f, bild + "-uebersicht.png");
                Klick(f, abbrechen); Klick(f, speichern); Klick(f, weiter); Pumpe(100); Ist(!File.Exists(datei) && Da(f, speichern) && !Da(f, weiter), "Abbrechen speichert nichts"); f.paketZiel = () => datei; Klick(f, speichern); Klick(f, weiter); Pumpe(150); Ist(Steht(f, T("The installation package is ready.", "Das Installationspaket ist fertig.")), "gespeichert");
                var b = File.ReadAllBytes(datei); var s = new UTF8Encoding(false, true).GetString(b); var soll = Paket.Skript(new[] { "p:Brave.Brave", "p:Valve.Steam", "a:" + Json.Lade<string[][]>("windows-apps.json")[0][0], "u:update-aus" }, f.laufend, false); Func<string, string> ohneZeit = x => Regex.Replace(x, @"\d\d-\d\d-\d{4} \d\d:\d\d:\d\d", ""); Ist(b[0] == '@' && ohneZeit(s) == ohneZeit(soll), "gespeichert ist genau, was die Übersicht nennt");
                Klick(f, T("Open folder", "Ordner öffnen")); Pumpe(80); Ist(ziele.SequenceEqual(new[] { o }) && Steht(f, T("6 changes", "6 Änderungen")) && f.fuerPaket.K.Count == 4, "Ordner geöffnet, Auftrag und Auswahl bleiben");
                f.paketZiel = () => System.IO.Path.Combine(o, "fehlt", "x.bat"); Klick(f, speichern); Klick(f, weiter); Pumpe(100); Ist(Steht(f, T("That didn't work", "Das hat nicht geklappt")), "Fehler beim Speichern gemeldet"); Klick(f, T("Close", "Schließen")); Leere(f); Pumpe(80); Ist(f.fuerPaket.K.Count == 4, "Verwerfen lässt die Auswahl in Ruhe"); Klick(f, Auswahlleeren);
                f.Merke(Programmposten("direkt:nvidia-app")); Pumpe(80); Klick(f, Paketknopf); Ist(Steht(f, raus) && f.fuerPaket.K.Count == 0, "passt nichts, gibt es nur die Gründe"); Klick(f, T("Close", "Schließen")); Ist(!Da(f, speichern), "ohne Auswahl nichts zu speichern"); Leere(f); Pumpe(80);
            }
            finally { f.paketZiel = null; f.oeffne = alt; Directory.Delete(o, true); }
        }

        // Beide Seiten mit offener Liste und mit Auswahl, dazu eine lange Ansicht mit allem.
        static void Auswahlbilder(Fenster f, string bild)
        {
            var gross = f.Height; foreach (var seite in new[] { "Installationspaket", "Windows-ISO" })
            {
                var n = bild + (seite == "Windows-ISO" ? "-iso" : "-paket"); var z = seite == "Windows-ISO" ? f.fuerIso : f.fuerPaket; z.Offen.Add("t:Windows Update"); /* im Menü steht derselbe Name */ f.Oeffne(seite); Pumpe(80); Klick(f, Sprache.Name("Browser")); Klick(f, Sprache.Name("Launcher & Spiele")); Klick(f, "Brave"); Klick(f, "Steam"); Klick(f, f.UpdateTweaks[0].Name); if (seite != "Windows-ISO") { Klick(f, T("Preinstalled apps", "Vorinstallierte Apps")); Klick(f, T("Remove Clipchamp", "Clipchamp entfernen")); }
                Knips(f, n + ".png"); f.Height = 3400; Pumpe(300); Knips(f, n + "-lang.png"); f.Height = gross; Pumpe(100); z.K.Clear(); z.Offen.Clear(); f.Oeffne(seite);
            }
        }

        // Programme in der ISO: Auswahl, Nachfrage und fertige Datei. Zwei Tweaks sind vorgemerkt und übernommen.
        static void Programmablauf(Fenster f, string ziel, Func<string, string> bild, Action los, Action<string> warteAuf)
        {
            string erstellen = T("Create ISO", "ISO erstellen"), apps = T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), knopf = T("shortcut “WUT finish setup”", "Verknüpfung „WUT Einrichtung fortsetzen“");
            Klick(f, Auswahlleeren); Klick(f, apps); Ist(!Da(f, erstellen), "nichts gewählt"); foreach (var g in new[] { "Browser", "Launcher & Spiele", "Runtimes & Treiber" }) Klick(f, Sprache.Name(g)); Ist(!Haken(f, "NVIDIA App").IsEnabled && Steht(f, T("Not possible here. ", "Hier nicht möglich. ")), "Unpassendes ist gesperrt, mit Grund");
            // „installiert“ und „noch nicht geprüft“ spielen keine Rolle.
            var da = f.installiert; foreach (var x in new[] { null, new HashSet<string>(new[] { "Brave.Brave", "Valve.Steam" }) }) { f.installiert = x; f.Oeffne("Windows-ISO"); Pumpe(80); Ist(Haken(f, "Brave").IsEnabled && Haken(f, "Steam").IsEnabled, "Installiertes ist wählbar"); } Klick(f, "Brave"); Ist(Da(f, erstellen), "reicht allein für eine ISO"); Klick(f, "Steam"); f.installiert = da; Knips(f, bild("programme-seite"));
            Klick(f, erstellen); Ist(Steht(f, knopf) && Steht(f, "Brave, Steam") && Steht(f, T("Nothing changes on this PC", "An diesem PC ändert sich nichts")), "Nachfrage erklärt Programme und zweiten Versuch"); Knips(f, bild("programme-nachfrage")); los(); warteAuf(T("The new ISO is ready.", "Die neue ISO ist fertig.")); Ist(Steht(f, T("connect the PC to the internet", "Verbinde den PC nach der Installation")), "Hinweis auf das Internet"); Klick(f, T("Close", "Schließen"));
            string antwort; using (var l = new IsoLeser(ziel)) antwort = Encoding.UTF8.GetString(l.Lies(l.Dateien["Autounattend.xml"])); var a = System.Xml.Linq.XDocument.Parse(antwort.TrimStart('\uFEFF')); System.Xml.Linq.XNamespace n = "urn:schemas-microsoft-com:unattend"; var teile = a.Descendants(n + "Path").Select(x => x.Value).ToList();
            var roh = string.Concat(teile.Where(x => x.Contains("\\p\" echo ")).Select(x => x.Substring(x.LastIndexOf(' ') + 1))); string s; using (var g = new StreamReader(new System.IO.Compression.GZipStream(new MemoryStream(Convert.FromBase64String(roh)), System.IO.Compression.CompressionMode.Decompress), Encoding.UTF8)) s = g.ReadToEnd();
            Ist(s.Contains("Brave.Brave") && s.Contains("Valve.Steam") && !s.Contains("NVIDIA") && s.Contains("$AusIso = $true") && a.Descendants(n + "CommandLine").Single().Value == Paket.Start && !teile.Any(x => x.StartsWith("reg.exe")), "das Paket steht in der ISO, sonst nichts");
            foreach (var g in new[] { "Browser", "Launcher & Spiele", "Runtimes & Treiber" }) Klick(f, Sprache.Name(g)); Klick(f, Auswahlleeren); Klick(f, Uebernehmen); Klick(f, erstellen); Ist(!Steht(f, knopf), "ohne Programme steht nichts davon in der Nachfrage"); Klick(f, T("Cancel", "Abbrechen")); Klick(f, apps); Ist(Steht(f, T("2 changes", "2 Änderungen")) && Da(f, erstellen), "wieder wie vorher");
        }
    }
}
