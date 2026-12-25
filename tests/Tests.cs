// Prüft Listen, Kern und Texte. Schreibt nur unter HKCU\Software\WUT-Test… und in einen eigenen Temp-Ordner.
// Ohne Angaben laufen die schnellen Prüfungen. Bilder: Tests.exe <Ordner> <Lauf>, Lauf = technik, win, kompakt oder ablauf (Klicks durch die Oberfläche), auf Deutsch mit -de dahinter. Alle acht dürfen gleichzeitig laufen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static class Tests
    {
        const string B = @"HKCU\Software\WUT-Test";
        static int fehler, gut; static string wurzel = "WUT-Test";
        static string T(string en, string de) { return Sprache.T(en, de); }
        static void Ist(bool w, string was) { if (w) gut++; else { fehler++; Console.WriteLine("FEHLER  " + was); } }
        static void Weg() { using (var k = Registry.CurrentUser.OpenSubKey("Software", true)) k.DeleteSubKeyTree(wurzel, false); }

        [STAThread]
        public static int Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            // Kein Lauf fragt die echte GitHub-API, sonst ist deren Stundenlimit schnell aufgebraucht.
            GitHub.Api = Ersatz.Starte();
            if (a.Length > 1) { wurzel = "WUT-Test-" + a[1]; Weg(); try { Bilder(a[0], a[1]); } finally { Weg(); } Console.WriteLine(a[1] + ": " + fehler + " fehlgeschlagen"); return fehler; }
            Speicher.Basis = B + @"\Speicher"; Fenster.Einstellungen = B + @"\Einstellungen";
            Weg();
            try
            {
                Sprachwahl(); Texte(); Quelltext();
                // Alles in beiden Sprachen: Die Logik darf nicht davon abhängen.
                foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Listen(); Rueckgaengig(); Skripte(); Kleines(); Umzug(); Sortierung(); Deinstallieren(); Updates(); Versionen(); Abfragen(); Ordner(); Weg(); }
            }
            finally { Weg(); }
            Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen");
            return fehler == 0 ? 0 : 1;
        }

        static string[] Paar(string s) { return new[] { s, s }; }
        // Wörter, an denen ein Text in der falschen Sprache auffällt.
        static readonly Regex NurDeutsch = new Regex(@"[äöüÄÖÜß„]|\b(der|die|das|den|dem|des|ein|eine|einen|einem|einer|und|oder|nicht|nichts|kein|keine|wird|werden|wurde|ist|sind|mit|von|vom|auf|aus|bei|beim|zu|zum|zur|nach|vor|alle|alles|noch|sich|ohne|wenn|mehr|nur|dein|deine|deinem|du|es|gibt|programme|suchen|abbrechen|einstellungen|treiber|werkzeuge|deinstallieren|installiert|installieren|laden|verlauf|wiederherstellung|autostart|vorgemerkt|anwenden|entfernen|datenschutz|kern|kerne|speicher|sockel|spiele|dunkel|hell|protokolle)\b", RegexOptions.IgnoreCase);
        static readonly Regex NurEnglisch = new Regex(@"[“][^“”„]*[”]|\b(the|and|your|you|is|are|not|with|from|of|for|turn|this|that|will|when|after|before|been|can|programs|settings|overview|search|cancel|close|cleanup|restore|delete|queued|installed|apply|discard|checking|loading|available|drivers|dark|privacy|utilities|cores|socket|logs)\b", RegexOptions.IgnoreCase);
        static bool Falsch(string s, bool de) { return (de ? NurEnglisch : NurDeutsch).IsMatch(Eigennamen.Replace(s, " ")); }
        // Eigennamen und feste englische Begriffe, die in beiden Sprachen vorkommen.
        static readonly Regex Eigennamen = new Regex(@"Display Driver Uninstaller|League of Legends|Battle\.net|Fast Startup|Startup Boost|Win Utility Tools|Windows Utility Tools|Language / Sprache|HKLM\\\S+|HKCU\\\S+|C:\\.*?\\Logs|C:\\\S+|Cleanup-Image", RegexOptions.IgnoreCase);

        // Die Texte aller Listen: jeweils beide Sprachen, keine leer, jede in ihrer Sprache.
        static void Texte()
        {
            var l = new List<KeyValuePair<string, string[]>>(); Action<string, string[]> dazu = (wo, p) => l.Add(new KeyValuePair<string, string[]>(wo, p));
            foreach (var t in Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(x => x)) { dazu("Tweak " + t.id, t.name); dazu("Tweak " + t.id, t.text); }
            foreach (var w in Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json").Values.SelectMany(x => x)) { dazu("Werkzeug " + w.id, w.name); dazu("Werkzeug " + w.id, w.text); dazu("Werkzeug " + w.id, w.knopf); }
            foreach (var p in Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x)) { dazu("Programm " + p[0], new[] { p[1], p[1] }); dazu("Programm " + p[0], p.Skip(2).Take(2).ToArray()); }
            foreach (var a in Json.Lade<string[][]>("windows-apps.json")) { Ist(a.Length == 5, "Windows-App vollständig: " + a[0]); dazu("App " + a[0], new[] { a[1], a[2] }); dazu("App " + a[0], new[] { a[3], a[4] }); }
            var gr = Json.Lade<Dictionary<string, string[]>>("gruppen.json"); foreach (var g in gr) dazu("Gruppe " + g.Key, g.Value);
            foreach (var x in l)
            {
                Ist(x.Value != null && x.Value.Length == 2 && x.Value.All(s => !string.IsNullOrWhiteSpace(s)), "beide Sprachen: " + x.Key); if (x.Value == null || x.Value.Length != 2) continue;
                Ist(!Falsch(x.Value[0], false), "englischer Text ohne Deutsch: " + x.Key + ": " + x.Value[0]); Ist(!Falsch(x.Value[1], true), "deutscher Text ohne Englisch: " + x.Key + ": " + x.Value[1]);
            }
            var namen = new[] { "programme.json", "tweaks.json", "werkzeuge.json", "profile.json" }.SelectMany(d => Json.Lade<Dictionary<string, object>>(d).Keys).Distinct().ToList();
            Ist(namen.All(gr.ContainsKey) && gr.Count == namen.Count, "jede Gruppe hat einen Namen: " + string.Join(", ", namen.Except(gr.Keys).Concat(gr.Keys.Except(namen))));
            // Mitten in Befehlen und Adressen: «englisch|deutsch»
            foreach (var d in new[] { "programme.json", "icons.json", "tweaks.json", "werkzeuge.json", "hersteller.json" })
            {
                var r = Json.Ressource(d); var m = Regex.Matches(r, "«([^«»|]+)\\|([^«»|]+)»").Cast<Match>().ToList();
                Ist(m.Count == r.Count(c => c == '«') && m.Count == r.Count(c => c == '»'), "«englisch|deutsch» vollständig in " + d);
                foreach (var x in m) Ist(!Falsch(x.Groups[1].Value, false) && !Falsch(x.Groups[2].Value, true), "Sprache in " + d + ": " + x.Value);
                foreach (Match x in Regex.Matches(r, "throw (\\\\\"|')(.)")) Ist(x.Groups[2].Value == "«", "Meldung in einem Befehl in beiden Sprachen: " + d);
            }
        }

        // Jeder Aufruf von Sprache.T, Anzahl und Meldung im Quelltext. Außerhalb davon darf kein deutscher Text stehen, nur Schlüssel.
        static void Quelltext()
        {
            var o = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\src"); Ist(Directory.Exists(o), "Quelltext gefunden"); if (!Directory.Exists(o)) return;
            var schluessel = new HashSet<string>(new[] { "Türkis", "Grün", "Dunkel", "Übersicht", "Aufräumen", "Programme", "Deinstallieren", "Programm-Updates", "Windows-Apps", "Autostart", "Werkzeuge", "Verlauf", "Wiederherstellung", "Einstellungen", "Sicherung", "Deutsch", "aus", "an", "Rot", "Leise", "Laden", "hell", "--nach-update", "programme.json", "werkzeuge.json", "Windows installiert alle Updates wie vorgesehen." }); int aufrufe = 0;
            foreach (var datei in Directory.GetFiles(o, "*.cs"))
            {
                var q = File.ReadAllText(datei); var n = System.IO.Path.GetFileName(datei); var texte = new List<KeyValuePair<int, string>>(); var leer = new System.Text.StringBuilder(q);
                // Literale merken und im Gerüst durch Leerzeichen ersetzen, Kommentare auch.
                foreach (Match m in Regex.Matches(q, "//[^\\n]*|@\"(?:[^\"]|\"\")*\"|\"(?:[^\"\\\\\\n]|\\\\.)*\"|'(?:[^'\\\\\\n]|\\\\.)+'", RegexOptions.Singleline))
                {
                    if (m.Value.Contains("\"") && m.Value[0] != '/' && m.Value[0] != '\'') texte.Add(new KeyValuePair<int, string>(m.Index, m.Value.TrimStart('@').Trim('"')));
                    for (int i = m.Index; i < m.Index + m.Length; i++) leer[i] = ' ';
                }
                var g = leer.ToString(); var inAufruf = new HashSet<int>();
                foreach (Match m in Regex.Matches(g, @"(Sprache\.T|Sprache\.Anzahl|new Meldung)\("))
                {
                    int tiefe = 1, i = m.Index + m.Length, von = i; var teile = new List<int[]>();
                    for (; tiefe > 0; i++) { var c = g[i]; if (c == '(' || c == '[' || c == '{') tiefe++; else if (c == ')' || c == ']' || c == '}') { if (--tiefe == 0) teile.Add(new[] { von, i }); } else if (c == ',' && tiefe == 1) { teile.Add(new[] { von, i }); von = i + 1; } }
                    if (!texte.Any(x => x.Key > m.Index && x.Key < i)) continue; // Sprache.T(paar), beide Texte stehen woanders
                    var zahl = m.Value.Contains("Anzahl"); if (zahl) teile.RemoveAt(0); aufrufe++; Ist(teile.Count == (zahl ? 4 : 2), "zwei Texte je Aufruf: " + n + " " + q.Substring(m.Index, Math.Min(80, q.Length - m.Index)));
                    for (int k = 0; k < teile.Count; k++)
                    {
                        var de = k >= teile.Count / 2; var t = texte.Where(x => x.Key >= teile[k][0] && x.Key < teile[k][1]).ToList(); foreach (var x in t) inAufruf.Add(x.Key);
                        Ist(t.Count > 0 && t.Any(x => x.Value.Trim().Length > 0), "Text nicht leer: " + n + " " + q.Substring(m.Index, Math.Min(80, q.Length - m.Index)));
                        foreach (var x in t) Ist(!Falsch(x.Value, de), (de ? "deutscher" : "englischer") + " Text in seiner Sprache: " + n + ": " + x.Value);
                    }
                }
                if (n != "Sprache.cs") foreach (var x in texte.Where(x => !inAufruf.Contains(x.Key) && NurDeutsch.IsMatch(x.Value) && !schluessel.Contains(x.Value))) Ist(Regex.IsMatch(x.Value, @"^(HK|\\)"), "Text ohne Übersetzung: " + n + ": " + x.Value);
            }
            Ist(aufrufe > 250, "Aufrufe gefunden: " + aufrufe);
        }

        static void Sprachwahl()
        {
            var echt = Fenster.Einstellungen; Fenster.Einstellungen = B + @"\Sprache";
            try
            {
                Sprache.Deutsch = true; Sprache.Lies(); Ist(!Sprache.Deutsch, "Standard ist Englisch"); Ist(!Registrierung.Gibt(Fenster.Einstellungen), "Lesen legt nichts an");
                Registrierung.Schreib(Fenster.Einstellungen, "Stil", "win", RegistryValueKind.String); Sprache.Deutsch = true; Sprache.Lies(); Ist(!Sprache.Deutsch, "Einstellungen einer älteren Version: Englisch");
                Sprache.Deutsch = true; Sprache.Merke(); Sprache.Deutsch = false; Sprache.Lies(); Ist(Sprache.Deutsch, "gespeicherte Wahl Deutsch"); Sprache.Deutsch = false; Sprache.Merke(); Sprache.Lies(); Ist(!Sprache.Deutsch, "gespeicherte Wahl Englisch");
                Registrierung.Schreib(Fenster.Einstellungen, "Sprache", "xx", RegistryValueKind.String); Sprache.Deutsch = true; Sprache.Lies(); Ist(!Sprache.Deutsch, "unbekannte Wahl: Englisch");
            }
            finally { Fenster.Einstellungen = echt; }
            var fehlt = new Meldung("English", "Deutsch"); Sprache.Deutsch = false; Ist(fehlt.Message == "English" && Sprache.Anzahl(1, "a", "b", "c", "d") == "1 a" && Sprache.Anzahl(0, "a", "b", "c", "d") == "0 b", "englische Meldung und Mehrzahl"); Ist(Sprache.Setze("x «a b|c» y «d|e»") == "x a b y d", "Teile englisch");
            Ist(Fenster.Groesse(1610612736) == "1.5 GB" && Fenster.Groesse(5242880) == "5 MB", "englische Größe"); var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); Func<string> reihe = () => string.Join("|", AbisZ.Gruppen(tw, t => t.Name)["Explorer"].Select(t => t.id)); var en = reihe(); Ist(en == "startseite|auswahlkaesten|dieserpc|dateiendungen|versteckte|ordnertyp", "englische Reihenfolge: " + en);
            Sprache.Deutsch = true; Ist(fehlt.Message == "Deutsch" && Sprache.Anzahl(1, "a", "b", "c", "d") == "1 c" && Sprache.Anzahl(2, "a", "b", "c", "d") == "2 d", "deutsche Meldung und Mehrzahl"); Ist(Sprache.Setze("x «a b|c» y «d|e»") == "x c y e" && Sprache.Setze(null) == null, "Teile deutsch");
            Ist(Fenster.Groesse(1610612736) == "1,5 GB", "deutsche Größe"); Ist(reihe() == "auswahlkaesten|ordnertyp|dateiendungen|dieserpc|startseite|versteckte", "deutsche Reihenfolge: " + reihe());
            foreach (var de in new[] { true, false }) { Sprache.Deutsch = de; Ist(Zeit.Voll(new DateTime(2026, 12, 5, 7, 8, 9)) == "05-12-2026 07:08:09" && Zeit.Datum(new DateTime(2026, 12, 5)) == "05-12-2026", "Datum in beiden Sprachen gleich"); }
        }

        static void Listen()
        {
            var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json"); var alle = pr.Values.SelectMany(x => x).ToList();
            Ist(string.Join("|", pr.Keys) == "Browser|Kommunikation|Launcher & Spiele|Medien|Werkzeuge|Entwicklung|Runtimes & Treiber", "Kategorien");
            Ist(string.Join("|", pr["Launcher & Spiele"].Where(p => Eintrag.Abschnitt(p) == "Spiele").Select(p => p[1])) == "Valorant|League of Legends|Roblox", "Spiele abgetrennt");
            Ist(alle.Select(p => p[0]).Distinct().Count() == alle.Count, "Programm-Kennungen eindeutig");
            foreach (var p in alle) Ist(p.Length >= 4 && (p[0].StartsWith("https://") || GitHub.Ist(p[0]) || Winget.Gueltig(p[0])), "Programm " + p[0]);
            var ic = Json.Lade<Dictionary<string, string>>("icons.json"); Ist(alle.All(p => ic.ContainsKey(p[0])) && ic.Count == alle.Count, "Icon-Quelle für jedes Programm");
            Ist(ic.Values.SelectMany(Symbole.Adressen).All(a => { Uri u; return Uri.TryCreate(a, UriKind.Absolute, out u) && u.Scheme == "https"; }), "Icon-Adressen");
            Ist(Symbole.Dekodiere(new byte[] { 1, 2, 3 }) == null && Symbole.Dekodiere(new byte[0]) == null, "kaputtes Icon wird übergangen");
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var t = tw.Values.SelectMany(x => x).ToList();
            Ist(tw.ContainsKey("Windows Update"), "Windows-Update-Modi"); Ist(t.Select(x => x.id).Distinct().Count() == t.Count, "Tweak-Kennungen eindeutig");
            foreach (var x in t)
            {
                Ist(x.neustart == null || x.neustart == "pc" || x.neustart == "explorer", "Neustart " + x.id);
                Ist((x.befehl == null) == (x.rueck == null) && (x.befehl == null || x.pruefen != null), "Befehl umkehrbar " + x.id);
                Ist((x.reg ?? new string[0]).Length + (x.dienste ?? new string[0]).Length + (x.befehl == null ? 0 : 1) > 0, "Tut etwas " + x.id);
                foreach (var r in x.reg ?? new string[0]) { var e = RegEintrag.Lies(r); e.AlsWert(e.Wert); if (e.Standard != null) e.AlsWert(e.Standard); Ist(e.Wert != e.Standard && !e.Pfad.Contains("{CDM}") && !e.Pfad.Contains("{ADV}"), "Registry " + r); }
                foreach (var d in x.dienste ?? new string[0]) { var s = d.Split('|'); Ist(s.Length == 3 && Dienste.Bekannt(s[1]) && Dienste.Bekannt(s[2]), "Dienst " + d); }
                TweakKern.Aktiv(x); TweakKern.Vorschau(x, true); TweakKern.Vorschau(x, false);
            }
            var w = Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json").Values.SelectMany(x => x).ToList();
            // Windows Server, zum Beispiel auf GitHub, hat keine Systemwiederherstellung.
            var server = (Registrierung.Lies(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "InstallationType") as string) != "Client";
            Ist(w.Select(x => x.id).Distinct().Count() == w.Count, "Werkzeug-Kennungen eindeutig");
            foreach (var x in w)
            {
                Ist((x.befehl == null) != (x.starten == null), "Werkzeug " + x.id);
                if (x.starten != null && x.starten.StartsWith("shell:")) Ist(Registrierung.Gibt(@"HKLM\SOFTWARE\Classes\CLSID\" + x.starten.Substring(x.starten.IndexOf('{'))), "Ordner " + x.starten);
                else if (x.starten != null && !(server && x.starten == "rstrui.exe")) Ist(File.Exists(Ausfuehrer.System32(x.starten)), "Datei " + x.starten);
            }
            var sk = string.Join(",", w.Select(x => x.befehl).Concat(t.Select(x => x.befehl)).Concat(t.Select(x => x.rueck)).Where(x => x != null).Select(Sprache.Setze).Select(s => "'" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)) + "'"));
            Ausfuehrer.PowerShell("foreach($s in " + sk + "){$f=$null;[void][Management.Automation.Language.Parser]::ParseInput([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($s)),[ref]$null,[ref]$f);if($f){throw $f[0].Message}}", null);
            foreach (var p in alle.Where(x => Eintrag.Zusatz(x) != null)) Ist(alle.Any(x => x[0] == Eintrag.Zusatz(p)), "Zusatzprogramm zu " + p[1]);
            var ap = Json.Lade<string[][]>("windows-apps.json");
            foreach (var p in Json.Lade<Dictionary<string, string[]>>("profile.json").SelectMany(x => x.Value))
                Ist(t.Any(x => "t:" + x.id == p) || alle.Any(x => "p:" + x[0] == p) || ap.Any(x => "a:" + x[0] == p), "Profil-Eintrag " + p);
            Ist(Json.Lade<Hersteller[]>("hersteller.json").All(h => { Uri u; return Uri.TryCreate(Sprache.Setze(h.url), UriKind.Absolute, out u) && u.Scheme == "https"; }), "Hersteller-Adressen");
        }

        // OneDrive und Energieplan mit Attrappen: Registry-Pfade zeigen auf den Testschlüssel, Programme sind Funktionen im Skript. Nichts davon erreicht Windows.
        static void Skripte()
        {
            var w = Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json").Values.SelectMany(x => x).ToDictionary(x => x.id);
            foreach (var x in w.Values.Where(x => x.id.StartsWith("dns-") && x.id != "dns-auto"))
            {
                var ip = Regex.Matches(x.befehl, "'([0-9a-f.:]+)'").Cast<Match>().Select(m => System.Net.IPAddress.Parse(m.Groups[1].Value)).ToList();
                Ist(ip.Distinct().Count() == 4 && ip.Take(2).All(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) && ip.Skip(2).All(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6) && x.text.All(t => t.StartsWith(ip[0].ToString())), "zwei IPv4- und zwei IPv6-Adressen " + x.id);
            }

            const string einzel = B + @"\HKCU\Microsoft\Windows\CurrentVersion\Uninstall\OneDriveSetup.exe", alle = B + @"\HKLM\Microsoft\Windows\CurrentVersion\Uninstall\OneDriveSetup.exe", ordner = B + @"\HKCU\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", profile = B + @"\HKLM\Microsoft\Windows NT\CurrentVersion\ProfileList";
            var temp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-onedrive-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(temp); var exe = System.IO.Path.Combine(temp, "OneDriveSetup.exe"); File.WriteAllText(exe, "");
            var lauf = System.IO.Path.Combine(temp, "lauf.txt"); Func<string, string, string> eins = (signatur, weg) =>
            {
                var s = Sprache.Setze(w["onedrive"].befehl).Replace("HKCU:\\Software", "HKCU:\\Software\\" + wurzel + "\\HKCU").Replace("HKLM:\\SOFTWARE", "HKCU:\\Software\\" + wurzel + "\\HKLM").Replace("'HKLM:*'", "'*\\HKLM\\*'");
                Ist(!s.Contains("HKLM:"), "Probe bleibt im Testschlüssel");
                s = "$env:OneDrive = 'C:\\Probe\\Wolke'; $env:OneDriveConsumer = $env:OneDriveCommercial = $null\nfunction Start-Sleep {}\nfunction Get-AuthenticodeSignature { [pscustomobject]@{ Status = '" + signatur + "'; SignerCertificate = [pscustomobject]@{ Subject = 'CN=x, O=Microsoft Corporation, C=US' } } }\nfunction Start-Process { param($FilePath, $ArgumentList, [switch]$PassThru) [IO.File]::WriteAllText('" + lauf + "', \"PROBE $ArgumentList\"); " + weg + "; $o = [pscustomobject]@{}; $o | Add-Member ScriptMethod WaitForExit { param($ms) $true }; $o }\n" + s;
                File.Delete(lauf); string aus; try { aus = Ausfuehrer.PowerShell(s, null); } catch (InvalidOperationException x) { aus = "FEHLER " + x.Message; }
                return File.Exists(lauf) ? File.ReadAllText(lauf) + " " + aus : aus; // Ob das Deinstallationsprogramm gestartet worden wäre, steht vorn.
            };
            const string loesche = "Remove-Item $e";
            try
            {
                Registrierung.Schreib(ordner, "Desktop", @"C:\Probe\Desktop", RegistryValueKind.ExpandString); Registrierung.Schreib(profile + @"\S-1-5-21-1", "ProfileImagePath", System.IO.Path.Combine(temp, "anderes"), RegistryValueKind.ExpandString);
                Ist(eins("Valid", loesche).Contains(T("is not installed", "ist nicht installiert")), "OneDrive fehlt");
                Registrierung.Schreib(einzel, "UninstallString", "\"" + exe + "\"  /uninstall ", RegistryValueKind.String);
                foreach (var p in new[] { @"C:\Probe\Wolke\Desktop", @"C:\Probe\OneDrive\Desktop", @"C:\Probe\OneDrive - Firma\Desktop", @"C:\Probe\Wolke" })
                {
                    Registrierung.Schreib(ordner, "Desktop", p, RegistryValueKind.ExpandString); var r = eins("Valid", loesche); Ist(r.Contains(p) && r.StartsWith("FEHLER") && !r.Contains("PROBE") && Registrierung.Gibt(einzel), "umgeleiteter Ordner bricht ab: " + p + ": " + r);
                }
                Registrierung.Schreib(ordner, "Desktop", @"C:\Probe\Wolke7\Desktop", RegistryValueKind.ExpandString);
                var f = eins("NotSigned", loesche); Ist(f.Contains(T("signature", "Signatur")) && !f.Contains("PROBE"), "ohne Signatur nicht gestartet: " + f);
                f = eins("Valid", ""); Ist(f.Contains("PROBE") && f.Contains(T("could not be removed", "ließ sich nicht entfernen")), "Fehlschlag wird gemeldet: " + f);
                f = eins("Valid", loesche); Ist(f.Trim() == "PROBE /uninstall" && !Registrierung.Gibt(einzel), "OneDrive für einen Benutzer: " + f);
                Registrierung.Schreib(alle, "UninstallString", "\"" + exe + "\"  /uninstall  /allusers ", RegistryValueKind.String); Directory.CreateDirectory(System.IO.Path.Combine(temp, @"anderes\OneDrive\Dokumente"));
                f = eins("Valid", loesche); Ist(f.StartsWith("FEHLER") && !f.Contains("PROBE") && Registrierung.Gibt(alle), "Dateien eines anderen Kontos brechen ab: " + f);
                Directory.Delete(System.IO.Path.Combine(temp, @"anderes\OneDrive\Dokumente")); f = eins("Valid", loesche); Ist(f.Trim() == "PROBE /uninstall /allusers" && !Registrierung.Gibt(alle), "OneDrive für alle Benutzer: " + f);
            }
            finally { Directory.Delete(temp, true); }

            const string an = "381b4222-f694-41f0-9685-ff5bb260df2e", ult = "e9a42b02-d5df-448d-aa00-03f14749eb61", eigen = "b5fe4c79-ec92-4e6d-9d57-5fcaf8e50879";
            // Liefert „aktiver Plan|vorhandene Pläne“ nach dem Skript, davor eine mögliche Meldung.
            Func<string, string, string, bool, string> plan = (id, aktiv, da, sperre) =>
            {
                var s = "$global:da = [Collections.ArrayList]@('" + da.Replace(",", "','") + "'); $global:aktiv = '" + aktiv + "'\nfunction powercfg.exe {\n  $global:LASTEXITCODE = 0\n  switch ($args[0]) {\n    '/list' { $da }\n    '/getactivescheme' { \"GUID: $aktiv (x)\" }\n    '/duplicatescheme' { [void]$da.Add($args[2]) }\n    '/setactive' { if ($da -contains $args[1] -and -not ($" + (sperre ? "true" : "false") + " -and $args[1] -ne '" + an + "')) { $global:aktiv = $args[1] } else { $global:LASTEXITCODE = 1 } }\n    '/delete' { if ($aktiv -eq $args[1]) { $global:LASTEXITCODE = 1 } else { $da.Remove($args[1]) } }\n    default { throw 'unbekannt' }\n  }\n}\nif ((Get-Command powercfg.exe).CommandType -ne 'Function') { throw 'Attrappe fehlt' }\ntry {\n" + Sprache.Setze(w[id].befehl) + "\n} catch { Write-Output ('FEHLER ' + $_.Exception.Message) }\nWrite-Output (\"ENDE $aktiv|\" + ($da -join ','))";
                return Ausfuehrer.PowerShell(s, null);
            };
            Ist(plan("ultimativ", an, an, false).Contains("ENDE " + eigen + "|" + an + "," + eigen), "Plan angelegt und aktiv"); Ist(plan("ultimativ", an, an + "," + eigen, false).Contains("ENDE " + eigen + "|" + an + "," + eigen), "Plan nicht doppelt");
            Ist(plan("ultimativ", an, an + "," + ult, false).Contains("ENDE " + ult + "|" + an + "," + ult), "vorhandener Plan von Windows"); var z = plan("ultimativ", an, an, true); Ist(z.Contains("FEHLER " + T("Windows does not allow", "Windows lässt")) && z.TrimEnd().EndsWith("ENDE " + an + "|" + an), "nicht erlaubt: alles wie vorher: " + z);
            Ist(plan("ultimativweg", eigen, an + "," + eigen, false).TrimEnd().EndsWith("ENDE " + an + "|" + an), "Plan entfernt"); Ist(plan("ultimativweg", ult, an + "," + ult, false).TrimEnd().EndsWith("ENDE " + an + "|" + an + "," + ult), "Plan von Windows bleibt"); Ist(plan("ultimativweg", "probe", an + ",probe", false).TrimEnd().EndsWith("ENDE probe|" + an + ",probe"), "anderer Plan bleibt aktiv");

            // Jeder neue Registry-Tweak einmal hin und zurück, umgelenkt in den Testschlüssel.
            foreach (var t in Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(x => x).Where(x => new[] { "startseite", "ordnertyp", "akkuprozent", "benachrichtigungen", "numlock", "spielmodus", "speicheroptimierung", "wpbt" }.Contains(x.id)))
            {
                var probe = new Tweak { id = t.id, name = t.name, text = t.text, reg = t.reg.Select(r => { var e = RegEintrag.Lies(r); return B + @"\Tweaks\" + e.Pfad + "|" + e.Name + "|" + e.Wert + "|" + e.Standard + (e.Text ? "|s" : ""); }).ToArray() };
                Ist(!TweakKern.Aktiv(probe), "vorher aus " + t.id); TweakKern.Einschalten(probe); Ist(TweakKern.Aktiv(probe), "eingeschaltet " + t.id); TweakKern.Ausschalten(probe); Ist(!TweakKern.Aktiv(probe) && !Registrierung.Gibt(B + @"\Tweaks"), "Spuren weg " + t.id);
                var erst = RegEintrag.Lies(probe.reg[0]); Registrierung.Schreib(erst.Pfad, erst.Name, erst.Text ? (object)"77" : 77, erst.Text ? RegistryValueKind.String : RegistryValueKind.DWord); TweakKern.Einschalten(probe); TweakKern.Ausschalten(probe);
                Ist(Registrierung.AlsText(Registrierung.Lies(erst.Pfad, erst.Name)) == "77", "eigener Wert zurück " + t.id); Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + wurzel + @"\Tweaks", false);
            }
        }

        static void Rueckgaengig()
        {
            var t = new Tweak { id = "probe", name = Paar("Probe"), reg = new[] { B + @"\Da|Zahl|1|0", B + @"\Da|Fehlt|1|", B + @"\Neu\Tief|Text|abc||s", B + @"\Neu\Tief||||s" } };
            Registrierung.Schreib(B + @"\Da", "Zahl", 7, RegistryValueKind.DWord);
            Ist(!TweakKern.Aktiv(t), "vorher aus"); TweakKern.Einschalten(t);
            Ist(TweakKern.Aktiv(t) && Speicher.Hole("probe") != null, "danach an"); Ist(TweakKern.Vorschau(t, false).Contains("1 → 7"), "Vorschau nennt gesicherten Wert");
            TweakKern.Einschalten(t); TweakKern.Ausschalten(t); // zweimal einschalten darf die Sicherung nicht überschreiben
            Ist((int)Registrierung.Lies(B + @"\Da", "Zahl") == 7, "alter Wert zurück, nicht der Windows-Standard");
            Ist(Registrierung.Lies(B + @"\Da", "Fehlt") == null, "neuer Wert entfernt"); Ist(!Registrierung.Gibt(B + @"\Neu"), "neue Schlüssel entfernt"); Ist(Registrierung.Gibt(B + @"\Da"), "alter Schlüssel bleibt"); Ist(Speicher.Hole("probe") == null, "Sicherung verbraucht");

            Registrierung.Schreib(B + @"\Neu\Tief", "Fremd", "x", RegistryValueKind.String); TweakKern.Einschalten(t); TweakKern.Ausschalten(t);
            Ist((string)Registrierung.Lies(B + @"\Neu\Tief", "Fremd") == "x", "fremde Werte bleiben");
            TweakKern.Einschalten(t); Speicher.Loesche("probe"); TweakKern.Ausschalten(t); Ist((int)Registrierung.Lies(B + @"\Da", "Zahl") == 0, "ohne Sicherung gilt der Standard");

            foreach (var x in new Dictionary<RegistryValueKind, object> { { RegistryValueKind.DWord, -1 }, { RegistryValueKind.QWord, -5L }, { RegistryValueKind.Binary, new byte[] { 0, 255 } }, { RegistryValueKind.MultiString, new[] { "a", "b" } }, { RegistryValueKind.ExpandString, "%TEMP%\\x" }, { RegistryValueKind.String, "" } })
            {
                Registrierung.Schreib(B + @"\Art", "W", x.Value, x.Key); var e = new Tweak { id = "art", name = Paar("Art"), reg = new[] { B + @"\Art|W|1|" } };
                TweakKern.Einschalten(e); TweakKern.Ausschalten(e);
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\WUT-Test\Art")) Ist(k.GetValueKind("W") == x.Key && Registrierung.AlsText(k.GetValue("W", null, RegistryValueOptions.DoNotExpandEnvironmentNames)) == Registrierung.AlsText(x.Value), "Typ bleibt " + x.Key);
            }
            var kaputt = new Tweak { id = "kaputt", name = Paar("Kaputt"), reg = new[] { B + @"\Da|Zahl|1|0" }, befehl = "throw 'Absicht'", rueck = "1" };
            Registrierung.Schreib(B + @"\Da", "Zahl", 7, RegistryValueKind.DWord); string m = null;
            try { TweakKern.Einschalten(kaputt); } catch (InvalidOperationException x) { m = x.Message; }
            Ist(m == "Absicht" && (int)Registrierung.Lies(B + @"\Da", "Zahl") == 7, "Fehler setzt zurück: " + m);
            Speicher.Vermerke("a", "b", null); Speicher.Vermerke("c", "d", "t:x"); var v = Speicher.Verlauf(); Ist(v.Count == 2 && v[0].Name == "c" && Regex.IsMatch(v[0].Zeit, @"^\d\d-\d\d-\d{4} \d\d:\d\d:\d\d$"), "Verlauf und Datumsformat");
        }

        static void Kleines()
        {
            var l = Winget.LiesTabelle("Name            ID              Version  Verfügbar\n------------------------------------------------\nMein Programm   Firma.Programm  < 1.0    2.0\nKurz            A.B             1        2\n2 Aktualisierungen verfügbar.\n");
            Func<string, string> zeilen = k => string.Join("|", Winget.LiesTabelle(k + "\n------------------------------------------------\nMein Programm   Firma.Programm  < 1.0       2.0        winget\n").Select(u => u.Name + "," + u.Id + "," + u.Alt + "," + u.Neu));
            foreach (var k in new[] { "Name            Id              Version     Available  Source", "Name            ID              Version     Verfügbar  Quelle", "Nom             ID              Version     Disponible Source", "名前            ID              バージョン  利用可能   ソース" }) Ist(zeilen(k) == "Mein Programm,Firma.Programm,< 1.0,2.0", "WinGet-Tabelle in jeder Windows-Sprache: " + zeilen(k));
            Ist(l.Count == 2 && l[0].Id == "Firma.Programm" && l[0].Alt == "< 1.0" && l[0].Neu == "2.0" && l[1].Name == "Kurz", "Update-Tabelle");
            Ist(Winget.LiesExport("{\"Sources\":[{\"Packages\":[{\"PackageIdentifier\":\"A.B\"}]}]}").Contains("a.b"), "Export");
            Ist(!Winget.Gueltig("a b") && !Winget.Gueltig("--x") && !Winget.Gueltig("a\"b") && Winget.Gueltig("Notepad++.Notepad++"), "Kennungen geprüft");
            Ist(Autostart.ExeAus("\"C:\\A B\\c.exe\" -x") == @"C:\A B\c.exe" && Autostart.ExeAus(@"C:\A B\c.exe -x") == @"C:\A B\c.exe", "Pfad aus Befehl");
            Ist(Autostart.IstAn(null) && Autostart.IstAn(Autostart.Wert(true)) && !Autostart.IstAn(Autostart.Wert(false)) && Autostart.Wert(false).Length == 12, "Autostart-Ablage");
            Ist(Hardware.NvidiaVersion("32.0.15.9144") == "591.44", "NVIDIA-Version");
            var id = "github:A/B#^x-setup\\.exe$"; Func<string, string, string> gh = (url, dig) => { try { return GitHub.Waehle(new GitHub.Release { assets = new[] { new GitHub.Datei { name = "x-setup.exe", browser_download_url = url, digest = dig } } }, id).name; } catch (InvalidOperationException) { return null; } };
            var ok = "sha256:" + new string('a', 64); Ist(gh("https://github.com/A/B/x", ok) != null && gh("https://github.com/A/Bx/x", ok) == null && gh("https://github.com/A/B/x", null) == null, "GitHub-Installer nur mit Prüfsumme und richtiger Adresse");
            Ist(Aktualisierung.LiesVersion("v1.2.10") > Aktualisierung.LiesVersion("1.2.9") && Aktualisierung.LiesVersion("neu") == null && Aktualisierung.LiesVersion("v1.2.3-beta") == null, "Versionen vergleichen");
            var zeit = Wiederherstellung.LiesZeit("20261224232300.000000-000"); Ist(zeit.ToUniversalTime() == new DateTime(2026, 12, 24, 23, 23, 0), "Zeit der Wiederherstellungspunkte");
            var g = new Geraet { Modell = "B650 X" }; Hardware.Verlinke(g, "ASUSTeK COMPUTER INC.", Json.Lade<Hersteller[]>("hersteller.json")); Ist(g.Hersteller == "ASUS" && g.Url.EndsWith("B650%20X"), "Hersteller-Link");
            var s = Ausfuehrer.PowerShell("Write-Output 'äöü→'", null); Ist(s.Trim() == "äöü→", "Umlaute aus PowerShell: " + s);
        }

        [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int RegSetValueExW(Microsoft.Win32.SafeHandles.SafeRegistryHandle k, string name, int frei, int art, byte[] daten, int laenge);
        [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int RegQueryValueExW(Microsoft.Win32.SafeHandles.SafeRegistryHandle k, string name, IntPtr frei, out int art, byte[] daten, ref int laenge);
        // Alles unter einem Probe-Schlüssel: Unterschlüssel, Namen, Typnummern und rohe Bytes.
        static string Inhalt(string pfad)
        {
            string rest; using (var w = Registrierung.Wurzel(pfad, out rest)) using (var k = w.OpenSubKey(rest)) return k == null ? null : Inhalt(k, "");
        }
        static string Inhalt(RegistryKey k, string wo)
        {
            var z = "[" + wo + "]\n";
            foreach (var n in k.GetValueNames().OrderBy(x => x, StringComparer.Ordinal)) { int art, l = 70000; var d = new byte[l]; Ist(RegQueryValueExW(k.Handle, n, IntPtr.Zero, out art, d, ref l) == 0, "Wert lesbar " + n); z += n + "|" + art + "|" + Convert.ToBase64String(d, 0, l) + "\n"; }
            foreach (var n in k.GetSubKeyNames().OrderBy(x => x, StringComparer.Ordinal)) using (var u = k.OpenSubKey(n)) z += Inhalt(u, wo + "\\" + n);
            return z;
        }

        // Umzug vom früheren Namen. Nur in Probe-Schlüsseln, die echten Orte kommen hier nicht vor.
        static void Umzug()
        {
            const string alt = B + @"\Umzug\Alt", neu = B + @"\Umzug\Neu", marke = neu + Uebernahme.Marke;
            Ist(Uebernahme.Ort(neu, alt) == neu && !Registrierung.Gibt(neu) && !Registrierung.Gibt(marke), "nichts Altes: nichts angelegt");

            Registrierung.Schreib(alt, "Stil", "kompakt", RegistryValueKind.String); Registrierung.Schreib(alt, "", "Standardwert", RegistryValueKind.String); Registrierung.Schreib(alt, "Leer", "", RegistryValueKind.String);
            Registrierung.Schreib(alt + @"\Sicherung\S-1-5-21-1", "tweak", "{\"Zeit\":\"ä→\"}", RegistryValueKind.String); Registrierung.Schreib(alt + @"\Sicherung\S-1-5-21-2", "Lang", new string('x', 30000), RegistryValueKind.String);
            Registrierung.Schreib(alt + @"\Arten", "DWord", -1, RegistryValueKind.DWord); Registrierung.Schreib(alt + @"\Arten", "QWord", -5L, RegistryValueKind.QWord); Registrierung.Schreib(alt + @"\Arten", "Binary", new byte[] { 0, 255 }, RegistryValueKind.Binary);
            Registrierung.Schreib(alt + @"\Arten", "Multi", new[] { "a", "b" }, RegistryValueKind.MultiString); Registrierung.Schreib(alt + @"\Arten", "Expand", "%TEMP%\\x", RegistryValueKind.ExpandString); Registrierung.Schreib(alt + @"\Arten", "None", new byte[] { 1, 2 }, RegistryValueKind.None);
            using (var k = Registry.CurrentUser.OpenSubKey(alt.Substring(5) + @"\Arten", true)) Ist(RegSetValueExW(k.Handle, "BigEndian", 0, 5, new byte[] { 0, 0, 0, 7 }, 4) == 0 && RegSetValueExW(k.Handle, "OhneEnde", 0, 1, new byte[] { 65, 0 }, 2) == 0, "seltene Werte angelegt");
            using (Registry.CurrentUser.CreateSubKey(alt.Substring(5) + @"\Leerer")) { }
            var soll = Inhalt(alt); Ist(soll.Contains("BigEndian|5|") && soll.Contains(@"[\Leerer]"), "Probe vollständig");

            // Abbruch vor jeder einzelnen Änderung, wie bei einem Absturz: nichts wird aufgeräumt. Der halbe Stand gilt nie, der nächste Start vervollständigt ihn.
            Action weg = () => { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\WUT-Test\Umzug", true)) { k.DeleteSubKeyTree("Neu", false); k.DeleteSubKeyTree("Neu" + Uebernahme.Marke, false); } };
            int schritte = 0, stelle = 0; var echt = Uebernahme.vorSchritt;
            try
            {
                Uebernahme.vorSchritt = () => schritte++; Ist(Uebernahme.Ort(neu, alt) == neu && Inhalt(neu) == soll && !Registrierung.Gibt(marke), "vollständig übernommen, alle Typen gleich"); Ist(schritte >= 18, "Schritte: " + schritte);
                for (int i = 1; i <= schritte; i++)
                {
                    weg(); stelle = 0; Uebernahme.vorSchritt = () => { if (++stelle == i) throw new InvalidOperationException("Absichtlicher Abbruch."); };
                    Ist(Uebernahme.Ort(neu, alt) == alt && stelle == i && Inhalt(alt) == soll, "Abbruch " + i + ": der alte Ort gilt");
                    Ist(Registrierung.Gibt(marke) || !Registrierung.Gibt(neu), "Abbruch " + i + ": nie ein halber Schlüssel ohne Marke");
                    // Der zweite Versuch bricht an derselben Stelle ab, erst der dritte läuft durch.
                    stelle = 0; Ist(Uebernahme.Ort(neu, alt) == alt, "Abbruch " + i + ": auch beim zweiten Mal der alte Ort");
                    Uebernahme.vorSchritt = echt; Ist(Uebernahme.Ort(neu, alt) == neu && Inhalt(neu) == soll && !Registrierung.Gibt(marke) && Inhalt(alt) == soll, "Abbruch " + i + ": danach vollständig");
                }
            }
            finally { Uebernahme.vorSchritt = echt; }

            // Reste und Änderungen zwischen Abbruch und nächstem Start.
            weg(); Registrierung.Schreib(marke, "x", 1, RegistryValueKind.DWord); Registrierung.Schreib(neu, "Stil", "halb", RegistryValueKind.String); Registrierung.Schreib(neu + @"\Rest", "x", 1, RegistryValueKind.DWord);
            Registrierung.Schreib(alt, "Dazu", "später", RegistryValueKind.String); soll = Inhalt(alt); Ist(Uebernahme.Ort(neu, alt) == neu && Inhalt(neu) == soll && !Registrierung.Gibt(marke), "Reste kommen nicht mit, neue Werte vom alten Ort schon");
            // Marke da, alter Schlüssel fehlt: Das Halbe wird weder benutzt noch gelöscht.
            const string fehlt = B + @"\Umzug\Fehlt", ohne = B + @"\Umzug\Ohne"; Registrierung.Schreib(ohne, "x", 1, RegistryValueKind.DWord); Registrierung.Schreib(ohne + Uebernahme.Marke, "x", 1, RegistryValueKind.DWord); var rest = Inhalt(ohne);
            Ist(Uebernahme.Ort(ohne, fehlt) == fehlt && Inhalt(ohne) == rest && !Registrierung.Gibt(fehlt), "halb und nichts Altes: Halbes nicht benutzt");
            // Werte mit dem Namen der Marke sind gewöhnliche Werte.
            const string gleich = B + @"\Umzug\Gleich"; Registrierung.Schreib(alt, Uebernahme.Marke, "fremd", RegistryValueKind.String); soll = Inhalt(alt); Ist(Uebernahme.Ort(gleich, alt) == gleich && Inhalt(gleich) == soll && Uebernahme.Ort(gleich, fehlt) == gleich, "fremder Wert mit dem Namen der Marke stört nicht");

            // Der neue Ort zählt ab jetzt allein.
            Registrierung.Schreib(neu, "Stil", "win", RegistryValueKind.String); Registrierung.LoescheWert(neu, "Leer"); Registrierung.Schreib(alt, "Stil", "technik", RegistryValueKind.String); var stand = Inhalt(neu);
            Ist(Uebernahme.Ort(neu, alt) == neu && Inhalt(neu) == stand && !Registrierung.Gibt(marke), "neuere Daten nicht überschrieben"); bool nein;
            const string einzeln = B + @"\Umzug\Einzeln"; Registrierung.Schreib(einzeln, "x", 1, RegistryValueKind.DWord); stand = Inhalt(einzeln); Ist(Uebernahme.Ort(einzeln, fehlt) == einzeln && Inhalt(einzeln) == stand, "nur Neues vorhanden: bleibt");

            // Scheitern: Der Name der Marke ist zu lang für die Registry. Dann gilt der alte Ort, bis es klappt.
            var lang = B + @"\Umzug\" + new string('n', 252); soll = Inhalt(alt); Ist(Uebernahme.Ort(lang, alt) == alt && !Registrierung.Gibt(lang) && Inhalt(alt) == soll, "gescheitert: weiter mit dem alten Ort");

            // Sicherung aus der alten Version: Rückgängig holt nach dem Umzug den ursprünglichen Wert.
            var basis = Speicher.Basis; var t = new Tweak { id = "umzug", name = Paar("Umzug"), reg = new[] { B + @"\Umzug\Ziel|Zahl|1|0" } }; Registrierung.Schreib(B + @"\Umzug\Ziel", "Zahl", 7, RegistryValueKind.DWord);
            try { Speicher.Basis = B + @"\Umzug\AltBasis"; TweakKern.Einschalten(t); Speicher.Vermerke("Umzug", "Probe", "t:umzug"); Speicher.Basis = Uebernahme.Ort(B + @"\Umzug\NeuBasis", Speicher.Basis); Ist(Speicher.Basis.EndsWith("NeuBasis") && Speicher.Verlauf().Count == 1, "Verlauf übernommen"); TweakKern.Ausschalten(t); Ist((int)Registrierung.Lies(B + @"\Umzug\Ziel", "Zahl") == 7, "Rückgängig nach dem Umzug"); }
            finally { Speicher.Basis = basis; }

            Ist(Projekt.Eigenes("Win Utility Tools") && Projekt.Eigenes("windows utility tools 0.3.1") && !Projekt.Eigenes("Windows Terminal"), "eigenes Programm unter beiden Namen");
            foreach (var p in new[] { "\"programm\":\"Windows Utility Tools\",", "\"programm\":\"Win Utility Tools\",", "" }) Ist(Fenster.LiesAuswahl("{" + p + "\"version\":1,\"auswahl\":[\"t:a\",\"p:b\"]}").SequenceEqual(new[] { "t:a", "p:b" }), "Auswahldatei gelesen: " + p);
            nein = false; try { Fenster.LiesAuswahl("{\"programm\":\"Win Utility Tools\"}"); } catch (InvalidDataException) { nein = true; } Ist(nein, "Datei ohne Auswahl abgelehnt");

            // Die Namen hier sind erfunden, damit eine laufende echte Version nicht gestört wird.
            Ist(Sperre.Namen.SequenceEqual(new[] { @"Local\WindowsUtilityTools", @"Local\WinUtilityTools" }), "Sperre hält beide Namen");
            var g = Guid.NewGuid().ToString("N"); var namen = new[] { @"Local\WUT-Test-alt-" + g, @"Local\WUT-Test-neu-" + g }; bool frei;
            using (new System.Threading.Mutex(true, namen[0], out frei)) Ist(Sperre.Nimm(namen, 0) == null, "alte Version läuft: neue startet nicht");
            using (new System.Threading.Mutex(true, namen[1], out frei)) Ist(Sperre.Nimm(namen, 0) == null, "neue Version läuft: zweite startet nicht");
            using (var a = Sperre.Nimm(namen, 0)) { Ist(a != null, "nach dem Beenden wieder frei"); using (new System.Threading.Mutex(true, namen[0], out frei)) Ist(!frei, "alte Version sieht die laufende neue"); }
            var bereit = new System.Threading.ManualResetEvent(false); var faden = new System.Threading.Thread(() => { var x = Sperre.Nimm(namen, 0); bereit.Set(); System.Threading.Thread.Sleep(400); GC.KeepAlive(x); }); faden.Start(); bereit.WaitOne();
            using (var a = Sperre.Nimm(namen, 5000)) Ist(a != null, "nach einem Update wird auf das Ende der alten gewartet"); faden.Join();
        }

        static void Sortierung()
        {
            Func<string, string> s = x => string.Join("|", x.Split('|').OrderBy(y => y, AbisZ.Regel));
            Ist(s("Zoom|ähnlich|Birne|apfel|Öl|Orange|Ofen|zebra") == "ähnlich|apfel|Birne|Ofen|Öl|Orange|zebra|Zoom", "A bis Z mit Umlauten: " + s("Zoom|ähnlich|Birne|apfel|Öl|Orange|Ofen|zebra"));
            Ist(s("Teil 10|teil 9|Teil 2|7-Zip") == "7-Zip|Teil 2|teil 9|Teil 10", "Zahlen zählen als Zahl"); Ist(AbisZ.Regel.Compare("STEAM", "steam") == 0 && AbisZ.Regel.Compare(null, "a") < 0, "Groß und klein gleich");
            var roh = Json.Lade<Dictionary<string, string[][]>>("programme.json"); var pr = AbisZ.Programme(roh);
            Ist(pr.Keys.SequenceEqual(roh.Keys) && pr.All(g => g.Value.Length == roh[g.Key].Length), "Kategorien bleiben in ihrer Reihenfolge");
            foreach (var g in pr)
            {
                foreach (var t in g.Value.GroupBy(Eintrag.Abschnitt)) Ist(AufSteigend(t.Select(p => p[1])), "Programme sortiert: " + g.Key + " " + t.Key);
                Ist(g.Value.SkipWhile(p => Eintrag.Abschnitt(p) == null).All(p => Eintrag.Abschnitt(p) != null), "Abschnitte bleiben hinten: " + g.Key);
            }
            var tr = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var tw = AbisZ.Gruppen(tr, t => t.Name, "Windows Update");
            Ist(tw.Keys.SequenceEqual(tr.Keys) && tw.Where(g => g.Key != "Windows Update").All(g => AufSteigend(g.Value.Select(t => t.Name))), "Tweaks sortiert"); Ist(tw["Windows Update"].SequenceEqual(tr["Windows Update"]), "Windows-Update-Modi unverändert");
            Ist(AufSteigend(Autostart.Lies().Select(a => a.Name)), "Autostart sortiert");
        }
        static bool AufSteigend(IEnumerable<string> l) { var a = l.ToList(); return Enumerable.Range(1, Math.Max(0, a.Count - 1)).All(i => AbisZ.Regel.Compare(a[i - 1], a[i]) <= 0); }

        static void Deinstallieren()
        {
            Ist(Winget.EntferneBefehl(@"ARP\Machine\X64\Probe App 10") == "uninstall --id \"ARP\\Machine\\X64\\Probe App 10\" --exact --silent", "Befehl zum Entfernen");
            foreach (var g in new[] { @"ARP\Machine\X86\{0E3BB569-69D6-4C34-BFF9-C2F81DB5E5F0}", @"ARP\User\X64\Probe: Teil 1 (x64)_is1", @"ARP\Machine\X64\Notepad++", @"ARP\Machine\X64\Büro - de-de" }) Ist(Winget.ArpGueltig(g), "gültig: " + g);
            foreach (var g in new[] { "", "Probe", @"ARP\Machine\X64\", @"ARP\Machine\X64\a\b", @"ARP\Machine\X64\a"" --all ""b", "ARP\\Machine\\X64\\a\n", "ARP\\Machine\\X64\\a\0b", @"ARP\Machine\X64\-a", @"ARP\Machine\X64\%PATH%", @"ARP\Machine\X64\a|b", @"ARP\Andere\X64\a", "x" + @"ARP\Machine\X64\a", @"ARP\Machine\X64\" + new string('a', 300) })
            {
                bool nein = false; try { Winget.EntferneBefehl(g); } catch (ArgumentException) { nein = true; } Ist(nein && !Winget.ArpGueltig(g), "abgelehnt: " + g);
            }
            Ist(Installierte.Gepackt("{12345678-9ABC-DEF0-1234-56789ABCDEF0}") == "87654321CBA90FED21436587A9CBED0F" && Installierte.Gepackt("Probe") == null, "Produktnummer gepackt");

            // Liest Einträge aus dem Testzweig, nicht aus den echten Uninstall-Schlüsseln.
            Action<string, string, object> setz = (k, n, w) => Registrierung.Schreib(B + @"\Arp\" + k, n, w, w is int ? RegistryValueKind.DWord : RegistryValueKind.String);
            foreach (var k in new[] { "a", "b", "c", "d", "e", "f", "g", "h", "i", "j" }) { setz(k, "DisplayName", "Probe " + k); setz(k, "UninstallString", "x.exe"); }
            setz("a", "DisplayIcon", "\"C:\\P\\a.exe\",0"); setz("a", "DisplayVersion", "1.0"); setz("b", "SystemComponent", 1); setz("c", "ParentKeyName", "a"); setz("d", "DisplayName", " ");
            setz("e", "DisplayName", "Doppelt"); setz("e", "WindowsInstaller", 1); setz("f", "DisplayName", "DOPPELT"); setz("g", "DisplayName", "Win Utility Tools"); setz("j", "DisplayName", "Windows Utility Tools 0.3.1"); setz("h", "NoRemove", 1); setz("i", "UninstallString", "");
            var l = new List<ArpEintrag>(); foreach (var k in "abcdefghij") using (var u = Registry.CurrentUser.OpenSubKey(@"Software\WUT-Test\Arp\" + k)) l.Add(Installierte.Lies(u, @"ARP\User\X64\" + k));
            var r = Installierte.Liste(l); Ist(string.Join("|", r.Select(p => p.Name)) == "DOPPELT|Probe a|Probe h|Probe i", "Auswahl der Einträge: " + string.Join("|", r.Select(p => p.Name)));
            Ist(string.Join("|", r[0].Arp) == @"ARP\User\X64\f|ARP\User\X64\e" && !r[0].Fest, "doppelte zusammengefasst, Paket zuerst"); Ist(r[1].Version == "1.0" && r[1].Icon == @"C:\P\a.exe" && !r[1].Fest, "Version und Icon"); Ist(r[2].Fest && r[3].Fest, "nicht entfernbare erkannt");
            // Zwei Programme mit gleichem Namen: jedes wird nur über seinen eigenen Schlüssel angesprochen, nie über eine Paket-Kennung.
            var zwei = Installierte.Liste(new[] { new ArpEintrag { Arp = @"ARP\Machine\X64\{A}_is1", Name = "Probe Hub", Version = "1.0", Hersteller = "Firma A" }, new ArpEintrag { Arp = @"ARP\Machine\X64\{B}_is1", Name = "Probe Hub", Version = "1.0", Hersteller = "Firma B" } });
            Ist(zwei.Count == 2 && zwei.All(p => p.Arp.Length == 1) && zwei[0].K != zwei[1].K, "gleicher Name, anderer Hersteller bleibt getrennt");
            Ist(Winget.EntferneBefehl(zwei[0].Arp[0]).Contains(@"""ARP\Machine\X64\{A}_is1""") && !Winget.EntferneBefehl(zwei[0].Arp[0]).Contains("{B}"), "Befehl trifft nur den eigenen Eintrag");
            foreach (var g in new[] { "Firma.ProbeHub", "Git.Git", "9MV0B5HZVK9Z", "github:A/B#x" }) { bool nein = false; try { Winget.EntferneBefehl(g); } catch (ArgumentException) { nein = true; } Ist(nein, "Paket-Kennung zum Entfernen abgelehnt: " + g); }
            var da = new[] { "Probe Hub", "Firma.App", "Claude", "Fest.Paket" };
            Ist(Fenster.AppPaket(new[] { "Firma.ProbeHub", "Probe Hub", "" }, da) == null, "App-Paket nie nur nach dem Anzeigenamen"); Ist(Fenster.AppPaket(new[] { "Firma.App", "x", "" }, da) == "Firma.App" && Fenster.AppPaket(new[] { "Anthropic.Claude", "Claude", "" }, da) == "Claude" && Fenster.AppPaket(new[] { "x", "x", "", "", "Fest.Paket" }, da) == "Fest.Paket", "App-Paket über feste Zuordnung");
            Ist(Fenster.AppPaket(new[] { "Microsoft.Teams", "Microsoft Teams", "" }, new[] { "MSTeams" }) == "MSTeams" && Fenster.AppPaket(new[] { "SlackTechnologies.Slack", "Slack", "" }, new[] { "Slack" }) == null, "neue App-Pakete zugeordnet");
            var netz = Path.Combine(Path.GetTempPath(), "wut-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Path.Combine(netz, "8.0.34")); Directory.CreateDirectory(Path.Combine(netz, "10.0.1"));
            const string lz = "Microsoft.DotNet.DesktopRuntime."; try { Ist(Laufzeit.Da(lz + "8", netz) && Laufzeit.Da(lz + "10", netz) && !Laufzeit.Da(lz + "9", netz) && !Laufzeit.Da(lz + "1", netz) && !Laufzeit.Da("Git.Git", netz) && !Laufzeit.Da(lz + "8", netz + "x"), ".NET-Laufzeit am Ordner erkannt"); } finally { Directory.Delete(netz, true); }
            var echt = Installierte.Liste(Installierte.Alle()); Ist(AufSteigend(echt.Select(p => p.Name)) && echt.SelectMany(p => p.Arp).All(Installierte.Gibt), "Einträge dieses PCs lesbar"); Ist(echt.Select(p => p.K).Distinct().Count() == echt.Count, "Kennungen eindeutig");
            Ist(!Installierte.Gibt(@"ARP\User\X64\WUT-gibt-es-nicht"), "fehlender Eintrag erkannt");
            foreach (var p in echt.Where(p => p.Fest)) Console.WriteLine("nicht entfernbar: " + p.Name);
        }

        // Ohne Netz: WinGet-Zeilen, Einträge und GitHub-Antworten sind vorgegeben.
        static void Updates()
        {
            var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).ToList();
            foreach (var p in pr.Where(p => GitHub.Ist(p[0]))) Ist(GitHubUpdates.Bekannt(p[0]), "Kennzeichen fehlt: " + p[1]);
            Func<string, string, string, string, ArpEintrag> e = (k, n, v, h) => new ArpEintrag { Arp = @"ARP\Machine\X64\" + k, Name = n, Version = v, Hersteller = h };
            var hub = e("{7E0B5C2A-3F4D-4C8E-9B61-2D5A8F1C4E93}_is1", "BatteryHub", "1.1.5", "BatteryHub contributors");
            var side = e("aae8d241-3176-5e88-b5ce-91816d5c40f7", "Sidekick Monitor 1.0.11", "1.0.11", ""); var tail = e("TailRemote", "TailRemote", "2.4.0", "TailRemote");
            Func<string, string, string, ArpEintrag[], bool> bleibt = (n, v, id, da) => GitHubUpdates.Bereinige(new[] { new ProgrammUpdate { Name = n, Id = id, Alt = v, Neu = "9.0" } }, da, pr).Count == 1;
            const string fremdId = "DORON177.BatteryHub"; Func<string, string, ArpEintrag> fremd = (n, v) => e("3dbe5c54-f0bc-5ecd-8ed5-c18e28514bdd", n, v, "Battery Hub contributors");
            Ist(!bleibt("BatteryHub", "1.1.5", fremdId, new[] { hub }), "falsche Zuordnung verworfen"); Ist(!bleibt("BatteryHub", "< 2.0", fremdId, new[] { hub }) && !bleibt("Battery…", "1.1.5", fremdId, new[] { hub }), "auch mit anderer Versionsangabe oder gekürztem Namen");
            Ist(!bleibt("Sidekick Monitor 1.0.11", "1.0.11", "X.Y", new[] { side }) && !bleibt("TailRemote", "2.4.0", "X.Y", new[] { tail }), "Sidekick Monitor und TailRemote verworfen");
            Ist(bleibt("Battery Hub 2.1.1", "2.1.1", fremdId, new[] { fremd("Battery Hub 2.1.1", "2.1.1") }) && bleibt("BatteryHub", "2.1.1", fremdId, new[] { fremd("BatteryHub", "2.1.1") }), "echtes fremdes Programm bleibt");
            Ist(bleibt("Battery Hub 2.1.1", "2.1.1", fremdId, new[] { hub, fremd("Battery Hub 2.1.1", "2.1.1") }) && bleibt("BatteryHub", "2.1.1", fremdId, new[] { hub, fremd("BatteryHub", "2.1.1") }), "fremdes bleibt, wenn beide installiert sind");
            Ist(!bleibt("BatteryHub", "1.1.5", fremdId, new[] { hub, fremd("BatteryHub", "2.1.1") }) && !bleibt("BatteryHub", "1.1.5", fremdId, new[] { hub, fremd("BatteryHub", "1.1.5") }) && !bleibt("BatteryHub", "Unknown", fremdId, new[] { hub, fremd("BatteryHub", "2.1.1") }), "im Zweifel kein Update");
            Ist(!bleibt("BatteryHub", "1.1.5", fremdId, new[] { e("x", "BatteryHub", "1.1.5", "") }), "ohne Hersteller kein Update"); Ist(bleibt("Probe", "1.0", "Firma.Probe", new[] { hub, tail, side }), "andere Programme bleiben");

            foreach (var t in new[] { "1.1.5|v1.1.5|0", "1.1.5|1.1.5.0|0", "1.2|1.2.0|0", "1.10|1.9.9|1", "V2|1.9|1", "1.1.4|v1.1.5|-1", "1.1.5|1.1.5.1|-1" }) { var x = t.Split('|'); var c = GitHubUpdates.Vergleiche(x[0], x[1]); Ist(c != null && Math.Sign(c.Value) == int.Parse(x[2]), "Versionsvergleich " + t); }
            foreach (var t in new[] { null, "", "Unknown", "< 1.0", "v1.2-beta", "1..2", "99999999999" }) Ist(GitHubUpdates.Vergleiche(t, "1.0") == null, "Version nicht lesbar: " + t);

            var gefragt = new System.Collections.Concurrent.ConcurrentBag<string>(); var offen = new List<Ungeprueft>();
            Func<string, string, GitHub.Release> rel = (id, tag) => new GitHub.Release { tag_name = tag, assets = new[] { "BatteryHub-Setup-x.exe", "TailRemote-windows-x64-setup.exe", "Sidekick.Monitor.Setup.x.exe" }.Select(n => new GitHub.Datei { name = n, browser_download_url = "https://github.com/" + GitHub.Projekt(id) + "/x", digest = "sha256:" + new string('a', 64) }).ToArray() };
            Func<ArpEintrag[], Func<string, GitHub.Release>, string> suche = (da, f) => { offen.Clear(); return string.Join("|", GitHubUpdates.Suche(da, pr, id => { gefragt.Add(id); return f(id); }, 5000, offen).Select(u => u.Name + " " + u.Alt + ">" + u.Neu)); };
            Ist(suche(new[] { hub }, id => rel(id, "v1.1.5")) == "" && offen.Count == 0 && gefragt.Count == 1 && gefragt.First().Contains("krisgfx9"), "aktuell: kein Update, nur Installiertes gefragt");
            Ist(suche(new[] { hub }, id => rel(id, "v1.2.0")) == "BatteryHub 1.1.5>1.2.0" && suche(new[] { hub }, id => rel(id, "v1.1.4")) == "", "nur neuere Version angezeigt"); gefragt = new System.Collections.Concurrent.ConcurrentBag<string>();
            Ist(suche(new[] { fremd("BatteryHub", "1.0"), e("x", "BatteryHub", "1.0", "") }, id => rel(id, "v9")) == "" && gefragt.IsEmpty, "fremdes Programm nicht auf GitHub gefragt");
            Ist(suche(new[] { hub, tail, side }, id => { if (id.Contains("krisgfx9")) throw new System.Net.WebException("Limit"); return rel(id, "v9.0"); }) == "TailRemote 2.4.0>9.0|Sidekick Monitor 1.0.11>9.0" && offen.Count == 1 && offen[0].Name == "BatteryHub" && offen[0].Grund.Message == "Limit", "Fehler bei GitHub lässt den Rest stehen");
            Ist(suche(new[] { hub }, id => rel(id, "neu")) == "" && offen.Count == 1 && suche(new[] { hub }, id => new GitHub.Release { tag_name = "v9", assets = new GitHub.Datei[0] }) == "" && offen.Count == 1, "unlesbare Version oder kein Installer: kein Update");
            offen.Clear(); var uhr = System.Diagnostics.Stopwatch.StartNew(); Ist(GitHubUpdates.Suche(new[] { hub }, pr, id => { System.Threading.Thread.Sleep(3000); return rel(id, "v9"); }, 200, offen).Count == 0 && offen.Count == 1 && offen[0].Grund.Message == T("GitHub did not answer in time.", "GitHub hat nicht rechtzeitig geantwortet.") && uhr.ElapsedMilliseconds < 2000, "Zeitlimit hält");
            using (var beide = new System.Threading.Barrier(3)) Ist(suche(new[] { hub, tail, side }, id => { if (!beide.SignalAndWait(4000)) throw new TimeoutException(); return rel(id, "v1.0"); }) == "" && offen.Count == 0, "gleichzeitig gefragt");
        }

        static GitHub.Release Rel(string tag, string datum = "2026-12-24T12:00:00Z", string digest = null, string datei = "WinUtilityTools.exe", bool entwurf = false, bool vorab = false)
        {
            return new GitHub.Release { tag_name = tag, published_at = datum, draft = entwurf, prerelease = vorab, body = "Beispieltext " + tag, assets = new[] { new GitHub.Datei { name = "SHA256.txt" }, new GitHub.Datei { name = datei, browser_download_url = "https://github.com/nilszh/win-utility-tools/releases/download/" + tag + "/" + datei, digest = digest ?? "sha256:" + new string('a', 64) } } };
        }
        // Erfundene Releases, ungeordnet und mit allem, was nicht angeboten werden darf.
        static List<GitHub.Release> Erfunden()
        {
            return new List<GitHub.Release> { Rel("v0.3.0", datei: "WindowsUtilityTools.exe"), Rel("v0.10.0"), Rel("v0.9.0", digest: ""), Rel("v0.8.0", entwurf: true), Rel("v0.7.0", vorab: true), Rel("v0.6.0", datei: "Anderes.exe"), Rel("v0.5.0-beta"), new GitHub.Release { tag_name = "v0.4.5" },
                Rel("v0.4.0", "2026-12-23T12:00:00Z"), Rel("v0.4.1", datei: "WindowsUtilityTools.exe"), Rel("v0.2.0"), Rel("v0.1.0", datei: "WindowsUtilityTools.exe"), Rel("v0.11.0"), Rel("v0.12.0") };
        }
        static void Versionen()
        {
            var l = Aktualisierung.Aeltere(Erfunden(), new Version(0, 11, 0)); var s = string.Join("|", l.Select(r => r.tag_name));
            Ist(s == "v0.10.0|v0.4.0", "ältere Versionen gefiltert und sortiert: " + s);
            Ist(Aktualisierung.Aeltere(Erfunden(), new Version(0, 4, 0)).Count == 0, "nichts Älteres als die erste unter dem neuen Namen"); Ist(Aktualisierung.GibtFruehere(Erfunden()) && !Aktualisierung.GibtFruehere(new[] { Rel("v0.4.0"), Rel("neu"), Rel("v0.3.0", entwurf: true) }), "Versionen unter dem alten Namen erkannt");
            Ist(Aktualisierung.Datum(l[1]) == "23-12-2026" && Aktualisierung.Datum(new GitHub.Release()) == "", "Datum der Version");
            var fremd = Rel("v0.5.0"); fremd.assets[1].browser_download_url = "https://github.com/fremd/x/WinUtilityTools.exe"; Ist(Aktualisierung.Aeltere(new[] { fremd }, new Version(1, 0, 0)).Count == 0, "Download aus fremdem Projekt verworfen");
            var j = Json.Lies<List<GitHub.Release>>("[{\"tag_name\":\"v0.3.0\",\"draft\":false,\"prerelease\":true,\"published_at\":\"2026-12-24T12:00:00Z\",\"id\":5,\"assets\":[{\"name\":\"a\",\"size\":1}]}]");
            Ist(j.Count == 1 && j[0].prerelease && !j[0].draft && Aktualisierung.Datum(j[0]) == "24-12-2026", "Antwort von GitHub gelesen");
        }

        // Eine Antwort der API mit passenden Dateien für jedes Programm der Liste.
        static string Antwort(string tag, string projekt = "nilszh/win-utility-tools")
        {
            return Json.Schreib(new { tag_name = tag, body = "Beispieltext", published_at = "2026-12-24T12:00:00Z", assets = new[] { "WinUtilityTools.exe", "x-setup.exe", "BatteryHub-Setup-x.exe" }.Select(n => new { name = n, browser_download_url = "https://github.com/" + projekt + "/releases/download/" + tag + "/" + n, digest = "sha256:" + new string('a', 64) }).ToArray() });
        }
        static string Fehltext(Action a) { try { a(); return ""; } catch (Meldung x) { return x.Message; } }

        // Limit, andere Fehler und Merken. Alles gegen den lokalen Ersatz.
        static void Abfragen()
        {
            const string id = "github:A/B#^x-setup\\.exe$"; var ort = GitHub.Merkort; var api = GitHub.Api; string rest; using (var w = Registrierung.Wurzel(ort, out rest)) w.DeleteSubKeyTree(rest, false);
            Action<string, string> lege = (n, w) => Registrierung.Schreib(ort, n, w, RegistryValueKind.String); Func<string, string> lies = n => Registrierung.Lies(ort, n) as string; Action frei = () => { Registrierung.LoescheWert(ort, "Limit"); Ersatz.Gefragt.Clear(); };
            Func<string> frage = () => Fehltext(() => GitHub.Neueste(id, 5000)); var zuViele = T("Too many requests to GitHub", "zu viele Abfragen an GitHub");
            Action<long, string, string> limit = (sek, text, was) =>
            {
                long bis; Ist(long.TryParse(lies("Limit"), out bis) && Math.Abs(bis - GitHub.Jetzt - sek) <= 3, was + ": Zeitpunkt " + (bis - GitHub.Jetzt)); Ist(text.Contains(zuViele) && text.Contains(Zeit.Voll(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(bis).ToLocalTime())), was + ": " + text);
                Ist(frage() == text && Ersatz.Gefragt.Count == 1, was + ": nicht weiter gefragt"); frei();
            };
            try
            {
                // Limit erkennen und Zeitpunkt nennen.
                frei(); Ersatz.Antworte = p => Ersatz.Json(403, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt + 1200)); limit(1200, frage(), "403 mit Reset");
                Ersatz.Antworte = p => Ersatz.Json(429, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt + 1200)); limit(1200, frage(), "429 mit Reset");
                Ersatz.Antworte = p => Ersatz.Json(403, "{}", "Retry-After: 90", "X-RateLimit-Remaining: 12"); limit(90, frage(), "Retry-After in Sekunden");
                Ersatz.Antworte = p => Ersatz.Json(429, "{}", "Retry-After: " + DateTime.UtcNow.AddSeconds(300).ToString("r")); limit(300, frage(), "Retry-After als Datum");
                Ersatz.Antworte = p => Ersatz.Json(403, "{}", "Retry-After: 90", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt + 600)); limit(600, frage(), "beides: der spätere Zeitpunkt");
                Ersatz.Antworte = p => Ersatz.Json(429, "{}"); limit(60, frage(), "429 ohne Zeit"); Ersatz.Antworte = p => Ersatz.Json(403, "{\"message\":\"You have exceeded a secondary rate limit.\"}"); limit(60, frage(), "zweites Limit ohne Zeit");
                Ersatz.Antworte = p => Ersatz.Json(403, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt - 5)); limit(60, frage(), "Reset schon vorbei"); Ersatz.Antworte = p => Ersatz.Json(403, "{}", "Retry-After: 9000000000000000000"); limit(GitHub.LaengsteSperre, frage(), "unsinnig lang");
                // Die Uhr des PCs geht drei Stunden vor: Es zählt der Abstand zur Uhr von GitHub.
                Ersatz.Uhr = -10800; Ersatz.Antworte = p => Ersatz.Json(403, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt - 10800 + 900)); limit(900, frage(), "PC-Uhr falsch"); Ersatz.Uhr = 0;

                // Andere Fehler bleiben unterscheidbar und sperren nichts.
                Action<string, string> anders = (was, soll) => { frei(); var t = frage(); Ist(t.Contains(soll) && !t.Contains(zuViele) && lies("Limit") == null, was + ": " + t); };
                Ersatz.Antworte = p => Ersatz.Json(403, "{\"message\":\"Forbidden\"}", "X-RateLimit-Remaining: 40", "X-RateLimit-Reset: " + (GitHub.Jetzt + 900)); anders("anderes 403", T("rejected the request (error 403)", "abgelehnt (Fehler 403)"));
                Ersatz.Antworte = p => Ersatz.Json(404, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt + 900)); anders("404", T("no public version", "keine öffentliche Version")); Ersatz.Antworte = p => Ersatz.Json(503, "{}", "Retry-After: 90"); anders("503", "503");
                Ersatz.Antworte = p => Ersatz.Json(200, "<html>"); anders("keine JSON-Antwort", T("not readable", "nicht lesbar")); Ersatz.Antworte = p => Ersatz.Json(200, ""); anders("leere Antwort", T("not readable", "nicht lesbar"));
                Ersatz.Antworte = p => { System.Threading.Thread.Sleep(1500); return Ersatz.Json(200, "{}"); }; var spaet = Fehltext(() => GitHub.Neueste(id, 300)); Ist(spaet == T("GitHub did not answer in time.", "GitHub hat nicht rechtzeitig geantwortet."), "Zeitüberschreitung: " + spaet); System.Threading.Thread.Sleep(1500);
                GitHub.Api = "http://127.0.0.1:1/"; anders("kein Netz", T("can't be reached", "nicht erreichbar")); GitHub.Api = api;

                // Merken: eine Stunde, je Projekt, nur Version und Zeitpunkt.
                frei(); var tag = "v1.0"; Ersatz.Antworte = p => Ersatz.Json(200, Antwort(tag, "A/B")); Func<string> auto = () => GitHub.NeuesteOderGemerkt(id, 5000).tag_name; Func<int> anzahl = () => Ersatz.Gefragt.Count;
                Ist(auto() == "v1.0" && anzahl() == 1 && Regex.IsMatch(lies("A/B"), @"^\d+\|v1\.0$"), "erste Suche fragt und merkt nur Version und Zeitpunkt: " + lies("A/B")); tag = "v2.0"; Ist(auto() == "v1.0" && anzahl() == 1, "zweite Suche nimmt das Gemerkte");
                Ist(Fehltext(() => GitHub.Waehle(GitHub.NeuesteOderGemerkt(id), id)) != "", "Gemerktes lässt sich nicht installieren"); lege("A/B", (GitHub.Jetzt - GitHub.MerkDauer + 30) + "|v1.0"); Ist(auto() == "v1.0" && anzahl() == 1, "kurz vor Ablauf");
                lege("A/B", (GitHub.Jetzt - GitHub.MerkDauer) + "|v1.0"); Ist(auto() == "v2.0" && anzahl() == 2, "abgelaufen: neu gefragt"); tag = "v3.0"; Ist(GitHub.Neueste(id).tag_name == "v3.0" && anzahl() == 3 && auto() == "v3.0" && anzahl() == 3, "frische Suche fragt trotz Gemerktem und erneuert es");
                var gutes = lies("A/B"); foreach (var code in new[] { 500, 404, 403, 429 }) { frei(); Ersatz.Antworte = p => Ersatz.Json(code, "{}"); Ist(frage() != "" && lies("A/B") == gutes, "Fehler " + code + " lässt das Gemerkte stehen"); }
                Ist(auto() == "v3.0", "Gemerktes gilt auch während des Limits"); frei(); Ersatz.Antworte = p => Ersatz.Json(200, "{\"tag_name\":\"v4.0\",\"assets\":[]}"); GitHub.Neueste(id); Ist(lies("A/B") == gutes, "ohne Installer nicht gemerkt");

                // Beschädigter Speicher: wird übergangen und neu geschrieben.
                Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v5.0", "A/B")); foreach (var x in new[] { "", "|", "abc", "123", (GitHub.Jetzt + 500) + "|v9.0", GitHub.Jetzt + "|v9.0\n", GitHub.Jetzt + "|../../x", "99999999999999999999|v9.0", "-5|v9.0" }) { frei(); lege("A/B", x); Ist(auto() == "v5.0" && anzahl() == 1 && lies("A/B").EndsWith("|v5.0"), "beschädigt: " + x); }
                Registrierung.Schreib(ort, "A/B", 7, RegistryValueKind.DWord); frei(); Ist(auto() == "v5.0" && anzahl() == 1, "falscher Typ");
                foreach (var x in new[] { "", "abc", "99999999999999999999999", "-1", (GitHub.Jetzt - 1).ToString(), (GitHub.Jetzt + 900000).ToString() }) { frei(); lege("Limit", x); Ist(frage() == "" && anzahl() == 1, "Sperre vorbei oder unsinnig: " + x); }

                // Selbst-Update: von selbst höchstens einmal, per Klick immer. Vor dem Installieren kommt die Version frisch.
                frei(); Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v8.0.0")); Ist(Aktualisierung.Suche(false).tag_name == "v8.0.0" && Aktualisierung.Suche(false).assets == null && anzahl() == 1 && Aktualisierung.Suche(true).assets != null && anzahl() == 2, "Selbst-Update merkt, Klick fragt neu");
                Ersatz.Antworte = p => Ersatz.Json(500, "{}"); Ist(Fehltext(() => Aktualisierung.Suche(true)) != "" && Aktualisierung.Gemerkt().tag_name == "v8.0.0", "bekanntes Update übersteht einen Fehler"); lege("nilszh/win-utility-tools", GitHub.Jetzt + "|v0.0.0"); Ist(Aktualisierung.Gemerkt() == null && Aktualisierung.Suche(false) == null, "gleiche Version ist kein Update");
                frei(); Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v8.0.0")); var r = Aktualisierung.Hole("v8.0.0"); Ist(r.assets.Length == 3 && Ersatz.Gefragt.Single() == "/repos/nilszh/win-utility-tools/releases/tags/v8.0.0", "genau diese Version frisch geholt"); Ist(Fehltext(() => Aktualisierung.Hole("v7.0.0")) != "" && Fehltext(() => Aktualisierung.Hole("../x")) != "", "andere Version abgelehnt");
                Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v8.0.0", "fremd/x")); Ist(Fehltext(() => Aktualisierung.Hole("v8.0.0")).Contains(T("expected GitHub project", "erwarteten GitHub-Projekt")), "fremde Adresse abgelehnt");

                // Programm-Updates: Ein bekanntes Update bleibt trotz Limit in der Liste, der Grund steht dabei.
                var hub = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).First(p => p[1] == "BatteryHub"); var da = new[] { new ArpEintrag { Arp = @"ARP\Machine\X64\{7E0B5C2A-3F4D-4C8E-9B61-2D5A8F1C4E93}_is1", Name = "BatteryHub", Version = "1.1.5", Hersteller = "BatteryHub contributors" } };
                var offen = new List<Ungeprueft>(); Func<bool, string> liste = frisch => { offen.Clear(); return string.Join("|", GitHubUpdates.Suche(da, new[] { hub }, x => frisch ? GitHub.Neueste(x) : GitHub.NeuesteOderGemerkt(x), 9000, offen).Select(u => u.Neu)); };
                frei(); Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v2.0", GitHub.Projekt(hub[0]))); Ist(liste(false) == "2.0" && liste(false) == "2.0" && anzahl() == 1 && offen.Count == 0 && liste(true) == "2.0" && anzahl() == 2, "Programm-Updates merken, Klick fragt neu");
                Ersatz.Antworte = p => Ersatz.Json(403, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + (GitHub.Jetzt + 1200)); Ist(liste(true) == "2.0" && offen.Count == 1 && offen[0].Grund.Message.Contains(zuViele), "bekanntes Update bleibt beim Limit stehen");
                Ist(Fehltext(() => GitHub.Installiere(hub[0], z => { })).Contains(zuViele) && Fehltext(() => Aktualisierung.Alle()).Contains(zuViele) && Fehltext(() => Aktualisierung.Hole("v8.0.0")).Contains(zuViele), "Limit bei Installation, älteren Versionen und Wechsel");
            }
            finally { Ersatz.Antworte = Ersatz.Standard; Ersatz.Uhr = 0; GitHub.Api = api; frei(); }
        }

        // Kleiner Webserver auf diesem PC, der sich wie die GitHub-API verhält.
        static class Ersatz
        {
            public static readonly Func<string, string> Standard = p => Json(200, Antwort("v0.0.0"));
            public static volatile Func<string, string> Antworte = Standard; public static int Uhr;
            public static readonly Liste Gefragt = new Liste();
            public class Liste : IEnumerable<string>
            {
                readonly List<string> l = new List<string>(); public int Count { get { lock (l) return l.Count; } } public void Add(string s) { lock (l) l.Add(s); } public void Clear() { lock (l) l.Clear(); }
                public IEnumerator<string> GetEnumerator() { lock (l) return l.ToList().GetEnumerator(); } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { return GetEnumerator(); }
            }
            public static string Json(int code, string text, params string[] kopf)
            {
                return "HTTP/1.1 " + code + " Probe\r\nDate: " + DateTime.UtcNow.AddSeconds(Uhr).ToString("r") + "\r\nContent-Length: " + System.Text.Encoding.UTF8.GetByteCount(text) + "\r\nConnection: close\r\n" + string.Concat(kopf.Select(k => k + "\r\n")) + "\r\n" + text;
            }
            public static string Starte()
            {
                var s = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0); s.Start();
                new System.Threading.Thread(() => { while (true) { var c = s.AcceptTcpClient(); System.Threading.Tasks.Task.Run(() => Bediene(c)); } }) { IsBackground = true }.Start();
                return "http://127.0.0.1:" + ((System.Net.IPEndPoint)s.LocalEndpoint).Port + "/";
            }
            static void Bediene(System.Net.Sockets.TcpClient c)
            {
                try
                {
                    using (c) using (var n = c.GetStream()) using (var l = new StreamReader(n))
                    {
                        var erste = l.ReadLine(); if (erste == null) return; while (!string.IsNullOrEmpty(l.ReadLine())) { }
                        var pfad = erste.Split(' ')[1]; Gefragt.Add(pfad); var b = System.Text.Encoding.UTF8.GetBytes(Antworte(pfad)); n.Write(b, 0, b.Length);
                    }
                }
                catch (IOException) { } // Der Aufrufer hat aufgegeben.
            }
        }

        static void Ordner()
        {
            var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-" + Guid.NewGuid().ToString("N")); var ziel = o + "-ziel";
            Directory.CreateDirectory(o + @"\alt"); Directory.CreateDirectory(ziel);
            try
            {
                File.WriteAllText(o + @"\alt\a.txt", "12345"); File.WriteAllText(o + @"\neu.txt", "123"); File.WriteAllText(ziel + @"\wichtig.txt", "x");
                var frueher = DateTime.Now.AddDays(-5); File.SetCreationTime(o + @"\alt\a.txt", frueher); File.SetLastWriteTime(o + @"\alt\a.txt", frueher); File.SetCreationTime(ziel + @"\wichtig.txt", frueher); File.SetLastWriteTime(ziel + @"\wichtig.txt", frueher);
                Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c mklink /J \"" + o + "\\link\" \"" + ziel + "\"", null).Code == 0, "Verknüpfung angelegt");
                Directory.SetCreationTime(o + @"\alt", frueher); var bis = DateTime.Now.AddDays(-1);
                Ist(Aufraeumen.Gehe(o, "*", bis, false) == 5, "Messen"); Aufraeumen.Gehe(o, "*", bis, true);
                var exe = o + @"\WindowsUtilityTools (1) – Kopie & ä.exe"; // beim Nutzer darf die Datei beliebig heißen
                File.WriteAllText(exe, "alt"); File.WriteAllText(exe + ".neu", "neu");
                var summe = "sha256:" + BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes("neu"))).Replace("-", "").ToLowerInvariant();
                bool falsch = false; try { GitHub.Pruefe(new GitHub.Datei { digest = "sha256:" + new string('0', 64) }, exe + ".neu", FileShare.Read).Dispose(); } catch (InvalidOperationException) { falsch = true; } Ist(falsch, "falsche Prüfsumme abgelehnt");
                using (GitHub.Pruefe(new GitHub.Datei { digest = summe }, exe + ".neu", FileShare.Read | FileShare.Delete)) { bool zu = false; try { File.WriteAllText(exe + ".neu", "böse"); } catch (IOException) { zu = true; } Ist(zu, "geprüfte Datei gesperrt"); Aktualisierung.Tausche(exe, exe + ".neu"); }
                Ist(File.ReadAllText(exe) == "neu" && File.ReadAllText(exe + ".alt") == "alt", "Update getauscht");
                bool fehlt = false; try { Aktualisierung.Tausche(exe, exe + ".gibtsnicht"); } catch (IOException) { fehlt = true; } Ist(fehlt && File.ReadAllText(exe) == "neu", "misslungener Tausch stellt zurück");
                Ist(!Directory.Exists(o + @"\alt") && File.Exists(o + @"\neu.txt"), "nur Altes gelöscht"); Ist(File.Exists(ziel + @"\wichtig.txt"), "Verknüpfungen nicht betreten");
            }
            finally { if (Directory.Exists(o + @"\link")) Directory.Delete(o + @"\link"); Directory.Delete(o, true); Directory.Delete(ziel, true); }
        }

        // Zeichnet das Fenster unsichtbar in PNG-Dateien. Liest dabei echte Daten, ändert nichts.
        static void Bilder(string ordner, string lauf)
        {
            var de = lauf.EndsWith("-de"); var ablauf = lauf.StartsWith("ablauf"); var stil = ablauf ? "technik" : lauf.Split('-')[0]; if (!Fenster.Stile.ContainsKey(stil)) throw new ArgumentException("Unbekannter Lauf: " + lauf);
            Directory.CreateDirectory(ordner); new Application();
            // Das Fenster liest hier aus leeren Probe-Schlüsseln, nie aus den echten. Beim Öffnen darf keine Übernahme laufen.
            var echte = new[] { Fenster.Einstellungen, Speicher.Basis, Fenster.Einstellungen + Uebernahme.Marke, Speicher.Basis + Uebernahme.Marke }; var vorher = echte.Select(Registrierung.Gibt).ToList();
            Fenster.Einstellungen = @"HKCU\Software\" + wurzel + @"\Einstellungen"; Speicher.Basis = @"HKCU\Software\" + wurzel + @"\Speicher";
            // Einstellungen wie aus einer älteren Version: ohne Sprache. Nur der deutsche Lauf hat eine gespeicherte Wahl.
            Registrierung.Schreib(Fenster.Einstellungen, "Stil", stil, RegistryValueKind.String); Registrierung.Schreib(Fenster.Einstellungen, "UpdateSuche", "aus", RegistryValueKind.String); /* sonst ist das Limit von GitHub schnell erreicht */ if (de) Registrierung.Schreib(Fenster.Einstellungen, "Sprache", "de", RegistryValueKind.String); Sprache.Deutsch = !de; System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var f = new Fenster { merkeGruppen = false, Left = -6000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; Fenster.Bewegung = () => false; /* sonst zeigt ein Bild einen halb eingeblendeten Dialog */ f.machePunkt = n => { throw new InvalidOperationException("Tests legen keinen Punkt an."); }; f.oeffne = z => Ist(false, "Test wollte öffnen: " + z); f.Show();
            var ende = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende);
            Ist(f.Bereit, "Daten geladen"); Ist(Sprache.Deutsch == de, "Sprache aus den Einstellungen, sonst Englisch"); Ist(f.Title == "WUT – Win Utility Tools" && Steht(f, "WUT"), "Kürzel in Titel und Menü");
            if (ablauf) { Ablauf(f, ordner); f.Close(); Ist(echte.Select(Registrierung.Gibt).SequenceEqual(vorher), "Ablauf hat an den echten Schlüsseln nichts angelegt"); return; }
            foreach (var s in Fenster.Stile.Keys.Where(x => x == stil)) foreach (var h in s == "technik" ? new[] { "dark" } : new[] { "light", "dark" })
            {
                foreach (var a in Fenster.Akzente.Keys) { f.Stelle(s, a, h, false); Kontrast(f, s + ", " + h + ", " + a); }
                f.Stelle(s, "Türkis", h, false);
                foreach (var n in f.SeitenNamen) { if (h == "dark" && s != "technik" && !new[] { "Tweaks", "Programme", "Deinstallieren" }.Contains(n)) continue; f.Oeffne(n); Pumpe(120); Knips(f, System.IO.Path.Combine(ordner, s + "-" + h + "-" + n + ".png")); }
            }
            // Jede Seite im kleinsten Fenster.
            f.Width = f.MinWidth; f.Height = f.MinHeight; foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(120); Knips(f, System.IO.Path.Combine(ordner, "klein-" + n + ".png")); } f.Width = 1240; f.Height = 800;
            f.Oeffne("Einstellungen"); Pumpe(100); Ist(Steht(f, T("not affiliated with Microsoft", "gehört nicht zu Microsoft")), "Hinweis zu Microsoft"); f.Height = 1300; Pumpe(200); Knips(f, System.IO.Path.Combine(ordner, "einstellungen-" + stil + ".png")); f.Height = 800; Pumpe(100);
            Bewegt(); Umschalten(f, de);
            Reihenfolge(f, System.IO.Path.Combine(ordner, "reihenfolge-" + stil));
            foreach (var h in stil == "technik" ? new[] { "dark" } : new[] { "light", "dark" }) { f.Stelle(stil, "Türkis", h, false); UntenLinks(f, System.IO.Path.Combine(ordner, "unten-" + stil + "-" + h)); }
            f.Close();
            Ist(echte.Select(Registrierung.Gibt).SequenceEqual(vorher), "Fenster hat an den echten Schlüsseln nichts angelegt");
        }

        // Text braucht auf jeder Fläche, auf der er stehen kann, mindestens 4,5:1. Kästchen, Schalter und Fokusrahmen brauchen 3:1.
        static void Kontrast(Fenster f, string wo)
        {
            Func<string, Color> c = k => ((SolidColorBrush)f.Resources[k]).Color; Func<byte, double> l = b => { var x = b / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); };
            Func<string, double> hell = k => .2126 * l(c(k).R) + .7152 * l(c(k).G) + .0722 * l(c(k).B);
            Action<string, double, string> pruefe = (vorn, soll, hinten) => { foreach (var h in hinten.Split(' ')) { var a = hell(vorn); var b = hell(h); var w = (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05); Ist(w >= soll, "Kontrast " + wo + ": " + vorn + " auf " + h + " " + w.ToString("0.00")); } };
            pruefe("Text", 4.5, "Bg Fl Fl2 Hoch Kn KnHover KnDruck Hover Zart NavHier NavHover"); pruefe("Leise", 4.5, "Bg Fl Hoch Kn KnHover KnDruck Hover Zart");
            pruefe("Ak", 4.5, "Bg Fl Hoch Hover Zart NavHier"); pruefe("AufAk", 4.5, "Ak AkHover"); pruefe("Gelb", 4.5, "GelbZ"); pruefe("Rot", 4.5, "RotZ"); pruefe("Ak", 3, "Kn KnHover KnDruck");
        }
        // Eingeblendet wird nur, wenn Windows Animationen zulässt, und danach ist alles voll sichtbar.
        static void Bewegt()
        {
            var alt = Fenster.Bewegung; var e = new System.Windows.Controls.Border(); var b = new System.Windows.Controls.ProgressBar();
            Fenster.Bewegung = () => false; Fenster.Blende(e); Fenster.Endlos(b, true); Ist(!e.HasAnimatedProperties && !b.HasAnimatedProperties && b.IsIndeterminate, "ohne Animationen in Windows bewegt sich nichts"); Fenster.Endlos(b, false); Ist(b.Opacity == 1 && !b.IsIndeterminate, "Balken danach voll sichtbar");
            Fenster.Bewegung = () => true; Fenster.Blende(e); Fenster.Endlos(b, true); Ist(e.HasAnimatedProperties && b.HasAnimatedProperties, "mit Animationen wird eingeblendet"); Pumpe(400); Ist(e.Opacity == 1, "Einblenden endet voll sichtbar"); Fenster.Endlos(b, false); Ist(b.Opacity == 1, "Balken hält an"); Fenster.Bewegung = alt;
        }

        static IEnumerable<T> Alle<T>(DependencyObject o) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var k = VisualTreeHelper.GetChild(o, i); if (k is T) yield return (T)k; foreach (var x in Alle<T>(k)) yield return x; }
        }
        static void Klick(Fenster f, string name)
        {
            var b = Alle<System.Windows.Controls.Primitives.ButtonBase>(f).FirstOrDefault(x => (System.Windows.Automation.AutomationProperties.GetName(x) == name || x.Content as string == name) && x.IsVisible && x.IsEnabled);
            Ist(b != null, "Knopf " + name); if (b == null) return;
            var c = b as System.Windows.Controls.Primitives.ToggleButton; if (c != null && !(c is System.Windows.Controls.RadioButton)) c.IsChecked = c.IsChecked != true;
            b.Focus(); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(80); // Der Zeitgeber dahinter ist nachrangig: Gezeichnet wird immer vorher.
        }
        static System.Windows.Controls.CheckBox Haken(Fenster f, string name) { return Alle<System.Windows.Controls.CheckBox>(f).FirstOrDefault(x => System.Windows.Automation.AutomationProperties.GetName(x) == name); }
        static bool Steht(Fenster f, string text) { return Alle<System.Windows.Controls.TextBlock>(f).Any(x => x.IsVisible && x.Text.Contains(text)); }

        static bool Da(Fenster f, string knopf) { return Alle<System.Windows.Controls.Primitives.ButtonBase>(f).Any(x => (System.Windows.Automation.AutomationProperties.GetName(x) == knopf || x.Content as string == knopf) && x.IsVisible && x.IsEnabled); }
        static string Fokus(Fenster f) { var e = System.Windows.Input.FocusManager.GetFocusedElement(f) as DependencyObject; if (e == null) return ""; var n = System.Windows.Automation.AutomationProperties.GetName(e); var c = e as System.Windows.Controls.ContentControl; return n != "" ? n : c == null ? "" : c.Content as string ?? ""; }
        static string Punkthaken { get { return T("Create a restore point", "Wiederherstellungspunkt erstellen"); } }

        static Rect Ort(Fenster f, FrameworkElement e) { return e.TransformToAncestor((Visual)f.Content).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight)); }
        // Das Popup liegt rechts unten ganz im Fenster, und die Seite lässt sich darunter hervorrollen.
        static void Schwebt(Fenster f)
        {
            var c = (FrameworkElement)f.Content; DependencyObject o = Alle<System.Windows.Controls.Button>(f).First(x => x.IsVisible && x.Content as string == T("Apply", "Anwenden")); while (!(o is System.Windows.Controls.Border) || ((FrameworkElement)o).ActualWidth < 250) o = VisualTreeHelper.GetParent(o);
            var p = Ort(f, (FrameworkElement)o); Ist(p.Left > 232 && p.Top > 0 && p.Right < c.ActualWidth - 12 && p.Right > c.ActualWidth - 40 && p.Bottom < c.ActualHeight && p.Bottom > c.ActualHeight - 40, "Popup unten rechts: " + p);
            var seite = Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First(); var stand = seite.VerticalOffset; seite.ScrollToEnd(); Pumpe(100);
            var letzte = Alle<System.Windows.Controls.CheckBox>(seite).Where(x => x.IsVisible).Max(x => Ort(f, x).Bottom); Ist(letzte <= p.Top, "letzte Zeile frei: " + letzte + " über " + p.Top); seite.ScrollToVerticalOffset(stand); Pumpe(100);
        }

        // Die drei Verweise unter der Version: Ziel, Name, Hinweis, Tastatur und Platz.
        static void Verweise(Fenster f, string bild)
        {
            var namen = new[] { T("Open GitHub project", "GitHub-Projekt öffnen"), T("Open website", "Webseite öffnen"), T("Donate on Ko-fi", "Auf Ko-Fi spenden") };
            var l = Alle<System.Windows.Controls.Button>(f).Where(x => namen.Contains(System.Windows.Automation.AutomationProperties.GetName(x))).ToList();
            Ist(l.Count == 3 && l.All(x => x.IsVisible && x.IsEnabled && x.ToolTip as string == System.Windows.Automation.AutomationProperties.GetName(x)), "drei Verweise mit Name und Hinweis"); if (l.Count != 3) return;
            Ist(l.All(x => x.Focusable && x.IsTabStop && x.FocusVisualStyle != null), "Verweise mit Tab erreichbar, Fokus sichtbar");
            var ziele = new List<string>(); var alt = f.oeffne; f.oeffne = ziele.Add; try { foreach (var n in namen) { Klick(f, n); Ist(Fokus(f) == n, "Fokus auf " + n); } } finally { f.oeffne = alt; }
            Ist(string.Join("|", ziele) == "https://github.com/nilszh/win-utility-tools|https://wut.nilszh.de|https://ko-fi.com/nilszh", "Adressen: " + string.Join("|", ziele));
            var version = Alle<System.Windows.Controls.Button>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith("WUT ")); version.Focus(); var reihe = new List<string>();
            foreach (var n in namen) { ((UIElement)System.Windows.Input.FocusManager.GetFocusedElement(f)).MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)); reihe.Add(Fokus(f)); } Ist(reihe.SequenceEqual(namen), "Tab-Reihenfolge: " + string.Join("|", reihe));
            var b = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(200);
            var c = (FrameworkElement)f.Content; var menue = Ort(f, Alle<System.Windows.Controls.ScrollViewer>(f).First(x => x.IsVisible && Ort(f, x).Left < 1)); var v = Ort(f, version);
            Ist(menue.Bottom <= v.Top && l.All(x => { var o = Ort(f, x); return o.Top >= v.Bottom && o.Bottom <= c.ActualHeight && o.Left >= 0 && o.Right <= 232; }), "Verweise im kleinsten Fenster frei unter Menü und Version");
            Knips(f, bild + "-klein-verweise.png"); f.Width = b; f.Height = h; Pumpe(200);
        }

        // Popup, Versionsmenü, Bestätigung und ältere Versionen. Alles wird abgebrochen, Releases sind erfunden.
        static void UntenLinks(Fenster f, string bild)
        {
            var warte = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < warte);
            f.laufend = new Version(0, 11, 0); f.neueVersion = null; f.geprueft = false; f.holeReleases = Erfunden; f.holeVersion = t => Rel(t); f.Oeffne("Tweaks"); Pumpe(200); f.AllesAuf(); Pumpe(200);
            Ist(!Da(f, T("Apply", "Anwenden")), "ohne Auswahl kein Popup"); Func<double> hoehe = () => Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First().ExtentHeight; var vorher = hoehe(); Ist(Steht(f, T("Not checked", "Nicht geprüft")), "Stand: nicht geprüft"); f.geprueft = true; f.ZeichneUnten(); Pumpe(50); Ist(Steht(f, T("Up to date", "Aktuell")), "Stand: aktuell");
            Verweise(f, bild);
            Klick(f, T("WUT 0.11.0, Up to date, open menu", "WUT 0.11.0, Aktuell, Menü öffnen")); Ist(Da(f, T("Check for updates", "Nach Updates suchen")) && Da(f, T("Older version …", "Ältere Version …")) && !Alle<System.Windows.Controls.Button>(f).Any(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith(T("Install update to", "Update auf"))), "Menü ohne Update"); Ist(Fokus(f) == T("Check for updates", "Nach Updates suchen"), "Fokus im Menü: " + Fokus(f));
            Ist(f.Taste(System.Windows.Input.Key.Escape, false), "Esc im Menü"); Pumpe(100); Ist(!Da(f, T("Older version …", "Ältere Version …")) && Fokus(f).StartsWith("WUT 0.11.0"), "Esc schließt das Menü, Fokus zurück: " + Fokus(f));

            Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Klick(f, T("Block location", "Standort sperren")); Ist(Da(f, T("Apply", "Anwenden")) && Steht(f, T("2 changes", "2 Änderungen")) && !Da(f, T("Discard all", "Alle verwerfen")), "Popup erscheint zugeklappt"); Schwebt(f); Knips(f, bild + "-zu.png");
            Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Ist(Da(f, T("Discard all", "Alle verwerfen")) && Da(f, T("Remove: Block location", "Standort sperren entfernen")), "Popup aufgeklappt"); Knips(f, bild + "-auf.png");
            Klick(f, T("Remove: Turn off activity history", "Aktivitätsverlauf ausschalten entfernen")); Ist(Steht(f, T("1 change", "1 Änderung")) && !Da(f, T("Remove: Turn off activity history", "Aktivitätsverlauf ausschalten entfernen")) && Da(f, T("Remove: Block location", "Standort sperren entfernen")), "einzelnen Eintrag entfernt"); Ist(Fokus(f) == T("Remove: Block location", "Standort sperren entfernen"), "Fokus auf dem nächsten: " + Fokus(f));
            Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Ist(Steht(f, T("2 changes", "2 Änderungen")), "Schalter und Popup stimmen überein");

            Klick(f, T("Apply", "Anwenden")); var h = Haken(f, Punkthaken); Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, "EnableActivityFeed") && Steht(f, " → ") && h != null && h.IsChecked == true, "Bestätigung mit Werten und gesetztem Haken"); Ist(Fokus(f) == T("Apply now", "Jetzt anwenden"), "Fokus in der Bestätigung: " + Fokus(f)); Ist(f.Taste(System.Windows.Input.Key.Enter, true) && !f.Taste(System.Windows.Input.Key.Enter, false), "gehaltene Eingabetaste bestätigt nicht"); Knips(f, bild + "-bestaetigung.png");
            Klick(f, Punkthaken); Ist(h.IsChecked == false, "Haken abwählbar"); Klick(f, T("Cancel", "Abbrechen")); Ist(!Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("2 changes", "2 Änderungen")) && Da(f, T("Remove: Block location", "Standort sperren entfernen")), "Abbrechen behält die Auswahl"); Ist(Fokus(f) == T("Apply", "Anwenden"), "Fokus zurück im Popup: " + Fokus(f));
            Klick(f, T("Apply", "Anwenden")); Ist(Haken(f, Punkthaken).IsChecked == true, "Haken ist wieder gesetzt"); f.Taste(System.Windows.Input.Key.Escape, false); Pumpe(100); Ist(!Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("2 changes", "2 Änderungen")), "Esc bricht ab und behält die Auswahl");
            f.Taste(System.Windows.Input.Key.Escape, false); Pumpe(100); Ist(!Da(f, T("Discard all", "Alle verwerfen")) && Da(f, T("Apply", "Anwenden")), "Esc klappt das Popup zu"); Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")) && !Da(f, T("Discard all", "Alle verwerfen")), "Popup verschwindet"); Ist(Math.Abs(hoehe() - vorher) < 1, "zusätzlicher Platz wieder weg: " + vorher + " und " + hoehe());

            // Viele Einträge im kleinsten Fenster.
            f.neueVersion = Rel("v0.12.0"); var b = f.Width; var g = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(200); foreach (var t in Alle<System.Windows.Controls.CheckBox>(f).Where(x => x.IsVisible && x.IsEnabled).Take(12).ToList()) t.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(200);
            Klick(f, T("12 changes queued", "12 Änderungen vorgemerkt")); Pumpe(200); Knips(f, bild + "-klein-auf.png"); Schwebt(f);
            Klick(f, T("Apply", "Anwenden")); Knips(f, bild + "-klein-bestaetigung.png"); Ist(Haken(f, Punkthaken) != null && Da(f, T("Apply now", "Jetzt anwenden")), "Haken und Knöpfe bleiben sichtbar"); Klick(f, T("Cancel", "Abbrechen"));
            Ist(Steht(f, T("Update available", "Update verfügbar")), "Stand: Update verfügbar"); Klick(f, T("WUT 0.11.0, Update available, open menu", "WUT 0.11.0, Update verfügbar, Menü öffnen")); Ist(Da(f, T("Install update to 0.12.0", "Update auf 0.12.0 installieren")), "Menü mit Update"); Knips(f, bild + "-klein-menue.png");
            Klick(f, T("Older version …", "Ältere Version …")); Pumpe(400); var v = string.Join("|", Alle<System.Windows.Controls.Button>(f).Where(x => x.IsVisible).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).Where(x => x.StartsWith("Version ")));
            Ist(v == T("Version 0.10.0 from 24-12-2026|Version 0.4.0 from 23-12-2026", "Version 0.10.0 vom 24-12-2026|Version 0.4.0 vom 23-12-2026"), "Auswahl älterer Versionen: " + v); Ist(Steht(f, T("don't have newer features", "kennen neuere Funktionen nicht")) && Steht(f, T("Versions before 0.4.0 were released under the old name", "Versionen vor 0.4.0 sind noch unter dem alten Namen")), "Hinweise zu älteren Versionen"); Ist(Fokus(f).StartsWith("Version 0.10.0"), "Fokus auf der neuesten: " + Fokus(f)); Knips(f, bild + "-klein-aeltere.png");
            Klick(f, T("Version 0.4.0 from 23-12-2026", "Version 0.4.0 vom 23-12-2026")); Pumpe(400); Ist(Steht(f, T("Switch to version 0.4.0?", "Zu Version 0.4.0 wechseln?")) && Steht(f, T("won't be installed on its own", "nicht von selbst installiert")) && Steht(f, T("12 changes queued", "12 Änderungen vorgemerkt")), "Bestätigung vor dem Wechsel"); Knips(f, bild + "-klein-wechsel.png"); Klick(f, T("Cancel", "Abbrechen"));
            f.Width = b; f.Height = g; Pumpe(200); Klick(f, T("WUT 0.11.0, Update available, open menu", "WUT 0.11.0, Update verfügbar, Menü öffnen")); Knips(f, bild + "-menue.png"); Klick(f, T("Install update to 0.12.0", "Update auf 0.12.0 installieren")); Pumpe(400); Ist(Steht(f, T("Update to version 0.12.0?", "Auf Version 0.12.0 aktualisieren?")) && Steht(f, "Beispieltext v0.12.0"), "Update aus dem Menü"); Klick(f, T("Cancel", "Abbrechen"));
            f.laufend = new Version(0, 4, 0); f.ZeichneUnten(); Klick(f, T("WUT 0.4.0, Update available, open menu", "WUT 0.4.0, Update verfügbar, Menü öffnen")); Klick(f, T("Older version …", "Ältere Version …")); Pumpe(400); Ist(Steht(f, T("There is no older version", "Es gibt keine ältere Version")) && Steht(f, T("only download them manually from GitHub", "nur von Hand über GitHub")), "0.4.0: Hinweis auf den alten Namen"); Knips(f, bild + "-aeltere-040.png"); Klick(f, T("Close", "Schließen")); f.laufend = new Version(0, 11, 0); f.ZeichneUnten();
            f.holeReleases = () => { throw new InvalidOperationException(T("GitHub can't be reached: Probe", "GitHub ist nicht erreichbar: Probe")); }; Klick(f, T("WUT 0.11.0, Update available, open menu", "WUT 0.11.0, Update verfügbar, Menü öffnen")); Klick(f, T("Older version …", "Ältere Version …")); Pumpe(400); Ist(Steht(f, T("That didn't work", "Das hat nicht geklappt")) && Steht(f, T("can't be reached", "nicht erreichbar")), "Fehler bei GitHub gemeldet"); Klick(f, T("Close", "Schließen"));
            Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")), "am Ende nichts vorgemerkt");
        }

        // Klickt durch die Oberfläche. Bestätigt nie echte Posten, ausgeführt werden nur harmlose Probe-Posten.
        static void Ablauf(Fenster f, string ordner)
        {
            f.Oeffne("Programme"); Pumpe(200); f.AllesAuf(); Knips(f, System.IO.Path.Combine(ordner, "ablauf-auf.png"));
            Console.WriteLine("ohne Icon: " + string.Join(", ", f.OhneIcon()));
            Klick(f, Sprache.Name("Browser")); Ist(!Steht(f, "LibreWolf") && Steht(f, "Discord"), "Browser eingeklappt"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-zu.png")); Klick(f, Sprache.Name("Browser")); Ist(Steht(f, "LibreWolf"), "Browser ausgeklappt");
            Klick(f, T("Collapse all", "Alle einklappen")); Ist(!Steht(f, "Discord") && !Steht(f, "Blender"), "alle eingeklappt"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-allezu.png")); Klick(f, T("Expand all", "Alle ausklappen")); Ist(Steht(f, "Discord"), "alle ausgeklappt");
            var gross = f.Height; f.Height = 3400; Pumpe(400); Knips(f, System.IO.Path.Combine(ordner, "ablauf-lang.png")); f.Oeffne("Deinstallieren"); Pumpe(300); Knips(f, System.IO.Path.Combine(ordner, "ablauf-deinstallieren.png")); f.Oeffne("Windows-Apps"); Pumpe(300); Knips(f, System.IO.Path.Combine(ordner, "ablauf-apps.png")); f.Height = gross;
            Entfernen(f, ordner); Aktualisieren(f, ordner);
            f.Oeffne("Tweaks"); Pumpe(200); Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Klick(f, T("Block location", "Standort sperren")); Ist(Steht(f, T("2 changes", "2 Änderungen")), "zwei vorgemerkt");
            f.Oeffne("Programme"); Pumpe(200); if (!Symbole.Installiert("TailRemote")) { Klick(f, "TailRemote"); Ist(Steht(f, T("3 changes", "3 Änderungen")) || Steht(f, T("4 changes", "4 Änderungen")), "TailRemote bringt Tailscale mit"); } Knips(f, System.IO.Path.Combine(ordner, "ablauf-tailremote.png"));
            Klick(f, T("Apply", "Anwenden")); Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, "EnableActivityFeed"), "Vorschau"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-vorschau.png")); Klick(f, T("Cancel", "Abbrechen"));
            Klick(f, Symbole.Installiert("TailRemote") ? T("2 changes queued", "2 Änderungen vorgemerkt") : Steht(f, T("3 changes", "3 Änderungen")) ? T("3 changes queued", "3 Änderungen vorgemerkt") : T("4 changes queued", "4 Änderungen vorgemerkt")); Knips(f, System.IO.Path.Combine(ordner, "ablauf-ansehen.png")); Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")), "Auftrag leer");
            Klick(f, T("Load profile", "Profil laden")); Knips(f, System.IO.Path.Combine(ordner, "ablauf-profil.png")); Klick(f, Sprache.Name("Datenschutz")); Ist(Da(f, T("Apply", "Anwenden")), "Profil vorgemerkt");
            var t = f.Fuehre(new List<Posten> { new Posten { K = "x:1", Name = () => "Probe gut", Art = () => "Probe", Tun = z => { z("Probe"); System.Threading.Thread.Sleep(600); } }, new Posten { K = "x:2", Name = () => "Probe schlecht", Art = () => "Probe", Tun = z => { throw new InvalidOperationException("Absichtlicher Fehler."); } } }, false);
            Pumpe(250); Ist(Steht(f, T("Step 1 of 2", "Schritt 1 von 2")), "Fortschritt"); Ist(!Da(f, T("Apply", "Anwenden")) && !Alle<System.Windows.Controls.Button>(f).Any(x => x.IsEnabled && System.Windows.Automation.AutomationProperties.GetName(x).StartsWith("WUT ")), "Popup und Version gesperrt, solange etwas läuft"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-laeuft.png")); Pumpe(1200);
            Ist(Steht(f, T("Not everything worked", "Nicht alles hat geklappt")) && Steht(f, "Absichtlicher Fehler."), "Fehler gemeldet"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-ergebnis.png")); Klick(f, T("Close", "Schließen"));
            f.Oeffne("Werkzeuge"); Pumpe(200); Klick(f, T("Check system files: Check", "Systemdateien prüfen: Prüfen")); Ist(Steht(f, T("This will be run", "Das wird ausgeführt")) && Steht(f, "dism.exe") && Haken(f, Punkthaken).IsChecked == true, "Rückfrage Werkzeug"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-werkzeug.png")); Klick(f, T("Cancel", "Abbrechen"));
            bool lief = false; var a1 = f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true); Pumpe(250);
            Ist(Haken(f, Punkthaken) != null && !lief, "Nachfrage vor der Änderung"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-nachfrage.png")); Klick(f, T("Cancel", "Abbrechen")); Pumpe(300); Ist(!lief, "Abbrechen ändert nichts");
            var a2 = f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true); Pumpe(250); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(600); Ist(lief, "ohne Punkt läuft es"); Klick(f, T("Close", "Schließen"));
            // Der Punkt ist hier nur nachgestellt: einmal scheitert er, einmal klappt er.
            lief = false; string punkt = null; Func<System.Threading.Tasks.Task> probe = () => f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true);
            f.machePunkt = n => { throw new InvalidOperationException("Probe 42."); };
            var a3 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(400); Ist(Steht(f, "Probe 42.") && !lief, "ohne Punkt wird nichts geändert"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-keinpunkt.png")); Klick(f, T("Cancel", "Abbrechen")); Pumpe(300); Ist(!lief && a3.IsCompleted, "Abbrechen nach gescheitertem Punkt ändert nichts");
            var a4 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(400); Klick(f, T("Continue anyway", "Trotzdem fortfahren")); Pumpe(600); Ist(lief, "nur mit Zustimmung geht es ohne Punkt weiter"); Klick(f, T("Close", "Schließen"));
            lief = false; f.machePunkt = n => { if (!lief) punkt = n; }; var a5 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(600); Ist(lief && punkt == T("Win Utility Tools: before Probe", "Win Utility Tools: vor Probe"), "Punkt kommt vor der Änderung"); Klick(f, T("Close", "Schließen"));
            Klick(f, Alle<System.Windows.Controls.Primitives.ToggleButton>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.EndsWith(T(" queued", " vorgemerkt")))); Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")), "Profil verworfen");
            var ende = DateTime.Now.AddSeconds(60); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende);
            f.punkte = new List<Punkt> { new Punkt { Nummer = 2, Name = "Win Utility Tools: vor 3 Änderungen", Zeitpunkt = new DateTime(2026, 12, 25, 1, 2, 3) }, new Punkt { Nummer = 3, Name = "Windows Utility Tools: vor Probe", Zeitpunkt = new DateTime(2026, 12, 24, 20, 0, 0) }, new Punkt { Nummer = 1, Name = "Eigener Punkt", Zeitpunkt = new DateTime(2026, 12, 24, 18, 0, 0) } }; f.OhneLadefehler();
            f.neueVersion = new GitHub.Release { tag_name = "v9.0.0" }; f.holeVersion = v => Rel(v);
            f.Oeffne("Wiederherstellung"); Pumpe(200); Ist(Da(f, T("Restore Windows Utility Tools: vor Probe from 24-12-2026 20:00:00", "Windows Utility Tools: vor Probe vom 24-12-2026 20:00:00 laden")) && Da(f, T("Restore Win Utility Tools: vor 3 Änderungen from 25-12-2026 01:02:03", "Win Utility Tools: vor 3 Änderungen vom 25-12-2026 01:02:03 laden")), "Punkte unter altem und neuem Namen"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-punkte.png"));
            Klick(f, T("Restore Eigener Punkt from 24-12-2026 18:00:00", "Eigener Punkt vom 24-12-2026 18:00:00 laden")); Ist(Steht(f, T("will restart for this", "startet dafür neu")), "Warnung vor dem Laden"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-laden.png")); Klick(f, T("Cancel", "Abbrechen"));
            Klick(f, T("Delete Eigener Punkt from 24-12-2026 18:00:00", "Eigener Punkt vom 24-12-2026 18:00:00 löschen")); Ist(Steht(f, T("can't be undone", "nicht rückgängig")), "Warnung vor dem Löschen"); Klick(f, T("Cancel", "Abbrechen"));
            f.Oeffne("Übersicht"); Pumpe(200); Klick(f, T("Update now", "Jetzt aktualisieren")); Pumpe(400); Ist(Steht(f, T("Update to version 9.0.0?", "Auf Version 9.0.0 aktualisieren?")), "Update-Rückfrage"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-update.png")); Klick(f, T("Cancel", "Abbrechen"));
            Limit(f, ordner);
        }
        // Die Meldungen zum Abfragelimit an allen Stellen, die GitHub fragen. Die Antworten kommen vom lokalen Ersatz.
        static void Limit(Fenster f, string ordner)
        {
            var knopf = T("Check for updates", "Nach Updates suchen"); Action<Func<bool>> warte = w => { var ende = DateTime.Now.AddSeconds(90); do Pumpe(200); while (!w() && DateTime.Now < ende); }; Pumpe(200); warte(() => f.Bereit);
            // Erst klappt alles. Jeder Klick fragt neu, obwohl das Ergebnis gemerkt ist.
            f.neueVersion = null; f.holeVersion = Aktualisierung.Hole; f.holeReleases = Aktualisierung.Alle; f.laufend = Aktualisierung.Jetzige; Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v0.0.0")); Ersatz.Gefragt.Clear();
            f.Oeffne("Einstellungen"); Pumpe(100); for (int i = 1; i < 3; i++) { Klick(f, knopf); var n = i; warte(() => Ersatz.Gefragt.Count == n && Da(f, knopf)); Ist(Ersatz.Gefragt.Count == n && f.geprueft && Steht(f, T("You have the latest version.", "Du hast die neueste Version.")), "Klick fragt wirklich neu: " + Ersatz.Gefragt.Count); }

            var reset = GitHub.Jetzt + 1800; Ersatz.Antworte = p => Ersatz.Json(403, "{}", "X-RateLimit-Remaining: 0", "X-RateLimit-Reset: " + reset); Ersatz.Gefragt.Clear();
            Klick(f, knopf); warte(() => Steht(f, T("Too many requests", "zu viele Abfragen")) && Da(f, knopf)); var text = Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible).Select(x => x.Text).FirstOrDefault(x => x.Contains(T("Too many requests", "zu viele Abfragen"))) ?? "";
            Ist(Regex.IsMatch(text, @"\d\d-\d\d-\d{4} \d\d:\d\d:\d\d") && !text.Contains("403") && !text.Contains(T("can't be reached", "nicht erreichbar")), "Limit mit Uhrzeit: " + text); Ist(Steht(f, T("Not checked", "Nicht geprüft")), "Stand beim Limit");
            Knips(f, System.IO.Path.Combine(ordner, "limit-einstellungen.png")); var b = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; f.Oeffne("Übersicht"); Pumpe(200); Klick(f, Alle<System.Windows.Controls.Button>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.StartsWith("WUT "))); Klick(f, knopf); Pumpe(400); Ist(Steht(f, text), "Meldung unten im kleinsten Fenster"); Knips(f, System.IO.Path.Combine(ordner, "limit-klein.png"));
            Action zu = () => { warte(() => Steht(f, T("That didn't work", "Das hat nicht geklappt"))); Ist(Steht(f, text), "Limit im Dialog"); };
            Klick(f, Alle<System.Windows.Controls.Button>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.StartsWith("WUT "))); Klick(f, T("Older version …", "Ältere Version …")); zu(); Knips(f, System.IO.Path.Combine(ordner, "limit-aeltere.png")); Klick(f, T("Close", "Schließen"));
            f.neueVersion = new GitHub.Release { tag_name = "v9.0.0" }; f.Oeffne("Übersicht"); Pumpe(100); Klick(f, T("Update now", "Jetzt aktualisieren")); zu(); Klick(f, T("Close", "Schließen")); f.neueVersion = null;
            Ist(Ersatz.Gefragt.Count == 1, "nach dem Limit nicht weiter gefragt: " + Ersatz.Gefragt.Count);
            var id = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).First(p => p[1] == "BatteryHub")[0]; Exception grund = null; try { GitHub.Neueste(id); } catch (Meldung x) { grund = x; }
            var echt = f.updates; var offen = f.updatesOffen; f.updates = new List<ProgrammUpdate>(); f.updatesOffen = new[] { "BatteryHub", "Sidekick Monitor", "TailRemote" }.Select(x => new Ungeprueft { Name = x, Grund = grund }).ToList();
            f.Oeffne("Programm-Updates"); Pumpe(200); Ist(Steht(f, "BatteryHub, Sidekick Monitor, TailRemote.\n" + text) && Da(f, T("Check again", "Neu suchen")), "Limit bei den Programm-Updates, neu suchen auch ohne Fund"); Knips(f, System.IO.Path.Combine(ordner, "limit-programme.png"));
            f.Width = b; f.Height = h; Pumpe(200); Knips(f, System.IO.Path.Combine(ordner, "limit-programme-breit.png")); f.updates = echt; f.updatesOffen = offen;
            // Installieren eines GitHub-Programms: Die Abfrage scheitert, bevor etwas geladen wird.
            var t = f.Fuehre(new List<Posten> { new Posten { K = "x:9", Name = () => "BatteryHub", Art = () => "Probe", Tun = z => GitHub.Installiere(id, z) } }, false); warte(() => Steht(f, T("Not everything worked", "Nicht alles hat geklappt"))); Ist(Steht(f, "BatteryHub\n" + text), "Limit beim Installieren"); Knips(f, System.IO.Path.Combine(ordner, "limit-installieren.png")); Klick(f, T("Close", "Schließen"));
            Ersatz.Antworte = Ersatz.Standard;
        }
        // Benutzt erfundene Programme. Die Vorschau wird immer abgebrochen.
        static void Entfernen(Fenster f, string ordner)
        {
            var pc = f.aufDemPc; var inst = f.installiert;
            f.aufDemPc = new List<Installiertes> { new Installiertes { Name = "Probe Zwei", Version = "2.0", Hersteller = "Probe GmbH", Arp = new[] { @"ARP\User\X64\WUT-Probe-2" } }, new Installiertes { Name = "Probe Fest", Version = "1.0", Arp = new[] { @"ARP\User\X64\WUT-Probe-1" }, Fest = true } };
            f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Discord.Discord" };
            f.Oeffne("Programme"); Pumpe(200); var da = Haken(f, T("Discord, installed", "Discord, installiert")); var frei = Haken(f, "Signal"); Ist(da != null && !da.IsEnabled && frei != null && frei.IsEnabled && Steht(f, T("Installed", "Installiert")), "Installiertes ausgegraut und gesperrt");
            f.Oeffne("Deinstallieren"); Pumpe(200); var fest = Haken(f, "Probe Fest 1.0"); Ist(fest != null && !fest.IsEnabled && Steht(f, T("Can't be removed", "Nicht entfernbar")), "nicht Entfernbares gesperrt");
            Klick(f, "Probe Zwei 2.0"); Ist(Steht(f, T("1 change", "1 Änderung")), "Entfernen vorgemerkt"); Klick(f, T("Apply", "Anwenden"));
            Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("Uninstall program", "Programm deinstallieren")) && Steht(f, "WUT-Probe-2") && Steht(f, "Probe GmbH") && !Steht(f, T("license terms", "Lizenzbedingungen")), "Vorschau zum Entfernen"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-entfernen.png")); Klick(f, T("Cancel", "Abbrechen"));
            Ist(Steht(f, T("1 change", "1 Änderung")) && Haken(f, "Probe Zwei 2.0").IsChecked == true, "Abbrechen lässt es vorgemerkt"); Klick(f, "Probe Zwei 2.0"); Ist(!Da(f, T("Apply", "Anwenden")), "wieder abgewählt");
            f.aufDemPc = pc; f.installiert = inst;
        }
        // Was auf der Seite Programme steht, je Kategorie von oben nach unten. Installiertes trägt ein *.
        static Dictionary<string, List<string>> Angezeigt(Fenster f)
        {
            var d = new Dictionary<string, List<string>>(); List<string> l = null; var kategorien = Json.Lade<Dictionary<string, string[][]>>("programme.json").Keys;
            foreach (var b in Alle<System.Windows.Controls.Primitives.ButtonBase>(f).Where(x => x.IsVisible))
            {
                var n = System.Windows.Automation.AutomationProperties.GetName(b);
                if (b is System.Windows.Controls.CheckBox) { if (l != null) l.Add(n.Replace(T(", installed", ", installiert"), "*")); }
                else if (b is System.Windows.Controls.Primitives.ToggleButton) { l = null; var kat = kategorien.FirstOrDefault(k => Sprache.Name(k) == n); if (kat != null) d[kat] = l = new List<string>(); }
                else if (l != null && n.EndsWith(T(": open website", ": Website öffnen"))) l.Add(n.Replace(T(": open website", ": Website öffnen"), ""));
            }
            return d;
        }
        // Installiertes steht je Abschnitt hinten. Der Installationsstand ist erfunden.
        static void Reihenfolge(Fenster f, string bild)
        {
            var ende = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende);
            var inst = f.installiert; var apps = f.vorhandeneApps; f.OhneLadefehler();
            var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Brave.Brave", "Mozilla.Firefox", "Discord.Discord", "Valve.Steam", "ElectronicArts.EADesktop", "RiotGames.LeagueOfLegends.EUW" };
            var xbox = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Microsoft.GamingApp" }; var pr = AbisZ.Programme(Json.Lade<Dictionary<string, string[][]>>("programme.json"));
            const string spiele = "Launcher & Spiele", launcher = "Battle.net|CurseForge|Epic Games Launcher|GeForce NOW|GOG Galaxy|Heroic Games Launcher|itch.io|Modrinth|Moonlight|Playnite|Prism Launcher|Rockstar Games Launcher|Sunshine|Ubisoft Connect";
            Func<string, string> zeige = k => { List<string> l; return Angezeigt(f).TryGetValue(k, out l) ? string.Join("|", l) : ""; }; Action<string, string, string> gleich = (k, soll, was) => { var s = zeige(k); Ist(s == soll, was + ": " + s); };
            Func<bool> nurAbisZ = () => { var a = Angezeigt(f); return a.Count == pr.Count && a.All(g => g.Value.Select(x => x.TrimEnd('*')).SequenceEqual(pr[g.Key].Select(p => p[1]))); };
            var rolle = Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First();
            Func<System.Windows.Controls.TextBox> feld = () => Alle<System.Windows.Controls.TextBox>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x) == T("Search", "Suchen"));

            f.installiert = null; f.vorhandeneApps = null; f.Oeffne("Programme"); f.AllesAuf(); Pumpe(200); Ist(nurAbisZ(), "vor dem Laden A bis Z");
            Klick(f, Sprache.Name("Medien")); var web = Alle<System.Windows.Controls.Button>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x) == T("NVIDIA App: open website", "NVIDIA App: Website öffnen")); web.Focus(); Pumpe(100); rolle.ScrollToVerticalOffset(300); Pumpe(100); var stand = rolle.VerticalOffset; Ist(stand == 300, "Bildlauf gesetzt: " + stand);
            f.installiert = da; f.Erneuere(); Pumpe(200); gleich("Browser", "Brave*|Firefox*|Floorp|Google Chrome|LibreWolf|Opera|Opera GX|Tor Browser|Ungoogled Chromium|Vivaldi|Waterfox|Zen Browser", "solange die Apps fehlen, wird nicht umsortiert");
            f.vorhandeneApps = xbox; f.Erneuere(); Pumpe(200);
            gleich("Browser", "Floorp|Google Chrome|LibreWolf|Opera|Opera GX|Tor Browser|Ungoogled Chromium|Vivaldi|Waterfox|Zen Browser|Brave*|Firefox*", "Installiertes hinten");
            gleich("Kommunikation", "Element|Microsoft Teams|Proton Mail|Signal|Slack|TeamSpeak 3|TeamSpeak 6|Telegram|Thunderbird|WhatsApp|Zoom|Discord*", "Website-Knopf zählt als nicht installiert");
            gleich(spiele, launcher + "|EA app*|Steam*|Xbox*|Roblox|Valorant|League of Legends*", "Launcher und Spiele getrennt");
            Ist(Angezeigt(f).Keys.SequenceEqual(pr.Keys), "Kategorien in gleicher Reihenfolge"); gleich("Medien", "", "Medien bleibt eingeklappt");
            Ist(rolle.VerticalOffset == stand, "Bildlauf bleibt: " + rolle.VerticalOffset); Ist(Fokus(f) == T("NVIDIA App: open website", "NVIDIA App: Website öffnen"), "Fokus bleibt: " + Fokus(f));
            rolle.ScrollToTop(); Pumpe(100); Knips(f, bild + ".png"); Klick(f, Sprache.Name("Medien"));

            // Alle Launcher installiert: Die Spiele bleiben trotzdem darunter.
            f.installiert = new HashSet<string>(pr[spiele].Where(p => Eintrag.Abschnitt(p) == null).Select(p => p[0])); f.Erneuere(); Pumpe(100); Ist(zeige(spiele).EndsWith("|Xbox*|League of Legends|Roblox|Valorant"), "Spiele bleiben unten: " + zeige(spiele)); f.installiert = da; f.Erneuere(); Pumpe(100);

            // Suche: vor und nach dem Laden, mit Auswahl und Fokus im Suchfeld.
            Klick(f, "Google Chrome"); f.installiert = null; f.vorhandeneApps = null; feld().Text = "browser"; feld().Focus(); Pumpe(200); gleich("Browser", "Brave|Firefox|Google Chrome|Opera|Opera GX|Tor Browser|Vivaldi|Zen Browser", "Suche vor dem Laden");
            f.installiert = da; f.vorhandeneApps = xbox; f.Erneuere(); Pumpe(200); gleich("Browser", "Google Chrome|Opera|Opera GX|Tor Browser|Vivaldi|Zen Browser|Brave*|Firefox*", "Suche nach dem Laden");
            Ist(feld().Text == "browser" && Fokus(f) == T("Search", "Suchen"), "Suchtext und Fokus bleiben: " + Fokus(f)); Ist(Haken(f, "Google Chrome").IsChecked == true && Steht(f, T("1 change", "1 Änderung")), "Auswahl bleibt");
            Klick(f, "Tor Browser"); f.Erneuere(); Pumpe(100); Ist(Fokus(f) == "Tor Browser" && Haken(f, "Tor Browser").IsChecked == true, "Fokus auf der Zeile bleibt: " + Fokus(f)); Klick(f, "Tor Browser"); Klick(f, "Google Chrome"); Ist(!Da(f, T("Apply", "Anwenden")), "Auswahl wieder leer");
            f.installiert = inst; f.vorhandeneApps = apps; f.Oeffne("Übersicht"); Pumpe(100);
        }
        // Echte Zeilen dieses PCs dürfen nie BatteryHub über WinGet anbieten. Danach ein erfundenes GitHub-Update bis zur Vorschau, dann Abbrechen.
        static void Aktualisieren(Fenster f, string ordner)
        {
            var echt = f.updates; var offen = f.updatesOffen; Ist(echt != null, "Updates geladen"); if (echt == null) return;
            if (Installierte.Alle().Any(e => e.Hersteller == "BatteryHub contributors")) Ist(!echt.Any(u => u.Id == "DORON177.BatteryHub" && u.Name == "BatteryHub"), "BatteryHub nicht über WinGet angeboten");
            Console.WriteLine("BatteryHub in der echten Liste: " + echt.Count(u => u.Name.StartsWith("BatteryHub")) + ", auf GitHub nicht geprüft: " + offen.Count);
            f.updates = new List<ProgrammUpdate> { new ProgrammUpdate { Id = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).First(p => p[1] == "BatteryHub")[0], Name = "BatteryHub", Alt = "1.1.5", Neu = "9.0" } }; f.updatesOffen = new List<Ungeprueft> { new Ungeprueft { Name = "TailRemote", Grund = new Meldung("Probe one.", "Probe eins.") } };
            f.Oeffne("Programm-Updates"); Pumpe(200); Ist(Steht(f, T("Not checked on GitHub: TailRemote", "Auf GitHub nicht geprüft: TailRemote")), "Hinweis bei GitHub-Fehler"); Klick(f, "BatteryHub"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-programmupdate.png")); Klick(f, T("Apply", "Anwenden"));
            Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("Update from 1.1.5 to 9.0", "Von 1.1.5 auf 9.0 aktualisieren")) && Steht(f, "github.com/krisgfx9/") && Steht(f, T("license terms", "Lizenzbedingungen")), "Vorschau GitHub-Update"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-programmupdate-vorschau.png")); Klick(f, T("Cancel", "Abbrechen"));
            Klick(f, "BatteryHub"); Ist(!Da(f, T("Apply", "Anwenden")), "Update wieder abgewählt"); f.updates = echt; f.updatesOffen = offen;
        }
        // Schaltet im laufenden Fenster um: Seite, Auswahl und Auftrag bleiben, eine Auswahldatei gilt in beiden Sprachen.
        static void Umschalten(Fenster f, bool de)
        {
            Func<string> gespeichert = () => Registrierung.Lies(Fenster.Einstellungen, "Sprache") as string; Action<bool, string> seite = (w, was) => Ist(Sprache.Deutsch == w && Steht(f, T("What you switch is queued first", "Was du umlegst, wird erst vorgemerkt")) && Steht(f, T("Your PC", "Dein PC")), was);
            var ein = "t:aktivitaet|t:standort"; f.Oeffne("Tweaks"); f.AllesAuf(); Pumpe(200); Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Klick(f, T("Block location", "Standort sperren")); Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt"));
            var l = f.Ausfuhr(); Ist(string.Join("|", l) == ein, "Auswahl vor dem Wechsel: " + string.Join("|", l)); var datei = Json.Schreib(new Auswahl { programm = Projekt.Name, version = 1, auswahl = l });
            foreach (var w in new[] { !de, de })
            {
                f.Sprich(w, false); Pumpe(200); seite(w, "Seite bleibt beim Umschalten"); Ist(string.Join("|", f.Ausfuhr()) == ein, "Auftrag bleibt");
                Ist(Da(f, T("Remove: Block location", "Standort sperren entfernen")) && Da(f, T("Discard all", "Alle verwerfen")) && Da(f, T("Apply", "Anwenden")) && Da(f, T("Open website", "Webseite öffnen")), "Popup und Verweise folgen der Sprache"); Ist(Haken(f, T("Block location", "Standort sperren")).IsChecked == true, "Schalter bleibt umgelegt"); Lesbar(f, "umgeschaltet");
            }
            Ist(gespeichert() == (de ? "de" : null), "Umschalten ohne Merken speichert nichts"); Klick(f, T("Discard all", "Alle verwerfen")); Ist(f.Ausfuhr().Count == 0, "Auftrag leer");
            // In der einen Sprache exportiert, in der anderen importiert.
            // Mit fester Programmliste: WinGet liefert unter Last manchmal keine, und ohne sie lehnt WUT den Import ab.
            f.Sprich(!de, false); var inst = f.installiert; var pakete = f.vorhandeneApps; f.installiert = null; f.Vormerken(Fenster.LiesAuswahl(datei), "Import"); Pumpe(100); Ist(f.Ausfuhr().Count == 0 && Steht(f, T("the program list is still loading", "die Programmliste wird noch geladen")), "ohne Programmliste kein Import");
            f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.vorhandeneApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.Vormerken(Fenster.LiesAuswahl(datei), "Import"); f.installiert = inst; f.vorhandeneApps = pakete; Pumpe(100); Ist(string.Join("|", f.Ausfuhr()) == ein && Da(f, T("2 changes queued", "2 Änderungen vorgemerkt")), "Import aus der anderen Sprache"); Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Klick(f, T("Discard all", "Alle verwerfen"));
            // Von Hand in den Einstellungen, beide Namen stehen immer in ihrer eigenen Sprache da.
            f.Oeffne("Einstellungen"); Pumpe(100); foreach (var w in new[] { true, false, de }) { Ist(Da(f, "English") && Da(f, "Deutsch"), "beide Sprachen wählbar"); Klick(f, w ? "Deutsch" : "English"); Ist(Sprache.Deutsch == w && gespeichert() == (w ? "de" : "en") && Steht(f, w ? "Akzentfarbe" : "Accent color"), "Wahl wirkt sofort und ist gespeichert"); }
            Sprache.Deutsch = !de; Sprache.Lies(); Ist(Sprache.Deutsch == de, "gespeicherte Wahl gilt beim nächsten Start");
        }

        static readonly HashSet<string> gemeldet = new HashSet<string>();
        // Alles Sichtbare in der richtigen Sprache und nichts abgeschnitten. Was von diesem PC stammt, zählt nicht mit.
        static void Lesbar(Fenster f, string bild)
        {
            f.UpdateLayout(); var vomPc = new List<string>(); if (f.aufDemPc != null) vomPc.AddRange(f.aufDemPc.SelectMany(p => new[] { p.Name, p.Version })); if (f.updates != null) vomPc.AddRange(f.updates.Select(u => u.Name)); if (f.punkte != null) vomPc.AddRange(f.punkte.Select(p => p.Name));
            if (f.geraete != null) vomPc.AddRange(f.geraete.Select(g => g.Modell)); vomPc.AddRange(f.autostart.SelectMany(a => new[] { a.Befehl, a.Name })); vomPc = vomPc.Where(x => !string.IsNullOrEmpty(x)).Distinct().OrderByDescending(x => x.Length).ToList();
            Action<string, string> pruefe = (s, wo) => { if (string.IsNullOrEmpty(s)) return; foreach (var x in vomPc) if (s.Contains(x)) s = s.Replace(x, " "); if (Falsch(s, Sprache.Deutsch) && gemeldet.Add(Sprache.Deutsch + s)) Ist(false, "falsche Sprache (" + (Sprache.Deutsch ? "de" : "en") + "), " + bild + ", " + wo + ": " + s); };
            foreach (var e in Alle<FrameworkElement>(f).Where(x => x.IsVisible))
            {
                pruefe(System.Windows.Automation.AutomationProperties.GetName(e), "Name"); pruefe(e.ToolTip as string, "Hinweis");
                var t = e as System.Windows.Controls.TextBlock; if (t == null || t.Text.Trim() == "") continue; pruefe(t.Text, "Text"); if (t.TextTrimming != TextTrimming.None) continue;
                var weg = false;
                for (DependencyObject o = t; o != null && !weg && !(o is System.Windows.Controls.ScrollContentPresenter); o = VisualTreeHelper.GetParent(o))
                {
                    var u = o as FrameworkElement; var clip = u == null ? null : System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(u); if (clip == null) continue;
                    var r = new Rect(0, 0, t.ActualWidth, t.ActualHeight); if (u != t) r = t.TransformToAncestor(u).TransformBounds(r); var c = clip.Bounds;
                    weg = r.Left < c.Left - 1 || r.Top < c.Top - 1 || r.Right > c.Right + 1 || r.Bottom > c.Bottom + 1;
                }
                // Auch ein Umbruch mitten im Wort zählt. Pfade und Kennungen dürfen umbrechen.
                var worte = string.Join(" ", t.Text.Split(' ', '\n').Where(x => x.Length < 32 && x.IndexOfAny(new[] { '\\', '/', '|', '{', '_' }) < 0)); var m = new FormattedText(worte, Sprache.Kultur, FlowDirection.LeftToRight, new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.Black, null, TextFormattingMode.Display, 1);
                if ((weg || m.MinWidth > t.ActualWidth + 1.5 || Ort(f, t).Right > ((FrameworkElement)f.Content).ActualWidth) && gemeldet.Add(bild + t.Text)) Ist(false, "abgeschnitten, " + bild + ": " + t.Text + " (" + t.ActualWidth.ToString("0") + " von " + m.MinWidth.ToString("0") + ")");
            }
        }

        static void Pumpe(int ms) { var r = new DispatcherFrame(); var u = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; u.Tick += (o, e) => { u.Stop(); r.Continue = false; }; u.Start(); Dispatcher.PushFrame(r); }
        static void Knips(Fenster f, string datei)
        {
            Lesbar(f, System.IO.Path.GetFileNameWithoutExtension(datei));
            var c = (FrameworkElement)f.Content; var b = new RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual();
            using (var z = d.RenderOpen()) { var r = new Rect(0, 0, c.ActualWidth, c.ActualHeight); z.DrawRectangle(f.Background, null, r); z.DrawRectangle(new VisualBrush(c) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = r }, null, r); }
            b.Render(d); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(datei)) p.Save(s);
        }
    }
}
