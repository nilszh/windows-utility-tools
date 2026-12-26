// Prüft Listen, Kern und Texte. Schreibt nur unter HKCU\Software\WUT-Test… und in einen eigenen Temp-Ordner.
// Ohne Angaben laufen die schnellen Prüfungen, mit „setup“ davon nur Setup, portable Art und Selbst-Update. Bilder: Tests.exe <Ordner> <Lauf>, Lauf = technik (alle Seiten), ablauf (Klicks durch die Oberfläche), setup (Fenster des Setups) oder zugang-technik (Größen, Kontrast, Tastatur, Namen), auf Deutsch mit -de dahinter. Alle acht dürfen gleichzeitig laufen.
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
    public static partial class Tests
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
            Protokoll.Aus = true; // Das echte Protokoll bleibt unberührt.
            if (a.Length > 2 && a[0] == "--setup-probe") return SetupProbe(a);
            if (a.Length == 2 && a[0] == "--datei-probe") return DateiProbe(a[1]);
            if (a.Length == 2 && a[0] == "--paket-beispiel") { Sprache.Deutsch = true; File.WriteAllText(a[1], Paket.Skript(new[] { "p:Brave.Brave", "p:Valve.Steam", "p:VideoLAN.VLC", "a:Clipchamp.Clipchamp", "t:standort", "t:kontextmenue", "t:ruhezustand", "u:update-sicherheit" }, new Version(0, 7, 0), false), new System.Text.UTF8Encoding(false)); return 0; }
            // Kein Lauf fragt die echte GitHub-API, sonst ist deren Stundenlimit schnell aufgebraucht.
            GitHub.Api = Ersatz.Starte();
            if (a.Length > 1) { wurzel = "WUT-Test-" + a[1]; Weg(); try { if (a[1].StartsWith("setup")) Setupbilder(a[0], a[1]); else Bilder(a[0], a[1]); } finally { Weg(); } Console.WriteLine(a[1] + ": " + fehler + " fehlgeschlagen"); return fehler; }
            Speicher.Basis = B + @"\Speicher"; Fenster.Einstellungen = B + @"\Einstellungen";
            Weg();
            try
            {
                var nurSetup = a.Length == 1 && a[0] == "setup"; if (nurSetup) { Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Setuptests(); Weg(); Portabel(); Weg(); Selbstupdate(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler == 0 ? 0 : 1; }
                if (a.Length == 1 && a[0] == "iso") { Texte(); Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Isos(); Downloads(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler; }
                if (a.Length == 1 && a[0] == "ohnerechte") { Texte(); Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Paketinhalt(); OhneAdminrechte(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler; }
                if (a.Length == 1 && a[0] == "reste") { Texte(); Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Restesuche(); Startpruefung(); Startloeschen(); Deinstallieren(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler; }
                if (a.Length == 1 && a[0] == "paket") { Texte(); Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Auswahlen(); Weg(); Pakete(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler; }
                if (a.Length == 1 && a[0] == "zip") { Texte(); Quelltext(); foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Zipstart(); Zwischenordner(); Zwischendateien(); SicherungZuerst(); Pruefungsmeldung(); Weg(); } Console.WriteLine(gut + " bestanden, " + fehler + " fehlgeschlagen"); return fehler; }
                Sprachwahl(); Texte(); Quelltext(); Zugaenge(); AlterStil();
                // Alles in beiden Sprachen: Die Logik darf nicht davon abhängen.
                foreach (var de in new[] { false, true }) { Sprache.Deutsch = de; Listen(); Rueckgaengig(); Skripte(); Kleines(); Umzug(); Sortierung(); Deinstallieren(); Installationsdatum(); Zwischendateien(); Zipstart(); Zwischenordner(); SicherungZuerst(); Pruefungsmeldung(); Weg(); Knopftexte(); Updates(); Versionen(); Abfragen(); Direktes(); Ordner(); Isos(); Downloads(); Auswahlen(); Pakete(); Startpruefung(); Startloeschen(); Weg(); Restesuche(); Weg(); Setuptests(); Weg(); Portabel(); Weg(); Selbstupdate(); Weg(); Erklaerungen(); Weg(); }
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
            foreach (var q in Direkt.Quellen.Where(x => x.Value.danach != null)) dazu(q.Key, q.Value.danach);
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
            foreach (var d in new[] { "programme.json", "icons.json", "tweaks.json", "werkzeuge.json", "hersteller.json", "direkt.json", "Paket.ps1" })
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
            foreach (var datei in Directory.GetFiles(o, "*.cs").Concat(Directory.GetFiles(System.IO.Path.Combine(o, @"..\setup"), "*.cs")))
            {
                var q = File.ReadAllText(datei); var n = System.IO.Path.GetFileName(datei); var texte = new List<KeyValuePair<int, string>>(); var leer = new System.Text.StringBuilder(q);
                // Literale merken und im Gerüst durch Leerzeichen ersetzen, Kommentare auch.
                foreach (Match m in Regex.Matches(q, "//[^\\n]*|@\"(?:[^\"]|\"\")*\"|\"(?:[^\"\\\\\\n]|\\\\.)*\"|'(?:[^'\\\\\\n]|\\\\.)+'", RegexOptions.Singleline))
                {
                    if (m.Value.Contains("\"") && m.Value[0] != '/' && m.Value[0] != '\'') texte.Add(new KeyValuePair<int, string>(m.Index, m.Value.TrimStart('@').Trim('"')));
                    for (int i = m.Index; i < m.Index + m.Length; i++) leer[i] = ' ';
                }
                var g = leer.ToString(); var inAufruf = new HashSet<int>();
                foreach (Match m in Regex.Matches(g, @"(Sprache\.T|Sprache\.Anzahl|new Meldung|new Unbrauchbar|new Fehlschlag|(?<=[=w] )nein)\("))
                {
                    int tiefe = 1, i = m.Index + m.Length, von = i; var teile = new List<int[]>();
                    for (; tiefe > 0; i++) { var c = g[i]; if (c == '(' || c == '[' || c == '{') tiefe++; else if (c == ')' || c == ']' || c == '}') { if (--tiefe == 0) teile.Add(new[] { von, i }); } else if (c == ',' && tiefe == 1) { teile.Add(new[] { von, i }); von = i + 1; } }
                    if (!texte.Any(x => x.Key > m.Index && x.Key < i)) continue; // Sprache.T(paar), beide Texte stehen woanders
                    var zahl = m.Value.Contains("Anzahl"); if (zahl || m.Value.Contains("Fehlschlag")) teile.RemoveAt(0); aufrufe++; Ist(teile.Count == (zahl ? 4 : 2), "zwei Texte je Aufruf: " + n + " " + q.Substring(m.Index, Math.Min(80, q.Length - m.Index)));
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

        // Bis 0.7.0 gab es drei Stile und zwei Helligkeiten. Was davon gespeichert ist, ändert nichts mehr. Die Fenster bleiben unsichtbar.
        static void AlterStil()
        {
            var echt = Fenster.Einstellungen; Fenster.Einstellungen = B + @"\AlterStil"; var deutsch = Sprache.Deutsch;
            try { AlteStile("Registry"); } finally { Fenster.Einstellungen = echt; Sprache.Deutsch = deutsch; }
        }
        static void AlteStile(string wo)
        {
            Func<Fenster, string> aussehen = f => string.Join("|", f.Resources.Keys.OfType<string>().OrderBy(k => k, StringComparer.Ordinal).Select(k => k + "=" + f.Resources[k]));
            Merker.Loesche(Fenster.Einstellungen, "Stil"); Merker.Loesche(Fenster.Einstellungen, "Helligkeit"); Merker.Schreib(Fenster.Einstellungen, "Akzent", "Blau"); var neu = new Fenster(); var soll = aussehen(neu); neu.Close(); Ist(soll.Contains("Zm=0,0,0,6") && soll.Contains("Schrift=Bahnschrift"), "Aussehen gelesen, " + wo);
            foreach (var stil in new[] { "win", "kompakt", "technik", "unbekannt", "" }) foreach (var hell in new[] { "light", "dark" })
            {
                Merker.Schreib(Fenster.Einstellungen, "Stil", stil); Merker.Schreib(Fenster.Einstellungen, "Helligkeit", hell); var f = new Fenster(); var was = "alter Stil „" + stil + "“, " + hell + ", " + wo + ": ";
                Ist(aussehen(f) == soll, was + "gleiches Aussehen, Akzentfarbe bleibt"); f.Oeffne("Einstellungen"); var alles = (FrameworkElement)f.Content; alles.Measure(new Size(1240, 800)); alles.Arrange(new Rect(0, 0, 1240, 800)); var wahl = Alle<System.Windows.Controls.RadioButton>(alles).GroupBy(x => x.GroupName).ToDictionary(g => g.Key, g => g.Count());
                Ist(string.Join(" ", wahl.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + x.Value)) == "akzent5 groesse8 sprache2", was + "Auswahl in den Einstellungen: " + string.Join(" ", wahl.Select(x => x.Key + x.Value)));
                f.Stelle("Rot", true); Ist(Merker.Lies(Fenster.Einstellungen, "Akzent") == "Rot", was + "Akzentfarbe gespeichert"); f.Stelle("Blau", true); f.Close();
            }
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
            foreach (var p in alle) Ist(p.Length >= 4 && (Direkt.Ist(p[0]) || GitHub.Ist(p[0]) || Winget.Gueltig(p[0])), "Programm " + p[0]);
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
            {
                // Frisches Windows: WinGet antwortet erst nach einem Moment.
                Func<int, string> geduld = bereit =>
                {
                    int n = 0; var ab = new List<string>();
                    try { Winget.Geduldig(() => { n++; ab.Add("ruf"); return new Lauf { Code = n >= bereit ? 0 : 5, Text = "Data required by the source is missing" }; }, erg => erg.Code == 0, () => ab.Add("neu"), ms => ab.Add(ms.ToString())); }
                    catch (InvalidOperationException fehl) { ab.Add(fehl.Message); }
                    return string.Join(" ", ab);
                };
                Ist(geduld(1) == "ruf", "WinGet ist gleich bereit: kein Warten");
                Ist(geduld(2) == "ruf neu 2000 ruf" && geduld(4) == "ruf neu 2000 ruf 5000 ruf 10000 ruf", "WinGet braucht einen Moment");
                Ist(geduld(9).StartsWith("ruf neu 2000 ruf 5000 ruf 10000 ruf Data required by the source is missing (") && geduld(9).Contains("0x00000005"), "WinGet bleibt stumm: der echte Fehler");
            }
            {
                // WinGet bietet ein Update an, findet das Programm unter seiner Paket-Kennung aber nicht (Opera GX).
                var og = new ProgrammUpdate { Id = "Opera.OperaGX", Name = "Opera GX Stable 1.0", Alt = "1.0", Neu = "1.1" }; const string ogArp = @"ARP\User\X64\Opera GX 1.0";
                Func<string, string> tabelle = id => "Name                 Id             Version  Available\n---------------------------------------------------\nOpera GX Stable 1.0  " + id.PadRight(15) + "1.0      1.1\n";
                Func<string, int, int, string, string[], string> probe = (gemeldet, erster, zweiter, arp, namen) =>
                {
                    var rufe = new List<string>(); var ende = "ok";
                    try
                    {
                        Winget.Aktualisiere(og, null, (ruf, qu, za) => { rufe.Add(ruf + "@" + qu); return ruf.StartsWith("list") ? new Lauf { Code = 0, Text = tabelle(gemeldet) } : new Lauf { Code = ruf.Contains("ARP") ? zweiter : erster, Text = "No installed package found." }; },
                            () => namen.Select(n => new ArpEintrag { Arp = arp, Name = n }).ToList());
                    }
                    catch (InvalidOperationException) { ende = "Fehler"; }
                    return ende + " " + string.Join("|", rufe);
                };
                var ein = new[] { "Opera GX Stable 1.0", "Anderes" }; const string anfang = "upgrade --accept-package-agreements --id ", erst = anfang + "Opera.OperaGX --exact --silent@winget", liste = "|list --id \"" + ogArp + "\" --exact@winget", dann = "|" + anfang + "\"" + ogArp + "\" --exact --silent@winget";
                Ist(probe("Opera.OperaGX", 0, 0, ogArp, ein) == "ok " + erst, "Update über die Paket-Kennung wie bisher");
                Ist(probe("Opera.OperaGX", Winget.NichtGefunden, 0, ogArp, ein) == "ok " + erst + liste + dann, "nicht gefunden: Update über den eigenen Eintrag");
                Ist(probe("Opera.OperaGX", Winget.NichtGefunden, 5, ogArp, ein) == "Fehler " + erst + liste + dann, "scheitert auch das, kommt der Fehler");
                Ist(probe("Fremd.Paket", Winget.NichtGefunden, 0, ogArp, ein) == "Fehler " + erst + liste, "anderes Paket: kein Update");
                Ist(probe("Opera.OperaGX", Winget.NichtGefunden, 0, ogArp, new[] { ein[0], ein[0] }) == "Fehler " + erst && probe("Opera.OperaGX", Winget.NichtGefunden, 0, ogArp, new[] { "Anderes" }) == "Fehler " + erst, "nicht eindeutig oder nicht da: kein Update");
                Ist(probe("Opera.OperaGX", Winget.NichtGefunden, 0, ogArp + "\" & x", ein) == "Fehler " + erst, "unsicherer Schlüsselname: kein Update");
                Ist(probe("Opera.OperaGX", 7, 0, ogArp, ein) == "Fehler " + erst, "anderer Fehler: kein zweiter Versuch");
            }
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

        // Der Knopf im Popup nennt die Anzahl nur, wenn ausschließlich entfernt wird.
        // Jede Art von Änderung erklärt sich in ganzen Sätzen und nennt darunter das Technische.
        static void Erklaerungen()
        {
            Action<Posten, string, string> erklaert = (p, was, technisch) =>
            {
                var s = Fenster.Folgen(p); var d = p.Details == null ? "" : p.Details() ?? ""; var wo = p.K + ": " + s;
                Ist(s.Length > 18 && s.EndsWith(".") && !s.Contains("..") && !s.Contains("  ") && s != p.Art(), "Erklärung in ganzen Sätzen: " + wo); Ist(!Falsch(Regex.Replace(s, @"\([a-z.]+\.com\)", ""), Sprache.Deutsch), "Erklärung in der richtigen Sprache: " + wo);
                Ist(d.Trim().Length > 3 && !d.Contains("\n\n") && !d.EndsWith("\n"), "Technisches dazu: " + p.K + ": " + d); Ist(s.Contains(was), "Erklärung nennt „" + was + "“: " + wo); Ist(d.Contains(technisch), "Technisches nennt „" + technisch + "“: " + p.K + ": " + d);
            };
            var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).ToList(); var fenster = T("own window", "eigenes Fenster");
            foreach (var p in pr)
            {
                var id = p[0]; var x = Fenster.PostenProgramm(p); erklaert(x, fenster, Direkt.Ist(id) ? Direkt.Quellen[id].url : GitHub.Ist(id) ? "github.com/" + GitHub.Projekt(id) : id); Ist(Fenster.Folgen(x).StartsWith(Eintrag.Text(p)), "sagt, was das Programm ist: " + id);
                erklaert(x, Direkt.Ist(id) ? Direkt.Quellen[id].hersteller : GitHub.Ist(id) ? "GitHub" : Winget.Quelle(id) == "msstore" ? "Microsoft Store" : "WinGet", Direkt.Ist(id) ? Direkt.Quellen[id].firma : GitHub.Ist(id) ? "github.com" : Winget.Quelle(id));
                if (Direkt.Ist(id) && Direkt.Quellen[id].version != null) erklaert(x, "Version " + Direkt.Quellen[id].version, ""); if (!Direkt.Ist(id)) erklaert(Fenster.PostenUpdate(new ProgrammUpdate { Id = id, Name = p[1], Alt = "1.0", Neu = "2.5" }), T("Version 1.0 is replaced with 2.5.", "Version 1.0 wird durch 2.5 ersetzt."), "");
            }
            // Eine gemerkte Version steht dabei, sonst keine.
            var gh = pr.First(p => GitHub.Ist(p[0])); var bekannt = T("Last known version: ", "Zuletzt bekannte Version: "); Ist(!Fenster.PostenProgramm(gh).Details().Contains(bekannt), "ohne gemerkte Version keine Angabe"); Registrierung.Schreib(GitHub.Merkort, GitHub.Projekt(gh[0]), GitHub.Jetzt + "|v3.2.1", RegistryValueKind.String); erklaert(Fenster.PostenProgramm(gh), "GitHub", bekannt + "3.2.1"); Registrierung.LoescheWert(GitHub.Merkort, GitHub.Projekt(gh[0]));

            erklaert(Fenster.PostenEntfernen(new Installiertes { Name = "Probe", Version = "2.0", Hersteller = "Probe GmbH", Arp = new[] { @"ARP\User\X64\WUT-Probe" } }), fenster, "Version 2.0\n" + T("Publisher: ", "Hersteller: ") + "Probe GmbH\n" + @"ARP\User\X64\WUT-Probe"); erklaert(Fenster.PostenEntfernen(new Installiertes { Name = "Probe", App = "Probe.App" }), T("for all users", "für alle Benutzer"), "Probe.App");
            foreach (var a in Json.Lade<string[][]>("windows-apps.json")) { var x = Fenster.PostenApp(a); erklaert(x, T("for all users", "für alle Benutzer"), a[0]); erklaert(x, "Microsoft Store", a[0]); }
            var alle = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json");
            foreach (var t in alle.Values.SelectMany(x => x)) erklaert(Fenster.PostenTweak(t), TweakKern.Aktiv(t) ? "" : t.Text, "");
            foreach (var w in Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json").Values.SelectMany(x => x).Where(x => x.befehl != null)) { erklaert(Fenster.PostenWerkzeug(w), w.Text, Sprache.Setze(w.befehl)); Ist(Fenster.Folgen(Fenster.PostenWerkzeug(w)).Contains(T("restart your PC", "Neustart des PCs")) || !w.neustart, "Neustart genannt: " + w.id); }
            foreach (var m in Aufraeumen.Liste()) { m.Groesse = 5242880; erklaert(Fenster.PostenMuell(m), "5 MB", ""); erklaert(Fenster.PostenMuell(m), T("can't be brought back", "lassen sich nicht zurückholen"), m.Ort()); }

            // Ein- und Ausschalten mit alten und neuen Werten, mit und ohne Sicherung, nur im Probe-Schlüssel.
            var probe = new Tweak { id = "wut-probe", name = Paar("Probe"), text = new[] { "Sample text.", "Beispieltext." }, reg = new[] { B + @"\Tweak|Wert|1|7" }, neustart = "explorer" }; Registrierung.Schreib(B + @"\Tweak", "Wert", 5, RegistryValueKind.DWord);
            erklaert(Fenster.PostenTweak(probe), T("File Explorer restarts", "Explorer neu gestartet"), "Wert: 5 → 1"); TweakKern.Einschalten(probe); erklaert(Fenster.PostenTweak(probe), T("from the backup", "aus der Sicherung"), "Wert: 1 → 5"); Speicher.Loesche(probe.id); erklaert(Fenster.PostenTweak(probe), T("Windows defaults", "Standardwerte von Windows"), "Wert: 1 → 7");
            var modus = new Tweak { id = "wut-modus", name = Paar("Modus"), text = new[] { "Sample text.", "Beispieltext." }, reg = new[] { B + @"\Tweak|Modus|3|" } }; erklaert(Fenster.PostenModus(modus, new[] { probe, modus }), "“", "Wert: 1 → 7\n" + T("No backup", "Keine Sicherung")); Ist(Fenster.PostenModus(modus, new[] { probe, modus }).Details().Contains("Modus: " + T("not set", "nicht gesetzt") + " → 3"), "Modus nennt den neuen Wert");
            erklaert(Fenster.PostenModus(new Tweak { id = "standard", name = Paar("Standard"), text = new[] { "Sample text.", "Beispieltext." } }, new[] { probe, modus }), T("Sample text.", "Beispieltext."), "Wert: 1 → 7");

            Func<bool, string, Befund, AutostartEintrag> start = (an, b, s) => new AutostartEintrag { Name = "Probe", Befehl = b, An = an, Freigabe = "Probe", Quelle = () => "Probe", Stand = s, Grund = s == Befund.Gut ? null : (Func<string>)(() => T("The command is empty.", "Der Befehl ist leer.")) };
            erklaert(Fenster.PostenAutostart(start(true, "a.exe", Befund.Gut)), T("no longer starts", "startet nicht mehr"), "a.exe\n" + T("On → Off", "An → Aus")); erklaert(Fenster.PostenAutostart(start(false, "", Befund.Gut)), T("starts together with Windows again", "startet wieder zusammen mit Windows"), T("(empty)", "(leer)") + "\n" + T("Off → On", "Aus → An"));
            erklaert(Fenster.PostenLoeschen(start(true, "a.exe", Befund.Gut)), T("not the program", "nicht das Programm"), "a.exe"); erklaert(Fenster.PostenLoeschen(start(true, "", Befund.Defekt)), T("from the history", "Über den Verlauf"), T("The command is empty.", "Der Befehl ist leer.")); erklaert(Fenster.PostenZurueck("start-1", new AutostartSicherung { Name = "Probe", Pfad = "Probe", Befehl = "a.exe" }), T("exactly as it was", "genau so zurück"), "a.exe");
        }

        static void Knopftexte()
        {
            Func<string, string> text = l => Fenster.AnwendenText(l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(k => new Posten { K = k.TrimEnd('-'), Loescht = k.EndsWith("-") }).ToList());
            foreach (var x in new[] { new[] { "s:x-", "Delete 1 entry", "1 Eintrag löschen" }, new[] { "s:x- s:y-", "Delete 2 entries", "2 Einträge löschen" }, new[] { "s:x- a:y", "Remove 2 entries", "2 Einträge entfernen" }, new[] { "s:x- s:y", "Apply", "Anwenden" }, new[] { "s:x- p:y", "Apply", "Anwenden" }, new[] { "s:x", "Apply", "Anwenden" } }) Ist(text(x[0]) == T(x[1], x[2]), "Knopf bei „" + x[0] + "“: " + text(x[0]));
            foreach (var x in new[] { new[] { "a:x", "Remove 1 app", "1 App entfernen" }, new[] { "a:x a:y", "Remove 2 apps", "2 Apps entfernen" }, new[] { "d:x", "Remove 1 program", "1 Programm entfernen" }, new[] { "d:x d:y d:z", "Remove 3 programs", "3 Programme entfernen" }, new[] { "a:x d:y", "Remove 2 entries", "2 Einträge entfernen" },
                new[] { "", "Apply", "Anwenden" }, new[] { "p:x", "Apply", "Anwenden" }, new[] { "a:x p:y", "Apply", "Anwenden" }, new[] { "d:x t:y", "Apply", "Anwenden" }, new[] { "c:x", "Apply", "Anwenden" } }) Ist(text(x[0]) == T(x[1], x[2]), "Knopf bei „" + x[0] + "“: " + text(x[0]));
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
            var air = e("{31AFA3D8-EA36-40DE-BA17-94CC616BF8D7}_is1", "AirMirror", "1.0.0", "AirMirror"); var airId = pr.First(p => p[1] == "AirMirror")[0];
            Ist(!bleibt("AirMirror", "1.0.0", "X.Y", new[] { air }) && bleibt("AirMirror", "1.0.0", "X.Y", new[] { e("x", "AirMirror", "1.0.0", "Andere Firma") }), "AirMirror verworfen, ein fremdes AirMirror bleibt");
            var airRel = new GitHub.Release { tag_name = "v1.0.0", assets = new[] { "AirMirror-1.0.0-source.zip", "AirMirror-Setup-1.0.0.exe", "SHA256SUMS.txt" }.Select(n => new GitHub.Datei { name = n, browser_download_url = "https://github.com/nilszh/AirMirror/releases/download/v1.0.0/" + n, digest = "sha256:" + new string('a', 64) }).ToArray() };
            Ist(GitHub.Waehle(airRel, airId).name == "AirMirror-Setup-1.0.0.exe", "AirMirror: der Installer wird gewählt, nicht der Quellcode");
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
            public static volatile Func<string, byte[]> Roh; // für Antworten, die kein Text sind
            public static readonly Liste Gefragt = new Liste(), Verweise = new Liste(); // Pfade und mitgeschickte Referer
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
                        var erste = l.ReadLine(); if (erste == null) return; string kopf; while (!string.IsNullOrEmpty(kopf = l.ReadLine())) if (kopf.StartsWith("Referer:", StringComparison.OrdinalIgnoreCase)) Verweise.Add(kopf.Substring(8).Trim());
                        var pfad = erste.Split(' ')[1]; Gefragt.Add(pfad); var roh = Roh; var b = (roh == null ? null : roh(pfad)) ?? System.Text.Encoding.UTF8.GetBytes(Antworte(pfad)); n.Write(b, 0, b.Length);
                    }
                }
                catch (IOException) { } // Der Aufrufer hat aufgegeben.
            }
        }

        // ---------- Direkt vom Hersteller ----------
        // Eine kleine Windows-Datei, die ihre Signatur von Microsoft in sich trägt.
        static readonly string Signiert = Ausfuehrer.System32(@"drivers\disk.sys");
        static byte[] Binaer(byte[] inhalt, string art = "application/octet-stream") { return System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + art + "\r\nContent-Length: " + inhalt.Length + "\r\nConnection: close\r\n\r\n").Concat(inhalt).ToArray(); }
        static byte[] Gepackt(byte[] b) { using (var m = new MemoryStream()) { using (var g = new System.IO.Compression.GZipStream(m, System.IO.Compression.CompressionMode.Compress)) g.Write(b, 0, b.Length); return m.ToArray(); } }
        static string Summe(byte[] b) { using (var s = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }

        static void Direktes()
        {
            var ids = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).Select(p => p[0]).ToList();
            Ist(ids.Where(Direkt.Ist).OrderBy(x => x).SequenceEqual(Direkt.Quellen.Keys.OrderBy(x => x)) && ids.Count(x => x.StartsWith("direkt:")) == 5, "jede direkte Kennung hat eine Quelle");
            foreach (var x in Direkt.Quellen)
            {
                var q = x.Value; var u = new Uri(q.url); Ist(u.Scheme == "https" && q.hosts.Contains(u.Host) && q.seite.StartsWith("https://") && !string.IsNullOrEmpty(q.firma) && !string.IsNullOrEmpty(q.hersteller), "Quelle vollständig: " + x.Key);
                Ist((q.version == null) == (q.sha256 == null) && (q.version == null || (q.url.Contains(q.version) && Regex.IsMatch(q.sha256, "^[0-9a-f]{64}$"))), "Version, Adresse und Prüfsumme passen zusammen: " + x.Key);
                Ist((q.referer != null) == (x.Key == "direkt:amd-software"), "Referer nur bei AMD: " + x.Key); Ist(Direkt.Details(x.Key).Contains(q.hersteller) && Direkt.Seite(x.Key).IndexOf('«') < 0, "Details: " + x.Key);
            }
            Ist(Direkt.Quellen["direkt:nvidia-app"].sha256 != null && Direkt.Quellen["direkt:amd-software"].sha256 != null, "NVIDIA und AMD mit fester Prüfsumme");
            Ist(Direkt.Stand("direkt:roblox") == T("Always the latest version", "Immer die neueste Version") && Direkt.Stand("direkt:nvidia-app") == "Version 11.0.9.603", "Stand");
            Ist(Winget.Quelle("XPDCJ80KGNRVSS") == "msstore" && Winget.Quelle("9NF8H0H7WMLT") == "msstore" && Winget.Quelle("shinchiro.mpv") == "winget" && Winget.Quelle("7zip.7zip") == "winget", "Store-Kennungen erkannt");
            foreach (var alt in new[] { "https://teamspeak.com/«en|de»/downloads/", "https://mpv.io/installation/", "https://www.roblox.com/download", "https://www.nvidia.com/«en-us|de-de»/software/nvidia-app/", "https://www.amd.com/«en|de»/products/software/adrenalin.html" }) Ist(ids.Contains(Direkt.Heutige("p:" + alt).Substring(2)), "alte Webadresse zugeordnet: " + alt);
            Ist(Direkt.Heutige(null) == null && Direkt.Heutige("p:Git.Git") == "p:Git.Git" && Direkt.Heutige("p:https://example.com") == "p:https://example.com", "anderes bleibt");

            // Erkennen, was installiert ist. „winget“ ist, was WinGet meint.
            Func<string, string, string, ArpEintrag> e = (name, version, firma) => new ArpEintrag { Arp = "x", Name = name, Version = version, Hersteller = firma };
            Func<string, ArpEintrag[], string> da = (winget, alle) => { var i = new HashSet<string>(winget.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase); Erkennung.Korrigiere(i, alle); return string.Join(" ", i.OrderBy(x => x, StringComparer.Ordinal)); };
            const string ts3 = "TeamSpeakSystems.TeamSpeakClient", ts6 = "XPDCJ80KGNRVSS"; var e3 = e("TeamSpeak 3 Client", "3.6.2", "TeamSpeak Systems GmbH"); var e6 = e("TeamSpeak", "6.0.0", "TeamSpeak");
            Ist(da("", new[] { e6 }) == ts6 && da(ts3, new[] { e6 }) == ts6, "TeamSpeak 6 ist nicht TeamSpeak 3"); Ist(da("", new[] { e3 }) == ts3 && da(ts6, new[] { e3 }) == ts3, "TeamSpeak 3 ist nicht TeamSpeak 6"); Ist(da("", new[] { e3, e6 }) == ts3 + " " + ts6, "beide TeamSpeak");
            Ist(da("Git.Git", new[] { e("TeamSpeak", "6.0.0", "Fremd"), e("TeamSpeak", "5.0", "TeamSpeak") }) == "Git.Git", "fremdes TeamSpeak zählt nicht");
            Ist(da("", new[] { e("NVIDIA App 11.0.9.603", "11.0.9.603", "NVIDIA Corporation") }) == "direkt:nvidia-app" && da("", new[] { e("NVIDIA App driver settings", "1.0", "NVIDIA Corporation"), e("NVIDIA MessageBus 3 for NvApp", "3", "NVIDIA Corporation"), e("NVIDIA App 1", "1", null) }) == "", "NVIDIA App erkannt");
            Ist(da("", new[] { e("AMD Software", "2026.04.15", "Advanced Micro Devices, Inc.") }) == "direkt:amd-software" && da("", new[] { e("AMD Chipset Software", "8", "Advanced Micro Devices, Inc.") }) == "", "AMD Software erkannt");
            Ist(da("", new[] { e("Roblox Player", "1", "Roblox Corporation") }) == "direkt:roblox" && da("", new[] { e("Roblox Studio", "1", "Roblox Corporation") }) == "", "Roblox erkannt");
            // Overwolf selbst, nicht CurseForge und nicht die einzelnen Apps. So stehen die Einträge in Windows.
            Func<string, string, string, ArpEintrag> arp = (schluessel, name, firma) => new ArpEintrag { Arp = @"ARP\" + schluessel, Name = name, Version = "1.0", Hersteller = firma };
            var wolf = arp(@"Machine\X86\Overwolf", "Overwolf", "Overwolf Ltd."); var forge = arp(@"User\X64\ca0e291c-abd4-5fc3-b6a0-3d4333eccbd7", "CurseForge 1.341.0-45244", "Overwolf"); var app = arp(@"User\X64\Overwolf_abcdefghijklmnop", "Outplayed", "Overwolf app"); var gleichnamig = arp(@"User\X64\Overwolf_ponmlkjihgfedcba", "Overwolf", "Overwolf app");
            Ist(da("", new[] { wolf }) == "direkt:overwolf" && da("", new[] { wolf, forge, app }) == "direkt:overwolf", "Overwolf erkannt"); Ist(da("Overwolf.CurseForge", new[] { forge, app, gleichnamig }) == "Overwolf.CurseForge" && da("direkt:overwolf", new[] { forge, app, gleichnamig, e("Overwolf", "1", "Fremd"), e("Overwolf", "1", null), e("Overwolf Helper", "1", "Overwolf Ltd.") }) == "", "CurseForge, Apps und Fremdes sind nicht Overwolf");
            var weg3 = Installierte.Liste(new[] { wolf, forge, app }); Ist(string.Join("|", weg3.Select(p => p.Name)) == "CurseForge 1.341.0-45244|Outplayed|Overwolf" && weg3.All(p => !p.Fest && p.Arp.Length == 1) && weg3[2].K == @"d:ARP\Machine\X86\Overwolf" && Winget.EntferneBefehl(weg3[2].Arp[0]) == "uninstall --id \"ARP\\Machine\\X86\\Overwolf\" --exact --silent", "Overwolf einzeln entfernbar");
            // Blitz kommt aus WinGet, also gilt dessen Zuordnung.
            Ist(Winget.Quelle("Blitz.Blitz") == "winget" && !Direkt.Ist("Blitz.Blitz") && da("Blitz.Blitz", new[] { e("Blitz 3.0.41", "3.0.41", "Blitz, Inc.") }) == "Blitz.Blitz" && da("", new[] { wolf }).IndexOf("Blitz") < 0, "Blitz über WinGet");
            Ist(Direkt.Quellen["direkt:overwolf"].version == null && Direkt.Quellen["direkt:overwolf"].firma == "Overwolf Ltd" && Direkt.Details("direkt:overwolf").StartsWith(T("Always the latest version, updates itself afterwards.", "Immer die neueste Version, aktualisiert sich danach selbst.")), "Overwolf ohne feste Version");
            // OP.GG trägt die Version im Namen. Die Fassung über Overwolf und Gleichnamiges zählen nicht.
            var op = arp(@"User\X64\35c3f6f2-9851-552e-9b8e-cd08ef2d1674", "OP.GG 3.5.2", "OP.GG"); var opWolf = arp(@"User\X64\Overwolf_abcdefghijklmnop", "OP.GG", "OP.GG");
            Ist(da("", new[] { op }) == "direkt:opgg" && da("", new[] { e("OP.GG", "3.5.2", "OP.GG Inc.") }) == "direkt:opgg", "OP.GG erkannt");
            Ist(da("direkt:opgg", new[] { opWolf, e("OP.GG", "1", "Fremd"), e("OP.GG", "1", null), e("OP.GG Helper", "1", "OP.GG"), e("OPXGG 3.5.2", "1", "OP.GG") }) == "", "Overwolf-Fassung und Fremdes sind nicht OP.GG");
            Ist(Reste.Kern("OP.GG") == "opgg" && Reste.Brauchbar("opgg") && string.Concat(Reste.Woerter("OP.GG 3.5.2", false)) == "OP.GG", "OP.GG in der Restesuche");

            // Laden und Prüfen. Die Adressen sind die echten, geantwortet wird von diesem PC. Statt eines Starts wird nur gezählt.
            var basis = GitHub.Api; var um = Direkt.Umleitung; var fuehre = GitHub.Fuehre; const string id = "direkt:probe"; var echt = File.ReadAllBytes(Signiert); int starts = 0, code = 0; string gestartet = null; bool gleich = false, gesperrt = false;
            Direkt.Umleitung = u => new Uri(basis + u.Host + u.PathAndQuery); Signatur.Widerruf = false;
            GitHub.Fuehre = d => { starts++; gestartet = d; gleich = File.ReadAllBytes(d).SequenceEqual(echt); try { File.WriteAllText(d, "böse"); } catch (IOException) { gesperrt = true; } return code; };
            Func<Direkt.Quelle> neu = () => Direkt.Quellen[id] = new Direkt.Quelle { hersteller = "Probe", firma = "Microsoft Corporation", version = "1", url = "https://eins.example/a.exe", sha256 = Summe(echt), hosts = new[] { "eins.example", "zwei.example" }, seite = "https://eins.example/" };
            Func<string> lauf = () => { starts = 0; gestartet = null; Ersatz.Gefragt.Clear(); Ersatz.Verweise.Clear(); try { Direkt.Installiere(id, z => { }); return null; } catch (Meldung x) { return x.Message; } };
            Func<int> ordner = () => Directory.GetDirectories(System.IO.Path.GetTempPath(), "wut-*").Count(o => File.Exists(System.IO.Path.Combine(o, "setup.exe"))); var vorher = ordner();
            Action<string, string, string> nein = (was, text, gefragt) => { var m = lauf(); Ist(m != null && m.Contains(text), was + ": " + m); Ist(starts == 0, was + ": nichts gestartet"); Ist(string.Join("|", Ersatz.Gefragt) == gefragt, was + ", gefragt: " + string.Join("|", Ersatz.Gefragt)); Ist(ordner() == vorher, was + ": Datei gelöscht"); };
            Func<int, string, string> weiter = (c, ziel) => Ersatz.Json(c, "", "Location: " + ziel);
            try
            {
                const string a = "/eins.example/a.exe"; var weg = T("no longer offers this file", "bietet diese Datei nicht mehr an"); var signatur = T("signature is missing or not valid", "Signatur fehlt oder ist nicht gültig");
                Ersatz.Roh = p => Binaer(echt); neu(); var r = lauf(); Ist(r == null && starts == 1 && gleich && gesperrt, "geprüfte Datei gestartet und bis dahin gesperrt: " + r); Ist(Ersatz.Verweise.Count == 0, "kein Referer"); Ist(gestartet != null && !Directory.Exists(System.IO.Path.GetDirectoryName(gestartet)), "Ordner danach weg");
                neu().sha256 = null; Ist(lauf() == null && starts == 1, "ohne feste Prüfsumme zählt die Signatur");
                code = 3010; Ist(lauf() == null, "Neustart nötig ist kein Fehler"); code = 2; r = lauf(); Ist(r != null && r.Contains("2") && starts == 1 && !Directory.Exists(System.IO.Path.GetDirectoryName(gestartet)), "Abbruch im Installer gemeldet: " + r); code = 0;

                neu().sha256 = new string('0', 64); nein("falsche Prüfsumme", T("checksum does not match", "Prüfsumme stimmt nicht"), a);
                neu().firma = "Microsoft"; nein("falscher Unterzeichner", "Microsoft Corporation", a); neu().firma = "microsoft corporation"; nein("Unterzeichner genau verglichen", "Microsoft Corporation", a);
                var kaputt = (byte[])echt.Clone(); kaputt[kaputt.Length / 3] ^= 1; Ersatz.Roh = p => Binaer(kaputt); neu().sha256 = Summe(kaputt); nein("veränderte Datei", signatur, a); neu().sha256 = null; nein("veränderte Datei ohne feste Prüfsumme", signatur, a);
                var ohne = File.ReadAllBytes(System.Reflection.Assembly.GetExecutingAssembly().Location); Ersatz.Roh = p => Binaer(ohne); neu().sha256 = Summe(ohne); nein("Datei ohne Signatur", signatur, a);

                Ersatz.Roh = null; foreach (var c in new[] { 404, 403, 410, 500 }) { var k = c; Ersatz.Antworte = p => Ersatz.Json(k, "nein"); neu(); nein("Antwort " + c, "HTTP " + c, a); Ist(lauf().Contains(weg), "verständlich bei " + c); }
                Ersatz.Roh = p => Binaer(System.Text.Encoding.UTF8.GetBytes("<html>"), "text/html; charset=utf-8"); neu(); nein("Hilfeseite statt Datei", weg, a); Ersatz.Roh = null;
                neu().url = "https://fremd.example/a.exe"; nein("falscher Host", "fremd.example", ""); neu().url = "http://eins.example/a.exe"; nein("ohne https", "http://eins.example", "");
                foreach (var ziel in new[] { "https://fremd.example/a.exe", "//fremd.example/a.exe", "http://zwei.example/a.exe", "https://zwei.example:444/a.exe", "https://zwei.example@fremd.example/a.exe", "https://x@zwei.example/a.exe", "https://zwei.example.fremd.example/a.exe", "file:///C:/Windows/notepad.exe" }) { var z = ziel; Ersatz.Antworte = p => weiter(302, z); neu(); nein("Weiterleitung auf " + z, weg, a); }
                Ersatz.Antworte = p => weiter(302, "/a.exe"); neu(); nein("endlose Weiterleitung", weg, string.Join("|", Enumerable.Repeat(a, 6)));
                Ersatz.Antworte = p => weiter(301, "https://zwei.example/b.exe"); Ersatz.Roh = p => p == "/zwei.example/b.exe" ? Binaer(echt) : null; neu(); r = lauf(); Ist(r == null && starts == 1 && string.Join("|", Ersatz.Gefragt) == a + "|/zwei.example/b.exe", "erlaubte Weiterleitung: " + r);
                Ersatz.Roh = null; Direkt.Umleitung = u => new Uri("http://127.0.0.1:1/"); neu(); nein("kein Netz", T("can't be reached", "nicht erreichbar"), ""); Direkt.Umleitung = u => new Uri(basis + u.Host + u.PathAndQuery);

                // Gepackte Antworten, wie Overwolf sie immer schickt. Es zählen die entpackten Daten.
                Func<byte[], string, long, byte[]> roh = (b, art, laenge) => System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\n" + (art == null ? "" : "Content-Encoding: " + art + "\r\n") + (laenge < 0 ? "" : "Content-Length: " + laenge + "\r\n") + "Connection: close\r\n\r\n").Concat(b).ToArray();
                var klein = Gepackt(echt); Ist(klein.Length < echt.Length, "Probe ist gepackt kleiner"); var zeilen = new List<string>(); var ziel2 = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-test-" + Guid.NewGuid().ToString("N"));
                foreach (var art in new[] { "gzip", "GZIP", "x-gzip" }) { var k = art; Ersatz.Roh = p => roh(klein, k, klein.Length); neu(); r = lauf(); Ist(r == null && starts == 1 && gleich, "gepackte Antwort (" + art + ") entpackt, Prüfsumme und Signatur stimmen: " + r); }
                Ersatz.Roh = p => roh(klein, "gzip", -1); neu(); r = lauf(); Ist(r == null && starts == 1 && gleich, "gepackt ohne Größenangabe: " + r);
                Ersatz.Roh = p => roh(echt, "identity", echt.Length); neu(); r = lauf(); Ist(r == null && starts == 1 && gleich, "ungepackt mit identity: " + r);
                Ersatz.Roh = p => roh(klein, null, klein.Length); neu().sha256 = null; nein("gepackt, aber nicht angekündigt", signatur, a);
                Ersatz.Roh = p => roh(klein, "gzip", klein.Length); neu().sha256 = Summe(klein); nein("Prüfsumme der gepackten Daten zählt nicht", T("checksum does not match", "Prüfsumme stimmt nicht"), a); neu().firma = "Fremd"; nein("gepackt, falscher Unterzeichner", "Microsoft Corporation", a);
                var kaputtKlein = Gepackt(kaputt); Ersatz.Roh = p => roh(kaputtKlein, "gzip", kaputtKlein.Length); neu().sha256 = null; nein("gepackt, veränderte Datei", signatur, a);

                // Fortschritt: nie über 100 %, und die gepackte Größe steht nicht als Dateigröße da.
                Func<List<int>> prozent = () => zeilen.Select(z => int.Parse(Regex.Match(z, @"(\d+) ?%").Groups[1].Value)).ToList();
                foreach (var pack in new[] { true, false })
                {
                    // Gut packbar vorn, nicht packbar hinten: So laufen gepackte und entpackte Menge weit auseinander.
                    var viel = new byte[3000000]; var zufall = new byte[600000]; new Random(7).NextBytes(zufall); zufall.CopyTo(viel, viel.Length - zufall.Length); var b = pack ? Gepackt(viel) : viel; Ersatz.Roh = p => roh(b, pack ? "gzip" : null, b.Length); zeilen.Clear();
                    try { Direkt.Lade(neu(), ziel2, zeilen.Add); Ist(File.ReadAllBytes(ziel2).SequenceEqual(viel), "Inhalt stimmt, gepackt: " + pack); } finally { File.Delete(ziel2); }
                    var w = prozent(); Ist(w.Count > 1 && w.All(x => x >= 0 && x <= 100) && w.Last() == 100 && w.Zip(w.Skip(1), (x, y) => x < y).All(x => x), "Fortschritt steigt bis 100 %, gepackt: " + pack + ": " + string.Join(" ", w));
                    Ist(zeilen.All(z => z.EndsWith(Fenster.Groesse(viel.Length)) == !pack && (!pack || !z.Contains("B"))), "Größe nur, wenn sie stimmt, gepackt: " + pack + ": " + zeilen.Last());
                }

                // Zu groß: Der Download endet an der Grenze, statt die Platte zu füllen.
                var grenze = Direkt.Grenze; Ist(grenze > 400L << 20, "Platz für die echten Installer");
                try
                {
                    var bombe = Gepackt(new byte[20000000]); Direkt.Grenze = 1000000; var zuGross = T("is larger than", "ist größer als"); Ist(bombe.Length < 100000, "winzig gepackt");
                    foreach (var laenge in new[] { bombe.Length, -1 }) { var n = laenge; Ersatz.Roh = p => roh(bombe, "gzip", n); neu(); nein("zu große entpackte Datei", zuGross, a); }
                    try { Direkt.Lade(neu(), ziel2, z => { }); Ist(false, "zu groß geladen"); } catch (Meldung x) { Ist(x.Message.Contains(zuGross) && new FileInfo(ziel2).Length <= Direkt.Grenze, "an der Grenze abgebrochen: " + new FileInfo(ziel2).Length); } finally { File.Delete(ziel2); }
                    Ersatz.Roh = p => Binaer(new byte[1000001]); neu(); nein("zu große ungepackte Datei", zuGross, a);
                    Direkt.Grenze = echt.Length; Ersatz.Roh = p => roh(klein, "gzip", klein.Length); neu(); Ist(lauf() == null && starts == 1, "genau an der Grenze erlaubt"); Direkt.Grenze--; neu(); nein("ein Byte zu viel", zuGross, a);
                }
                finally { Direkt.Grenze = grenze; }

                // Abgebrochen oder beschädigt. Ohne Prüfsumme und mit passender Länge fällt es nur beim Entpacken auf.
                var halb = T("incomplete or damaged", "unvollständig oder beschädigt");
                foreach (var rest in new[] { klein.Length - 1, klein.Length - 4, klein.Length - 8, klein.Length - 9, klein.Length / 2, 12, 5, 0 }) foreach (var laenge in new[] { rest, -1 })
                    { var teil = klein.Take(rest).ToArray(); var n = laenge; Ersatz.Roh = p => roh(teil, "gzip", n); neu().sha256 = null; nein("abgebrochen nach " + rest + " von " + klein.Length + ", Länge " + laenge, halb, a); }
                { var teil = klein.Take(klein.Length / 2).ToArray(); Ersatz.Roh = p => roh(teil, "gzip", klein.Length); neu().sha256 = null; nein("Verbindung bricht ab", "", a); }
                Ersatz.Roh = p => roh(echt, "gzip", echt.Length); neu().sha256 = null; nein("als gepackt angekündigt, ist es aber nicht", halb, a);
                var falsch = (byte[])klein.Clone(); falsch[klein.Length - 6] ^= 1; Ersatz.Roh = p => roh(falsch, "gzip", falsch.Length); neu().sha256 = null; nein("falsche Summe im gepackten Teil", halb, a);

                // Der Weg von Overwolf: Weiterleitung auf demselben Host, dann gepackt. Unterschrieben haben muss Overwolf.
                const string ow = "direkt:overwolf"; var oq = Direkt.Quellen[ow]; var ofirma = oq.firma; const string owDatei = "/download.overwolf.com/installer/prod/0a1b/OverwolfInstaller.exe"; Ersatz.Antworte = p => weiter(302, "https://download.overwolf.com/installer/prod/0a1b/OverwolfInstaller.exe"); Ersatz.Roh = p => p == owDatei ? roh(klein, "gzip", klein.Length) : null;
                Func<string> owLauf = () => { starts = 0; Ersatz.Gefragt.Clear(); try { Direkt.Installiere(ow, z => { }); return null; } catch (Meldung x) { return x.Message; } };
                r = owLauf(); Ist(r != null && r.Contains("Microsoft Corporation") && r.Contains("Overwolf Ltd") && starts == 0, "Overwolf nur mit eigener Signatur: " + r);
                try { oq.firma = "Microsoft Corporation"; r = owLauf(); Ist(r == null && starts == 1 && gleich && string.Join("|", Ersatz.Gefragt) == "/download.overwolf.com/install/Download|" + owDatei, "Overwolf geladen: " + r + " " + string.Join("|", Ersatz.Gefragt)); } finally { oq.firma = ofirma; }
                Ersatz.Roh = null;

                // Der Weg von OP.GG: von op.gg auf den Download-Host, mit echten Leerzeichen in der Weiterleitung.
                var pq = Direkt.Quellen["direkt:opgg"]; var pfirma = pq.firma; const string opDatei = "/desktop-patch.op.gg/update/general/OP.GG%20Setup%203.5.2.exe"; Ersatz.Antworte = p => weiter(302, "https://desktop-patch.op.gg/update/general/OP.GG Setup 3.5.2.exe"); Ersatz.Roh = p => p == opDatei ? Binaer(echt) : null;
                Func<string> opLauf = () => { starts = 0; Ersatz.Gefragt.Clear(); try { Direkt.Installiere("direkt:opgg", z => { }); return null; } catch (Meldung x) { return x.Message; } };
                r = opLauf(); Ist(r != null && r.Contains("Microsoft Corporation") && r.Contains("OP.GG") && starts == 0, "OP.GG nur mit eigener Signatur: " + r);
                try { pq.firma = "Microsoft Corporation"; r = opLauf(); Ist(r == null && starts == 1 && gleich && string.Join("|", Ersatz.Gefragt) == "/op.gg/desktop/download/latest|" + opDatei, "OP.GG geladen: " + r + " " + string.Join("|", Ersatz.Gefragt)); } finally { pq.firma = pfirma; }
                Ersatz.Roh = null;

                // Die echten Einträge: Nur AMD bekommt den Referer. Fehlt die Datei, leitet AMD auf eine Hilfeseite um.
                Ersatz.Antworte = p => weiter(302, "https://www.amd.com/en/resources/support-articles/faqs/download-incomplete.html");
                foreach (var x in new[] { "direkt:nvidia-app", "direkt:amd-software", "direkt:roblox", "direkt:overwolf", "direkt:opgg" }) { Ersatz.Verweise.Clear(); Ersatz.Gefragt.Clear(); starts = 0; r = null; try { Direkt.Installiere(x, z => { }); } catch (Meldung y) { r = y.Message; } Ist(r != null && r.Contains("www.amd.com") && starts == 0 && Ersatz.Gefragt.Count == 1, "fremde Hilfeseite: " + x + ": " + r); Ist(string.Join("|", Ersatz.Verweise) == (x == "direkt:amd-software" ? "https://www.amd.com/" : ""), "Referer: " + x + " " + string.Join("|", Ersatz.Verweise)); }
            }
            finally { Direkt.Quellen.Remove(id); Direkt.Umleitung = um; GitHub.Fuehre = fuehre; Signatur.Widerruf = true; Ersatz.Roh = null; Ersatz.Antworte = Ersatz.Standard; }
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

        // ---------- Autostart ----------
        // Nur Probe-Schlüssel und Probe-Ordner. Der echte Autostart wird hier nie geändert.
        static AutostartOrt[] ProbeOrte(string basis, string ordner)
        {
            return new[] { new AutostartOrt { Pfad = basis + @"\Run", Freigabe = basis + @"\Frei\Run", Quelle = () => T("Only for you", "Nur für dich") }, new AutostartOrt { Ordner = ordner, Freigabe = basis + @"\Frei\StartupFolder", Quelle = () => T("Startup folder", "Autostart-Ordner") } };
        }
        static void Verknuepfe(string datei, string ziel, string argumente = "")
        {
            var t = Type.GetTypeFromProgID("WScript.Shell"); var sh = Activator.CreateInstance(t); var ruf = System.Reflection.BindingFlags.InvokeMethod; var setz = System.Reflection.BindingFlags.SetProperty;
            var l = t.InvokeMember("CreateShortcut", ruf, null, sh, new object[] { datei }); l.GetType().InvokeMember("TargetPath", setz, null, l, new object[] { ziel }); l.GetType().InvokeMember("Arguments", setz, null, l, new object[] { argumente }); l.GetType().InvokeMember("Save", ruf, null, l, null);
        }
        // Eine Verknüpfung von Hand: „netz“ mit Freigabe statt Pfad, „umgebung“ mit einem Pfad samt Variable.
        static byte[] Link(int merkmale, string netz = null, string umgebung = null)
        {
            var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(76); w.Write(new Guid("00021401-0000-0000-C000-000000000046").ToByteArray()); w.Write(merkmale | (netz != null ? 2 : 0) | (umgebung != null ? 0x200 : 0)); w.Write(new byte[52]);
            if (netz != null) { var n = System.Text.Encoding.Default.GetBytes(netz + "\0"); w.Write(28 + 20 + n.Length); w.Write(28); w.Write(2); w.Write(0); w.Write(0); w.Write(28); w.Write(0); w.Write(new byte[20]); w.Write(n); }
            if (umgebung != null) { w.Write(788); w.Write(0xA0000001); w.Write(new byte[260]); var u = new byte[520]; System.Text.Encoding.Unicode.GetBytes(umgebung).CopyTo(u, 0); w.Write(u); }
            w.Write(0); return m.ToArray();
        }

        static void Startpruefung()
        {
            var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut start " + Guid.NewGuid().ToString("N")); var tief = o + @"\Mein Programm (x86)"; Directory.CreateDirectory(tief); var exe = tief + @"\Probe App.exe"; var weg = tief + @"\Fehlt hier.exe";
            foreach (var x in new[] { exe, tief + @"\ohne.cmd", tief + @"\bib liothek.dll", tief + @"\skript.ps1", tief + @"\skript.vbs" }) File.WriteAllText(x, "x");
            Action<string, Befund, string> ist = (b, soll, was) => { var p = Autostart.Befehl(b); Ist(p.Stand == soll && (soll == Befund.Gut) == (p.Grund == null) && (soll != Befund.Gut || File.Exists(p.Exe) || Directory.Exists(p.Exe)), "Autostart, " + was + ": " + p.Stand + (p.Grund == null ? "" : ", " + p.Grund())); };
            Action<string, string> gut = (b, was) => ist(b, Befund.Gut, was), defekt = (b, was) => ist(b, Befund.Defekt, was), offen = (b, was) => ist(b, Befund.Offen, was);
            var frei = "ZYXWVUTSRQPONMLKJIHGFED".First(c => new DriveInfo(c.ToString()).DriveType == DriveType.NoRootDirectory);
            try
            {
                // Schreibweisen
                gut("\"" + exe + "\"", "mit Anführungszeichen"); gut("\"" + exe + "\" --leise \"C:\\gibt es nicht\"", "mit Argumenten"); gut(exe, "Leerzeichen ohne Anführungszeichen"); gut(exe + " --leise /x:\"a b\" http://probe", "ohne Anführungszeichen mit Argumenten"); gut("  " + exe + "  ", "Leerraum außen"); gut(exe.Replace('\\', '/'), "Schrägstriche"); gut(exe.ToUpperInvariant() + "/hintergrund", "Argument direkt dahinter"); gut(tief + @"\ohne", "ohne Endung"); gut("\"" + exe, "Anführungszeichen nicht geschlossen"); gut("\"" + exe + " -x\"", "Argument in den Anführungszeichen"); gut(tief, "Ordner"); gut(@"\\?\" + exe, "langer Pfad");
                Ist(Autostart.Befehl("\"" + exe + "\" -x").Exe == exe && Autostart.Befehl(exe + " -x").Exe == exe, "Pfad aus Befehl");
                defekt("\"" + weg + "\" -x", "Datei fehlt"); defekt(weg + " -x", "Datei fehlt, ohne Anführungszeichen"); defekt(tief + @"\fehlt.exe /a:b", "Ordner auf dem Weg ist kein Fund"); defekt(o + @"\nichts\da\x.exe", "ganzer Ordner fehlt"); Ist(Autostart.Befehl(weg + " -x").Grund() == T("File not found: ", "Datei nicht gefunden: ") + weg, "Grund nennt nur die Datei");
                foreach (var b in new[] { "", "   ", "\"\"", " \" \" ", null }) defekt(b, "leer");
                // Umgebungsvariablen
                Environment.SetEnvironmentVariable("WUTPROBE", tief); gut(@"%WUTPROBE%\Probe App.exe -x", "Variable"); gut("\"%wutprobe%\\Probe App.exe\"", "Variable in Anführungszeichen"); defekt(@"%WUTPROBE%\weg.exe", "Variable, Datei fehlt"); offen(@"%WUTGIBTSNICHT%\x.exe", "unbekannte Variable"); offen(@"C:\%WUTGIBTSNICHT%\x.exe", "unbekannte Variable mitten im Pfad");
                // Nur ein Name
                foreach (var b in new[] { "notepad.exe", "notepad", "NOTEPAD.EXE C:\\x.txt", "\"notepad.exe\" -x", "explorer.exe shell:AppsFolder\\Probe_1!App", "rundll32", "cmd", "powershell" }) gut(b, "nur Name " + b);
                var alt = Environment.GetEnvironmentVariable("PATH"); try { Environment.SetEnvironmentVariable("PATH", alt + ";" + tief); gut("\"Probe App.exe\" -x", "Suchpfad"); gut("ohne /x", "Suchpfad ohne Endung"); Environment.SetEnvironmentVariable("PATH", alt + @";\\wut-probe.invalid\x"); offen("wut-gibt-es-nicht.exe", "Netzwerk im Suchpfad"); } finally { Environment.SetEnvironmentVariable("PATH", alt); }
                var name = Autostart.Befehl("wut-gibt-es-nicht.exe -x"); Ist(name.Stand != Befund.Gut && name.Grund().Contains("wut-gibt-es-nicht.exe"), "unbekannter Name nicht gut");
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths")) foreach (var n in k.GetSubKeyNames()) { var v = Registrierung.Lies(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + n, "") as string; if (v == null || !File.Exists(Environment.ExpandEnvironmentVariables(v).Trim('"'))) continue; gut(n + " -x", "App Paths"); break; }
                // Programme, die nur ein anderes starten
                gut("rundll32.exe \"" + tief + "\\bib liothek.dll\",Start 1", "rundll32"); gut("rundll32 " + tief + @"\bib liothek.dll,Start", "rundll32 ohne Anführungszeichen"); gut("rundll32.exe shell32.dll,Control_RunDLL", "rundll32 mit Namen"); defekt(@"%windir%\system32\rundll32.exe " + tief + @"\weg.dll,Start", "rundll32, dll fehlt"); gut("rundll32.exe " + tief + @"\weg,Start", "rundll32, nicht sicher bestimmbar");
                gut("cmd /c \"" + tief + "\\ohne.cmd\"", "cmd"); gut("cmd.exe /d /c start \"\" /min \"" + exe + "\" -x", "cmd start"); defekt("cmd /c start \"\" \"" + weg + "\"", "cmd start, Datei fehlt"); defekt("cmd.exe /q /c \"\"" + weg + "\" -x\"", "cmd, Datei fehlt"); foreach (var b in new[] { "cmd /c del \"" + weg + "\"", "cmd /c \"" + weg + "\" & echo x", "cmd /c if exist " + weg + " echo", "cmd /k", "cmd /c start \"" + weg + "\"" }) gut(b, "cmd, nicht sicher bestimmbar");
                gut("powershell -NoProfile -ExecutionPolicy Bypass -File \"" + tief + "\\skript.ps1\" -a", "PowerShell"); defekt("powershell.exe -WindowStyle Hidden -ExecutionPolicy Bypass -File " + tief + @"\weg.ps1", "PowerShell, Skript fehlt"); gut("powershell -Command \"& '" + weg + "' -File C:\\weg.ps1\"", "PowerShell mit Befehl"); gut("powershell -File skript.ps1", "PowerShell, relativer Pfad"); gut("wscript.exe //B \"" + tief + "\\skript.vbs\"", "wscript"); defekt("wscript //B //Nologo \"" + tief + "\\weg.vbs\"", "wscript, Skript fehlt"); offen("wscript \"" + frei + ":\\x.vbs\"", "wscript auf fehlendem Laufwerk");
                // 32 und 64 Bit: Was nur im anderen Ordner liegt, gilt nie als defekt.
                var s64 = Environment.SystemDirectory; var s32 = Environment.GetFolderPath(Environment.SpecialFolder.SystemX86); Func<string, string, string> nur = (a, b) => System.IO.Path.GetFileName(Directory.GetFiles(a, "*.exe").First(x => !File.Exists(b + "\\" + System.IO.Path.GetFileName(x))));
                gut("\"" + s64 + "\\" + nur(s64, s32) + "\"", "System32 nicht umgeleitet"); gut(s32 + "\\" + nur(s32, s64), "SysWOW64"); offen("\"" + s64 + "\\" + nur(s32, s64) + "\"", "nur in SysWOW64"); offen(s32 + "\\" + nur(s64, s32), "nur in System32"); offen(@"%windir%\Sysnative\notepad.exe", "Sysnative"); defekt(s64 + @"\wut-gibt-es-nicht.exe", "in keinem Systemordner");
                var p32 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86); var p64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); var datei = Directory.GetDirectories(p32).SelectMany(x => { try { return Directory.GetFiles(x, "*.exe", SearchOption.AllDirectories); } catch (UnauthorizedAccessException) { return new string[0]; } }).FirstOrDefault(x => !File.Exists(p64 + x.Substring(p32.Length)));
                if (datei != null) offen("\"%ProgramFiles%" + datei.Substring(p32.Length) + "\"", "%ProgramFiles% aus einem 32-Bit-Programm");
                // Store und Adressen
                foreach (var b in new[] { "shell:AppsFolder\\Probe_1!App", "ms-settings:about", "probe://start?a=b", "https://example.org/a b" }) offen(b, "Adresse"); var alias = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\Microsoft\WindowsApps"; foreach (var x in Directory.Exists(alias) ? Directory.GetFiles(alias, "*.exe").Take(2) : new string[0]) gut("\"" + x + "\" -x", "Ausführungsalias");
                // Netzwerk, fehlendes Laufwerk, unvollständig, kein Zugriff, Umleitung
                var uhr = System.Diagnostics.Stopwatch.StartNew(); offen(@"\\wut-probe.invalid\freigabe\x.exe -a", "Netzwerkpfad"); offen("\"\\\\wut-probe.invalid\\frei gabe\\x.exe\"", "Netzwerkpfad in Anführungszeichen"); offen(@"\\?\UNC\wut-probe.invalid\x\x.exe", "langer Netzwerkpfad"); Ist(uhr.ElapsedMilliseconds < 500, "Netzwerkpfade werden nicht angefasst: " + uhr.ElapsedMilliseconds + " ms");
                offen(frei + @":\Programme\x.exe", "Laufwerk fehlt"); offen("\"" + frei + ":\\x y\\x.exe\" -a", "Laufwerk fehlt, mit Anführungszeichen"); offen(@"ordner\x.exe", "relativer Pfad"); offen(@"C:x.exe", "Pfad ohne Wurzel"); offen(@"\x\y.exe", "Pfad ohne Laufwerk");
                Directory.CreateDirectory(o + @"\ziel"); Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c mklink /J \"" + o + "\\link\" \"" + o + "\\ziel\"", null).Code == 0, "Verknüpfung angelegt"); Directory.Delete(o + @"\ziel"); offen("\"" + o + "\\link\\x.exe\"", "Ordner zeigt woandershin");
                var zu = o + @"\zu"; Directory.CreateDirectory(zu + @"\innen"); var regel = new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier("S-1-1-0"), System.Security.AccessControl.FileSystemRights.ReadAndExecute, System.Security.AccessControl.AccessControlType.Deny); var sperre = Directory.GetAccessControl(zu + @"\innen"); sperre.AddAccessRule(regel); Directory.SetAccessControl(zu + @"\innen", sperre);
                try { var p = Autostart.Befehl("\"" + zu + "\\innen\\x.exe\""); Ist(p.Stand != Befund.Gut, "gesperrter Ordner nicht gut"); File.WriteAllText(o + @"\gesperrt.lnk", "x"); using (new FileStream(o + @"\gesperrt.lnk", FileMode.Open, FileAccess.Read, FileShare.None)) Ist(Autostart.Pruefe(new AutostartEintrag { Name = "gesperrt.lnk", Datei = o + @"\gesperrt.lnk" }).Stand == Befund.Offen, "gesperrte Datei nicht prüfbar"); } finally { sperre.RemoveAccessRule(regel); Directory.SetAccessControl(zu + @"\innen", sperre); }

                // Verknüpfungen, einmal von Windows angelegt und einmal von Hand.
                Func<string, Pruefung> link = x => Autostart.Pruefe(new AutostartEintrag { Name = x, Datei = o + "\\" + x }); Action<string, Befund, string> lnk = (x, soll, was) => { var p = link(x); Ist(p.Stand == soll, "Verknüpfung, " + was + ": " + p.Stand + (p.Grund == null ? "" : ", " + p.Grund())); };
                var um = tief + @"\Größe ß.exe"; File.WriteAllText(um, "x"); File.WriteAllText(weg, "x"); Verknuepfe(o + @"\a.lnk", exe, "-x"); Verknuepfe(o + @"\b.lnk", um); Verknuepfe(o + @"\c.lnk", weg); Verknuepfe(o + @"\d.lnk", tief); Verknuepfe(o + @"\e.lnk", Ausfuehrer.System32("wscript.exe"), "\"" + tief + "\\weg.vbs\""); lnk("c.lnk", Befund.Gut, "Ziel da"); File.Delete(weg);
                lnk("a.lnk", Befund.Gut, "Ziel mit Leerzeichen"); lnk("b.lnk", Befund.Gut, "Ziel mit Umlauten"); lnk("c.lnk", Befund.Defekt, "Ziel fehlt"); lnk("d.lnk", Befund.Gut, "Ordner"); lnk("e.lnk", Befund.Defekt, "Skript dahinter fehlt"); Ist(link("c.lnk").Grund() == T("The target of the shortcut is missing: ", "Das Ziel der Verknüpfung fehlt: ") + weg, "Grund nennt das Ziel: " + link("c.lnk").Grund());
                File.WriteAllBytes(o + @"\f.lnk", new byte[0]); lnk("f.lnk", Befund.Defekt, "leer"); File.WriteAllText(o + @"\g.lnk", new string('x', 200)); lnk("g.lnk", Befund.Defekt, "keine Verknüpfung"); File.WriteAllBytes(o + @"\h.lnk", File.ReadAllBytes(o + @"\c.lnk").Take(90).ToArray()); lnk("h.lnk", Befund.Offen, "abgeschnitten");
                Func<byte[], Befund> roh = b => Autostart.Verweis(b).Stand; Ist(roh(Link(0)) == Befund.Offen, "Verknüpfung ohne Dateiziel"); Ist(roh(Link(0x1000, null, @"C:\wut-weg\x.exe")) == Befund.Offen, "Verknüpfung von Windows Installer"); Ist(roh(Link(0, @"\\wut-probe.invalid\x")) == Befund.Offen, "Verknüpfung ins Netzwerk"); Ist(roh(Link(0, null, @"%WUTPROBE%\Probe App.exe")) == Befund.Gut && roh(Link(0, null, @"%WUTPROBE%\weg.exe")) == Befund.Defekt && roh(Link(0, null, @"%WUTNICHT%\x.exe")) == Befund.Offen && roh(Link(0, null, frei + @":\x.exe")) == Befund.Offen, "Verknüpfung mit Variable");
            }
            finally { Environment.SetEnvironmentVariable("WUTPROBE", null); if (Directory.Exists(o + @"\link")) Directory.Delete(o + @"\link"); Directory.Delete(o, true); }
        }

        static void Startloeschen()
        {
            var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-" + Guid.NewGuid().ToString("N")); var ordner = o + @"\Startup"; Directory.CreateDirectory(ordner); var ablage = Autostart.Ablage; Autostart.Ablage = o + @"\Ablage"; var s = B + @"\Start"; var run = s + @"\Run"; var frei = s + @"\Frei\Run"; var freiO = s + @"\Frei\StartupFolder";
            Func<List<AutostartEintrag>> lies = () => Autostart.Lies(ProbeOrte(s, ordner)); Func<string, AutostartEintrag> e = n => lies().FirstOrDefault(x => x.Name == n); Func<Action, string> fehler = a => { try { a(); return null; } catch (InvalidOperationException x) { return x.Message; } };
            Func<string, string, string> roh = (p, n) => { var r = Registrierung.LiesRoh(p, n); return r == null ? null : r.Stempel; };
            try
            {
                var prog = o + @"\Programm.exe"; File.WriteAllText(prog, "x"); Registrierung.Schreib(run, "Gut", "\"" + prog + "\" -x", RegistryValueKind.String); Registrierung.Schreib(run, "Weg", @"%TEMP%\wut-gibt-es-nicht\x.exe", RegistryValueKind.ExpandString); Registrierung.Schreib(run, "Leer", "", RegistryValueKind.String); Registrierung.Schreib(run, "Zahl", 7, RegistryValueKind.DWord); Registrierung.Schreib(run, "Netz", @"\\wut-probe.invalid\x\x.exe", RegistryValueKind.String); Registrierung.Schreib(run, "Mehrere", new[] { "a", "b" }, RegistryValueKind.MultiString);
                // Krumme Bytes: ungerade Länge, kein Ende, Rest hinter dem Ende.
                var krumm = new RohWert { Art = 2, Daten = System.Text.Encoding.Unicode.GetBytes(@"%TEMP%\wut-weg\y.exe" + "\0Rest").Concat(new byte[] { 65 }).ToArray() }; Registrierung.SchreibRoh(run, "Krumm", krumm); Registrierung.Schreib(frei, "Weg", Autostart.Wert(false), RegistryValueKind.Binary); Registrierung.Schreib(frei, "Fremd", new byte[] { 2 }, RegistryValueKind.Binary);
                File.WriteAllText(ordner + @"\desktop.ini", "x"); File.WriteAllText(ordner + @"\Notiz.txt", "Inhalt"); File.WriteAllText(o + @"\Ziel.exe", "x"); Verknuepfe(ordner + @"\Kaputt.lnk", o + @"\Ziel.exe"); File.Delete(o + @"\Ziel.exe");
                var l = lies(); Func<Befund, string> mit = b => string.Join(" ", l.Where(x => x.Stand == b).Select(x => x.Name)); Ist(mit(Befund.Gut) == "Gut Notiz.txt" && mit(Befund.Defekt) == "Kaputt.lnk Krumm Leer Weg Zahl" && mit(Befund.Offen) == "Mehrere Netz", "Einträge erkannt: " + mit(Befund.Gut) + " / " + mit(Befund.Defekt) + " / " + mit(Befund.Offen)); Ist(!e("Weg").An && e("Gut").An && e("Krumm").Befehl == @"%TEMP%\wut-weg\y.exe", "An, Aus und Befehl");
                Ist(l.All(x => x.Name.Length > 0), "Standardwert ohne Inhalt fehlt"); Registrierung.Schreib(run, "", prog, RegistryValueKind.String); Ist(e("") == null, "intakter Standardwert wie bisher nicht gezeigt"); Registrierung.Schreib(run, "", @"C:\wut-weg\x.exe", RegistryValueKind.String); Ist(e("") != null && e("").Defekt && e("").Anzeige == T("(Default)", "(Standard)"), "defekter Standardwert gezeigt"); Autostart.Loesche(e(""), "s0"); Ist(e("") == null && roh(run, "") == null, "Standardwert gelöscht");

                // Löschen und zurückholen: genau dieser Wert, Bytes und Schalter unverändert.
                foreach (var n in new[] { "Weg", "Krumm", "Leer", "Zahl", "Gut", "Mehrere" })
                {
                    var vorher = Inhalt(run); var vorFrei = Inhalt(frei); var w = roh(run, n); Autostart.Loesche(e(n), "s1"); Ist(roh(run, n) == null && roh(frei, n) == null && File.Exists(prog), "gelöscht: " + n); Ist(Inhalt(run) != vorher && Inhalt(run).Split('\n').Length < vorher.Split('\n').Length && roh(frei, "Fremd") != null, "nur dieser Eintrag: " + n);
                    Autostart.Hole("s1"); Ist(roh(run, n) == w && Inhalt(run) == vorher && Inhalt(frei) == vorFrei, "genau so zurück: " + n); Ist(Autostart.Gesichert("s1") == null && fehler(() => Autostart.Hole("s1")) != null, "Sicherung verbraucht: " + n);
                }
                // Nur den Schlüssel leeren, nie entfernen.
                Registrierung.Schreib(s + @"\Allein", "Eins", "", RegistryValueKind.String); Autostart.Loesche(Autostart.Lies(new[] { new AutostartOrt { Pfad = s + @"\Allein", Freigabe = s + @"\AlleinFrei", Quelle = () => "" } }).Single(), "s2"); Ist(Registrierung.Gibt(s + @"\Allein") && !Registrierung.Gibt(s + @"\AlleinFrei"), "Schlüssel bleibt, nichts Neues angelegt"); Autostart.Hole("s2"); Ist((string)Registrierung.Lies(s + @"\Allein", "Eins") == "" && !Registrierung.Gibt(s + @"\AlleinFrei"), "letzter Eintrag zurück");

                // Geändert, verschwunden, wieder in Ordnung: abbrechen.
                var alt = e("Weg"); Registrierung.Schreib(run, "Weg", @"%TEMP%\wut-gibt-es-nicht\x.exe", RegistryValueKind.String); var m = fehler(() => Autostart.Loesche(alt, "s3")); Ist(m != null && m.Contains(T("has changed in the meantime", "hat sich inzwischen geändert")) && Registrierung.Lies(run, "Weg") != null && Autostart.Gesichert("s3") == null, "anderer Typ gilt als geändert: " + m); Registrierung.Schreib(run, "Weg", @"%TEMP%\wut-gibt-es-nicht\x.exe", RegistryValueKind.ExpandString);
                alt = e("Leer"); Registrierung.Schreib(run, "Leer", prog, RegistryValueKind.String); Ist(fehler(() => Autostart.Loesche(alt, "s3")) != null && (string)Registrierung.Lies(run, "Leer") == prog, "geänderter Befehl bleibt"); alt = e("Leer"); Registrierung.LoescheWert(run, "Leer"); m = fehler(() => Autostart.Loesche(alt, "s3")); Ist(m != null && m.Contains(T("no longer exists", "gibt es nicht mehr")), "verschwundener Eintrag: " + m);
                Registrierung.Schreib(run, "Spät", o + @"\spaet.exe", RegistryValueKind.String); alt = e("Spät"); File.WriteAllText(o + @"\spaet.exe", "x"); m = fehler(() => Autostart.Loesche(alt, "s3")); Ist(alt.Defekt && m != null && m.Contains(T("no longer broken", "nicht mehr defekt")) && Registrierung.Lies(run, "Spät") != null, "nicht mehr defekt: " + m);
                // Gleicher Name beim Zurückholen: nichts überschreiben, Sicherung bleibt.
                Autostart.Loesche(e("Gut"), "s4"); Registrierung.Schreib(run, "Gut", "neu", RegistryValueKind.String); Registrierung.Schreib(frei, "Gut", new byte[] { 3 }, RegistryValueKind.Binary); m = fehler(() => Autostart.Hole("s4")); Ist(m != null && (string)Registrierung.Lies(run, "Gut") == "neu" && ((byte[])Registrierung.Lies(frei, "Gut"))[0] == 3 && Autostart.Gesichert("s4") != null, "gleichnamiger Eintrag bleibt: " + m);

                // Dateien
                var datei = ordner + @"\Notiz.txt"; var zeit = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc); File.SetLastWriteTimeUtc(datei, zeit); File.SetAttributes(datei, FileAttributes.ReadOnly); Registrierung.Schreib(freiO, "Notiz.txt", Autostart.Wert(false), RegistryValueKind.Binary); var schalter = roh(freiO, "Notiz.txt");
                Autostart.Loesche(e("Notiz.txt"), "s5"); Ist(!File.Exists(datei) && roh(freiO, "Notiz.txt") == null && File.Exists(ordner + @"\Kaputt.lnk") && File.Exists(ordner + @"\desktop.ini") && File.Exists(Autostart.Ablage + @"\s5"), "nur diese Datei gelöscht und abgelegt");
                File.WriteAllText(datei, "neu"); m = fehler(() => Autostart.Hole("s5")); Ist(m != null && File.ReadAllText(datei) == "neu" && roh(freiO, "Notiz.txt") == null, "gleichnamige Datei bleibt: " + m); File.Delete(datei);
                Autostart.Hole("s5"); Ist(File.ReadAllText(datei) == "Inhalt" && File.GetLastWriteTimeUtc(datei) == zeit && (File.GetAttributes(datei) & FileAttributes.ReadOnly) != 0 && roh(freiO, "Notiz.txt") == schalter && !File.Exists(Autostart.Ablage + @"\s5"), "Datei, Zeit, Schreibschutz und Schalter zurück"); File.SetAttributes(datei, FileAttributes.Normal);
                Autostart.Loesche(e("Notiz.txt"), "s6"); File.SetAttributes(Autostart.Ablage + @"\s6", FileAttributes.Normal); File.WriteAllText(Autostart.Ablage + @"\s6", "fremd"); m = fehler(() => Autostart.Hole("s6")); Ist(m != null && !File.Exists(datei), "veränderte Sicherung nicht zurückgeholt: " + m); File.Delete(Autostart.Ablage + @"\s6"); Ist(fehler(() => Autostart.Hole("s6")) != null, "fehlende Sicherung gemeldet");
                alt = e("Kaputt.lnk"); File.SetLastWriteTimeUtc(alt.Datei, zeit); Ist(fehler(() => Autostart.Loesche(alt, "s7")) != null && File.Exists(alt.Datei), "geänderte Datei bleibt"); alt = e("Kaputt.lnk"); using (new FileStream(alt.Datei, FileMode.Open, FileAccess.Read, FileShare.Read)) { bool zu = false; try { Autostart.Loesche(alt, "s7"); } catch (IOException) { zu = true; } Ist(zu && File.Exists(alt.Datei) && Autostart.Gesichert("s7") == null && !File.Exists(Autostart.Ablage + @"\s7"), "benutzte Datei bleibt, keine halbe Sicherung"); }

                // Was hängt, hält die anderen nicht auf.
                var uhr = System.Diagnostics.Stopwatch.StartNew(); l = Autostart.Lies(ProbeOrte(s, ordner), 400, x => { if (x.Name == "Weg") System.Threading.Thread.Sleep(4000); if (x.Name == "Zahl") throw new InvalidOperationException("Probe"); return Autostart.Pruefe(x); }); Ist(uhr.ElapsedMilliseconds < 3000 && l.First(x => x.Name == "Weg").Stand == Befund.Offen && l.First(x => x.Name == "Zahl").Stand == Befund.Offen && l.First(x => x.Name == "Kaputt.lnk").Defekt, "hängende Prüfung nicht prüfbar, nach " + uhr.ElapsedMilliseconds + " ms");
                // Fällt der Eintrag aus dem Verlauf, geht auch die Sicherung.
                var letzte = e("Kaputt.lnk"); Autostart.Loesche(letzte, "s8"); Speicher.Vermerke("a", "b", "l:s8"); for (int i = 0; i < 199; i++) Speicher.Vermerke("x", "y", null); Ist(Autostart.Gesichert("s8") != null, "Sicherung, solange sie im Verlauf steht"); Speicher.Vermerke("x", "y", null); Ist(Autostart.Gesichert("s8") == null && !File.Exists(Autostart.Ablage + @"\s8") && Speicher.Verlauf().Count == 200, "Sicherung geht mit dem Verlauf");
            }
            finally { Autostart.Ablage = ablage; foreach (var f in Directory.GetFiles(o, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal); Directory.Delete(o, true); }
        }

        // ---------- Windows-ISO ----------
        // Erzeugt eine kleine ISO, aufgebaut wie die von Microsoft, aber ohne Windows darin. Namen mit „\“ am Ende sind leere Ordner.
        static void TestIso(string datei, Dictionary<string, byte[]> inhalt, bool startfaehig = true)
        {
            // Mehrere Läufe zugleich: IMAPI braucht je Vorgang einen eigenen Ordner.
            var o = NeuerOrdner(); try { TestIso(datei, inhalt, startfaehig, o); } finally { GC.Collect(); GC.WaitForPendingFinalizers(); WindowsIso.Raeume(() => { if (Directory.Exists(o)) Directory.Delete(o, true); }); }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void TestIso(string datei, Dictionary<string, byte[]> inhalt, bool startfaehig, string eigener)
        {
            dynamic b = WindowsIso.NeuesBild(eigener); b.FileSystemsToCreate = 4; b.UDFRevision = 0x102; b.VolumeName = "PROBE_X64";
            if (startfaehig) { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("IMAPI2FS.BootOptions")); s.AssignBootImage(SHCreateMemStream(new byte[2048], 2048)); b.BootImageOptions = s; }
            dynamic w = b.Root; var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in inhalt)
            {
                for (int i = x.Key.IndexOf('\\'); i > 0; i = x.Key.IndexOf('\\', i + 1)) if (da.Add(x.Key.Substring(0, i))) w.AddDirectory(x.Key.Substring(0, i));
                if (!x.Key.EndsWith("\\")) w.AddFile(x.Key, SHCreateMemStream(x.Value, x.Value.Length));
            }
            var strom = (System.Runtime.InteropServices.ComTypes.IStream)b.CreateResultImage().ImageStream; var p = new byte[1 << 16]; var z = System.Runtime.InteropServices.Marshal.AllocCoTaskMem(4);
            try { using (var f = File.Create(datei)) while (true) { strom.Read(p, p.Length, z); var n = System.Runtime.InteropServices.Marshal.ReadInt32(z); if (n == 0) break; f.Write(p, 0, n); } } finally { System.Runtime.InteropServices.Marshal.FreeCoTaskMem(z); }
        }
        [System.Runtime.InteropServices.DllImport("shlwapi.dll")]
        static extern System.Runtime.InteropServices.ComTypes.IStream SHCreateMemStream(byte[] b, int n);

        static byte[] TestAbbild(string art = "WinNT", string arch = "9", string build = "26200", string xml = null)
        {
            Func<string, string> eins = n => "<IMAGE INDEX=\"1\"><WINDOWS><ARCH>" + arch + "</ARCH><EDITIONID>x</EDITIONID><PRODUCTTYPE>" + art + "</PRODUCTTYPE><VERSION><BUILD>" + build + "</BUILD></VERSION></WINDOWS><DISPLAYNAME>Windows 11 " + n + "</DISPLAYNAME></IMAGE>";
            var x = System.Text.Encoding.Unicode.GetPreamble().Concat(System.Text.Encoding.Unicode.GetBytes(xml ?? "<WIM><TOTALBYTES>1</TOTALBYTES>" + eins("Home") + eins("Pro") + "</WIM>")).ToArray();
            var b = new byte[70000 + x.Length]; new Random(5).NextBytes(b); Array.Clear(b, 0, 208); System.Text.Encoding.ASCII.GetBytes("MSWIM").CopyTo(b, 0); BitConverter.GetBytes(x.Length + (2L << 56)).CopyTo(b, 72); BitConverter.GetBytes(70000L).CopyTo(b, 80); x.CopyTo(b, 70000); return b;
        }
        static Dictionary<string, byte[]> TestInhalt(byte[] abbild = null)
        {
            var bios = new byte[4096]; new Random(1).NextBytes(bios); var uefi = new byte[1474560]; new Random(2).NextBytes(uefi);
            return new Dictionary<string, byte[]> { { "setup.exe", new byte[] { 1, 2, 3 } }, { "leer.txt", new byte[0] }, { @"boot\etfsboot.com", bios }, { @"efi\boot\bootx64.efi", new byte[5000] }, { @"efi\microsoft\boot\efisys.bin", uefi }, { @"sources\boot.wim", new byte[3000] }, { @"sources\install.wim", abbild ?? TestAbbild() }, { @"sources\de-de\Lizenz für Töne 日本.txt", new byte[] { 9 } }, { @"support\leer\", null } };
        }
        static string Summe(string datei) { using (var f = File.OpenRead(datei)) return BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(f)); }

        // Die Antwortdatei: nur erlaubte Einträge, richtige Reihenfolge und Maskierung, jeder Wert an der richtigen Stelle.
        static void Antworten()
        {
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToArray(); var ap = Json.Lade<string[][]>("windows-apps.json").Select(a => a[0]).ToArray();
            System.Xml.Linq.XNamespace n = "urn:schemas-microsoft-com:unattend"; Func<IsoWahl, string, System.Xml.Linq.XElement> lies = (w, arch) => { using (var r = System.Xml.XmlReader.Create(new StringReader(WindowsIso.Antwortdatei(w, arch)))) return System.Xml.Linq.XDocument.Load(r).Root; };
            Func<System.Xml.Linq.XElement, string, List<string>> befehle = (x, feld) => x.Descendants(n + feld).Select(e => e.Value).ToList();
            foreach (var arch in new[] { "amd64", "arm64" })
            {
                var x = lies(new IsoWahl { Apps = ap, Tweaks = tw }, arch); var erlaubt = "unattend settings component UseConfigurationSet RunSynchronous RunSynchronousCommand FirstLogonCommands SynchronousCommand Order Path CommandLine".Split(' ');
                Ist(x.Name == n + "unattend" && x.DescendantsAndSelf().All(e => e.Name.Namespace == n && erlaubt.Contains(e.Name.LocalName)), "Antwortdatei enthält nur Befehle: keine Datenträger, Schlüssel, Kennwörter oder Konten");
                Ist(string.Join("|", x.Elements().Select(e => e.Attribute("pass").Value)) == "windowsPE|specialize|oobeSystem" && x.Descendants(n + "component").All(e => e.Attribute("processorArchitecture").Value == arch), "Abschnitte und Prozessorart " + arch);
                Ist(x.Elements().First().Descendants(n + "component").Single().Elements().Single().Name.LocalName == "UseConfigurationSet", "erster Abschnitt ändert nichts");
                foreach (var l in new[] { "RunSynchronousCommand", "SynchronousCommand" }) { var o = x.Descendants(n + l).Select(e => (int)e.Element(n + "Order")).ToList(); Ist(o.Count > 0 && o.SequenceEqual(Enumerable.Range(1, o.Count)), "Reihenfolge " + l); }
                var system = befehle(x, "Path"); var anmeldung = befehle(x, "CommandLine"); Ist(system.All(b => b.Length <= 259) && anmeldung.All(b => b.Length <= 1024), "Höchstlängen von Microsoft: " + system.Max(b => b.Length) + " und " + anmeldung.Max(b => b.Length));
                Ist(!system.Any(b => b.Contains("HKCU\\")) && !anmeldung.Any(b => b.Contains("HKLM\\") || b.Contains("HKU\\")), "Persönliches bei der Anmeldung, der Rest vorher");
                Ist(!Regex.IsMatch(x.ToString(), @"diskpart|format(\.com|-volume)|clear-disk|remove-partition|labconfig|bypass(tpm|secureboot|ram|cpu|nro)|autologon|reg(\.exe)? (load|save|restore|copy|unload)|reg(\.exe)? delete", RegexOptions.IgnoreCase), "nichts Verbotenes in der Antwortdatei");
                foreach (var r in tw.SelectMany(t => t.reg ?? new string[0]).Select(RegEintrag.Lies)) Ist((r.Pfad.StartsWith("HKCU") ? anmeldung : system).Count(b => b.Contains(WindowsIso.RegBefehl(r))) == 1, "Tweak in der Antwortdatei: " + r.Pfad + " " + r.Name);
                foreach (var a in ap) Ist(system.Count(b => b.Contains("'" + a + "'")) == 1, "App in der Antwortdatei: " + a); Ist(system.Contains("sc.exe config \"DiagTrack\" start= disabled"), "Dienst in der Antwortdatei");
                var kodiert = anmeldung.Single(b => b.Contains("-EncodedCommand ")); Ist(System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(kodiert.Substring(kodiert.LastIndexOf(' ') + 1))) == Sprache.Setze(tw.Single(t => t.id == "ruhezustand").befehl), "Befehl in der Antwortdatei");
            }
            var nurApps = lies(new IsoWahl { Apps = ap }, "amd64"); Ist(nurApps.Elements().Count() == 2 && !nurApps.ToString().Contains("reg.exe") && !nurApps.ToString().Contains("PreventDeviceEncryption"), "ohne Tweaks keine Einstellungen, auch keine Schutzfunktion abgeschaltet");
            Ist(lies(new IsoWahl { Tweaks = tw.Where(t => t.id == "verschluesselung").ToArray() }, "amd64").ToString().Contains("PreventDeviceEncryption"), "Schutzfunktion nur, wenn selbst vorgemerkt");
            foreach (var s in new[] { "a\"b", "a&b", "%TEMP%", "a|b", "a\nb", "a\\" }) { var zu = false; try { WindowsIso.RegBefehl(new RegEintrag { Pfad = @"HKCU\Software\x", Name = "n", Wert = s, Text = true }); } catch (FormatException) { zu = true; } Ist(zu, "Wert mit Sonderzeichen abgelehnt: " + s); }
            foreach (var a in new[] { "x' ; y", "a b", "" }) { var zu = false; try { WindowsIso.Antwortdatei(new IsoWahl { Apps = new[] { a } }, "amd64"); } catch (ArgumentException) { zu = true; } Ist(zu, "App-Name abgelehnt: " + a); }

            // Die fertige Befehlszeile einmal wirklich ausführen, umgelenkt in den Testschlüssel.
            var probe = new Tweak { id = "p", name = Paar("p"), reg = new[] { B + @"\Iso Ordner\{a-1}|Zahl|4294967295|", B + @"\Iso Ordner|Mit Leer|50|400|s", B + @"\Iso Ordner|||x|s" } };
            foreach (var b in befehle(lies(new IsoWahl { Tweaks = new[] { probe } }, "amd64"), "CommandLine")) { Ist(b.StartsWith("cmd.exe /c "), "zusammengefasst"); Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), b.Substring(8), null).Code == 0, "Befehlszeile läuft"); }
            Ist(TweakKern.Aktiv(probe) && Registrierung.Lies(B + @"\Iso Ordner", "") as string == "", "Werte kommen richtig an");
            // Die App-Befehle mit Attrappen. Nichts davon erreicht Windows.
            var weg = Ausfuehrer.PowerShell("function Get-AppxProvisionedPackage([switch]$Online) { 'Fremd.App','" + string.Join("','", ap) + "' | ForEach-Object { [pscustomobject]@{ DisplayName = $_ } } }\nfunction Remove-AppxProvisionedPackage([switch]$Online) { process { 'WEG ' + $_.DisplayName } }\n" + string.Join("\n", befehle(nurApps, "Path").Select(b => { var m = Regex.Match(b, "^powershell\\.exe -NoProfile -EP Bypass -C \"([^\"]+);exit 0\"$"); Ist(m.Success, "App-Befehl: " + b); return m.Groups[1].Value; })), null);
            Ist(weg.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).OrderBy(x => x).SequenceEqual(ap.Select(a => "WEG " + a).OrderBy(x => x)), "genau die Apps aus der Liste: " + weg);
        }

        static void Kontonamen()
        {
            foreach (var s in new[] { "Max", "Max Muster", "Jörg Müßig", "Zoë", "O'Neil", "A&B", "M. Muster", ".max", "max-1_2", "a!b^c$(d)", "日本", "12345678901234567890", "Administrator2", "Gastgeber", "Common", "Com10" }) Ist(WindowsIso.KontoFehler(s) == null, "Kontoname erlaubt: " + s + ": " + WindowsIso.KontoFehler(s));
            Action<string, string> falsch = (text, namen) => { foreach (var s in namen.Split('~')) { var f = WindowsIso.KontoFehler(s) ?? ""; Ist(f.Contains(text), "Kontoname abgelehnt: „" + s + "“: " + f); var zu = false; try { WindowsIso.Antwortdatei(new IsoWahl { Konto = s }, "amd64"); } catch (ArgumentException x) { zu = x.Message == f; } Ist(zu, "auch beim Erstellen abgelehnt, ohne den Namen zu nennen: " + s); } };
            falsch(T("Enter a name", "Gib einen Namen"), "~ ~   "); Ist(WindowsIso.KontoFehler(null) != null, "ohne Namen");
            falsch(T("space", "Leerzeichen"), " Max~Max ~ Max "); falsch(T("up to 20", "höchstens 20"), "123456789012345678901~" + new string('x', 300));
            falsch(T("aren't allowed", "nicht erlaubt"), string.Join("~", "\"/\\[]:;|=,+*?<>@%".Select(c => "a" + c + "b")) + "~\" & calc & \"~</Name>~%TEMP%~a\" /add");
            falsch(T("invisible characters", "unsichtbaren Zeichen"), "a\nb~a\tb~a\0b~a\u200Eb~a\u00A0b~Max😀~a\uD800b~a\uE000b"); falsch(T("period", "Punkt"), "Max.~..~.");
            falsch(T("Windows uses this name", "verwendet Windows selbst"), "NONE~none~Administrator~administrator~GUEST~Gast~DefaultAccount~WDAGUtilityAccount~defaultuser0~System~Local Service~Administratoren~Benutzer~Gäste~Users~Jeder~Public~Default~con~NUL~com1~LPT9~COM²~nul.txt~Con .a");
        }

        // Jede Option der Windows-Einrichtung einzeln und alle Kombinationen: genau die eigenen Einträge, alles andere wie ohne sie.
        static void Einrichtungsdatei()
        {
            System.Xml.Linq.XNamespace n = "urn:schemas-microsoft-com:unattend", wcm = "http://schemas.microsoft.com/WMIConfig/2002/State"; var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Where(g => g.Key != "Windows Update").SelectMany(g => g.Value).ToArray(); var ap = Json.Lade<string[][]>("windows-apps.json").Select(a => a[0]).ToArray();
            Func<IsoWahl, string, System.Xml.Linq.XElement> lies = (w, arch) => { using (var r = System.Xml.XmlReader.Create(new StringReader(WindowsIso.Antwortdatei(w, arch)))) return System.Xml.Linq.XDocument.Load(r).Root; };
            Func<System.Xml.Linq.XElement, string, string, List<string>> befehle = (x, pass, feld) => x.Elements().Where(e => e.Attribute("pass").Value == pass).SelectMany(e => e.Descendants(n + feld)).Select(e => e.Value).ToList();
            const string anfang = "reg.exe add \"HKLM\\"; var labor = new[] { "TPM", "SecureBoot", "CPU", "RAM", "Storage" }.Select(p => anfang + "SYSTEM\\Setup\\LabConfig\" /v \"Bypass" + p + "Check\" /t REG_DWORD /d \"1\" /f").ToList();
            var netz = anfang + "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\OOBE\" /v \"BypassNRO\" /t REG_DWORD /d \"1\" /f"; var klar = anfang + "SYSTEM\\CurrentControlSet\\Control\\BitLocker\" /v \"PreventDeviceEncryption\" /t REG_DWORD /d \"1\" /f"; var fragen = anfang + "SOFTWARE\\Policies\\Microsoft\\Windows\\OOBE\" /v \"DisablePrivacyExperience\" /t REG_DWORD /d \"1\" /f";
            var antworten = new[] { "werbeid", "angepasst", "eingabedaten" }.SelectMany(id => tw.Single(t => t.id == id).reg).Select(r => WindowsIso.RegBefehl(RegEintrag.Lies(r))).ToList(); Ist(antworten.Count == 4 && antworten.All(b => b.Contains("HKCU\\")), "persönliche Antworten: " + antworten.Count);
            foreach (var arch in new[] { "amd64", "arm64" }) foreach (var mitRest in new[] { false, true })
            {
                var ohne = lies(new IsoWahl { Apps = mitRest ? ap : new string[0], Tweaks = mitRest ? tw : new Tweak[0] }, arch); Ist(!ohne.Descendants(n + "OOBE").Any() && !ohne.Descendants(n + "UserAccounts").Any(), "ohne Optionen wie bisher");
                for (int k = 1; k < 32; k++)
                {
                    bool konto = (k & 1) > 0, offline = (k & 2) > 0, daten = (k & 4) > 0, verschl = (k & 8) > 0, hardware = (k & 16) > 0; var wo = arch + (mitRest ? ", mit Apps und Tweaks, " : ", ") + k; const string name = "Jörg & O'Neil";
                    var w = new IsoWahl { Apps = mitRest ? ap : new string[0], Tweaks = mitRest ? tw : new Tweak[0], Konto = konto ? name : null, OhneInternet = offline, Datenschutz = daten, OhneVerschluesselung = verschl, OhnePruefung = hardware }; Ist(w.Einrichtung && w.Antwort, "schreibt eine Antwortdatei, " + wo);
                    var roh = WindowsIso.Antwortdatei(w, arch); var x = lies(w, arch); var pe = befehle(x, "windowsPE", "Path"); var system = befehle(x, "specialize", "Path"); var anmeldung = befehle(x, "oobeSystem", "CommandLine");
                    var soll = new List<string> { "windowsPE" }; if (mitRest || offline || daten || verschl) soll.Add("specialize"); if (mitRest || konto || daten) soll.Add("oobeSystem"); Ist(x.Elements().Select(e => e.Attribute("pass").Value).SequenceEqual(soll), "Abschnitte, " + wo); Ist(x.Elements().All(e => e.Elements().Count() == 1) && x.Descendants(n + "component").All(e => e.Attribute("processorArchitecture").Value == arch), "eine Komponente je Abschnitt, " + wo);
                    Ist(pe.SequenceEqual(hardware ? labor : new List<string>()) && x.Elements().First().Descendants(n + "UseConfigurationSet").Single().Value == "false", "Hardwareprüfung vor der Installation, " + wo);
                    Ist(system.Count(b => b == netz) == (offline ? 1 : 0) && system.Count(b => b == fragen) == (daten ? 1 : 0) && system.Count(b => b == klar) == (verschl || mitRest ? 1 : 0), "Werte für das ganze Windows, keiner doppelt, " + wo);
                    var ohneSystem = befehle(ohne, "specialize", "Path"); Ist(ohneSystem.All(system.Contains) && system.Count == ohneSystem.Count + (offline ? 1 : 0) + (daten ? 1 : 0) + (verschl && !mitRest ? 1 : 0), "Apps und Tweaks bleiben vollständig, " + wo);
                    var gruppen = string.Join("\n", anmeldung); Ist(antworten.All(b => Regex.Matches(gruppen, Regex.Escape(b)).Count == (daten || mitRest ? 1 : 0)), "sparsame Antworten für das Konto, " + wo); if (mitRest) foreach (var r in tw.SelectMany(t => t.reg ?? new string[0]).Select(RegEintrag.Lies).Where(r => r.Pfad.StartsWith("HKCU"))) Ist(gruppen.Contains(WindowsIso.RegBefehl(r)), "Tweak bleibt, " + wo + ": " + r.Name);
                    var seiten = x.Descendants(n + "OOBE").SelectMany(e => e.Elements()).Select(e => e.Name.LocalName + "=" + e.Value).ToList(); Ist(seiten.SequenceEqual(new[] { konto ? "HideOnlineAccountScreens=true" : null, daten ? "ProtectYourPC=3" : null }.Where(s => s != null)), "Seiten der Einrichtung, " + wo + ": " + string.Join("|", seiten));
                    if (konto)
                    {
                        var a = x.Descendants(n + "LocalAccount").Single(); Ist(a.Attribute(wcm + "action").Value == "add" && string.Join("|", a.Elements().Select(e => e.Name.LocalName)) == "Password|Group|Name" && a.Element(n + "Name").Value == name && a.Element(n + "Group").Value == "Administrators" && a.Parent.Name == n + "LocalAccounts" && a.Parent.Parent.Name == n + "UserAccounts", "Konto mit Administratorrechten, " + wo);
                        Ist(anmeldung[0] == "net.exe accounts /maxpwage:unlimited" && anmeldung[1] == "net.exe user \"" + name + "\" /logonpasswordchg:yes" && anmeldung.Count(b => b.StartsWith("net.exe")) == 2, "Windows verlangt ein Kennwort, zuerst vor allen anderen Befehlen, " + wo);
                        Ist(roh.Contains("<Name>Jörg &amp; O'Neil</Name>") && Regex.Matches(roh, "O'Neil").Count == 2, "Name maskiert und nur an zwei Stellen, " + wo); Ist(string.Join("|", x.Elements().Last().Elements().Single().Elements().Select(e => e.Name.LocalName)) == "OOBE|UserAccounts|FirstLogonCommands", "Reihenfolge der Einrichtung, " + wo);
                    }
                    else Ist(!x.Descendants(n + "UserAccounts").Any() && !gruppen.Contains("net.exe"), "kein Konto, " + wo);
                    // Kein Kennwort, kein Datenträger, keine automatische Anmeldung, kein Schlüssel, keine Lizenz.
                    Ist(x.Descendants(n + "Password").Count() == (konto ? 1 : 0) && x.Descendants(n + "Password").All(e => e.Element(n + "Value").Value == "" && e.Element(n + "PlainText").Value == "true"), "kein Kennwort in der Datei, " + wo);
                    var erlaubt = "unattend settings component UseConfigurationSet RunSynchronous RunSynchronousCommand FirstLogonCommands SynchronousCommand Order Path CommandLine OOBE HideOnlineAccountScreens ProtectYourPC UserAccounts LocalAccounts LocalAccount Password Value PlainText Group Name".Split(' '); Ist(x.DescendantsAndSelf().All(e => e.Name.Namespace == n && erlaubt.Contains(e.Name.LocalName)), "nur bekannte Einträge, " + wo);
                    Ist(!Regex.IsMatch(roh, @"DiskConfiguration|ImageInstall|InstallTo|ProductKey|AcceptEula|AutoLogon|AdministratorPassword|diskpart|format(\.com|-volume)|clear-disk|remove-partition|SkipMachineOOBE|reg(\.exe)? (load|save|restore|copy|unload|delete)", RegexOptions.IgnoreCase), "keine Laufwerke, keine automatische Anmeldung, " + wo);
                    Ist(pe.Concat(system).All(b => b.Length <= 259) && anmeldung.All(b => b.Length <= 1024), "Höchstlängen, " + wo); foreach (var e in x.Descendants().Where(e => e.Name.LocalName == "RunSynchronous" || e.Name.LocalName == "FirstLogonCommands")) Ist(e.Elements().Select(c => (int)c.Element(n + "Order")).SequenceEqual(Enumerable.Range(1, e.Elements().Count())), "Reihenfolge, " + wo);
                }
            }
            // Ein Name mit allen erlaubten Sonderzeichen kommt als ein einziges Argument an. Nur ausgegeben, kein Konto wird geändert.
            foreach (var name in new[] { "Jörg & O'Neil", "a!b^c$(d)`e#~{}", "&calc&", "12345678901234567890" })
            {
                var b = befehle(lies(new IsoWahl { Konto = name }, "amd64"), "oobeSystem", "CommandLine")[1]; int zahl; var z = CommandLineToArgvW(b, out zahl); var teile = Enumerable.Range(0, zahl).Select(i => System.Runtime.InteropServices.Marshal.PtrToStringUni(System.Runtime.InteropServices.Marshal.ReadIntPtr(z, i * IntPtr.Size))).ToArray(); LocalFree(z);
                Ist(teile.SequenceEqual(new[] { "net.exe", "user", name, "/logonpasswordchg:yes" }), "Name ist genau ein Argument: " + string.Join("|", teile));
            }
        }
        [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr CommandLineToArgvW(string s, out int n);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr p);

        static void Isos()
        {
            Antworten(); Kontonamen(); Einrichtungsdatei();
            var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-isotest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(o); Func<string, string> nach = d => System.IO.Path.Combine(o, d); var frei = WindowsIso.Frei; var export = WindowsIso.ExportiereTreiber;
            Func<string> reste = () => string.Join("|", Directory.GetFileSystemEntries(o).Select(System.IO.Path.GetFileName).Where(x => x.EndsWith(".tmp")).Concat(Directory.GetDirectories(System.IO.Path.GetTempPath(), "wut-iso-*").Select(System.IO.Path.GetFileName)));
            WindowsIso.ExportiereTreiber = (z, h) => { throw new InvalidOperationException("Tests exportieren keine echten Treiber."); };
            try
            {
                // Erkennen
                var quelle = nach("Quelle.iso"); var inhalt = TestInhalt(); TestIso(quelle, inhalt); var i = WindowsIso.Pruefe(quelle);
                Ist(string.Join("|", i.Editionen) == "Windows 11 Home|Windows 11 Pro" && Fenster.IsoEditionen(i) == "Windows 11 Home, Pro" && i.Architektur == "amd64" && i.Groesse == new FileInfo(quelle).Length, "Editionen gelesen: " + string.Join("|", i.Editionen));
                var esd = TestInhalt(); esd[@"sources\install.esd"] = esd[@"sources\install.wim"]; esd.Remove(@"sources\install.wim"); TestIso(nach("esd.iso"), esd); Ist(WindowsIso.Pruefe(nach("esd.iso")).Editionen.Length == 2, "install.esd erkannt");
                var arm = TestInhalt(TestAbbild(arch: "12")); arm.Remove(@"boot\etfsboot.com"); arm.Remove(@"efi\boot\bootx64.efi"); arm[@"efi\boot\bootaa64.efi"] = new byte[9]; TestIso(nach("arm.iso"), arm); Ist(WindowsIso.Pruefe(nach("arm.iso")).Architektur == "arm64", "ARM erkannt");
                Action<string, string, Action> schlecht = (was, text, tu) => { var f = Fehltext(tu); Ist(f.Contains(text), was + ": " + f); };
                Action<string, string, Action<Dictionary<string, byte[]>>> falsch = (was, text, aendere) => { var x = TestInhalt(); aendere(x); TestIso(nach("falsch.iso"), x); schlecht(was, text, () => WindowsIso.Pruefe(nach("falsch.iso"))); };
                var kaputt = T("not a readable Windows ISO", "keine lesbare Windows-ISO"); var fehlt = T("Files that belong to it are missing", "Es fehlen Dateien"); var nicht11 = T("but not Windows 11", "aber nicht Windows 11"); var bild = T("Windows image in this ISO", "Windows-Abbild in dieser ISO"); var schon = T("already been customized", "schon angepasst");
                File.WriteAllBytes(nach("leer.iso"), new byte[0]); schlecht("leere Datei", kaputt, () => WindowsIso.Pruefe(nach("leer.iso"))); var zufall = new byte[900000]; new Random(3).NextBytes(zufall); File.WriteAllBytes(nach("zufall.iso"), zufall); schlecht("Zufallsdaten", kaputt, () => WindowsIso.Pruefe(nach("zufall.iso")));
                var ganz = File.ReadAllBytes(quelle); foreach (var teil in new[] { 300000, 600000, ganz.Length / 2 }) { File.WriteAllBytes(nach("kurz.iso"), ganz.Take(teil).ToArray()); Ist(Fehltext(() => WindowsIso.Pruefe(nach("kurz.iso"))) != "", "abgeschnitten nach " + teil); }
                // Einzelne Bytes in der Verwaltung kippen: Es kommt immer eine Meldung oder ein gültiges Ergebnis, nie ein Absturz.
                var zz = new Random(4); for (int k = 0; k < 150; k++) { var c = (byte[])ganz.Clone(); for (int m = 0; m < 4; m++) c[zz.Next(32 * 2048, 340 * 2048)] ^= (byte)zz.Next(1, 256); File.WriteAllBytes(nach("kurz.iso"), c); try { WindowsIso.Pruefe(nach("kurz.iso")); } catch (Meldung) { } catch (Exception x) { Ist(false, "beschädigt: " + x.GetType().Name + " " + x.StackTrace); } }
                falsch("ohne setup.exe", fehlt, x => x.Remove("setup.exe")); falsch("ohne BIOS-Start", fehlt, x => x.Remove(@"boot\etfsboot.com")); falsch("ohne UEFI-Start", fehlt, x => x.Remove(@"efi\microsoft\boot\efisys.bin")); falsch("ohne Abbild", fehlt, x => x.Remove(@"sources\install.wim"));
                falsch("Windows 10", nicht11, x => x[@"sources\install.wim"] = TestAbbild(build: "19045")); falsch("Windows Server", nicht11, x => x[@"sources\install.wim"] = TestAbbild("ServerNT")); falsch("falsche Prozessorart", nicht11, x => x[@"sources\install.wim"] = TestAbbild(arch: "0"));
                falsch("kaputtes Abbild", bild, x => x[@"sources\install.wim"] = new byte[5000]); falsch("kaputte Beschreibung", bild, x => x[@"sources\install.wim"] = TestAbbild(xml: "<WIM><IMAGE></WIM>")); falsch("DTD in der Beschreibung", bild, x => x[@"sources\install.wim"] = TestAbbild(xml: "<!DOCTYPE a [<!ENTITY b 'c'>]><WIM>&b;</WIM>"));
                falsch("fremde Antwortdatei", schon, x => x["AutoUnattend.XML"] = new byte[1]); falsch("fremde Treiber", schon, x => x[@"$WinPEDriver$\a.inf"] = new byte[1]); falsch("fremde Skripte", schon, x => x[@"sources\$OEM$\"] = null);

                // Erstellen
                var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(x => x).Where(x => x.id == "dateiendungen" || x.id == "diagnosedaten").ToArray(); var wahl = new IsoWahl { Apps = new[] { "Microsoft.Todos" }, Tweaks = tw, Treiber = true };
                var davor = Summe(quelle); var ziel = nach("Neue ISO & mehr.iso"); var texte = new List<string>(); double zuletzt = 0; var steigt = true; WindowsIso.ExportiereTreiber = (z, h) => { Directory.CreateDirectory(z + @"\probe.inf_amd64_1"); File.WriteAllText(z + @"\probe.inf_amd64_1\probe.inf", "x"); File.WriteAllText(z + @"\probe.inf_amd64_1\probe.sys", "yy"); File.SetAttributes(z + @"\probe.inf_amd64_1\probe.sys", FileAttributes.ReadOnly); };
                if (WindowsIso.DieserPc != "amd64") wahl.Treiber = false;
                Action<string, bool, Func<bool>> baue = (z, ersetzen, halt) => WindowsIso.Erstelle(quelle, z, ersetzen, wahl, texte.Add, a => { steigt &= a >= zuletzt; zuletzt = a; }, halt); Func<bool> nie = () => false;
                baue(ziel, false, nie); Ist(File.Exists(ziel) && steigt && zuletzt == 1 && texte.Count == (wahl.Treiber ? 3 : 2), "neue ISO mit Fortschritt"); Ist(reste() == "", "keine Arbeitsdateien: " + reste()); Ist(Summe(quelle) == davor, "Original unverändert");
                using (var l = new IsoLeser(ziel))
                {
                    Ist(inhalt.Where(x => x.Value != null).All(x => l.Lies(l.Dateien[x.Key]).SequenceEqual(x.Value)) && l.Ordner.Contains(@"support\leer") && l.Name == "PROBE_X64", "Inhalt vollständig übernommen"); Ist(l.Dateien.Count == inhalt.Count - 1 + (wahl.Treiber ? 3 : 1), "nur die eigenen Dateien dazu");
                    Ist(System.Text.Encoding.UTF8.GetString(l.Lies(l.Dateien["autounattend.xml"])) == WindowsIso.Antwortdatei(wahl, "amd64"), "Antwortdatei in der ISO"); if (wahl.Treiber) Ist(l.Lies(l.Dateien[@"$WinPEDriver$\probe.inf_amd64_1\probe.sys"]).Length == 2, "Treiber in der ISO");
                    var s = l.Starts(); Ist(s.Count == 2 && s[0].Plattform == 0 && s[1].Plattform == 0xEF && l.Lies(s[0].Ort, 4096).SequenceEqual(inhalt[@"boot\etfsboot.com"]) && l.Lies(s[1].Ort, 1474560).SequenceEqual(inhalt[@"efi\microsoft\boot\efisys.bin"]), "startet über BIOS und UEFI");
                    // Startkatalog nach „El Torito“: Prüfsumme, kein Diskettenmodus, Länge in Blöcken zu 512 Bytes.
                    var kat = l.Lies(BitConverter.ToUInt32(l.Lies(17 * 2048, 2048), 71) * 2048L, 2048); Ist(Enumerable.Range(0, 16).Sum(k => (int)BitConverter.ToUInt16(kat, k * 2)) % 65536 == 0 && kat[33] == 0 && BitConverter.ToUInt16(kat, 38) == 8 && kat[97] == 0 && BitConverter.ToUInt16(kat, 102) == 2880, "Startkatalog: " + BitConverter.ToString(kat, 0, 128));
                }
                schlecht("eigene ISO nicht noch einmal", schon, () => WindowsIso.Pruefe(ziel));
                TestIso(nach("groesser.iso"), arm); WindowsIso.Erstelle(nach("groesser.iso"), nach("arm-neu.iso"), false, new IsoWahl { Apps = wahl.Apps }, z => { }, a => { }, nie); using (var l = new IsoLeser(nach("arm-neu.iso"))) Ist(l.Starts().Count == 1 && l.Starts()[0].Plattform == 0xEF && System.Text.Encoding.UTF8.GetString(l.Lies(l.Dateien["Autounattend.xml"])).Contains("\"arm64\""), "ARM startet nur über UEFI");
                if (!Sprache.Deutsch) Eingebunden(ziel, inhalt);
                // Nur Optionen der Einrichtung, ohne Apps und Tweaks: Die Antwortdatei muss trotzdem in die ISO.
                foreach (var q in new[] { "Quelle.iso", "arm.iso" }) foreach (var w in new[] { new IsoWahl { OhnePruefung = true }, new IsoWahl { Konto = "Jörg & Söhne", OhneInternet = true, Datenschutz = true, OhneVerschluesselung = true, OhnePruefung = true } })
                {
                    WindowsIso.Erstelle(nach(q), nach("einrichtung.iso"), true, w, z => { }, a => { }, nie); var arch = q == "arm.iso" ? "arm64" : "amd64"; using (var l = new IsoLeser(nach("einrichtung.iso"))) Ist(System.Text.Encoding.UTF8.GetString(l.Lies(l.Dateien["Autounattend.xml"])) == WindowsIso.Antwortdatei(w, arch), "Einrichtung in der ISO, " + arch); Ist(Summe(quelle) == davor, "Original unverändert, " + arch);
                }
                WindowsIso.Erstelle(quelle, nach("einrichtung.iso"), true, new IsoWahl(), z => { }, a => { }, nie); using (var l = new IsoLeser(nach("einrichtung.iso"))) Ist(!l.Dateien.ContainsKey("Autounattend.xml"), "ohne Auswahl keine Antwortdatei");
                { var protokolliert = false; try { WindowsIso.Erstelle(quelle, nach("einrichtung2.iso"), false, new IsoWahl { Konto = "Geheim%Name" }, z => { }, a => { }, nie); } catch (ArgumentException x) { protokolliert = x.ToString().Contains("Geheim"); } Ist(!protokolliert && !File.Exists(nach("einrichtung2.iso")) && reste() == "", "falscher Name: keine ISO, Name nicht in der Meldung"); }

                // Nichts Falsches überschreiben
                var selbst = T("can't replace the original", "darf das Original nicht ersetzen"); foreach (var z in new[] { quelle, quelle.ToUpperInvariant(), nach(@"x\..\Quelle.iso") }) schlecht("Quelle gleich Ziel", selbst, () => baue(z, true, nie));
                Ist(Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c mklink /H \"" + nach("zweiter Name.iso") + "\" \"" + quelle + "\"", null).Code == 0, "zweiter Name angelegt"); schlecht("Quelle unter anderem Namen", selbst, () => baue(nach("zweiter Name.iso"), true, nie)); Ist(Summe(quelle) == davor, "Original danach unverändert");
                var fertig = Summe(ziel); schlecht("vorhandene Datei bleibt ohne Nachfrage", T("could not be saved", "ließ sich nicht"), () => baue(ziel, false, nie)); Ist(Summe(ziel) == fertig, "vorhandene Datei unverändert");
                File.WriteAllText(nach("alt.iso"), "alt"); baue(nach("alt.iso"), true, nie); Ist(new FileInfo(nach("alt.iso")).Length > 1000000, "nach Nachfrage ersetzt");

                // Abbrechen, Platzmangel und Fehler lassen nichts zurück
                File.WriteAllText(nach("alt.iso"), "alt"); foreach (var ab in new[] { 1, 3, 12, 14 }) { int n = 0; var gestoppt = false; try { baue(nach("alt.iso"), true, () => ++n >= ab); } catch (OperationCanceledException) { gestoppt = true; } Ist(gestoppt && File.ReadAllText(nach("alt.iso")) == "alt" && reste() == "", "abgebrochen bei " + ab + ": " + reste()); }
                { var stand = 0.0; var gestoppt = false; try { WindowsIso.Erstelle(quelle, nach("mitten.iso"), false, wahl, z => { }, a => stand = a, () => stand > 0); } catch (OperationCanceledException) { gestoppt = true; } Ist(gestoppt && stand > 0 && !File.Exists(nach("mitten.iso")) && reste() == "", "mitten im Schreiben abgebrochen: " + reste()); }
                WindowsIso.Frei = z => 1000000; var exportiert = false; var guter = WindowsIso.ExportiereTreiber; WindowsIso.ExportiereTreiber = (z, h) => exportiert = true; schlecht("zu wenig Platz", T("not enough free space", "Speicherplatz reicht nicht"), () => baue(nach("platz.iso"), false, nie)); Ist(!exportiert && !File.Exists(nach("platz.iso")) && reste() == "", "bei Platzmangel nichts angefangen"); WindowsIso.Frei = frei;
                Ist(WindowsIso.Frei(o) > 0, "freier Platz gelesen");
                if (wahl.Treiber)
                {
                    WindowsIso.ExportiereTreiber = (z, h) => File.WriteAllText(z + @"\nur.txt", "x"); schlecht("keine Treiber", T("no additional drivers", "keine zusätzlichen Treiber"), () => baue(nach("t.iso"), false, nie)); WindowsIso.ExportiereTreiber = (z, h) => { File.WriteAllText(z + @"\halb.inf", "x"); throw new Meldung("Probe 43", "Probe 43"); }; schlecht("Export scheitert", "Probe 43", () => baue(nach("t.iso"), false, nie));
                    schlecht("Treiber für andere Prozessorart", T("different processor type", "andere Prozessorart"), () => WindowsIso.Erstelle(nach("arm.iso"), nach("t.iso"), false, wahl, z => { }, a => { }, nie)); Ist(!File.Exists(nach("t.iso")) && reste() == "", "nach Fehlern aufgeräumt: " + reste()); WindowsIso.ExportiereTreiber = guter;
                }
                // Ein laufendes Programm lässt sich beim Abbrechen beenden.
                var uhr = System.Diagnostics.Stopwatch.StartNew(); Ausfuehrer.Starte(Ausfuehrer.System32("ping.exe"), "-n 30 127.0.0.1", null, () => uhr.ElapsedMilliseconds > 500); Ist(uhr.ElapsedMilliseconds < 10000, "Programm beim Abbrechen beendet");
            }
            finally { WindowsIso.Frei = frei; WindowsIso.ExportiereTreiber = export; Directory.Delete(o, true); }
        }

        // Windows selbst liest die neue ISO: kurz eingebunden, ohne Laufwerksbuchstaben, danach immer wieder ausgehängt.
        static void Eingebunden(string iso, Dictionary<string, byte[]> inhalt)
        {
            var aus = Ausfuehrer.PowerShell("$p = '" + iso.Replace("'", "''") + "'\ntry {\n  $v = Mount-DiskImage -ImagePath $p -Access ReadOnly -NoDriveLetter -PassThru | Get-Volume\n  'NAME ' + $v.FileSystemLabel\n  $w = $v.Path\n  function Lies($o) { foreach ($d in [IO.Directory]::GetFiles($o)) { $s = [Security.Cryptography.SHA256]::Create(); $f = [IO.File]::OpenRead($d); try { 'D ' + $d.Substring($w.Length) + '|' + [BitConverter]::ToString($s.ComputeHash($f)) } finally { $f.Dispose() } }; foreach ($d in [IO.Directory]::GetDirectories($o)) { Lies $d } }\n  Lies $w\n} finally { Dismount-DiskImage -ImagePath $p | Out-Null }\n'AN ' + (Get-DiskImage -ImagePath $p).Attached", null);
            var da = aus.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Where(x => x.StartsWith("D ")).Select(x => x.Substring(2).Split('|')).ToDictionary(x => x[0], x => x[1], StringComparer.OrdinalIgnoreCase); string h;
            Ist(aus.Contains("NAME PROBE_X64") && da.ContainsKey("Autounattend.xml") && inhalt.Where(x => x.Value != null).All(x => da.TryGetValue(x.Key, out h) && h == BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(x.Value))), "Windows liest die neue ISO: " + aus); Ist(aus.Contains("AN False"), "Test-ISO wieder ausgehängt");
        }

        // Wählen, anpassen, erstellen und abbrechen auf der Seite „Windows-ISO“, mit einer kleinen Test-ISO.
        static void IsoAblauf(Fenster f, string ordner)
        {
            var o = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-isotest-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(o); var quelle = System.IO.Path.Combine(o, "Win11.iso"); var ziel = System.IO.Path.Combine(o, "Win11_WUT.iso"); var frei = WindowsIso.Frei; var export = WindowsIso.ExportiereTreiber; var alt = f.oeffne; var ziele = new List<string>();
            WindowsIso.ExportiereTreiber = (z, h) => { throw new InvalidOperationException("Tests exportieren keine echten Treiber."); }; Func<string, string> bild = n => System.IO.Path.Combine(ordner, "ablauf-iso-" + n + ".png");
            string apps = T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), treiber = T("Include the drivers of this PC", "Treiber dieses PCs übernehmen"), erstellen = T("Create ISO", "ISO erstellen"), abbrechen = T("Cancel", "Abbrechen"), frage = T("Create ISO?", "ISO erstellen?");
            Action<string> warteAuf = t => { var ende = DateTime.Now.AddSeconds(20); while (!Steht(f, t) && DateTime.Now < ende) Pumpe(100); Ist(Steht(f, t), "erscheint: " + t); };
            Action los = () => { var l = Alle<System.Windows.Controls.Button>(f).Where(x => x.Content as string == erstellen && x.IsVisible).ToList(); Ist(l.Count == 2, "Knopf in der Nachfrage"); var b = l.Last(); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(150); }; // auf der Seite dahinter heißt ein Knopf gleich
            try
            {
                TestIso(quelle, TestInhalt()); File.WriteAllText(System.IO.Path.Combine(o, "falsch.iso"), "x"); f.oeffne = ziele.Add; f.isoZiel = () => ziel;
                f.Oeffne("Windows-ISO"); Pumpe(150); Ist(Steht(f, T("No file chosen", "Keine Datei gewählt")) && !Steht(f, T("2. Customize", "2. Anpassen")), "ohne ISO nur der erste Schritt"); Klick(f, T("Microsoft website", "Webseite von Microsoft")); Ist(ziele.Count == 1 && ziele[0].StartsWith("https://www.microsoft.com/") && ziele[0].EndsWith("/software-download/windows11"), "Seite von Microsoft: " + string.Join("|", ziele));
                f.isoQuelle = () => null; Klick(f, T("Choose file", "Datei wählen")); Ist(f.iso == null, "Auswahl abgebrochen"); f.isoQuelle = () => System.IO.Path.Combine(o, "falsch.iso"); Klick(f, T("Choose file", "Datei wählen")); warteAuf(T("not a readable Windows ISO", "keine lesbare Windows-ISO")); Klick(f, T("Close", "Schließen")); Ist(f.iso == null, "falsche ISO nicht übernommen");
                f.isoQuelle = () => quelle; Klick(f, T("Choose file", "Datei wählen")); warteAuf("Windows 11 Home, Pro"); Ist(Steht(f, "Win11.iso") && f.fuerIso.K.Count == 0 && Steht(f, T("Nothing selected yet", "Noch nichts ausgewählt")) && Da(f, erstellen), "ISO übernommen"); Klick(f, apps); Ist(!Da(f, erstellen), "ohne Auswahl nichts zu erstellen"); Klick(f, apps); Ist(Da(f, erstellen), "Knopf wieder an");
                // Zwei Tweaks mit Warnung, die auf diesem PC noch aus sind. Vormerken ändert nichts.
                var offen = f.AlleTweaks.Where(t => t.risiko > 0 && t.reg != null && t.befehl == null && !f.UpdateTweaks.Contains(t) && !TweakKern.Aktiv(t)).OrderByDescending(t => t.risiko).Take(2).ToArray(); Ist(offen.Length == 2, "zwei Tweaks zum Vormerken"); f.Oeffne("Tweaks"); Pumpe(150); foreach (var t in offen) Klick(f, t.Name); f.Oeffne("Windows-ISO"); Pumpe(150); Ist(f.fuerIso.K.Count == 0, "vorgemerkte Tweaks sind nicht von selbst dabei");
                // Erst mit „Vorgemerkte übernehmen“ kommen sie in die ISO.
                Klick(f, erstellen); Ist(Steht(f, frage) && Steht(f, "Solitaire") && !offen.Any(t => Steht(f, t.Text)), "Nachfrage ohne Tweaks"); Klick(f, abbrechen); Ist(!File.Exists(ziel), "Abbrechen erstellt nichts");
                Klick(f, Uebernehmen); Ist(Steht(f, T("Selected: 2 tweaks", "Ausgewählt: 2 Tweaks")), "beide übernommen"); Klick(f, treiber); Knips(f, bild("seite")); Klick(f, erstellen); Ist(offen.All(t => Steht(f, t.Text) && Steht(f, Fenster.RisikoText(t.risiko))) && Steht(f, T("Nothing changes on this PC", "An diesem PC ändert sich nichts")) && Fokus(f) == erstellen, "Nachfrage mit Warnung zu riskanten Tweaks"); Knips(f, bild("nachfrage")); Klick(f, abbrechen); Klick(f, treiber);
                Klick(f, erstellen); los(); warteAuf(T("The new ISO is ready.", "Die neue ISO ist fertig.")); Knips(f, bild("fertig")); ziele.Clear(); Klick(f, T("Open folder", "Ordner öffnen")); Pumpe(100); Ist(ziele.SequenceEqual(new[] { o }), "Ordner geöffnet: " + string.Join("|", ziele));
                using (var l = new IsoLeser(ziel)) { var a = System.Text.Encoding.UTF8.GetString(l.Lies(l.Dateien["Autounattend.xml"])); Ist(offen.All(t => a.Contains(RegEintrag.Lies(t.reg[0]).Name)) && a.Contains("Clipchamp.Clipchamp") && !l.Dateien.Keys.Any(k => k.StartsWith("$")), "Auswahl steht in der ISO"); } Ist(Steht(f, T("2 changes", "2 Änderungen")), "Tweaks bleiben vorgemerkt");
                Einrichtungsablauf(f, ziel, bild, los, warteAuf); Programmablauf(f, ziel, bild, los, warteAuf);
                // Abbrechen im laufenden Vorgang: vorhandene Datei bleibt.
                var vorher = Summe(ziel); WindowsIso.Frei = x => { while (!stoppGedrueckt) System.Threading.Thread.Sleep(20); return long.MaxValue; }; stoppGedrueckt = false; Klick(f, erstellen); Ist(Steht(f, T("This file will be replaced", "Diese Datei wird ersetzt")), "Nachfrage vor dem Ersetzen"); los(); Pumpe(300); Ist(Steht(f, T("Creating ISO", "ISO wird erstellt")), "Fortschritt"); Knips(f, bild("laeuft")); Klick(f, abbrechen); Ist(Steht(f, T("Cancelling …", "Wird abgebrochen …")), "Abbrechen angenommen"); stoppGedrueckt = true;
                warteAuf(T("Cancelled. The unfinished file", "Abgebrochen. Die unfertige Datei")); Ist(Summe(ziel) == vorher && Directory.GetFiles(o).Length == 3, "abgebrochen: alte Datei bleibt, nichts Halbes daneben"); Pumpe(200);
                WindowsIso.Frei = x => 5; Klick(f, erstellen); los(); warteAuf(T("not enough free space", "Speicherplatz reicht nicht")); Knips(f, bild("platz")); Klick(f, T("Close", "Schließen")); f.isoZiel = () => quelle; Klick(f, erstellen); los(); warteAuf(T("can't replace the original", "darf das Original nicht ersetzen")); Klick(f, T("Close", "Schließen"));
                Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Klick(f, T("Discard all", "Alle verwerfen")); Pumpe(150); Ist(f.fuerIso.K.Count == 2 && Steht(f, T("Selected: 2 tweaks", "Ausgewählt: 2 Tweaks")), "die Auswahl hängt nicht am Auftrag"); Klick(f, Auswahlleeren); Ist(f.fuerIso.K.Count == 0, "Auswahl geleert");
            }
            finally { stoppGedrueckt = true; WindowsIso.Frei = frei; WindowsIso.ExportiereTreiber = export; f.oeffne = alt; f.isoQuelle = f.isoZiel = null; f.iso = null; Directory.Delete(o, true); }
        }
        internal static string[] Einrichtungsoptionen { get { return new[] { T("Create a local account", "Lokales Konto anlegen"), T("Set up without internet", "Ohne Internet einrichten"), T("Skip privacy questions", "Datenschutzfragen überspringen"), T("Prevent automatic device encryption", "Automatische Geräteverschlüsselung verhindern"), T("Bypass the hardware check", "Hardwareprüfung umgehen") }; } }
        internal static System.Windows.Controls.TextBox Kontofeld(Fenster f) { return Alle<System.Windows.Controls.TextBox>(f).FirstOrDefault(x => x.IsVisible && System.Windows.Automation.AutomationProperties.GetName(x) == T("Account name", "Kontoname")); }
        // Die Optionen der Windows-Einrichtung auf der Seite, in der Nachfrage und in der fertigen ISO.
        static void Einrichtungsablauf(Fenster f, string ziel, Func<string, string> bild, Action los, Action<string> warteAuf)
        {
            var o = Einrichtungsoptionen; string erstellen = T("Create ISO", "ISO erstellen"), abbrechen = T("Cancel", "Abbrechen"), apps = T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen"), leer = T("Enter a name for the account.", "Gib einen Namen für das Konto ein.");
            Ist(o.All(x => Haken(f, x) != null && Haken(f, x).IsChecked == false && Haken(f, x).IsEnabled) && Kontofeld(f) == null, "Einrichtung: alles aus, kein Namensfeld"); Klick(f, erstellen); Ist(!o.Any(x => Alle<System.Windows.Controls.TextBlock>(f).Count(t => t.IsVisible && t.Text == x) > 1), "Nachfrage nennt keine nicht gewählte Option"); Klick(f, abbrechen);
            Klick(f, o[1]); Klick(f, erstellen); Ist(Alle<System.Windows.Controls.TextBlock>(f).Count(t => t.IsVisible && t.Text.Contains(T("Windows then asks for a name itself", "fragt Windows danach selbst nach einem Namen"))) == 2, "ohne Konto erklärt die Nachfrage, dass Windows nach einem Namen fragt"); Klick(f, abbrechen); Klick(f, o[1]);
            // Jede Option für sich reicht für eine neue ISO. Nur das Konto braucht erst einen Namen.
            Klick(f, apps); Klick(f, Auswahlleeren); Ist(!Da(f, erstellen), "nichts gewählt"); foreach (var x in o) { Klick(f, x); Ist(Da(f, erstellen) == (x != o[0]), "allein wählbar: " + x); Klick(f, x); Ist(!Da(f, erstellen), "wieder aus: " + x); }
            Klick(f, o[0]); Pumpe(80); var feld = Kontofeld(f); Ist(feld != null && Steht(f, leer), "Namensfeld mit Hinweis"); var gesagt = new List<string>(); var echt = Zugang.Gesagt; Zugang.Gesagt = gesagt.Add;
            try
            {
                foreach (var x in new[] { Tuple.Create("Max<", T("aren't allowed", "nicht erlaubt")), Tuple.Create("Administrator", T("Windows uses this name", "verwendet Windows selbst")), Tuple.Create(new string('a', 21), T("too long", "zu lang")), Tuple.Create("Max.", T("end with a period", "Punkt enden")) }) { feld.Text = x.Item1; Pumpe(80); Ist(Steht(f, x.Item2) && !Da(f, erstellen) && System.Windows.Automation.AutomationProperties.GetHelpText(feld).Contains(x.Item2) && gesagt.Any(s => s.Contains(x.Item2)), "sofort gemeldet, auch dem Vorleseprogramm: " + x.Item1); }
                Knips(f, bild("konto-falsch")); feld.Text = " Max Muster "; Pumpe(80); Ist(Da(f, erstellen) && !Steht(f, T("end with a period", "Punkt enden")) && System.Windows.Automation.AutomationProperties.GetHelpText(feld) == "", "gültiger Name, Leerzeichen am Rand zählen nicht");
            }
            finally { Zugang.Gesagt = echt; }
            f.Oeffne("Tweaks"); Pumpe(80); f.Oeffne("Windows-ISO"); Pumpe(80); Ist(Kontofeld(f) != null && Kontofeld(f).Text == "Max Muster" && Da(f, erstellen), "Name bleibt in dieser Sitzung gemerkt"); foreach (var x in o.Skip(1)) Klick(f, x);
            Klick(f, erstellen); Ist(o.All(x => Alle<System.Windows.Controls.TextBlock>(f).Count(t => t.IsVisible && t.Text == x) == 2) && Alle<System.Windows.Controls.TextBlock>(f).Any(t => t.Text == "Max Muster"), "Nachfrage nennt jede Option und den Namen");
            foreach (var x in new[] { T("asks for a new password", "verlangt Windows ein neues"), T("anyone can use the PC", "kommt jeder an den PC"), T("“I don't have internet”", "„Ich habe kein Internet“"), T("Check SmartScreen", "Prüfe danach SmartScreen"), T("your data is less protected", "sind deine Daten weniger geschützt"), T("Microsoft doesn't support this", "Microsoft unterstützt das nicht"), T("You choose the drive and the edition yourself", "Laufwerk und Edition wählst du") }) Ist(Steht(f, x), "Folge genannt: " + x);
            Ist(Alle<System.Windows.Controls.TextBlock>(f).Count(t => t.IsVisible && t.Text.Contains(T("Windows then asks for a name itself", "fragt Windows danach selbst nach einem Namen"))) == 1, "mit Konto steht das nur auf der Seite"); Knips(f, bild("einrichtung")); los(); warteAuf(T("The new ISO is ready.", "Die neue ISO ist fertig.")); Klick(f, T("Close", "Schließen"));
            using (var l = new IsoLeser(ziel)) Ist(System.Text.Encoding.UTF8.GetString(l.Lies(l.Dateien["Autounattend.xml"])) == WindowsIso.Antwortdatei(new IsoWahl { Konto = "Max Muster", OhneInternet = true, Datenschutz = true, OhneVerschluesselung = true, OhnePruefung = true }, "amd64"), "Auswahl der Einrichtung steht in der ISO");
            var ort = Fenster.Einstellungen.Substring(5); using (var k = Registry.CurrentUser.OpenSubKey(ort)) Ist(!k.GetValueNames().Any(v => (k.GetValue(v) + "").Contains("Muster")), "Name steht in keiner Einstellung");
            foreach (var x in o) Klick(f, x); Klick(f, apps); Klick(f, Uebernehmen); Ist(Kontofeld(f) == null && Da(f, erstellen), "wieder wie vorher");
        }
        static volatile bool stoppGedrueckt; // hält das Erstellen an, bis der Test auf Abbrechen gedrückt hat

        // Zeichnet das Fenster unsichtbar in PNG-Dateien. Liest dabei echte Daten, ändert nichts.
        static void Bilder(string ordner, string lauf)
        {
            var de = lauf.EndsWith("-de"); var ablauf = lauf.StartsWith("ablauf"); var zugang = lauf.StartsWith("zugang-"); if (!new[] { "technik", "ablauf", "zugang-technik" }.Contains(de ? lauf.Substring(0, lauf.Length - 3) : lauf)) throw new ArgumentException("Unbekannter Lauf: " + lauf);
            Directory.CreateDirectory(ordner); new Application();
            // Das Fenster liest hier aus leeren Probe-Schlüsseln, nie aus den echten. Beim Öffnen darf keine Übernahme laufen.
            var echte = new[] { Fenster.Einstellungen, Speicher.Basis, Fenster.Einstellungen + Uebernahme.Marke, Speicher.Basis + Uebernahme.Marke }; var vorher = echte.Select(Registrierung.Gibt).ToList();
            Fenster.Einstellungen = @"HKCU\Software\" + wurzel + @"\Einstellungen"; Speicher.Basis = @"HKCU\Software\" + wurzel + @"\Speicher";
            // Einstellungen wie aus einer älteren Version: mit einem Stil, den es nicht mehr gibt, und ohne Sprache. Nur der deutsche Lauf hat eine gespeicherte Wahl.
            Registrierung.Schreib(Fenster.Einstellungen, "Stil", "win", RegistryValueKind.String); Registrierung.Schreib(Fenster.Einstellungen, "Helligkeit", "light", RegistryValueKind.String); Registrierung.Schreib(Fenster.Einstellungen, "UpdateSuche", "aus", RegistryValueKind.String); /* sonst ist das Limit von GitHub schnell erreicht */ if (de) Registrierung.Schreib(Fenster.Einstellungen, "Sprache", "de", RegistryValueKind.String); Sprache.Deutsch = !de; System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var f = new Fenster { merkeGruppen = false, Left = -6000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; Fenster.Bewegung = () => false; /* sonst zeigt ein Bild einen halb eingeblendeten Dialog */ f.machePunkt = n => { throw new InvalidOperationException("Tests legen keinen Punkt an."); }; f.oeffne = z => Ist(false, "Test wollte öffnen: " + z);
            // Auch der Autostart ist erfunden oder eine Probe, nie der echte.
            var start = @"HKCU\Software\" + wurzel + @"\Start"; var startOrdner = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wut-" + Guid.NewGuid().ToString("N")); if (ablauf) { Startprobe(start, startOrdner + @"\Startup"); Autostart.Ablage = startOrdner + @"\Ablage"; f.holeAutostart = () => Autostart.Lies(ProbeOrte(start, startOrdner + @"\Startup"), 60000); /* Nach 5 Sekunden gilt ein Ort sonst als nicht prüfbar, das ist auf einem ausgelasteten PC zu knapp. Die Grenze selbst prüft „Startpruefung“. */ } else f.holeAutostart = StartBeispiele; f.Show();
            var ende = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende);
            Ist(f.Bereit, "Daten geladen"); Ist(Sprache.Deutsch == de, "Sprache aus den Einstellungen, sonst Englisch"); Ist(f.Title == "WUT – Win Utility Tools" && Steht(f, "WUT"), "Kürzel in Titel und Menü");
            if (zugang) { Zugangslauf(f, ordner); f.Close(); Ist(echte.Select(Registrierung.Gibt).SequenceEqual(vorher), "Zugang hat an den echten Schlüsseln nichts angelegt"); return; }
            if (ablauf) { try { Ablauf(f, ordner); Startablauf(f, ordner, start); } finally { Directory.Delete(startOrdner, true); } f.Close(); Ist(echte.Select(Registrierung.Gibt).SequenceEqual(vorher), "Ablauf hat an den echten Schlüsseln nichts angelegt"); return; }
            foreach (var a in Fenster.Akzente.Keys) { f.Stelle(a, false); Kontrast(f, a); }
            f.Stelle("Türkis", false);
            foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(120); Knips(f, System.IO.Path.Combine(ordner, "seite-" + n + ".png")); }
            // Die ISO-Seite mit einer erfundenen Datei, zuerst ohne Auswahl.
            f.iso = new IsoInfo { Pfad = @"C:\ISO\" + T("Win11_25H2_English_x64.iso", "Win11_25H2_German_x64.iso"), Groesse = 7730941133, Architektur = "amd64", Editionen = "Home|Home N|Home Single Language|Education|Education N|Pro|Pro N|Pro Education|Pro for Workstations".Split('|').Select(e => "Windows 11 " + e).ToArray() };
            f.Oeffne("Windows-ISO"); Pumpe(120); Ist(f.fuerIso.K.Count == 0 && Da(f, Allesauf) && Haken(f, T("Leave out preinstalled apps", "Vorinstallierte Apps weglassen")).IsChecked == true && Haken(f, T("Include the drivers of this PC", "Treiber dieses PCs übernehmen")).IsChecked == false, "ISO: Vorauswahl wie im Mockup"); Knips(f, System.IO.Path.Combine(ordner, "iso.png")); Auswahlbilder(f, System.IO.Path.Combine(ordner, "auswahl"));
            // Mit allen Optionen der Einrichtung, in einem hohen Fenster ganz zu sehen.
            f.Height = 1500; foreach (var x in Einrichtungsoptionen) Klick(f, x); Kontofeld(f).Text = "Max Muster"; Pumpe(150); Lesbar(f, "einrichtung"); Knips(f, System.IO.Path.Combine(ordner, "einrichtung.png")); foreach (var x in Einrichtungsoptionen) Klick(f, x); Ist(Kontofeld(f) == null, "Namensfeld wieder zu"); f.Height = 800; Pumpe(100);
            // Jede Seite im kleinsten Fenster.
            f.Width = f.MinWidth; f.Height = f.MinHeight; foreach (var n in f.SeitenNamen) { f.Oeffne(n); Pumpe(120); Knips(f, System.IO.Path.Combine(ordner, "klein-" + n + ".png")); } f.Width = 1240; f.Height = 800;
            f.Oeffne("Einstellungen"); Pumpe(100); Ist(Steht(f, T("not affiliated with Microsoft", "gehört nicht zu Microsoft")), "Hinweis zu Microsoft"); f.Height = 1300; Pumpe(200); foreach (Laufart x in Enum.GetValues(typeof(Laufart))) { Lage.Art = x; f.Oeffne("Übersicht"); f.Oeffne("Einstellungen"); Pumpe(100); Ist(Steht(f, Lage.ArtName) && Steht(f, Lage.ArtText) && Steht(f, Lage.DatenText), "Einstellungen nennen Art und Datenort: " + x); Lesbar(f, "einstellungen-" + x); } Lage.Art = Laufart.Einzeln; f.Oeffne("Einstellungen"); Pumpe(100); Knips(f, System.IO.Path.Combine(ordner, "einstellungen-hoch.png")); f.Height = 800; Pumpe(100);
            Boxen(f, System.IO.Path.Combine(ordner, "boxen")); Startbilder(f, System.IO.Path.Combine(ordner, "start")); Popupdetails(f, System.IO.Path.Combine(ordner, "details")); Paketdialog(f, System.IO.Path.Combine(ordner, "paket")); Datumsseite(f, System.IO.Path.Combine(ordner, "datum"));
            Bewegt(); Umschalten(f, de);
            Reihenfolge(f, System.IO.Path.Combine(ordner, "reihenfolge"));
            UntenLinks(f, System.IO.Path.Combine(ordner, "unten"));
            f.Close();
            Ist(echte.Select(Registrierung.Gibt).SequenceEqual(vorher), "Fenster hat an den echten Schlüsseln nichts angelegt");
        }

        // Text braucht auf jeder Fläche, auf der er stehen kann, mindestens 4,5:1. Kästchen, Schalter und Fokusrahmen brauchen 3:1.
        static void Kontrast(Fenster f, string wo)
        {
            Func<string, Color> c = k => ((SolidColorBrush)f.Resources[k]).Color; Func<byte, double> l = b => { var x = b / 255.0; return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); };
            Func<string, double> hell = k => .2126 * l(c(k).R) + .7152 * l(c(k).G) + .0722 * l(c(k).B);
            Action<string, double, string> pruefe = (vorn, soll, hinten) => { foreach (var h in hinten.Split(' ')) { var a = hell(vorn); var b = hell(h); var w = (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05); Ist(w >= soll, "Kontrast " + wo + ": " + vorn + " auf " + h + " " + w.ToString("0.00")); } };
            pruefe("Text", 4.5, "Bg Fl Fl2 Hoch Kn KnHover KnDruck Hover Zart NavHier NavHover ZeFl RotZ RotZart"); pruefe("Leise", 4.5, "Bg Fl Hoch Kn KnHover KnDruck Hover Zart ZeFl RotZart");
            pruefe("Ak", 4.5, "Bg Fl Hoch Hover Zart NavHier ZeFl"); pruefe("AufAk", 4.5, "Ak AkHover Rot RotHover"); pruefe("Gelb", 4.5, "GelbZ"); pruefe("Rot", 4.5, "RotZ RotZart Hoch Bg Hover NavHover ZeFl KnHover KnDruck"); pruefe("Ak", 3, "Kn KnHover KnDruck RotZart");
        }
        // Den Fokusrahmen legt Windows über das Fenster, auf den anderen Bildern fehlt er. Hier wird er über die Zeilen gezeichnet.
        static void Fokusbild(Fenster f, string[] zeilen, string datei)
        {
            var d = new DrawingVisual(); double y = 0, breite = 0;
            using (var z = d.RenderOpen()) foreach (var n in zeilen)
            {
                var p = n.Split('|'); var c = Haken(f, T(p[0], p.Last())); Ist(c != null && c.FocusVisualStyle == f.FindResource("FokusInnen"), "Zeile mit Fokusrahmen: " + n); if (c == null) continue; var r = new Rect(0, y, c.ActualWidth, c.ActualHeight); y += r.Height + 6; breite = Math.Max(breite, r.Width);
                var k = new System.Windows.Controls.Control(); k.Resources.MergedDictionaries.Add(f.Resources); k.Style = c.FocusVisualStyle; k.Measure(r.Size); k.Arrange(new Rect(r.Size)); k.UpdateLayout(); var rahmen = Alle<System.Windows.Shapes.Rectangle>(k).Single(); Ist(rahmen.Margin.Left >= 2 && rahmen.StrokeThickness == 2 && Farbton(rahmen.Stroke) == Farbton((Brush)f.Resources["Ak"]), "Fokusrahmen liegt frei innerhalb der Box");
                foreach (var v in new Visual[] { c, k }) z.DrawRectangle(new VisualBrush(v) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(r.Size) }, null, r);
            }
            var b = new RenderTargetBitmap((int)breite, (int)y, 96, 96, PixelFormats.Pbgra32); b.Render(d); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(datei)) e.Save(s);
        }
        static Color Farbton(Brush b) { return ((SolidColorBrush)b).Color; }
        // Die Boxen aller Listen: runder Rahmen, gleiche Höhe je Reihe, Kennzeichnung von Vorgemerktem und von Entfernungen. Alle Einträge sind erfunden oder stehen in den Listen.
        static void Boxen(Fenster f, string bild)
        {
            var warte = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < warte);
            var pc = f.aufDemPc; var inst = f.installiert; var da = f.vorhandeneApps; var up = f.updates; var auto = f.autostart; f.OhneLadefehler();
            Func<string, Color> farbe = k => Farbton((Brush)f.Resources[k]);
            Func<List<System.Windows.Controls.Border>> boxen = () => Alle<System.Windows.Controls.Border>(f).Where(x => x.IsVisible && !(x.TemplatedParent is System.Windows.Controls.Button) && x.CornerRadius == (CornerRadius)f.Resources["R2"] && x.BorderThickness == new Thickness(1) && x.Padding == (Thickness)f.Resources["Zp"]).ToList();
            Func<string, System.Windows.Controls.Border> box = name => { DependencyObject o = Haken(f, name); var h = o as System.Windows.Controls.CheckBox; if (h != null && h.Style == f.FindResource("ZeileHaken")) return Alle<System.Windows.Controls.Border>(h).First(); while (!(o is System.Windows.Controls.Border) || ((FrameworkElement)o).Style != f.FindResource("Zeile")) o = VisualTreeHelper.GetParent(o); return (System.Windows.Controls.Border)o; };
            Action<string, bool, string> zustand = (name, an, rot) =>
            {
                Pumpe(80); var b = box(name); var c = Haken(f, name); var wo = bild.Substring(bild.LastIndexOf('\\') + 1) + ", " + name + (an ? ", an" : ", aus"); var text = rot != null ? T("Will be removed", "Wird entfernt") : T("Queued", "Vorgemerkt");
                Ist(Farbton(b.BorderBrush) == farbe(!an ? "Rand" : rot ?? "Ak") && Farbton(b.Background) == farbe(!an ? "ZeFl" : rot != null ? "RotZart" : "Zart"), "Rahmen und Tönung: " + wo);
                Ist(Alle<System.Windows.Controls.TextBlock>(b).Any(x => x.IsVisible && x.Text == text) == an, "Text dazu: " + wo);
                Ist(System.Windows.Automation.AutomationProperties.GetItemStatus(c) == (an ? text : "") && System.Windows.Automation.AutomationProperties.GetHelpText(c) == (an ? text : rot != null ? T("Check to remove", "Zum Entfernen anhaken") : ""), "für Vorleseprogramme: " + wo);
            };
            Action<string> kreuz = name => { var c = Haken(f, name); var p = Alle<System.Windows.Shapes.Path>(c).First(x => x.Name == "h"); Ist(p.IsVisible && Math.Abs(p.Data.Bounds.Width - p.Data.Bounds.Height) < .01 && Farbton(((System.Windows.Controls.Border)VisualTreeHelper.GetParent(p)).Background) == farbe("Rot"), "rotes Kreuz statt Haken: " + name); };
            Func<string, System.Windows.Controls.Button> popup = text => Alle<System.Windows.Controls.Button>(f).FirstOrDefault(x => x.IsVisible && x.Content as string == text);
            Action<string, bool> knopf = (text, rot) => { var b = popup(text); Ist(b != null && Farbton(b.Background) == farbe(rot ? "Rot" : "Ak"), "Knopf im Popup: " + text); };
            Func<string, bool> warnung = text => Steht(f, T("This page uninstalls, it doesn't install.", "Hier wird deinstalliert, nicht installiert.")) && Steht(f, text);

            var apps = Json.Lade<string[][]>("windows-apps.json"); f.vorhandeneApps = new HashSet<string>(apps.Select(a => a[0]), StringComparer.OrdinalIgnoreCase); f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Discord.Discord", "Brave.Brave" };
            f.aufDemPc = new[] { "7-Zip 26.01|26.01", "Audacity|3.7.7", "Blender|5.0.1", "GIMP|3.0.6", "Inkscape|1.4.3", "KeePassXC|2.7.11", "Krita|5.2.14", "LibreOffice|25.8.4", "Notepad++|8.9", "OBS Studio|32.0.4", "VLC media player|3.0.22", "WinSCP|6.5.5" }.Select(x => x.Split('|')).Select(x => new Installiertes { Name = x[0], Version = x[1], Arp = new[] { @"ARP\Machine\X64\WUT-Probe-" + x[0] } }).ToList(); f.aufDemPc[0].Fest = true;
            f.updates = new List<ProgrammUpdate> { new ProgrammUpdate { Id = "Probe.A", Name = "Probe A", Alt = "1.0", Neu = "2.0" }, new ProgrammUpdate { Id = "Probe.B", Name = "Probe B", Alt = "1.0", Neu = "1.1" } };
            f.autostart = new List<AutostartEintrag> { new AutostartEintrag { Name = "Probe A", Befehl = @"C:\Probe\a.exe", Exe = @"C:\Probe\a.exe", An = true, Freigabe = "Probe", Quelle = () => "Probe" }, new AutostartEintrag { Name = "Probe B", Befehl = @"C:\Probe\b.exe", Exe = @"C:\Probe\b.exe", Freigabe = "Probe", Quelle = () => "Probe" } };

            // Jede Zeile jeder Liste hat denselben Rahmen, in Kacheln je Reihe gleich hoch.
            foreach (var seite in new[] { "Programme", "Deinstallieren", "Programm-Updates", "Windows-Apps", "Autostart", "Tweaks", "Windows Update", "Werkzeuge" })
            {
                f.Oeffne(seite); Pumpe(150); f.AllesAuf(); Pumpe(150); var l = boxen(); var zeilen = Alle<System.Windows.Controls.Primitives.ToggleButton>(f).Count(x => x.IsVisible && (x is System.Windows.Controls.RadioButton || x is System.Windows.Controls.CheckBox));
                Ist(l.Count >= Math.Max(2, zeilen) && l.All(x => Farbton(x.BorderBrush) != farbe("Bg") && x.ActualHeight > 15), "Rahmen um jeden Eintrag: " + seite + " " + l.Count + " bei " + zeilen);
                var orte = l.Select(x => Ort(f, x)).ToList(); Ist(orte.GroupBy(o => Math.Round(o.Top)).All(g => g.Max(o => o.Height) - g.Min(o => o.Height) < 1.1), "Reihe gleich hoch: " + seite);
                Ist(orte.All(o => !orte.Any(p => p != o && p.IntersectsWith(o))), "Abstand zwischen den Boxen: " + seite);
            }
            // Ohne eigene Rahmen im Rahmen: ein einzelner Eintrag auf einer Fläche.
            f.Oeffne("Windows-ISO"); Pumpe(150); Ist(boxen().Count == 9, "kein doppelter Rahmen um einzelne Karten");

            // Windows-Apps
            f.Oeffne("Windows-Apps"); Pumpe(200); Ist(Steht(f, T("Remove Windows apps", "Windows-Apps entfernen")) && warnung(T("removed for all users. You can get them back from the Microsoft Store.", "für alle Benutzer entfernt. Über den Microsoft Store bekommst du sie zurück.")), "Windows-Apps als Entfernen gekennzeichnet");
            const string clip = "Clipchamp"; var zweite = Eintrag.AppName(apps.First(a => a[0] == "Microsoft.Copilot")); zustand(clip, false, "Rot"); var hoch = box(clip).ActualHeight;
            Klick(f, clip); zustand(clip, true, "Rot"); kreuz(clip); knopf(T("Remove 1 app", "1 App entfernen"), true); Ist(Math.Abs(box(clip).ActualHeight - hoch) < .1, "Box springt beim Anhaken nicht");
            Klick(f, zweite); zustand(zweite, true, "Rot"); knopf(T("Remove 2 apps", "2 Apps entfernen"), true); Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Pumpe(100); Knips(f, bild + "-apps.png");
            var art = Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible && x.Text == T("Remove Windows app for all users", "Windows-App für alle Benutzer entfernen")).ToList(); Ist(art.Count == 2 && art.All(x => Farbton(x.Foreground) == farbe("Rot")), "Entfernungen im Popup rot und als Text");
            Fokusbild(f, new[] { clip, "Camera|Kamera" }, bild + "-fokus.png");
            // Die Nachfrage bleibt.
            Klick(f, T("Remove 2 apps", "2 Apps entfernen")); Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Da(f, T("Apply now", "Jetzt anwenden")), "Nachfrage vor dem Entfernen"); Knips(f, bild + "-nachfrage.png"); Klick(f, T("Cancel", "Abbrechen"));

            // Dazu ein Programm zum Entfernen, dann eines zum Installieren.
            f.Oeffne("Deinstallieren"); Pumpe(200); Ist(warnung(T("you have to install it again", "wenn du sie neu installierst")) && !Steht(f, "Microsoft Store"), "Deinstallieren gekennzeichnet, ohne Hinweis auf den Store"); Ist(!Haken(f, "7-Zip 26.01 26.01").IsEnabled, "nicht Entfernbares gesperrt");
            Klick(f, "Audacity 3.7.7"); zustand("Audacity 3.7.7", true, "Rot"); kreuz("Audacity 3.7.7"); knopf(T("Remove 3 entries", "3 Einträge entfernen"), true);
            f.Oeffne("Programme"); Pumpe(200); zustand("Signal", false, null); hoch = box("Signal").ActualHeight; Klick(f, "Signal"); zustand("Signal", true, null); Ist(Math.Abs(box("Signal").ActualHeight - hoch) < .1, "Kachel springt nicht"); knopf(T("Apply", "Anwenden"), false); Ist(popup(T("Remove 3 entries", "3 Einträge entfernen")) == null, "gemischt heißt der Knopf Anwenden");
            var weg = Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible && (x.Text == T("Uninstall program", "Programm deinstallieren") || x.Text == T("Remove Windows app for all users", "Windows-App für alle Benutzer entfernen"))).ToList(); var dazu = Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible && x.Text == T("Install program", "Programm installieren")).ToList();
            Ist(weg.Count == 3 && weg.All(x => Farbton(x.Foreground) == farbe("Rot")) && dazu.Count == 1 && Farbton(dazu[0].Foreground) == farbe("Leise"), "gemischt: nur Entfernungen rot"); Knips(f, bild + "-gemischt.png");
            var grau = Haken(f, T("Discord, installed", "Discord, installiert")); Ist(!grau.IsEnabled && Farbton(Alle<System.Windows.Controls.Border>(grau).First().Background).A == 0, "Installiertes ohne Fläche, also klar anders"); Klick(f, T("Discard all", "Alle verwerfen")); zustand("Signal", false, null);

            // Bilder der Seiten mit Auswahl, normal und im kleinsten Fenster. Im kleinen Fenster auch zweistellig.
            foreach (var klein in new[] { false, true })
            {
                var b = f.Width; var h = f.Height; if (klein) { f.Width = f.MinWidth; f.Height = f.MinHeight; } Pumpe(150); Action<string, string[], string> knips = (seite, l, name) => { f.Oeffne(seite); Pumpe(150); foreach (var x in l) Klick(f, x); Pumpe(100); Knips(f, bild + (klein ? "-klein-" : "-") + name + ".png"); };
                Action leeren = () => { Klick(f, Alle<System.Windows.Controls.Primitives.ToggleButton>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.EndsWith(T(" queued", " vorgemerkt")))); Klick(f, T("Discard all", "Alle verwerfen")); };
                knips("Programme", new[] { "Floorp", "LibreWolf", "Element" }, "programme"); leeren(); knips("Deinstallieren", new[] { "Blender 5.0.1", "GIMP 3.0.6" }, "deinstallieren"); knopf(T("Remove 2 programs", "2 Programme entfernen"), true); leeren(); knips("Windows-Apps", new[] { clip, zweite }, "apps-zu"); leeren();
                knips("Tweaks", new[] { T("Turn off activity history", "Aktivitätsverlauf ausschalten"), T("Block location", "Standort sperren") }, "tweaks"); zustand(T("Block location", "Standort sperren"), true, null); leeren(); zustand(T("Block location", "Standort sperren"), false, null);
                knips("Programm-Updates", new[] { "Probe A" }, "updates"); zustand("Probe A", true, null); leeren(); knips("Autostart", new[] { "Probe B" }, "autostart"); zustand("Probe B", true, null); leeren(); knips("Werkzeuge", new string[0], "werkzeuge"); knips("Windows Update", new string[0], "windowsupdate");
                if (klein) { f.Oeffne("Deinstallieren"); Pumpe(150); foreach (var x in f.aufDemPc.Where(p => !p.Fest)) Klick(f, x.Name + " " + x.Version); knopf(T("Remove 11 programs", "11 Programme entfernen"), true); Knips(f, bild + "-klein-elf.png"); leeren(); }
                f.Width = b; f.Height = h; Pumpe(150);
            }
            f.aufDemPc = pc; f.installiert = inst; f.vorhandeneApps = da; f.updates = up; f.autostart = auto; f.Oeffne("Übersicht"); Pumpe(100);
        }

        // ---------- Autostart in der Oberfläche ----------
        // Erfunden, damit kein Bild echte Einträge zeigt.
        static List<AutostartEintrag> StartBeispiele()
        {
            Func<string, string, bool, Func<string>, AutostartEintrag> n = (name, befehl, an, wo) => new AutostartEintrag { Name = name, Befehl = befehl, Stempel = befehl, An = an, Freigabe = "Probe", Quelle = wo };
            Func<string> du = () => T("Only for you", "Nur für dich"), alle = () => T("For all users", "Für alle Benutzer"), ordner = () => T("Startup folder", "Autostart-Ordner");
            var l = new List<AutostartEintrag> { n("Backup Agent", @"""C:\Program Files\Backup Agent\agent.exe"" --tray", true, alle), n("Beispiel Chat", @"C:\Program Files\Beispiel Chat\chat.exe --hidden", true, du), n("Example Cloud", @"""C:\Program Files\Example Cloud\cloud.exe"" /background", true, alle), n("Music Player", @"""C:\Program Files\Music Player\player.exe""", false, du),
                n("Network Tool", @"\\server\tools\tool.exe", true, du), n("OldSync", @"""C:\Program Files\OldSync\OldSync.exe"" -startup", true, du), n("Photo Import.lnk", @"C:\ProgramData\Startup\Photo Import.lnk", true, ordner), n("Updater", "", false, alle) };
            Action<int, Befund, Func<string>> stand = (i, b, g) => { l[i].Stand = b; l[i].Grund = g; }; stand(4, Befund.Offen, () => T("It is on the network.", "Liegt im Netzwerk.")); stand(5, Befund.Defekt, () => T("File not found: ", "Datei nicht gefunden: ") + @"C:\Program Files\OldSync\OldSync.exe"); stand(6, Befund.Defekt, () => T("The target of the shortcut is missing: ", "Das Ziel der Verknüpfung fehlt: ") + @"C:\Tools\PhotoImport.exe"); stand(7, Befund.Defekt, () => T("The command is empty.", "Der Befehl ist leer."));
            return l;
        }
        static string Loeschknopf(string name) { return T("Delete " + name, name + " löschen"); }
        static string Behalteknopf(string name) { return T("Keep " + name, name + " behalten"); }
        static string Aufraeumknopf(int n) { return T("Clean up broken entries (" + n + ")", "Defekte Einträge aufräumen (" + n + ")"); }
        static System.Windows.Controls.Button Knopf(Fenster f, string name) { return Alle<System.Windows.Controls.Button>(f).FirstOrDefault(x => x.IsVisible && !IstRund(x) && (System.Windows.Automation.AutomationProperties.GetName(x) == name || x.Content as string == name)); }
        static System.Windows.Controls.Border Startbox(Fenster f, string schalter) { DependencyObject o = Haken(f, schalter); while (!(o is System.Windows.Controls.Border) || ((FrameworkElement)o).Style != f.FindResource("Zeile")) o = VisualTreeHelper.GetParent(o); return (System.Windows.Controls.Border)o; }
        static List<string> Startreihe(Fenster f) { return Alle<System.Windows.Controls.CheckBox>(f).Where(x => x.IsVisible && x.Style == f.FindResource("Schalter")).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).ToList(); }
        static void Leere(Fenster f) { Klick(f, Alle<System.Windows.Controls.Primitives.ToggleButton>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.EndsWith(T(" queued", " vorgemerkt")))); Klick(f, T("Discard all", "Alle verwerfen")); }

        // Marken, Reihenfolge, Farben und Knopftexte, mit erfundenen Einträgen.
        static void Startbilder(Fenster f, string bild)
        {
            var alt = f.autostart; f.autostart = StartBeispiele(); var kaputt = T(", broken", ", defekt"); Func<string, Color> farbe = k => Farbton((Brush)f.Resources[k]); f.Oeffne("Autostart"); Pumpe(150);
            Ist(string.Join("|", Startreihe(f)) == "OldSync" + kaputt + "|Photo Import.lnk" + kaputt + "|Updater" + kaputt + "|Backup Agent|Beispiel Chat|Example Cloud|Music Player|Network Tool", "defekte oben: " + string.Join("|", Startreihe(f)));
            Ist(Alle<System.Windows.Controls.TextBlock>(f).Count(x => x.IsVisible && x.Text == T("Broken", "Defekt")) == 3 && Steht(f, T("File not found: ", "Datei nicht gefunden: ") + @"C:\Program Files\OldSync\OldSync.exe") && Steht(f, T("The command is empty.", "Der Befehl ist leer.")) && Steht(f, T("Can't be checked: It is on the network.", "Nicht prüfbar: Liegt im Netzwerk.")), "Marke und Gründe"); Knips(f, bild + ".png");
            Action<string, string> box = (name, art) =>
            {
                var b = Startbox(f, name); var c = Haken(f, name); var text = art == "weg" ? T("Will be deleted", "Wird gelöscht") : art == "an" ? T("Queued", "Vorgemerkt") : "";
                Ist(Farbton(b.BorderBrush) == farbe(art == "weg" ? "Rot" : art == "an" ? "Ak" : "Rand") && Farbton(b.Background) == farbe(art == "weg" ? "RotZart" : art == "an" ? "Zart" : "ZeFl"), "Rahmen und Tönung, " + name + " " + art);
                Ist(string.Join("", Alle<System.Windows.Controls.TextBlock>(b).Where(x => x.IsVisible && (x.Text == T("Will be deleted", "Wird gelöscht") || x.Text == T("Queued", "Vorgemerkt"))).Select(x => x.Text)) == text && System.Windows.Automation.AutomationProperties.GetItemStatus(c) == text, "Text dazu, " + name + " " + art); Ist(c.IsEnabled == (art != "weg"), "Schalter nur ohne Löschen frei, " + name + " " + art);
            };
            // Ein intakter Eintrag: Löschen, Behalten, Schalten. Nie beides zugleich.
            box("Backup Agent", ""); var hoch = Startbox(f, "Backup Agent").ActualHeight; Klick(f, Loeschknopf("Backup Agent")); box("Backup Agent", "weg"); Ist(Haken(f, "Backup Agent").IsChecked == true && Math.Abs(Startbox(f, "Backup Agent").ActualHeight - hoch) < .1, "Schalter bleibt stehen, nichts springt"); var p = Knopf(f, T("Delete 1 entry", "1 Eintrag löschen")); Ist(p != null && Farbton(p.Background) == farbe("Rot"), "roter Knopf im Popup"); Ist(f.Ausfuhr().Count == 0, "Löschen kommt nicht in den Export");
            Klick(f, Behalteknopf("Backup Agent")); box("Backup Agent", ""); Ist(Knopf(f, T("Delete 1 entry", "1 Eintrag löschen")) == null, "Behalten nimmt es zurück"); Klick(f, "Backup Agent"); box("Backup Agent", "an"); Ist(Da(f, T("Apply", "Anwenden")), "Schalten heißt Anwenden"); Klick(f, Loeschknopf("Backup Agent")); box("Backup Agent", "weg"); Ist(Steht(f, T("1 change", "1 Änderung")) && Haken(f, "Backup Agent").IsChecked == true, "Löschen ersetzt das Schalten"); Klick(f, Behalteknopf("Backup Agent"));
            // Aufräumen merkt nur Defekte vor. Ein Klick in der Zeile gibt den Knopf wieder frei.
            Klick(f, "OldSync" + kaputt); box("OldSync" + kaputt, "an"); Klick(f, Aufraeumknopf(3)); foreach (var x in new[] { "OldSync", "Photo Import.lnk", "Updater" }) box(x + kaputt, "weg"); foreach (var x in new[] { "Network Tool", "Backup Agent" }) box(x, ""); Ist(Da(f, T("Delete 3 entries", "3 Einträge löschen")) && !Knopf(f, Aufraeumknopf(3)).IsEnabled, "Aufräumen merkt die drei Defekten vor");
            Klick(f, T("3 changes queued", "3 Änderungen vorgemerkt")); Pumpe(80); Ist(Alle<System.Windows.Controls.TextBlock>(f).Count(x => x.IsVisible && x.Text == T("Delete startup entry", "Autostart-Eintrag löschen") && Farbton(x.Foreground) == farbe("Rot")) == 3, "Liste im Popup rot"); Knips(f, bild + "-vorgemerkt.png"); Klick(f, T("3 changes queued", "3 Änderungen vorgemerkt"));
            Klick(f, Behalteknopf("Updater")); Ist(Knopf(f, Aufraeumknopf(3)).IsEnabled && Da(f, T("Delete 2 entries", "2 Einträge löschen")), "nach Behalten wieder frei"); Klick(f, "Music Player"); box("Music Player", "an"); Ist(Da(f, T("Apply", "Anwenden")) && Knopf(f, T("Delete 2 entries", "2 Einträge löschen")) == null, "gemischt heißt der Knopf Anwenden"); Leere(f); box("OldSync" + kaputt, "");
            // Im kleinsten Fenster.
            var w = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(150); Klick(f, Aufraeumknopf(3)); Klick(f, "Beispiel Chat"); Pumpe(100); Knips(f, bild + "-klein.png"); Leere(f); f.Width = w; f.Height = h; Pumpe(100);
            f.Oeffne("Übersicht"); Pumpe(100); Ist(Steht(f, T("4 programs start with Windows, 3 broken", "4 Programme starten mit, 3 defekt")), "Übersicht zählt Defekte nicht mit");
            f.autostart = f.autostart.Where(x => !x.Defekt).ToList(); f.Oeffne("Autostart"); Pumpe(100); Ist(!Alle<System.Windows.Controls.Button>(f).Any(x => (x.Content as string ?? "").StartsWith(T("Clean up broken", "Defekte Einträge"))), "ohne Defekte kein Knopf"); f.autostart = new List<AutostartEintrag>(); f.Oeffne("Autostart"); Pumpe(100); Ist(Steht(f, T("Nothing starts on its own.", "Es startet nichts von selbst.")), "leere Liste"); f.autostart = alt; f.Oeffne("Übersicht"); Pumpe(100);
        }

        // ---------- Details im Popup ----------
        static Aufklapper Details(Fenster f, string name) { return Alle<Aufklapper>(f).FirstOrDefault(x => x.IsVisible && x.Style == f.FindResource("Klapp") /* im Popup, nicht der auf der Seite „Tweaks“ */ && x.Content as string == "Details" && System.Windows.Automation.AutomationProperties.GetName(x) == T("Details about ", "Details zu ") + name); }
        static string Klappstand(Aufklapper a) { var p = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(a); return ((System.Windows.Automation.Provider.IExpandCollapseProvider)p.GetPattern(System.Windows.Automation.Peers.PatternInterface.ExpandCollapse)).ExpandCollapseState.ToString(); }
        static void KlickDetails(Fenster f, string name) { var b = Details(f, name); Ist(b != null, "Details zu " + name); if (b == null) return; b.IsChecked = b.IsChecked != true; b.Focus(); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(80); }
        static System.Windows.Controls.ScrollViewer Popuprolle(Fenster f) { return Alle<System.Windows.Controls.ScrollViewer>(f).First(x => x.IsVisible && System.Windows.Automation.AutomationProperties.GetName(x) == T("Queued changes", "Vorgemerkte Änderungen")); }
        // Alles ist erfunden oder steht in den Listen. Angewendet wird nichts.
        static void Popupdetails(Fenster f, string bild)
        {
            var warte = DateTime.Now.AddSeconds(90); while (!f.Bereit && DateTime.Now < warte) Pumpe(200); var inst = f.installiert; var pakete = f.vorhandeneApps; f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.vorhandeneApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.OhneLadefehler();
            Func<int, string> kopf = n => T(n + " changes queued", n + " Änderungen vorgemerkt"); var winget = T("WUT gets the latest version with WinGet", "WUT holt die neueste Version mit WinGet"); Func<string, bool> offen = id => Alle<System.Windows.Controls.TextBlock>(Popuprolle(f)).Any(x => x.IsVisible && x.Text.Contains(id));
            f.Oeffne("Programme"); Pumpe(150); Klick(f, "Brave"); Klick(f, "Google Chrome"); Knips(f, bild + "-zugeklappt.png"); Klick(f, kopf(2)); Ist(!offen(winget) && Klappstand(Details(f, "Brave")) == "Collapsed", "Details sind erst zu"); Knips(f, bild + "-zu.png");
            var kn = Details(f, "Brave"); Ist(kn.IsTabStop && kn.Focusable && kn.FocusVisualStyle != null && System.Windows.Input.KeyboardNavigation.GetAcceptsReturn(kn), "Details mit der Tastatur erreichbar");
            KlickDetails(f, "Brave"); Ist(offen(winget) && offen("Brave.Brave") && !offen("Google.Chrome") && Klappstand(Details(f, "Brave")) == "Expanded" && Klappstand(Details(f, "Google Chrome")) == "Collapsed", "nur Brave aufgeklappt"); Knips(f, bild + "-auf.png");
            var worte = Alle<System.Windows.Controls.TextBlock>(Popuprolle(f)).Where(x => x.IsVisible && x.Text.Contains(winget)).ToList(); var technik = Alle<System.Windows.Controls.TextBlock>(Popuprolle(f)).First(x => x.IsVisible && x.Text.Contains("Brave.Brave")); Ist(worte.Count == 1 && technik.FontSize < worte[0].FontSize && technik.FontSize >= 11, "Technisches kleiner darunter");

            // Neuzeichnen, Seite, Sprache und Stand ändern: Details und Fokus bleiben.
            Details(f, "Brave").Focus(); f.ZeichneUnten(); Pumpe(80); Ist(offen("Brave.Brave") && Fokus(f) == T("Details about Brave", "Details zu Brave"), "nach dem Neuzeichnen offen, Fokus bleibt: " + Fokus(f)); f.Oeffne("Tweaks"); Pumpe(100); Ist(offen("Brave.Brave") && !offen("Google.Chrome"), "nach dem Seitenwechsel offen");
            var de = Sprache.Deutsch; f.Sprich(!de, false); Pumpe(100); Ist(offen("Brave.Brave") && offen(T("WUT gets the latest version", "WUT holt die neueste Version")) && Klappstand(Details(f, "Brave")) == "Expanded", "nach dem Sprachwechsel offen und übersetzt"); f.Sprich(de, false); f.Oeffne("Programme"); Pumpe(100); Klick(f, "Signal"); Ist(offen("Brave.Brave"), "bleibt offen, wenn etwas dazukommt"); Klick(f, "Signal");
            Klick(f, kopf(2)); Klick(f, kopf(2)); Ist(offen("Brave.Brave"), "bleibt offen, wenn das Popup zu- und aufklappt");
            // Vorleseprogramm und Tasten gehen denselben Weg wie ein Klick.
            var peer = (System.Windows.Automation.Provider.IExpandCollapseProvider)System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(Details(f, "Google Chrome")).GetPattern(System.Windows.Automation.Peers.PatternInterface.ExpandCollapse); peer.Expand(); peer.Expand(); Pumpe(80); Ist(offen("Google.Chrome"), "Vorleseprogramm klappt auf"); peer.Collapse(); Pumpe(80); Ist(!offen("Google.Chrome"), "und wieder zu");
            Action<System.Windows.Input.Key> taste = k => { Details(f, "Google Chrome").RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(f), 0, k) { RoutedEvent = System.Windows.Input.Keyboard.KeyDownEvent }); Pumpe(80); }; taste(System.Windows.Input.Key.Enter); Ist(offen("Google.Chrome"), "Eingabetaste klappt auf"); taste(System.Windows.Input.Key.Enter); Ist(!offen("Google.Chrome"), "Eingabetaste klappt zu");
            KlickDetails(f, "Brave"); Ist(!offen("Brave.Brave") && Klappstand(Details(f, "Brave")) == "Collapsed", "wieder zugeklappt"); KlickDetails(f, "Brave"); Klick(f, T("Discard: Brave", "Brave verwerfen")); Ist(Fokus(f) == T("Discard: Google Chrome", "Google Chrome verwerfen"), "Fokus nach dem Verwerfen: " + Fokus(f)); Klick(f, "Brave"); Ist(!offen("Brave.Brave"), "neu vorgemerkt beginnt zugeklappt"); Klick(f, T("Discard all", "Alle verwerfen"));

            // Jede Art, die vorgemerkt werden kann, alle aufgeklappt.
            f.Oeffne("Übersicht"); Pumpe(100); var probe = StartBeispiele(); Action alle = () =>
            {
                f.Merke(Fenster.PostenProgramm(new[] { "Brave.Brave", "Brave", "Browser with an ad blocker", "Browser mit Werbeblocker" })); f.Merke(Fenster.PostenProgramm(Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).First(x => x[0] == "direkt:nvidia-app")));
                f.Merke(Fenster.PostenUpdate(new ProgrammUpdate { Id = "Probe.A", Name = "Probe A", Alt = "1.0", Neu = "2.0" })); f.Merke(Fenster.PostenEntfernen(new Installiertes { Name = "Probe B", Version = "2.0", Hersteller = "Probe GmbH", Arp = new[] { @"ARP\User\X64\WUT-Probe" } })); f.Merke(Fenster.PostenApp(Json.Lade<string[][]>("windows-apps.json")[0]));
                var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); f.Merke(Fenster.PostenTweak(tw.Values.SelectMany(x => x).First(x => x.id == "standort"))); f.Merke(Fenster.PostenModus(tw["Windows Update"][1], tw["Windows Update"])); f.Merke(Fenster.PostenAutostart(probe[0])); f.Merke(Fenster.PostenLoeschen(probe[5]));
                f.Merke(Fenster.PostenMuell(new Muell { Id = "probe", Name = () => T("Thumbnails", "Miniaturansichten"), Text = () => T("Windows creates them again when needed", "Windows legt sie bei Bedarf neu an"), Ort = () => @"C:\Probe\thumbcache_*.db", Groesse = 52428800 }));
            };
            alle(); Pumpe(100); Klick(f, kopf(10)); var knoepfe = Alle<Aufklapper>(Popuprolle(f)).ToList(); Ist(knoepfe.Count == 10 && knoepfe.Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).Distinct().Count() == 10, "Details bei jeder Art, Namen eindeutig: " + knoepfe.Count);
            var namen = knoepfe.Select(x => System.Windows.Automation.AutomationProperties.GetName(x).Substring(T("Details about ", "Details zu ").Length)).ToList();
            foreach (var n in namen) { KlickDetails(f, n); var r = Popuprolle(f); var o = Ort(f, Details(f, n)); var v = Ort(f, r); Ist(o.Top >= v.Top - 1 && o.Bottom <= v.Bottom + 1, "Name bleibt beim Aufklappen im Bild: " + n); }
            var texte = Alle<System.Windows.Controls.TextBlock>(Popuprolle(f)).Where(x => x.IsVisible).Select(x => x.Text).ToList(); foreach (var s in new[] { "Brave.Brave", "11.0.9.603", T("Version 1.0 is replaced with 2.0", "Version 1.0 wird durch 2.0 ersetzt"), "WUT-Probe", "Microsoft.Copilot", "DisableLocation", "NoAutoUpdate", T("On → Off", "An → Aus"), "OldSync.exe", "thumbcache" }) Ist(texte.Any(x => x.Contains(s)), "steht in den Details: " + s);
            Ist(texte.Contains(T("Has side effects", "Mit Nebenwirkung")) && texte.Contains(T("Risky", "Riskant")), "Nebenwirkung und Risiko genannt"); Ist(Alle<System.Windows.Controls.TextBlock>(Popuprolle(f)).Count(x => x.IsVisible && x.FontWeight == FontWeights.SemiBold && Farbton(x.Foreground) == Farbton((Brush)f.Resources["Rot"])) == 4, "drei Entfernungen und das Risiko sind rot"); Popuprolle(f).ScrollToTop(); Pumpe(80); Knips(f, bild + "-alle.png");

            // Im kleinsten Fenster: ganz im Fenster, ein Teil der Seite bleibt frei, alles lässt sich erreichen.
            var w = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(200); Action<string> rand = wo =>
            {
                var c = (FrameworkElement)f.Content; DependencyObject x = Popuprolle(f); while (!(x is System.Windows.Controls.Border) || ((System.Windows.Controls.Border)x).BorderThickness != new Thickness(1)) x = VisualTreeHelper.GetParent(x); var p = Ort(f, (FrameworkElement)x);
                Ist(p.Left >= 232 + 120 && p.Top >= 90 && p.Right <= c.ActualWidth - 20 && p.Bottom <= c.ActualHeight - 12, "Popup im Fenster, " + wo + ": " + p + " in " + c.ActualWidth + " x " + c.ActualHeight); var r = Popuprolle(f); Ist(r.ScrollableHeight > 0 && r.Focusable, "Liste rollt, auch mit Tasten, " + wo); r.ScrollToEnd(); Pumpe(80); var letzter = Ort(f, Alle<Aufklapper>(r).Last()); var v = Ort(f, r); Ist(Math.Abs(r.VerticalOffset - r.ScrollableHeight) < 1 && letzter.Top < v.Bottom, "Ende erreichbar, " + wo);
            };
            rand("alle Arten"); Knips(f, bild + "-klein-ende.png"); Popuprolle(f).ScrollToTop(); Pumpe(80); Knips(f, bild + "-klein.png"); f.Vormerken(new string[0], "Import"); Pumpe(100); Knips(f, bild + "-klein-meldung.png"); f.Width = w; f.Height = h; Pumpe(150);

            // Die Nachfrage sagt wörtlich dasselbe.
            var hier = texte.Where(x => x.Length > 25).ToList(); Klick(f, T("Apply", "Anwenden")); Pumpe(100); var dort = Alle<System.Windows.Controls.TextBlock>(f).Where(x => x.IsVisible && !Popuprolle(f).IsAncestorOf(x)).Select(x => x.Text).ToList(); foreach (var s in hier) Ist(dort.Contains(s), "steht genauso in der Nachfrage: " + s); Knips(f, bild + "-nachfrage.png"); Klick(f, T("Cancel", "Abbrechen")); Pumpe(100); Ist(Klappstand(Details(f, "Probe A")) == "Expanded", "nach dem Abbrechen noch offen"); Klick(f, T("Discard all", "Alle verwerfen"));

            // Viele Einträge.
            f.Width = f.MinWidth; f.Height = f.MinHeight; for (int i = 1; i <= 60; i++) f.Merke(Fenster.PostenUpdate(new ProgrammUpdate { Id = "Probe." + i, Name = "Probe " + i, Alt = "1.0", Neu = "2.0" })); Pumpe(150); Klick(f, kopf(60)); KlickDetails(f, "Probe 40"); var mitte = Popuprolle(f).VerticalOffset; f.ZeichneUnten(); Pumpe(80); Ist(offen("Probe.40") && Math.Abs(Popuprolle(f).VerticalOffset - mitte) < 1, "Bildlauf bleibt beim Neuzeichnen: " + mitte + " und " + Popuprolle(f).VerticalOffset); Ist(mitte > 100, "Aufgeklapptes ins Bild gerückt"); rand("60 Einträge"); Klick(f, T("Discard all", "Alle verwerfen")); f.Width = w; f.Height = h;
            f.installiert = inst; f.vorhandeneApps = pakete; f.Oeffne("Übersicht"); Pumpe(100); Ist(!Da(f, T("Apply", "Anwenden")), "am Ende nichts vorgemerkt");
        }

        // Wirklich löschen und über den Verlauf zurückholen, nur mit Probe-Schlüssel und Probe-Ordner.
        static void Startprobe(string basis, string ordner)
        {
            Directory.CreateDirectory(ordner); File.WriteAllText(ordner + @"\Probe Datei.txt", "x"); Action<string, string> dazu = (n, b) => Registrierung.Schreib(basis + @"\Run", n, b, RegistryValueKind.ExpandString);
            dazu("Probe Gut", @"%windir%\System32\notepad.exe -x"); dazu("Probe Weg", @"%windir%\wut-weg\a.exe"); dazu("Probe Leer", ""); dazu("Probe Netz", @"\\wut-probe.invalid\x\x.exe"); Registrierung.Schreib(basis + @"\Frei\Run", "Probe Weg", Autostart.Wert(false), RegistryValueKind.Binary);
        }
        static void Startablauf(Fenster f, string ordner, string basis)
        {
            Func<string, string> roh = n => { var r = Registrierung.LiesRoh(basis + @"\Run", n); return r == null ? null : r.Stempel; }; var kaputt = T(", broken", ", defekt"); Action<string> knips = n => Knips(f, System.IO.Path.Combine(ordner, "ablauf-start-" + n + ".png")); Action<Func<bool>, string> bis = (g, was) => { var uhr = System.Diagnostics.Stopwatch.StartNew(); while (!g() && uhr.Elapsed.TotalSeconds < 120) Pumpe(100); if (uhr.Elapsed.TotalSeconds > 10) Console.WriteLine("langsam: " + was + " nach " + uhr.Elapsed.TotalSeconds.ToString("0") + " s"); Ist(g(), was + ", Liste: " + string.Join("|", Startreihe(f)) + (f.Bereit ? "" : ", lädt noch")); };
            f.Oeffne("Autostart"); bis(() => Startreihe(f).Count == 5, "Probe-Einträge geladen"); Ist(string.Join("|", Startreihe(f)) == "Probe Leer" + kaputt + "|Probe Weg" + kaputt + "|Probe Datei.txt|Probe Gut|Probe Netz", "Reihenfolge der Probe-Einträge: " + string.Join("|", Startreihe(f)));
            // Import und Export übertragen keine Löschung.
            Klick(f, Loeschknopf("Probe Gut")); Ist(f.Ausfuhr().Count == 0, "Löschung nicht im Export"); Leere(f); var inst = f.installiert; var pakete = f.vorhandeneApps; f.installiert = new HashSet<string>(); f.vorhandeneApps = new HashSet<string>(); f.Vormerken(Fenster.LiesAuswahl("{\"auswahl\":[\"s:" + (basis + @"\Frei\Run|Probe Gut").Replace("\\", "\\\\") + "\",\"l:start-1\",\"r:start-1\"]}"), "Import"); f.installiert = inst; f.vorhandeneApps = pakete; Pumpe(100); Ist(!Da(f, T("Apply", "Anwenden")) && !Da(f, T("Delete 1 entry", "1 Eintrag löschen")) && Steht(f, T("3 unknown entries skipped", "3 unbekannte Einträge übergangen")), "Löschung aus einer Datei wird übergangen");
            // Nachfrage bei einem intakten Eintrag
            Klick(f, Loeschknopf("Probe Gut")); Klick(f, T("Delete 1 entry", "1 Eintrag löschen")); Ist(Steht(f, T("Only the startup entry is deleted, not the program. Turning it off is often enough.", "Nur der Autostart-Eintrag wird gelöscht, nicht das Programm. Ausschalten reicht oft.")), "Nachfrage erklärt das Löschen"); knips("nachfrage"); Klick(f, T("Cancel", "Abbrechen")); Leere(f);
            // Aufräumen, einer davon ändert sich vorher.
            var leer = roh("Probe Leer"); var weg = roh("Probe Weg"); Klick(f, Aufraeumknopf(2)); Ist(Da(f, T("Delete 2 entries", "2 Einträge löschen")) && roh("Probe Leer") == leer && roh("Probe Weg") == weg, "nur vorgemerkt, noch nichts gelöscht"); Registrierung.Schreib(basis + @"\Run", "Probe Leer", "wut-anders.exe", RegistryValueKind.String); var anders = roh("Probe Leer");
            Klick(f, T("Delete 2 entries", "2 Einträge löschen")); Ist(!Steht(f, T("Turning it off is often enough", "Ausschalten reicht oft")), "bei Defekten ohne diese Erklärung"); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); bis(() => Steht(f, T("Not everything worked", "Nicht alles hat geklappt")), "Ergebnis gemeldet");
            Ist(Steht(f, T("This entry has changed in the meantime", "Dieser Eintrag hat sich inzwischen geändert")) && !Steht(f, T("stays queued", "bleibt vorgemerkt")) && roh("Probe Leer") == anders && roh("Probe Weg") == null && Registrierung.LiesRoh(basis + @"\Frei\Run", "Probe Weg") == null && roh("Probe Gut") != null && roh("Probe Netz") != null, "geänderter bleibt, defekter ist weg, sonst nichts"); knips("ergebnis"); Klick(f, T("Close", "Schließen"));
            bis(() => Startreihe(f).Count == 4, "Liste nach dem Löschen neu"); Ist(!Alle<System.Windows.Controls.Button>(f).Any(x => x.IsVisible && (x.Content as string ?? "").StartsWith(T("Delete 1", "1 Eintrag"))), "Auftrag ist leer");
            // Eine Datei
            Klick(f, Loeschknopf("Probe Datei.txt")); Klick(f, T("Delete 1 entry", "1 Eintrag löschen")); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); bis(() => Steht(f, T("Probe Datei.txt: done.", "Probe Datei.txt: erledigt.")), "Datei gelöscht gemeldet"); var datei = f.autostart.Where(x => x.Datei != null).Select(x => x.Datei).FirstOrDefault(); Klick(f, T("Close", "Schließen")); bis(() => Startreihe(f).Count == 3, "Datei fehlt in der Liste");
            // Rückgängig über den Verlauf
            f.Oeffne("Verlauf"); Pumpe(200); var zurueck = T("Undo: Probe Weg", "Probe Weg rückgängig machen"); Ist(Da(f, zurueck) && Da(f, T("Undo: Probe Datei.txt", "Probe Datei.txt rückgängig machen")) && Steht(f, T("Startup entry deleted", "Autostart-Eintrag gelöscht")), "Verlauf bietet Rückgängig an"); knips("verlauf");
            foreach (var n in new[] { "Probe Weg", "Probe Datei.txt" }) { Klick(f, T("Undo: " + n, n + " rückgängig machen")); Ist(Steht(f, T("Restore startup entry", "Autostart-Eintrag wiederherstellen")), "Nachfrage vor dem Zurückholen"); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); bis(() => Steht(f, n + T(": done.", ": erledigt.")), "zurückgeholt: " + n); Klick(f, T("Close", "Schließen")); Pumpe(200); Ist(!Da(f, T("Undo: " + n, n + " rückgängig machen")), "nur einmal rückgängig: " + n); }
            Ist(roh("Probe Weg") == weg && !Autostart.IstAn(Registrierung.Lies(basis + @"\Frei\Run", "Probe Weg") as byte[]), "Eintrag samt Schalter zurück"); f.Oeffne("Autostart"); bis(() => Startreihe(f).Count == 5 && Startreihe(f)[0].StartsWith("Probe Weg") && Startreihe(f).Contains("Probe Datei.txt"), "wieder in der Liste");
            var fertig = DateTime.Now.AddSeconds(90); while (!f.Bereit && DateTime.Now < fertig) Pumpe(200);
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
        // Der runde Knopf neben der Version heißt genauso wie der Menüpunkt und der Knopf in den Einstellungen. Klick, Da und Knopf meinen nie ihn, Fokus nennt ihn „rund:“.
        static bool IstRund(DependencyObject x) { var b = x as System.Windows.Controls.Button; return b != null && b.Style == b.TryFindResource("Rund"); }
        static System.Windows.Controls.Button Suchknopf(Fenster f) { return Alle<System.Windows.Controls.Button>(f).Single(IstRund); }
        // Wie ein echter Klick: Ein gesperrter Knopf tut nichts.
        static void KlickRund(Fenster f) { var b = Suchknopf(f); if (!b.IsEnabled) return; b.Focus(); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); }
        static void Klick(Fenster f, string name)
        {
            var b = Alle<System.Windows.Controls.Primitives.ButtonBase>(f).FirstOrDefault(x => !IstRund(x) && (System.Windows.Automation.AutomationProperties.GetName(x) == name || x.Content as string == name) && x.IsVisible && x.IsEnabled);
            Ist(b != null, "Knopf " + name); if (b == null) return;
            var c = b as System.Windows.Controls.Primitives.ToggleButton; if (c != null && !(c is System.Windows.Controls.RadioButton)) c.IsChecked = c.IsChecked != true;
            b.Focus(); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(80); // Der Zeitgeber dahinter ist nachrangig: Gezeichnet wird immer vorher.
        }
        static System.Windows.Controls.CheckBox Haken(Fenster f, string name) { return Alle<System.Windows.Controls.CheckBox>(f).FirstOrDefault(x => System.Windows.Automation.AutomationProperties.GetName(x) == name); }
        static bool Steht(Fenster f, string text) { return Alle<System.Windows.Controls.TextBlock>(f).Any(x => x.IsVisible && x.Text.Contains(text)); }

        static bool Da(Fenster f, string knopf) { return Alle<System.Windows.Controls.Primitives.ButtonBase>(f).Any(x => !IstRund(x) && (System.Windows.Automation.AutomationProperties.GetName(x) == knopf || x.Content as string == knopf) && x.IsVisible && x.IsEnabled); }
        static string Fokus(Fenster f) { var e = System.Windows.Input.FocusManager.GetFocusedElement(f) as DependencyObject; if (e == null) return ""; var n = (IstRund(e) ? "rund:" : "") + System.Windows.Automation.AutomationProperties.GetName(e); var c = e as System.Windows.Controls.ContentControl; return n != "" ? n : c == null ? "" : c.Content as string ?? ""; }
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
            // Zwischen Version und Verweisen liegt der Knopf zum Suchen, nach ihnen das Zahnrad.
            namen = new[] { "rund:" + T("Check for updates", "Nach Updates suchen") }.Concat(namen).Concat(new[] { T("Settings", "Einstellungen") }).ToArray();
            foreach (var n in namen) { ((UIElement)System.Windows.Input.FocusManager.GetFocusedElement(f)).MoveFocus(new System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)); reihe.Add(Fokus(f)); } Ist(reihe.SequenceEqual(namen), "Tab-Reihenfolge: " + string.Join("|", reihe));
            var b = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; Pumpe(200);
            var c = (FrameworkElement)f.Content; var menue = Ort(f, Alle<System.Windows.Controls.ScrollViewer>(f).First(x => x.IsVisible && Ort(f, x).Left < 1)); var v = Ort(f, version);
            Ist(menue.Bottom <= v.Top && l.All(x => { var o = Ort(f, x); return o.Top >= v.Bottom && o.Bottom <= c.ActualHeight && o.Left >= 0 && o.Right <= 232; }), "Verweise im kleinsten Fenster frei unter Menü und Version");
            Knips(f, bild + "-klein-verweise.png"); f.Width = b; f.Height = h; Pumpe(200);
        }

        // Das Zahnrad rechts neben den Verweisen: einziger Weg im Menü zu den Einstellungen, Platz, aktiver Zustand, Tasten und Vorleseprogramm.
        static void Zahnrad(Fenster f, string bild)
        {
            var name = T("Settings", "Einstellungen"); Func<List<System.Windows.Controls.Button>> alle = () => Alle<System.Windows.Controls.Button>(f).Where(x => x.IsVisible && System.Windows.Automation.AutomationProperties.GetName(x) == name).ToList();
            var l = alle(); Ist(l.Count == 1 && l[0] is Seitenknopf, "Einstellungen nur noch als Zahnrad: " + l.Count); if (l.Count != 1 || !(l[0] is Seitenknopf)) return;
            var z = (Seitenknopf)l[0]; Func<System.Windows.Controls.Button> nachbar = () => Alle<System.Windows.Controls.Button>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x) == T("Donate on Ko-fi", "Auf Ko-Fi spenden")); /* entsteht beim Sprachwechsel neu */ var version = Alle<System.Windows.Controls.Button>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith("WUT "));
            var peer = System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(z); var wahl = (System.Windows.Automation.Provider.ISelectionItemProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.SelectionItem);
            var zeichen = (System.Windows.Shapes.Path)z.Content; Func<Color> grund = () => Farbton(Alle<System.Windows.Controls.Border>(z).First().Background);
            Func<List<System.Windows.Controls.Button>> markiert = () => Alle<System.Windows.Controls.Button>(f).Where(x => x.IsVisible && (x.Tag as string == "hier" || x.Tag as string == "hierweg")).ToList();
            Action<bool, string> stand = (offen, wo) =>
            {
                var m = markiert(); Ist(m.Count == 1 && (m[0] == z) == offen, "genau eine Seite markiert, " + wo + ": " + string.Join("|", m.Select(x => System.Windows.Automation.AutomationProperties.GetName(x))));
                Ist(z.Offen == offen && wahl.IsSelected == offen, "Vorleseprogramm kennt den Zustand, " + wo); Ist(Steht(f, T("Accent color", "Akzentfarbe")) == offen, "Einstellungen " + (offen ? "offen" : "zu") + ", " + wo);
                Ist(offen ? grund() == Farbton((Brush)f.Resources["NavHier"]) && zeichen.StrokeThickness == 2 : zeichen.StrokeThickness == 1.5 && grund() != Farbton((Brush)f.Resources["NavHier"]), "Zahnrad " + (offen ? "" : "nicht ") + "hervorgehoben, " + wo);
            };
            Action<string> platz = wo =>
            {
                var o = Ort(f, z); var n = Ort(f, nachbar()); var c = (FrameworkElement)f.Content; Ist(o.Size == n.Size && o.Top == n.Top && o.Left >= n.Right && Math.Abs(o.Right - 220) < 1, "Zahnrad so groß wie die Verweise, in ihrer Zeile ganz rechts, " + wo + ": " + o + " neben " + n);
                Ist(o.Top >= Ort(f, version).Bottom && o.Bottom <= c.ActualHeight && Oben(f, new Point(o.Left + 17, o.Top + 15)) == z, "Zahnrad frei und anklickbar, " + wo);
            };
            Ist(z.ToolTip as string == name && z.IsEnabled && z.IsTabStop && z.Focusable && z.Style == nachbar().Style && z.FocusVisualStyle == f.FindResource("FokusMenue"), "Zahnrad mit Hinweis, Tastatur und sichtbarem Fokus"); Ist(peer.GetName() == name && peer.GetAutomationControlType() == System.Windows.Automation.Peers.AutomationControlType.Button, "Zahnrad für Vorleseprogramme: " + peer.GetName());

            f.Oeffne("Tweaks"); Pumpe(100); stand(false, "auf einer anderen Seite"); platz("großes Fenster"); Klick(f, name); stand(true, "nach dem Klick"); Ist(Fokus(f) == name, "Fokus bleibt auf dem Zahnrad: " + Fokus(f)); Knips(f, bild + "-zahnrad.png"); Klick(f, name); stand(true, "nach dem zweiten Klick");
            Klick(f, "Tweaks"); stand(false, "über das Menü verlassen"); f.Oeffne("Einstellungen"); Pumpe(100); stand(true, "ohne Klick geöffnet");
            // Tasten und Vorleseprogramm gehen denselben Weg wie ein Klick.
            Action<System.Windows.Input.Key, bool> taste = (k, ab) => { z.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(f), 0, k) { RoutedEvent = ab ? System.Windows.Input.Keyboard.KeyDownEvent : System.Windows.Input.Keyboard.KeyUpEvent }); };
            f.Oeffne("Übersicht"); z.Focus(); taste(System.Windows.Input.Key.Enter, true); Pumpe(80); stand(true, "mit der Eingabetaste"); f.Oeffne("Übersicht"); z.Focus(); Leertaste(f, z); Pumpe(80); stand(true, "mit der Leertaste");
            f.Oeffne("Übersicht"); Pumpe(80); stand(false, "wieder auf der Übersicht"); wahl.Select(); Pumpe(80); stand(true, "mit dem Vorleseprogramm");
            // Name und Hinweis folgen der Sprache, der Zustand bleibt.
            var de = Sprache.Deutsch; f.Sprich(!de, false); Pumpe(100); var anders = T("Settings", "Einstellungen"); Ist(anders != name && System.Windows.Automation.AutomationProperties.GetName(z) == anders && z.ToolTip as string == anders && Oben(f, new Point(Ort(f, z).Left + 17, Ort(f, z).Top + 15)) == z, "Zahnrad folgt der Sprache"); stand(true, "nach dem Sprachwechsel"); f.Sprich(de, false); Pumpe(100);
            // Kleinstes Fenster, Update angeboten, Versionsmenü darüber offen.
            var b = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; var neu = f.neueVersion; f.neueVersion = Rel("v0.12.0"); f.ZeichneUnten(); Pumpe(200); platz("kleinstes Fenster mit Update"); stand(true, "kleinstes Fenster");
            Klick(f, System.Windows.Automation.AutomationProperties.GetName(version)); var eintrag = Alle<System.Windows.Controls.Button>(f).First(x => x.IsVisible && System.Windows.Automation.AutomationProperties.GetName(x) == T("Older version …", "Ältere Version …")); Ist(Ort(f, eintrag).Bottom < Ort(f, version).Top + 5 && Ort(f, z).Bottom <= ((FrameworkElement)f.Content).ActualHeight, "Versionsmenü verdeckt das Zahnrad nicht"); Knips(f, bild + "-klein-zahnrad.png");
            f.Taste(System.Windows.Input.Key.Escape, false); Pumpe(100); f.neueVersion = neu; f.Width = b; f.Height = h; f.Oeffne("Tweaks"); Pumpe(200); stand(false, "am Ende");
        }

        // Popup, Versionsmenü, Bestätigung und ältere Versionen. Alles wird abgebrochen, Releases sind erfunden.
        static void UntenLinks(Fenster f, string bild)
        {
            var warte = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < warte);
            f.laufend = new Version(0, 11, 0); f.neueVersion = null; f.geprueft = false; f.holeReleases = Erfunden; f.holeVersion = t => Rel(t); f.Oeffne("Tweaks"); Pumpe(200); f.AllesAuf(); Pumpe(200);
            Ist(!Da(f, T("Apply", "Anwenden")), "ohne Auswahl kein Popup"); Func<double> hoehe = () => Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First().ExtentHeight; var vorher = hoehe(); Ist(Steht(f, T("Not checked", "Nicht geprüft")), "Stand: nicht geprüft"); f.geprueft = true; f.ZeichneUnten(); Pumpe(50); Ist(Steht(f, T("Up to date", "Aktuell")), "Stand: aktuell");
            Verweise(f, bild); Zahnrad(f, bild);
            Klick(f, T("WUT 0.11.0, Up to date, open menu", "WUT 0.11.0, Aktuell, Menü öffnen")); Ist(Da(f, T("Check for updates", "Nach Updates suchen")) && Da(f, T("Older version …", "Ältere Version …")) && !Alle<System.Windows.Controls.Button>(f).Any(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith(T("Install update to", "Update auf"))), "Menü ohne Update"); Ist(Fokus(f) == T("Check for updates", "Nach Updates suchen"), "Fokus im Menü: " + Fokus(f));
            Ist(f.Taste(System.Windows.Input.Key.Escape, false), "Esc im Menü"); Pumpe(100); Ist(!Da(f, T("Older version …", "Ältere Version …")) && Fokus(f).StartsWith("WUT 0.11.0"), "Esc schließt das Menü, Fokus zurück: " + Fokus(f));

            Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Klick(f, T("Block location", "Standort sperren")); Ist(Da(f, T("Apply", "Anwenden")) && Steht(f, T("2 changes", "2 Änderungen")) && !Da(f, T("Discard all", "Alle verwerfen")), "Popup erscheint zugeklappt"); Schwebt(f); Knips(f, bild + "-zu.png");
            Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Ist(Da(f, T("Discard all", "Alle verwerfen")) && Da(f, T("Discard: Block location", "Standort sperren verwerfen")), "Popup aufgeklappt"); Knips(f, bild + "-auf.png");
            Klick(f, T("Discard: Turn off activity history", "Aktivitätsverlauf ausschalten verwerfen")); Ist(Steht(f, T("1 change", "1 Änderung")) && !Da(f, T("Discard: Turn off activity history", "Aktivitätsverlauf ausschalten verwerfen")) && Da(f, T("Discard: Block location", "Standort sperren verwerfen")), "einzelnen Eintrag entfernt"); Ist(Fokus(f) == T("Discard: Block location", "Standort sperren verwerfen"), "Fokus auf dem nächsten: " + Fokus(f));
            Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Ist(Steht(f, T("2 changes", "2 Änderungen")), "Schalter und Popup stimmen überein");

            Klick(f, T("Apply", "Anwenden")); var h = Haken(f, Punkthaken); Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, "EnableActivityFeed") && Steht(f, " → ") && h != null && h.IsChecked == true, "Bestätigung mit Werten und gesetztem Haken"); Ist(Fokus(f) == T("Apply now", "Jetzt anwenden"), "Fokus in der Bestätigung: " + Fokus(f)); Ist(f.Taste(System.Windows.Input.Key.Enter, true) && !f.Taste(System.Windows.Input.Key.Enter, false), "gehaltene Eingabetaste bestätigt nicht"); Knips(f, bild + "-bestaetigung.png");
            Klick(f, Punkthaken); Ist(h.IsChecked == false, "Haken abwählbar"); Klick(f, T("Cancel", "Abbrechen")); Ist(!Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("2 changes", "2 Änderungen")) && Da(f, T("Discard: Block location", "Standort sperren verwerfen")), "Abbrechen behält die Auswahl"); Ist(Fokus(f) == T("Apply", "Anwenden"), "Fokus zurück im Popup: " + Fokus(f));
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
            Suchbilder(f, bild);
        }

        // Der Knopf zum Suchen: Platz neben Text und Menüpfeil, und das Popup im kleinsten Fenster.
        static void Suchbilder(Fenster f, string bild)
        {
            var b = f.Width; var g = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; f.geprueft = true; var k = Suchknopf(f); var version = Alle<System.Windows.Controls.Button>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x).StartsWith("WUT "));
            Ist(k.ToolTip as string == T("Check for updates", "Nach Updates suchen") && System.Windows.Automation.AutomationProperties.GetName(k) == k.ToolTip as string && k.IsTabStop && k.Focusable && k.FocusVisualStyle != null, "Suchknopf mit Name, Hinweis und Tastatur");
            foreach (var r in new[] { null, Rel("v0.12.0") })
            {
                f.neueVersion = r; f.ZeichneUnten(); Pumpe(100); var o = Ort(f, k); var pfeil = Ort(f, Alle<System.Windows.Shapes.Path>(version).Single()); var v = Ort(f, version);
                Ist(Math.Abs(o.Width - o.Height) < .1 && o.Top >= v.Top && o.Bottom <= v.Bottom && o.Right <= pfeil.Left && pfeil.Right <= v.Right, "Suchknopf rund und links vom Menüpfeil: " + o + " in " + v); Ist(Alle<System.Windows.Controls.TextBlock>(version).All(x => { var q = Ort(f, x); return q.Right <= o.Left && x.ActualHeight < 25; }), "Text einzeilig und frei neben dem Suchknopf");
                Ist(IstRund(Oben(f, new Point(o.Left + 14, o.Top + 14))) && !IstRund(Oben(f, new Point(pfeil.Left + 6, pfeil.Top + 3))), "Klickfläche getrennt vom Menü");
            }
            Ersatz.Antworte = p => { System.Threading.Thread.Sleep(500); return Ersatz.Json(200, Antwort("v0.12.0")); }; f.neueVersion = null; f.ZeichneUnten(); KlickRund(f); Pumpe(200); Knips(f, bild + "-sucht.png");
            var ende = DateTime.Now.AddSeconds(30); while (!Da(f, T("Install now", "Jetzt installieren")) && DateTime.Now < ende) Pumpe(100); Pumpe(100); Knips(f, bild + "-klein-popup.png"); Klick(f, T("Later", "Später")); f.Width = b; f.Height = g; Pumpe(200); Knips(f, bild + "-verfuegbar.png"); Ersatz.Antworte = Ersatz.Standard; f.neueVersion = null; f.ZeichneUnten();
        }
        static DependencyObject Oben(Fenster f, Point p) { var x = ((UIElement)f.Content).InputHitTest(p) as DependencyObject; while (x != null && !(x is System.Windows.Controls.Button)) x = VisualTreeHelper.GetParent(x); return x; }

        // Klickt durch die Oberfläche. Bestätigt nie echte Posten, ausgeführt werden nur harmlose Probe-Posten.
        static void Ablauf(Fenster f, string ordner)
        {
            f.Oeffne("Programme"); Pumpe(200); f.AllesAuf(); Knips(f, System.IO.Path.Combine(ordner, "ablauf-auf.png"));
            Console.WriteLine("ohne Icon: " + string.Join(", ", f.OhneIcon()));
            Klick(f, Sprache.Name("Browser")); Ist(!Steht(f, "LibreWolf") && Steht(f, "Discord"), "Browser eingeklappt"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-zu.png")); Klick(f, Sprache.Name("Browser")); Ist(Steht(f, "LibreWolf"), "Browser ausgeklappt");
            Klick(f, T("Collapse all", "Alle einklappen")); Ist(!Steht(f, "Discord") && !Steht(f, "Blender"), "alle eingeklappt"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-allezu.png")); Klick(f, T("Expand all", "Alle ausklappen")); Ist(Steht(f, "Discord"), "alle ausgeklappt");
            var gross = f.Height; f.Height = 3400; Pumpe(400); Knips(f, System.IO.Path.Combine(ordner, "ablauf-lang.png")); f.Oeffne("Deinstallieren"); Pumpe(300); Knips(f, System.IO.Path.Combine(ordner, "ablauf-deinstallieren.png")); f.Oeffne("Windows-Apps"); Pumpe(300); Knips(f, System.IO.Path.Combine(ordner, "ablauf-apps.png")); f.Height = gross;
            Entfernen(f, ordner); Aktualisieren(f, ordner); IsoAblauf(f, ordner); LadeAblauf(f, ordner); VomHersteller(f, ordner);
            f.Oeffne("Tweaks"); Pumpe(200); Klick(f, T("Turn off activity history", "Aktivitätsverlauf ausschalten")); Klick(f, T("Block location", "Standort sperren")); Ist(Steht(f, T("2 changes", "2 Änderungen")), "zwei vorgemerkt");
            f.Oeffne("Programme"); Pumpe(200); if (!Symbole.Installiert("TailRemote")) { Klick(f, "TailRemote"); Ist(Steht(f, T("3 changes", "3 Änderungen")) || Steht(f, T("4 changes", "4 Änderungen")), "TailRemote bringt Tailscale mit"); } Knips(f, System.IO.Path.Combine(ordner, "ablauf-tailremote.png"));
            Klick(f, T("Apply", "Anwenden")); Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, "EnableActivityFeed"), "Vorschau"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-vorschau.png")); Klick(f, T("Cancel", "Abbrechen"));
            Klick(f, Symbole.Installiert("TailRemote") ? T("2 changes queued", "2 Änderungen vorgemerkt") : Steht(f, T("3 changes", "3 Änderungen")) ? T("3 changes queued", "3 Änderungen vorgemerkt") : T("4 changes queued", "4 Änderungen vorgemerkt")); Knips(f, System.IO.Path.Combine(ordner, "ablauf-ansehen.png")); Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")), "Auftrag leer");
            Klick(f, T("Load profile", "Profil laden")); Knips(f, System.IO.Path.Combine(ordner, "ablauf-profil.png")); Klick(f, Sprache.Name("Datenschutz")); Ist(Da(f, T("Apply", "Anwenden")), "Profil vorgemerkt");
            var t = f.Fuehre(new List<Posten> { new Posten { K = "x:1", Name = () => "Probe gut", Art = () => "Probe", Tun = z => { z("Probe"); System.Threading.Thread.Sleep(600); } }, new Posten { K = "x:2", Name = () => "Probe schlecht", Art = () => "Probe", Tun = z => { throw new InvalidOperationException("Absichtlicher Fehler."); } } }, false);
            Pumpe(250); Ist(Steht(f, T("Step 1 of 2", "Schritt 1 von 2")), "Fortschritt"); Ist(!Da(f, T("Apply", "Anwenden")) && !Alle<System.Windows.Controls.Button>(f).Any(x => x.IsEnabled && System.Windows.Automation.AutomationProperties.GetName(x).StartsWith("WUT ")), "Popup und Version gesperrt, solange etwas läuft"); Ist(!Suchknopf(f).IsEnabled, "Suchen gesperrt, solange etwas läuft"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-laeuft.png")); Pumpe(1200);
            Ist(Steht(f, T("Not everything worked", "Nicht alles hat geklappt")) && Steht(f, "Absichtlicher Fehler."), "Fehler gemeldet"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-ergebnis.png")); Klick(f, T("Close", "Schließen"));
            f.Oeffne("Werkzeuge"); Pumpe(200); Klick(f, T("Check system files: Check", "Systemdateien prüfen: Prüfen")); Ist(Steht(f, T("This will be run", "Das wird ausgeführt")) && Steht(f, "dism.exe") && Haken(f, Punkthaken).IsChecked == true, "Rückfrage Werkzeug"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-werkzeug.png")); Klick(f, T("Cancel", "Abbrechen"));
            bool lief = false; var a1 = f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true); Pumpe(250);
            Ist(Haken(f, Punkthaken) != null && !lief, "Nachfrage vor der Änderung"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-nachfrage.png")); Klick(f, T("Cancel", "Abbrechen")); Pumpe(300); Ist(!lief, "Abbrechen ändert nichts");
            var a2 = f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true); Pumpe(250); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(600); Ist(lief, "ohne Punkt läuft es"); Klick(f, T("Close", "Schließen"));
            // Der Punkt ist hier nur nachgestellt: einmal scheitert er, einmal klappt er.
            lief = false; string punkt = null; Func<System.Threading.Tasks.Task> probe = () => f.Fuehre(new List<Posten> { new Posten { K = "x:3", Name = () => "Probe", Art = () => "Probe", Tun = z => { lief = true; } } }, true);
            f.machePunkt = n => { throw new InvalidOperationException("Probe 42."); };
            var a3 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); Pumpe(400); Ist(Steht(f, "Probe 42.") && !lief, "ohne Punkt wird nichts geändert"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-keinpunkt.png")); Klick(f, T("Cancel", "Abbrechen")); Pumpe(300); Ist(!lief && a3.IsCompleted, "Abbrechen nach gescheitertem Punkt ändert nichts");
            var a4 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); for (var w = 0; w < 100 && !Da(f, T("Continue anyway", "Trotzdem fortfahren")); w++) Pumpe(100); Ist(!lief, "ohne Punkt wartet es auf die Zustimmung"); Klick(f, T("Continue anyway", "Trotzdem fortfahren")); for (var w = 0; w < 100 && !lief; w++) Pumpe(100); Pumpe(500); Ist(lief, "nur mit Zustimmung geht es ohne Punkt weiter"); Klick(f, T("Close", "Schließen"));
            lief = false; f.machePunkt = n => { if (!lief) punkt = n; }; var a5 = probe(); Pumpe(250); Klick(f, T("Apply now", "Jetzt anwenden")); for (var w = 0; w < 100 && !lief; w++) Pumpe(100); Pumpe(500); Ist(lief && punkt == T("Win Utility Tools: before Probe", "Win Utility Tools: vor Probe"), "Punkt kommt vor der Änderung"); Klick(f, T("Close", "Schließen"));
            Klick(f, Alle<System.Windows.Controls.Primitives.ToggleButton>(f).Select(x => System.Windows.Automation.AutomationProperties.GetName(x)).First(x => x.EndsWith(T(" queued", " vorgemerkt")))); Klick(f, T("Discard all", "Alle verwerfen")); Ist(!Da(f, T("Apply", "Anwenden")), "Profil verworfen");
            var ende = DateTime.Now.AddSeconds(60); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende);
            f.punkte = new List<Punkt> { new Punkt { Nummer = 2, Name = "Win Utility Tools: vor 3 Änderungen", Zeitpunkt = new DateTime(2026, 12, 25, 1, 2, 3) }, new Punkt { Nummer = 3, Name = "Windows Utility Tools: vor Probe", Zeitpunkt = new DateTime(2026, 12, 24, 20, 0, 0) }, new Punkt { Nummer = 1, Name = "Eigener Punkt", Zeitpunkt = new DateTime(2026, 12, 24, 18, 0, 0) } }; f.OhneLadefehler();
            f.neueVersion = new GitHub.Release { tag_name = "v9.0.0" }; f.holeVersion = v => Rel(v);
            f.Oeffne("Wiederherstellung"); Pumpe(200); Ist(Da(f, T("Restore Windows Utility Tools: vor Probe from 24-12-2026 20:00:00", "Windows Utility Tools: vor Probe vom 24-12-2026 20:00:00 laden")) && Da(f, T("Restore Win Utility Tools: vor 3 Änderungen from 25-12-2026 01:02:03", "Win Utility Tools: vor 3 Änderungen vom 25-12-2026 01:02:03 laden")), "Punkte unter altem und neuem Namen"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-punkte.png"));
            Klick(f, T("Restore Eigener Punkt from 24-12-2026 18:00:00", "Eigener Punkt vom 24-12-2026 18:00:00 laden")); Ist(Steht(f, T("will restart for this", "startet dafür neu")), "Warnung vor dem Laden"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-laden.png")); Klick(f, T("Cancel", "Abbrechen"));
            Klick(f, T("Delete Eigener Punkt from 24-12-2026 18:00:00", "Eigener Punkt vom 24-12-2026 18:00:00 löschen")); Ist(Steht(f, T("can't be undone", "nicht rückgängig")), "Warnung vor dem Löschen"); Klick(f, T("Cancel", "Abbrechen"));
            f.Oeffne("Übersicht"); Pumpe(200); Klick(f, T("Update now", "Jetzt aktualisieren")); Pumpe(400); Ist(Steht(f, T("Update to version 9.0.0?", "Auf Version 9.0.0 aktualisieren?")), "Update-Rückfrage"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-update.png")); Klick(f, T("Cancel", "Abbrechen"));
            Updateknopf(f, ordner);
            Limit(f, ordner);
        }
        // Der runde Knopf neben der Version und das Popup nach der Suche. GitHub ist der lokale Ersatz, installiert wird nur zum Schein.
        static void Updateknopf(Fenster f, string ordner)
        {
            var name = T("Check for updates", "Nach Updates suchen"); var da = T("Version 0.12.0 is available", "Version 0.12.0 ist verfügbar"); var jetzt = T("Install now", "Jetzt installieren"); var spaeter = T("Later", "Später"); var frei = T("Update available", "Update verfügbar");
            Action<Func<bool>, string> bis = (w, was) => { var ende = DateTime.Now.AddSeconds(30); while (!w() && DateTime.Now < ende) Pumpe(50); Ist(w(), "Update-Knopf: " + was); };
            var hole = f.holeVersion; var installiere = f.installiere; var laufend = f.laufend; int geladen = 0, frisch = 0; bis(() => f.Bereit, "alles geladen");
            f.laufend = new Version(0, 11, 0); f.neueVersion = null; f.geprueft = false; f.holeVersion = t => { frisch++; return Rel(t); }; f.installiere = (r, z) => { geladen++; throw new InvalidOperationException("Probe: nicht installiert."); }; f.Oeffne("Übersicht"); Pumpe(100);
            var tor = new System.Threading.ManualResetEvent(false); var weiter = new System.Threading.ManualResetEvent(false); Ersatz.Gefragt.Clear();
            try
            {
                // Doppelklick während der Suche: eine Abfrage, kein Menü, ein Popup.
                Ersatz.Antworte = p => { tor.WaitOne(20000); return Ersatz.Json(200, Antwort("v0.12.0")); }; Fenster.Bewegung = () => true;
                KlickRund(f); KlickRund(f); Pumpe(200); var b = Suchknopf(f); var zeichen = (UIElement)b.Content; var dreh = zeichen.RenderTransform as RotateTransform;
                Ist(!b.IsEnabled && Steht(f, T("Checking …", "Wird gesucht …")) && !Da(f, T("Older version …", "Ältere Version …")) && !Da(f, jetzt), "Suche läuft: Knopf gesperrt, kein Menü"); Ist(dreh != null && dreh.HasAnimatedProperties, "Pfeil dreht sich"); Knips(f, System.IO.Path.Combine(ordner, "update-sucht.png"));
                KlickRund(f); tor.Set(); bis(() => Da(f, jetzt), "Popup nach der Suche"); Fenster.Bewegung = () => false; Pumpe(300);
                Ist(Ersatz.Gefragt.Count == 1, "Doppelklick fragt nur einmal: " + Ersatz.Gefragt.Count); Ist(Steht(f, da) && Steht(f, T("You are using version 0.11.0.", "Du benutzt Version 0.11.0.")) && Steht(f, "Beispieltext") && Da(f, spaeter), "Popup nennt beide Versionen"); Ist(zeichen.RenderTransform as RotateTransform == null, "Pfeil steht wieder"); Ist(Fokus(f) == jetzt, "Fokus im Popup: " + Fokus(f)); Knips(f, System.IO.Path.Combine(ordner, "update-popup.png"));
                Klick(f, spaeter); Pumpe(100); Ist(!Steht(f, da) && Steht(f, frei) && f.neueVersion != null && geladen + frisch == 0, "Später ändert nichts"); Ist(Fokus(f) == "rund:" + name, "Fokus zurück auf dem Knopf: " + Fokus(f)); Ist(Suchknopf(f).IsEnabled, "Knopf wieder frei");

                // Menüpunkt und Einstellungen gehen denselben Weg. Jede Suche fragt frisch, obwohl das Ergebnis gemerkt ist.
                Klick(f, T("WUT 0.11.0, Update available, open menu", "WUT 0.11.0, Update verfügbar, Menü öffnen")); Klick(f, name); bis(() => Da(f, jetzt) && Steht(f, da), "Popup aus dem Menü"); f.Taste(System.Windows.Input.Key.Escape, false); Pumpe(100); Ist(!Steht(f, da) && Steht(f, frei), "Esc ist Später");
                f.neueVersion = null; f.Oeffne("Einstellungen"); Pumpe(100); Klick(f, name); bis(() => Da(f, jetzt) && Steht(f, da), "Popup aus den Einstellungen"); Klick(f, spaeter); Ist(Ersatz.Gefragt.Count == 3, "jeder Klick fragt frisch: " + Ersatz.Gefragt.Count); f.Oeffne("Übersicht"); Pumpe(100);

                // Jetzt installieren: frisch abfragen, laden, keine zweite Rückfrage.
                // Das Installieren steht still, bis der Test alles geprüft hat und es mit „weiter“ freigibt. So hängt nichts am Tempo des PCs.
                f.installiere = (r, z) => { Ist(r.tag_name == "v0.12.0" && r.assets.Length == 2, "installiert wird die frisch geholte Version"); geladen++; if (!weiter.WaitOne(120000)) throw new InvalidOperationException("Probe: nie freigegeben."); throw new InvalidOperationException("Probe: nicht installiert."); };
                KlickRund(f); bis(() => Da(f, jetzt), "Popup vor dem Installieren"); Klick(f, jetzt); bis(() => geladen == 1, "Installieren beginnt"); Ist(frisch == 1 && !Da(f, T("Update", "Aktualisieren")) && !Suchknopf(f).IsEnabled, "frisch geholt, keine zweite Frage, Knopf gesperrt"); Ist(Steht(f, T("Downloading version 0.12.0 …", "Version 0.12.0 wird geladen …")) && !Steht(f, "Probe: "), "Installieren läuft noch"); weiter.Set(); bis(() => Steht(f, "Probe: nicht installiert."), "Fehler beim Installieren"); Klick(f, T("Close", "Schließen")); Pumpe(100); Ist(Steht(f, frei) && geladen == 1, "nach dem Fehler bleibt das Update angeboten");
                // Klappt es, schließt sich das Fenster. Hier wird das nur gezählt.
                var zu = 0; System.ComponentModel.CancelEventHandler halt = (o, e) => { zu++; e.Cancel = true; }; f.Closing += halt; f.installiere = (r, z) => geladen++; KlickRund(f); bis(() => Da(f, jetzt), "Popup zum zweiten Mal"); Klick(f, jetzt); bis(() => zu == 1, "Fenster schließt sich nach dem Installieren"); f.Closing -= halt; Ist(geladen == 2 && frisch == 2, "genau einmal installiert");

                // Ist inzwischen ein Dialog offen, erscheint kein zweites Popup, auch nicht nach dem Schließen.
                tor.Reset(); KlickRund(f); Klick(f, T("Update now", "Jetzt aktualisieren")); bis(() => Steht(f, T("Update to version 0.12.0?", "Auf Version 0.12.0 aktualisieren?")), "Dialog während der Suche"); tor.Set(); bis(() => Suchknopf(f).IsEnabled, "Suche fertig"); Ist(!Da(f, jetzt) && Steht(f, T("Update to version 0.12.0?", "Auf Version 0.12.0 aktualisieren?")), "keine zwei Popups"); Klick(f, T("Cancel", "Abbrechen")); Pumpe(200); Ist(!Da(f, jetzt) && Steht(f, frei), "danach kein nachträgliches Popup");
                // Werden gerade Änderungen angewendet, bleibt es ebenfalls beim Stand unten links.
                tor.Reset(); KlickRund(f); var t = f.Fuehre(new List<Posten> { new Posten { K = "x:7", Name = () => "Probe", Art = () => "Probe", Tun = z => { tor.Set(); System.Threading.Thread.Sleep(1200); } } }, false); bis(() => Steht(f, frei), "Suche endet beim Anwenden"); Ist(!Suchknopf(f).IsEnabled && !Da(f, jetzt), "beim Anwenden gesperrt und ohne Popup"); bis(() => Da(f, T("Close", "Schließen")), "Anwenden fertig"); Klick(f, T("Close", "Schließen")); bis(() => f.Bereit, "neu geladen"); Ist(!Da(f, jetzt), "auch danach kein Popup");

                // Nichts Neues und Fehler: nur die kurze Meldung.
                f.neueVersion = null; Ersatz.Antworte = Ersatz.Standard; KlickRund(f); bis(() => Steht(f, T("You have the latest version.", "Du hast die neueste Version.")), "nichts Neues gemeldet"); Ist(!Da(f, jetzt) && !Da(f, spaeter) && Steht(f, T("Up to date", "Aktuell")), "nichts Neues ohne Popup"); Ist(Fokus(f) == "rund:" + name, "Fokus bleibt auf dem Knopf: " + Fokus(f));
                f.neueVersion = Rel("v0.12.0"); Ersatz.Antworte = p => Ersatz.Json(500, "{}"); KlickRund(f); Pumpe(50); bis(() => Suchknopf(f).IsEnabled && Steht(f, "500"), "Fehler gemeldet"); Ist(!Da(f, jetzt) && Steht(f, frei), "Fehler ohne Popup, bekanntes Update bleibt");

                // Die Suche beim Start zeigt nur den Stand. Dafür ein zweites Fenster mit eingeschalteter Suche.
                Registrierung.Schreib(Fenster.Einstellungen, "UpdateSuche", "an", RegistryValueKind.String); Registrierung.LoescheWert(GitHub.Merkort, "nilszh/win-utility-tools"); Ersatz.Antworte = p => Ersatz.Json(200, Antwort("v0.12.0")); Ersatz.Gefragt.Clear();
                var g = new Fenster { merkeGruppen = false, Left = -6000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false }; g.holeAutostart = f.holeAutostart; g.oeffne = f.oeffne; g.machePunkt = f.machePunkt; g.installiere = f.installiere; g.Show();
                try { bis(() => Steht(g, frei), "Suche beim Start"); bis(() => g.Bereit, "zweites Fenster geladen"); Pumpe(300); Ist(g.neueVersion != null && Ersatz.Gefragt.Any(p => p.Contains("win-utility-tools")) && !Da(g, jetzt) && !Da(g, spaeter) && !Steht(g, da), "beim Start kein Popup"); } finally { g.Close(); }
            }
            finally
            {
                tor.Set(); weiter.Set(); Fenster.Bewegung = () => false; Registrierung.Schreib(Fenster.Einstellungen, "UpdateSuche", "aus", RegistryValueKind.String); Ersatz.Antworte = Ersatz.Standard; f.holeVersion = hole; f.installiere = installiere; f.laufend = laufend; f.neueVersion = null; f.ZeichneUnten();
            }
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
        // Programme direkt vom Hersteller: alter Export, Vorschau, Fehler mit Weg zur Webseite, Verlauf. Es wird nichts gestartet.
        static void VomHersteller(Fenster f, string ordner)
        {
            var inst = f.installiert; var pakete = f.vorhandeneApps; var um = Direkt.Umleitung; var oeffne = f.oeffne; var ziele = new List<string>(); var api = GitHub.Api; var fuehre = GitHub.Fuehre; var amd = Erkennung.Regeln["direkt:amd-software"];
            Func<string, bool> warte = s => { var ende = DateTime.Now.AddSeconds(20); while (!Steht(f, s) && DateTime.Now < ende) Pumpe(100); return Steht(f, s); };
            try
            {
                Direkt.Umleitung = u => new Uri(api + u.Host + u.PathAndQuery); GitHub.Fuehre = d => { Ist(false, "Installer gestartet"); return 0; }; f.oeffne = ziele.Add; // Der Test darf nicht davon abhängen, ob AMD Software auf diesem PC installiert ist: Dann fiele die Vormerkung beim Einlesen heraus.
                Erkennung.Regeln["direkt:amd-software"] = e => false;
                f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.vorhandeneApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                f.Oeffne("Programme"); Pumpe(200); Ist(Steht(f, "Version 11.0.9.603") && Steht(f, "Version 26.12.1") && Steht(f, T("Always the latest version", "Immer die neueste Version")), "Versionen in der Liste");
                var rolle = Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First(); rolle.ScrollToEnd(); Pumpe(200); Knips(f, System.IO.Path.Combine(ordner, "direkt-liste.png")); rolle.ScrollToTop();
                f.Vormerken(new[] { "p:https://www.nvidia.com/«en-us|de-de»/software/nvidia-app/", "p:direkt:nvidia-app", "p:https://www.roblox.com/download", "p:https://teamspeak.com/«en|de»/downloads/", "p:https://mpv.io/installation/", "p:https://example.com/", "p:9NF8H0H7WMLT" }, "Import"); Pumpe(150);
                Ist(string.Join("|", f.Ausfuhr()) == "p:direkt:nvidia-app|p:direkt:roblox|p:XPDCJ80KGNRVSS|p:shinchiro.mpv|p:9NF8H0H7WMLT", "alter Export mit Webadressen: " + string.Join("|", f.Ausfuhr())); Ist(Steht(f, T("1 unknown entry skipped", "1 unbekannter Eintrag übergangen")), "Unbekanntes übergangen");
                Ist(Fenster.LiesAuswahl(Json.Schreib(new Auswahl { programm = Projekt.Name, version = 1, auswahl = f.Ausfuhr() })).SequenceEqual(f.Ausfuhr()), "neue Kennungen überstehen die Datei");
                Klick(f, T("Apply", "Anwenden")); Pumpe(200); Ist(Steht(f, T("Version 11.0.9.603, updates itself afterwards", "Version 11.0.9.603, aktualisiert sich danach selbst")), "Version in den Details"); Knips(f, System.IO.Path.Combine(ordner, "direkt-vorschau.png"));
                Klick(f, T("NVIDIA App: open website", "NVIDIA App: Webseite öffnen")); Ist(string.Join("|", ziele) == T("https://www.nvidia.com/en-us/software/nvidia-app/", "https://www.nvidia.com/de-de/software/nvidia-app/"), "Webseite aus den Details: " + string.Join("|", ziele)); ziele.Clear(); Klick(f, T("Cancel", "Abbrechen")); Pumpe(200);
                Klick(f, T("5 changes queued", "5 Änderungen vorgemerkt")); Klick(f, T("Discard all", "Alle verwerfen")); Pumpe(100);

                // Der echte Weg über Haken und Anwenden, nur antwortet der Hersteller mit 404.
                Ersatz.Antworte = p => Ersatz.Json(404, "weg"); Klick(f, "AMD Software (Adrenalin)"); Klick(f, T("Apply", "Anwenden")); Pumpe(200); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden"));
                Ist(warte(T("Not everything worked", "Nicht alles hat geklappt")) && Steht(f, "HTTP 404") && Steht(f, T("AMD no longer offers this file", "AMD bietet diese Datei nicht mehr an")), "404 verständlich gemeldet"); Knips(f, System.IO.Path.Combine(ordner, "direkt-fehler.png"));
                Klick(f, T("AMD Software (Adrenalin): open website", "AMD Software (Adrenalin): Webseite öffnen")); Ist(string.Join("|", ziele) == T("https://www.amd.com/en/products/software/adrenalin.html", "https://www.amd.com/de/products/software/adrenalin.html"), "Webseite nach dem Fehler: " + string.Join("|", ziele)); Klick(f, T("Close", "Schließen"));
                Ist(f.Ausfuhr().SequenceEqual(new[] { "p:direkt:amd-software" }) && !Speicher.Verlauf().Any(v => v.Name.StartsWith("AMD")), "nach dem Fehler noch vorgemerkt, nichts im Verlauf"); Klick(f, T("1 change queued", "1 Änderung vorgemerkt")); Klick(f, T("Discard all", "Alle verwerfen"));

                // Gelungen, mit einer Probe-Datei von Microsoft statt des Installers.
                int starts = 0; var bytes = File.ReadAllBytes(Signiert); var q = Direkt.Quellen["direkt:roblox"]; var firma = q.firma; q.firma = "Microsoft Corporation"; Signatur.Widerruf = false; GitHub.Fuehre = d => { starts++; return 0; }; Ersatz.Roh = p => Binaer(bytes);
                try
                {
                    var ende = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < ende); f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.vorhandeneApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.Vormerken(new[] { "p:direkt:roblox" }, "Import");
                    Klick(f, T("Apply", "Anwenden")); Pumpe(200); Klick(f, Punkthaken); Klick(f, T("Apply now", "Jetzt anwenden")); Ist(warte(T("Roblox: done.", "Roblox: erledigt.")) && starts == 1, "Installation gelungen: " + starts); Klick(f, T("Close", "Schließen"));
                    Ist(f.Ausfuhr().Count == 0 && Speicher.Verlauf().Any(v => v.Name == "Roblox" && v.Art == T("Program installed", "Programm installiert")), "Verlauf nach der Installation");
                }
                finally { q.firma = firma; Signatur.Widerruf = true; }
            }
            finally { Erkennung.Regeln["direkt:amd-software"] = amd; Ersatz.Roh = null; Ersatz.Antworte = Ersatz.Standard; Direkt.Umleitung = um; GitHub.Fuehre = fuehre; f.oeffne = oeffne; }
            var bis = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < bis); f.installiert = inst; f.vorhandeneApps = pakete; f.OhneLadefehler(); f.Oeffne("Programme"); Pumpe(100);
        }
        // Benutzt erfundene Programme. Die Vorschau wird immer abgebrochen.
        static void Entfernen(Fenster f, string ordner)
        {
            var pc = f.aufDemPc; var inst = f.installiert;
            f.aufDemPc = new List<Installiertes> { new Installiertes { Name = "Probe Zwei", Version = "2.0", Hersteller = "Probe GmbH", Arp = new[] { @"ARP\User\X64\WUT-Probe-2" } }, new Installiertes { Name = "Probe Fest", Version = "1.0", Arp = new[] { @"ARP\User\X64\WUT-Probe-1" }, Fest = true } };
            f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Discord.Discord" };
            f.Oeffne("Programme"); Pumpe(200); var da = Haken(f, T("Discord, installed", "Discord, installiert")); var frei = Haken(f, "Signal"); Ist(da != null && !da.IsEnabled && frei != null && frei.IsEnabled && Steht(f, T("Installed", "Installiert")), "Installiertes ausgegraut und gesperrt");
            f.Oeffne("Deinstallieren"); Pumpe(200); var fest = Haken(f, "Probe Fest 1.0"); Ist(fest != null && !fest.IsEnabled && Steht(f, T("Can't be removed", "Nicht entfernbar")), "nicht Entfernbares gesperrt");
            Klick(f, "Probe Zwei 2.0"); Ist(Steht(f, T("1 change", "1 Änderung")), "Entfernen vorgemerkt"); Klick(f, T("Remove 1 program", "1 Programm entfernen"));
            Ist(Steht(f, T("This will be changed", "Das wird geändert")) && Steht(f, T("Uninstall program", "Programm deinstallieren")) && Steht(f, "WUT-Probe-2") && Steht(f, "Probe GmbH") && !Steht(f, T("license terms", "Lizenzbedingungen")), "Vorschau zum Entfernen"); Knips(f, System.IO.Path.Combine(ordner, "ablauf-entfernen.png")); Klick(f, T("Cancel", "Abbrechen"));
            Ist(Steht(f, T("1 change", "1 Änderung")) && Haken(f, "Probe Zwei 2.0").IsChecked == true, "Abbrechen lässt es vorgemerkt"); Klick(f, "Probe Zwei 2.0"); Ist(!Da(f, T("Apply", "Anwenden")) && !Da(f, T("Remove 1 program", "1 Programm entfernen")), "wieder abgewählt");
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
            const string spiele = "Launcher & Spiele", launcher = "Battle.net|Blitz|CurseForge|Epic Games Launcher|GeForce NOW|GOG Galaxy|Heroic Games Launcher|itch.io|Modrinth|Moonlight|OP.GG|Overwolf|Playnite|Prism Launcher|Rockstar Games Launcher|Sunshine|Ubisoft Connect";
            Func<string, string> zeige = k => { List<string> l; return Angezeigt(f).TryGetValue(k, out l) ? string.Join("|", l) : ""; }; Action<string, string, string> gleich = (k, soll, was) => { var s = zeige(k); Ist(s == soll, was + ": " + s); };
            Func<bool> nurAbisZ = () => { var a = Angezeigt(f); return a.Count == pr.Count && a.All(g => g.Value.Select(x => x.TrimEnd('*')).SequenceEqual(pr[g.Key].Select(p => p[1]))); };
            var rolle = Alle<System.Windows.Controls.ScrollViewer>(f).Where(x => x.IsVisible).OrderByDescending(x => x.ActualWidth * x.ActualHeight).First();
            Func<System.Windows.Controls.TextBox> feld = () => Alle<System.Windows.Controls.TextBox>(f).First(x => System.Windows.Automation.AutomationProperties.GetName(x) == T("Search", "Suchen"));

            f.installiert = null; f.vorhandeneApps = null; f.Oeffne("Programme"); f.AllesAuf(); Pumpe(200); Ist(nurAbisZ(), "vor dem Laden A bis Z");
            Klick(f, Sprache.Name("Medien")); var knopf = Alle<System.Windows.Controls.Button>(f).First(x => x.Content as string == T("Export", "Exportieren")); knopf.Focus(); Pumpe(100); rolle.ScrollToVerticalOffset(300); Pumpe(100); var stand = rolle.VerticalOffset; Ist(stand == 300, "Bildlauf gesetzt: " + stand);
            f.installiert = da; f.Erneuere(); Pumpe(200); gleich("Browser", "Brave*|Firefox*|Floorp|Google Chrome|LibreWolf|Opera|Opera GX|Tor Browser|Ungoogled Chromium|Vivaldi|Waterfox|Zen Browser", "solange die Apps fehlen, wird nicht umsortiert");
            f.vorhandeneApps = xbox; f.Erneuere(); Pumpe(200);
            gleich("Browser", "Floorp|Google Chrome|LibreWolf|Opera|Opera GX|Tor Browser|Ungoogled Chromium|Vivaldi|Waterfox|Zen Browser|Brave*|Firefox*", "Installiertes hinten");
            gleich("Kommunikation", "Element|Microsoft Teams|Proton Mail|Signal|Slack|TeamSpeak 3|TeamSpeak 6|Telegram|Thunderbird|WhatsApp|Zoom|Discord*", "TeamSpeak 3 und 6 getrennt");
            gleich(spiele, launcher + "|EA app*|Steam*|Xbox*|Roblox|Valorant|League of Legends*", "Launcher und Spiele getrennt");
            Ist(Angezeigt(f).Keys.SequenceEqual(pr.Keys), "Kategorien in gleicher Reihenfolge"); gleich("Medien", "", "Medien bleibt eingeklappt");
            Ist(rolle.VerticalOffset == stand, "Bildlauf bleibt: " + rolle.VerticalOffset); Ist(knopf.IsKeyboardFocused || Fokus(f) == T("Export", "Exportieren"), "Fokus bleibt: " + Fokus(f));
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
                Ist(Da(f, T("Discard: Block location", "Standort sperren verwerfen")) && Da(f, T("Discard all", "Alle verwerfen")) && Da(f, T("Apply", "Anwenden")) && Da(f, T("Open website", "Webseite öffnen")), "Popup und Verweise folgen der Sprache"); Ist(Haken(f, T("Block location", "Standort sperren")).IsChecked == true, "Schalter bleibt umgelegt"); Lesbar(f, "umgeschaltet");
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
            f.UpdateLayout(); var vomPc = new List<string>(); if (f.aufDemPc != null) vomPc.AddRange(f.aufDemPc.SelectMany(p => new[] { p.Name, p.Version })); if (f.updates != null) vomPc.AddRange(f.updates.Select(u => u.Name)); if (f.punkte != null) vomPc.AddRange(f.punkte.Select(p => p.Name)); if (f.iso != null) vomPc.Add(Fenster.IsoEditionen(f.iso));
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
                var worte = string.Join(" ", t.Text.Split(' ', '\n').Where(x => x.Length < 32 && x.IndexOfAny(new[] { '\\', '/', '|', '{', '_' }) < 0)); var m = new FormattedText(worte, Sprache.Kultur, FlowDirection.LeftToRight, new Typeface(t.FontFamily, t.FontStyle, t.FontWeight, t.FontStretch), t.FontSize, Brushes.Black, null, TextOptions.GetTextFormattingMode(t), 1);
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
