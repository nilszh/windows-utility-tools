// Autostart: Einträge lesen, defekte erkennen, schalten, löschen und aus der Sicherung zurückholen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public enum Befund { Gut, Defekt, Offen } // Offen: lässt sich nicht sicher sagen und gilt deshalb nie als defekt.
    public class Pruefung { public Befund Stand; public Func<string> Grund; public string Exe, Rest = ""; }

    // Ein Ort, aus dem Windows startet: ein Run-Schlüssel oder ein Ordner. „Freigabe“ ist der Schlüssel, in dem Windows sich An und Aus merkt.
    public class AutostartOrt { public string Pfad, Ordner, Freigabe; public Func<string> Quelle; }

    public class AutostartEintrag
    {
        public string Name, Befehl, Freigabe, Exe;
        public string Pfad, Datei, Stempel; // Run-Schlüssel oder Datei, dazu der Stand beim Lesen
        public RohWert Roh;
        public Func<string> Quelle, Grund;
        public bool An;
        public Befund Stand;
        public ImageSource Bild;
        public bool Defekt { get { return Stand == Befund.Defekt; } }
        public string Schluessel { get { return Freigabe + "|" + Name; } }
        public string Anzeige { get { return string.IsNullOrWhiteSpace(Name) ? Sprache.T("(Default)", "(Standard)") : Name; } }
    }

    // Alles, was nötig ist, um einen gelöschten Eintrag genau so zurückzuholen.
    public class AutostartSicherung
    {
        public string Zeit, Name, Befehl, Freigabe, FreiWert, Pfad, Wert, Datei, Summe;
        public int Art, FreiArt;
    }

    // Der Eintrag ist nicht mehr der, der vorgemerkt wurde. Er fällt aus dem Auftrag.
    public class Veraltet : InvalidOperationException { public Veraltet(Meldung m) : base(null, m) { } public override string Message { get { return InnerException.Message; } } }

    public static class Autostart
    {
        const string Lauf = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Frei = @"\Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        internal static AutostartOrt[] Orte()
        {
            Func<string> alle = () => Sprache.T("For all users", "Für alle Benutzer"), ordner = () => Sprache.T("Startup folder", "Autostart-Ordner");
            Func<Environment.SpecialFolder, string> o = x => Environment.GetFolderPath(x, Environment.SpecialFolderOption.DoNotVerify);
            return new[]
            {
                new AutostartOrt { Pfad = @"HKCU\" + Lauf, Freigabe = "HKCU" + Frei + "Run", Quelle = () => Sprache.T("Only for you", "Nur für dich") },
                new AutostartOrt { Pfad = @"HKLM\" + Lauf, Freigabe = "HKLM" + Frei + "Run", Quelle = alle },
                new AutostartOrt { Pfad = @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", Freigabe = "HKLM" + Frei + "Run32", Quelle = alle },
                new AutostartOrt { Ordner = o(Environment.SpecialFolder.Startup), Freigabe = "HKCU" + Frei + "StartupFolder", Quelle = ordner },
                new AutostartOrt { Ordner = o(Environment.SpecialFolder.CommonStartup), Freigabe = "HKLM" + Frei + "StartupFolder", Quelle = ordner }
            };
        }

        // Jede Prüfung läuft für sich. Was zu lange dauert, zum Beispiel ein Ordner, der ins Netzwerk zeigt, hält die anderen nicht auf und gilt als nicht prüfbar.
        public static List<AutostartEintrag> Lies(IEnumerable<AutostartOrt> orte = null, int warten = 5000, Func<AutostartEintrag, Pruefung> pruefe = null)
        {
            var l = new List<AutostartEintrag>(); pruefe = pruefe ?? Pruefe;
            foreach (var x in orte ?? Orte())
            {
                var o = x; if (o.Pfad != null) { Run(l, o); continue; }
                var t = Neben(() => Ordner(o)); if (Task.WaitAny(new Task[] { t }, warten) == 0) l.AddRange(t.GetAwaiter().GetResult()); else Protokoll.Schreib(Sprache.T("A startup folder does not respond.", "Ein Autostart-Ordner antwortet nicht."));
            }
            var fragen = l.Select(e => Neben(() =>
            {
                try { var p = pruefe(e); return Tuple.Create(p, p.Stand == Befund.Gut ? Symbole.Lade(p.Exe) : null); }
                catch (Exception x) { Protokoll.Schreib(Sprache.T("Startup check: ", "Autostart-Prüfung: ") + x); return Tuple.Create(Offen(() => Sprache.T("The check failed.", "Die Prüfung ist fehlgeschlagen.")), (ImageSource)null); }
            })).ToArray();
            Task.WaitAll(fragen, warten);
            for (int i = 0; i < l.Count; i++)
            {
                var p = fragen[i].IsCompleted ? fragen[i].Result : Tuple.Create(Offen(() => Sprache.T("The location does not respond.", "Der Ort antwortet nicht.")), (ImageSource)null);
                l[i].Stand = p.Item1.Stand; l[i].Grund = p.Item1.Grund; l[i].Exe = p.Item1.Exe; l[i].Bild = p.Item2;
            }
            // Der Standardwert eines Schlüssels hat keinen Namen. Er zählt nur, wenn er defekt ist.
            return l.Where(e => e.Name.Length > 0 || e.Defekt).OrderBy(e => e.Name, AbisZ.Regel).ToList();
        }
        static Task<T> Neben<T>(Func<T> f) { return Task.Factory.StartNew(f, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default); }

        static void Run(List<AutostartEintrag> l, AutostartOrt o)
        {
            string rest; string[] namen;
            using (var w = Registrierung.Wurzel(o.Pfad, out rest)) using (var k = w.OpenSubKey(rest)) { if (k == null) return; namen = k.GetValueNames(); }
            foreach (var n in namen)
            {
                var r = Registrierung.LiesRoh(o.Pfad, n); if (r == null) continue;
                l.Add(new AutostartEintrag { Name = n, Pfad = o.Pfad, Roh = r, Stempel = r.Stempel, Befehl = r.Text ?? "", Quelle = o.Quelle, Freigabe = o.Freigabe, An = IstAn(Registrierung.Lies(o.Freigabe, n) as byte[]) });
            }
        }

        static List<AutostartEintrag> Ordner(AutostartOrt o)
        {
            var l = new List<AutostartEintrag>(); if (!Directory.Exists(o.Ordner)) return l;
            foreach (var f in Directory.GetFiles(o.Ordner).Where(x => !x.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
            {
                var n = Path.GetFileName(f);
                l.Add(new AutostartEintrag { Name = n, Befehl = f, Datei = f, Stempel = DateiStempel(f), Quelle = o.Quelle, Freigabe = o.Freigabe, An = IstAn(Registrierung.Lies(o.Freigabe, n) as byte[]) });
            }
            return l;
        }
        static string DateiStempel(string f) { var i = new FileInfo(f); return i.Exists ? i.Length + ":" + i.LastWriteTimeUtc.Ticks : null; }

        // Gleiche Ablage wie im Task-Manager: gerades erstes Byte = an, ungerades = aus.
        public static bool IstAn(byte[] b) { return b == null || b.Length == 0 || b[0] % 2 == 0; }
        public static byte[] Wert(bool an)
        {
            var b = new byte[12];
            b[0] = (byte)(an ? 2 : 3);
            if (!an) BitConverter.GetBytes(DateTime.Now.ToFileTime()).CopyTo(b, 4);
            return b;
        }
        public static void Setze(AutostartEintrag e, bool an) { Registrierung.Schreib(e.Freigabe, e.Name, Wert(an), RegistryValueKind.Binary); }

        // ---------- Erkennen ----------
        static Pruefung Offen(Func<string> grund) { return new Pruefung { Stand = Befund.Offen, Grund = grund }; }
        static Pruefung Defekt(Func<string> grund) { return new Pruefung { Stand = Befund.Defekt, Grund = grund }; }
        static Pruefung Netz() { return Offen(() => Sprache.T("It is on the network.", "Liegt im Netzwerk.")); }
        static Pruefung KeineDatei() { return Offen(() => Sprache.T("It opens an app or an address, not a file.", "Öffnet eine App oder Adresse, keine Datei.")); }
        static Pruefung Leer() { return Defekt(() => Sprache.T("The command is empty.", "Der Befehl ist leer.")); }

        public static Pruefung Pruefe(AutostartEintrag e)
        {
            if (e.Datei != null)
            {
                if (e.Datei.StartsWith(@"\\") || Laufwerk(e.Datei) == DriveType.Network) return Netz();
                if (!e.Datei.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return new Pruefung { Exe = e.Datei };
                byte[] b; try { b = File.ReadAllBytes(e.Datei); } catch (IOException) { return Zugriff(); } catch (UnauthorizedAccessException) { return Zugriff(); }
                var p = Verweis(b); if (p.Stand == Befund.Gut) p.Exe = e.Datei; return p;
            }
            // Windows startet nur Text (REG_SZ und REG_EXPAND_SZ).
            if (e.Roh.Art == 1 || e.Roh.Art == 2) return Befehl(e.Roh.Text);
            if (e.Roh.Art == 7) return Offen(() => Sprache.T("The entry has an unusual type.", "Der Eintrag hat einen ungewöhnlichen Typ."));
            return Defekt(() => Sprache.T("The entry contains no readable command.", "Der Eintrag enthält keinen lesbaren Befehl."));
        }

        public static Pruefung Befehl(string befehl)
        {
            var s = Environment.ExpandEnvironmentVariables(befehl ?? "").Trim();
            if (s.Trim('"', ' ', '\t').Length == 0) return Leer();
            var f = Finde(s); if (f.Stand == Befund.Gut) return Dahinter(f.Exe, f.Rest);
            // %ProgramFiles% heißt für 32-Bit-Programme ein anderer Ordner als für WUT.
            var anders = Regex.Replace(befehl, "%((?:Common)?ProgramFiles)%", "%$1(x86)%", RegexOptions.IgnoreCase);
            return f.Stand == Befund.Defekt && anders != befehl && Finde(Environment.ExpandEnvironmentVariables(anders).Trim()).Stand != Befund.Defekt ? Bitzahl() : f;
        }

        // Manche Programme starten nur ein anderes. Geprüft wird das nur, wenn dessen Pfad eindeutig dasteht.
        static Pruefung Dahinter(string exe, string argumente)
        {
            var innen = Inneres(Path.GetFileNameWithoutExtension(exe).ToLowerInvariant(), Environment.ExpandEnvironmentVariables(argumente).Trim());
            if (innen != null && Regex.IsMatch(innen, @"^""?([A-Za-z]:[\\/]|\\\\)")) { var g = Finde(innen); if (g.Stand != Befund.Gut) return g; }
            return new Pruefung { Exe = exe };
        }
        static string Inneres(string wirt, string a)
        {
            Match m;
            switch (wirt)
            {
                case "rundll32": m = Regex.Match(a, @"^(""[^""]+\.(?:dll|cpl|ocx)""|[^"",]+?\.(?:dll|cpl|ocx)(?=[,\s]|$))", RegexOptions.IgnoreCase); return m.Success ? m.Value : null;
                case "wscript": case "cscript": return Regex.Replace(a, @"^(//\S+\s+)+", "");
                case "powershell": case "pwsh":
                    m = Regex.Match(a, @"(?:^|\s)-f(?:i|il|ile)?\s+(.+)$", RegexOptions.IgnoreCase);
                    return m.Success && !Regex.IsMatch(a.Substring(0, m.Index), @"(^|\s)-(c\w*|e|ec|en\w*)\s", RegexOptions.IgnoreCase) ? m.Groups[1].Value : null;
                case "cmd":
                    m = Regex.Match(a, @"^(?:/[abdqsuefv](?::\w+)?\s+)*/[ck]\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline); if (!m.Success) return null;
                    var r = m.Groups[1].Value.Trim(); if (r.IndexOfAny(new[] { '&', '|', '<', '>', '^', '%', '!' }) >= 0) return null;
                    if (r.StartsWith("\"\"") && r.EndsWith("\"") && r.Length > 3) r = r.Substring(1, r.Length - 2);
                    r = Regex.Replace(r, @"^@?call\s+", "", RegexOptions.IgnoreCase); m = Regex.Match(r, @"^start\s+(?:""[^""]*""\s*)?(?:/[a-z]+\s+)*(.*)$", RegexOptions.IgnoreCase);
                    return m.Success ? m.Groups[1].Value : r;
                default: return null;
            }
        }

        const string Endungen = "exe|com|bat|cmd|scr|pif|vbs|vbe|js|jse|wsf|ps1|lnk|dll|cpl|ocx|hta|msi|jar";
        static readonly string[] Ausfuehrbar = { ".exe", ".com", ".bat", ".cmd" };

        // Findet das Programm am Anfang eines Befehls. Ohne Anführungszeichen ist offen, wo der Pfad endet: Windows probiert dann jedes Leerzeichen, also auch WUT.
        static Pruefung Finde(string s)
        {
            var m = Regex.Match(s, "^\"([^\"]*)\"?(.*)$", RegexOptions.Singleline); var kopf = (m.Success ? m.Groups[1].Value : s).Trim(); var hinten = m.Success ? m.Groups[2].Value : "";
            if (kopf.Length == 0) return Offen(() => Sprache.T("The command is unusual.", "Der Befehl ist ungewöhnlich."));
            if (Regex.IsMatch(kopf, @"^\\(\\|\?)\?\\[A-Za-z]:\\")) kopf = kopf.Substring(4);
            if (kopf.StartsWith(@"\\")) return Netz();
            if (Regex.IsMatch(kopf, @"^[A-Za-z]:[\\/]")) return Absolut(kopf, hinten);
            if (Regex.IsMatch(kopf, @"^(::|[A-Za-z][A-Za-z0-9+.-]+:)")) return KeineDatei();
            var wort = Regex.Match(kopf, @"^\S+").Value;
            if (Regex.IsMatch(wort, "%[^%]+%")) return Variable();
            if (wort.IndexOfAny(new[] { '\\', '/', ':' }) >= 0) return Offen(() => Sprache.T("The path is incomplete.", "Der Pfad ist unvollständig."));
            return Benannt(kopf, hinten, m.Success ? kopf : wort);
        }
        static Pruefung Variable() { return Offen(() => Sprache.T("It contains an unknown variable.", "Enthält eine unbekannte Variable.")); }
        static Pruefung Zugriff() { return Offen(() => Sprache.T("Windows denies access.", "Windows verweigert den Zugriff.")); }

        static IEnumerable<string> Anfaenge(string s)
        {
            var orte = Regex.Matches(s, @"(?<=\S)(?=\s|$)|(?<=\.(" + Endungen + @"))(?![\w.])", RegexOptions.IgnoreCase).Cast<Match>().Select(x => x.Index).Distinct().Take(100);
            return orte.Select(i => s.Substring(0, i));
        }
        static IEnumerable<string> MitEndung(string p) { return new[] { p }.Concat(Regex.IsMatch(p, @"\.(" + Endungen + ")$", RegexOptions.IgnoreCase) ? new string[0] : Ausfuehrbar.Select(x => p + x)); }

        static Pruefung Absolut(string kopf, string hinten)
        {
            var art = Laufwerk(kopf); if (art == DriveType.Network) return Netz();
            if (art == DriveType.NoRootDirectory || art == DriveType.Unknown) return Offen(() => Sprache.T("Drive " + kopf[0] + ": is not available right now.", "Laufwerk " + kopf[0] + ": ist gerade nicht vorhanden."));
            var unklar = false;
            foreach (var a in Anfaenge(kopf)) foreach (var p in MitEndung(a))
            {
                // Ein Ordner zählt nur, wenn er der ganze Pfad ist. Sonst gälte schon „C:\Program Files“ als Fund.
                var da = Da(p, p == kopf); if (da == true) return new Pruefung { Exe = p, Rest = kopf.Substring(a.Length) + hinten }; if (da == null) unklar = true;
            }
            if (unklar) return Zugriff();
            var m = Regex.Match(kopf, @"^.+?\.(" + Endungen + @")(?![\w.])", RegexOptions.IgnoreCase); var fehlt = m.Success ? m.Value : kopf;
            if (Regex.IsMatch(fehlt, "%[^%]+%")) return Variable();
            if (art != DriveType.Fixed && art != DriveType.Ram) return Offen(() => Sprache.T("It is on a removable drive.", "Liegt auf einem Wechseldatenträger."));
            // 32-Bit-Programme sehen manche Ordner unter anderem Namen. Liegt die Datei dort, ist der Eintrag vielleicht richtig.
            if (Anders(kopf).SelectMany(Anfaenge).SelectMany(MitEndung).Any(p => Da(p, false) != false)) return Bitzahl();
            return Defekt(() => Sprache.T("File not found: ", "Datei nicht gefunden: ") + fehlt);
        }
        static Pruefung Bitzahl() { return Offen(() => Sprache.T("The file is only in the folder for programs with a different bitness.", "Die Datei liegt nur im Ordner für Programme mit anderer Bitzahl.")); }
        static IEnumerable<string> Anders(string p)
        {
            var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var x in new[] { new[] { win + @"\System32", win + @"\SysWOW64" }, new[] { win + @"\SysWOW64", win + @"\System32" }, new[] { win + @"\Sysnative", win + @"\System32" } })
                if (p.StartsWith(x[0] + @"\", StringComparison.OrdinalIgnoreCase)) yield return x[1] + p.Substring(x[0].Length);
        }

        static DriveType Laufwerk(string pfad) { return new DriveInfo(pfad.Substring(0, 1)).DriveType; }

        // true oder false nur, wenn es sicher ist. null: kein Zugriff, oder ein Ordner auf dem Weg zeigt woandershin, vielleicht auf ein Laufwerk, das gerade fehlt.
        static bool? Da(string pfad, bool ordner)
        {
            try { return (File.GetAttributes(pfad) & FileAttributes.Directory) == 0 || ordner; }
            catch (Exception x) { var f = Fehlt(x); if (f != true) return f == null ? (bool?)null : false; }
            pfad = pfad.Replace('/', '\\'); for (var o = pfad.LastIndexOf('\\'); o > 2; o = pfad.LastIndexOf('\\', o - 1))
                try { if ((File.GetAttributes(pfad.Substring(0, o)) & FileAttributes.ReparsePoint) != 0) return null; }
                catch (Exception x) { if (Fehlt(x) == null) return null; }
            return false;
        }
        // true: gibt es nicht, false: kann gar kein Pfad sein, null: unklar.
        static bool? Fehlt(Exception x)
        {
            if (x is FileNotFoundException || x is DirectoryNotFoundException) return true;
            if (x is ArgumentException || x is NotSupportedException) return false;
            var c = x.HResult & 0xFFFF; if (x is IOException && (c == 123 || c == 161)) return false; // ungültiger Name
            return null;
        }

        // Nur ein Name: Windows sucht im Suchpfad und unter „App Paths“.
        static Pruefung Benannt(string kopf, string hinten, string wort)
        {
            var unklar = false; var ordner = new List<string>();
            foreach (var x in new[] { Environment.SystemDirectory, Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\Microsoft\WindowsApps" }
                .Concat(new[] { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine }.SelectMany(z => Environment.ExpandEnvironmentVariables(Environment.GetEnvironmentVariable("PATH", z) ?? "").Split(';'))).Select(x => x.Trim(' ', '"').TrimEnd('\\')).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (x.StartsWith(@"\\")) { unklar = true; continue; }
                if (!Regex.IsMatch(x, @"^[A-Za-z]:(\\|$)")) continue;
                var art = Laufwerk(x); if (art == DriveType.Fixed || art == DriveType.Ram) ordner.Add(x); else unklar = true;
            }
            foreach (var a in Anfaenge(kopf)) foreach (var n in MitEndung(a))
            {
                foreach (var o in ordner) { var da = Da(o + "\\" + n, false); if (da == true) return new Pruefung { Exe = o + "\\" + n, Rest = kopf.Substring(a.Length) + hinten }; if (da == null) unklar = true; }
            }
            Pruefung schlecht = null;
            foreach (var n in MitEndung(wort)) foreach (var w in new[] { @"HKCU\Software\", @"HKLM\SOFTWARE\", @"HKLM\SOFTWARE\WOW6432Node\" })
            {
                var v = Registrierung.Lies(w + @"Microsoft\Windows\CurrentVersion\App Paths\" + n, "") as string; if (string.IsNullOrWhiteSpace(v)) continue;
                v = Environment.ExpandEnvironmentVariables(v).Trim(); if (!Regex.IsMatch(v, @"^""?([A-Za-z]:[\\/]|\\\\)")) { unklar = true; continue; }
                var p = Finde(v); if (p.Stand != Befund.Defekt) { p.Rest = kopf.Substring(Math.Min(wort.Length, kopf.Length)) + hinten; return p; } schlecht = p;
            }
            if (unklar) return Offen(() => Sprache.T("“" + wort + "” was not found, but not every folder could be searched.", "„" + wort + "“ wurde nicht gefunden, aber nicht jeder Ordner ließ sich durchsuchen."));
            return schlecht ?? Defekt(() => Sprache.T("Program not found: ", "Programm nicht gefunden: ") + wort);
        }

        // ---------- Verknüpfungen ----------
        // Liest eine .lnk-Datei selbst (Format: MS-SHLLINK). So sucht Windows nicht nebenbei im Netzwerk nach dem Ziel.
        internal static Pruefung Verweis(byte[] b)
        {
            List<string> ziele; string argumente; var unlesbar = LiesVerweis(b, out ziele, out argumente); if (unlesbar != null) return unlesbar;
            Pruefung schlecht = null;
            foreach (var z in ziele)
            {
                var p = Finde("\"" + z + "\""); if (p.Stand == Befund.Gut) return Dahinter(p.Exe, argumente);
                if (schlecht == null || p.Stand == Befund.Offen) schlecht = p;
            }
            return schlecht.Stand == Befund.Offen ? schlecht : Defekt(() => Sprache.T("The target of the shortcut is missing: ", "Das Ziel der Verknüpfung fehlt: ") + ziele[0]);
        }
        // Wohin eine Verknüpfung zeigt, auch wenn das Ziel fehlt. Leer, wenn sich das nicht sagen lässt.
        internal static List<string> Ziele(byte[] b) { List<string> z; string a; return LiesVerweis(b, out z, out a) == null ? z : new List<string>(); }
        // null, wenn sie lesbar ist und auf eine Datei zeigt.
        static Pruefung LiesVerweis(byte[] b, out List<string> gefunden, out string argumente)
        {
            gefunden = null; argumente = "";
            if (b.Length < 76 || BitConverter.ToInt32(b, 0) != 76 || new Guid(b.Skip(4).Take(16).ToArray()) != new Guid("00021401-0000-0000-C000-000000000046")) return Defekt(() => Sprache.T("The shortcut can't be read.", "Die Verknüpfung ist nicht lesbar."));
            var ziele = new List<string>(); var f = BitConverter.ToInt32(b, 20);
            try
            {
                var i = 76; if ((f & 1) != 0) i += 2 + BitConverter.ToUInt16(b, i);
                if ((f & 2) != 0)
                {
                    var h = BitConverter.ToInt32(b, i + 4); var art = BitConverter.ToInt32(b, i + 8); var von = i; Func<int, int> ort = x => von + BitConverter.ToInt32(b, von + x);
                    if ((art & 1) != 0) ziele.Add(h >= 36 ? Zeichen(b, ort(28), true) + Zeichen(b, ort(32), true) : Zeichen(b, ort(16), false) + Zeichen(b, ort(24), false));
                    else if ((art & 2) != 0) return Netz();
                    i += BitConverter.ToInt32(b, i);
                }
                var breit = (f & 128) != 0;
                foreach (var x in new[] { 4, 8, 16, 32, 64 }.Where(x => (f & x) != 0))
                {
                    var n = BitConverter.ToUInt16(b, i) * (breit ? 2 : 1); if (x == 32) argumente = (breit ? Encoding.Unicode : Encoding.Default).GetString(b, i + 2, n); i += 2 + n;
                }
                for (int n; i + 8 <= b.Length && (n = BitConverter.ToInt32(b, i)) >= 8; i += n)
                    if (BitConverter.ToUInt32(b, i + 4) == 0xA0000001) ziele.Add(Zeichen(b, i + 268, true));
            }
            catch (ArgumentException) { return Offen(() => Sprache.T("The shortcut is unusual.", "Die Verknüpfung ist ungewöhnlich.")); }
            // Von Windows Installer verwaltet: Das Ziel steht nicht in der Datei.
            ziele = ziele.Select(z => Environment.ExpandEnvironmentVariables(z).Trim()).Where(z => z.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); if ((f & 0x1000) != 0 || ziele.Count == 0) return KeineDatei();
            gefunden = ziele; return null;
        }
        static string Zeichen(byte[] b, int i, bool breit)
        {
            if (i < 0 || i >= b.Length) throw new ArgumentException();
            var e = i; while (e + (breit ? 1 : 0) < b.Length && (b[e] != 0 || (breit && b[e + 1] != 0))) e += breit ? 2 : 1;
            return (breit ? Encoding.Unicode : Encoding.Default).GetString(b, i, e - i);
        }

        // ---------- Löschen und zurückholen ----------
        // Gelöschte Dateien liegen hier, damit der Verlauf sie zurückholen kann. Ihre Prüfsumme steht bei der Sicherung unter HKLM, an der Datei hier zu drehen bringt also nichts.
        internal static string Ablage = Path.Combine(Lage.JePc, "Startup");
        static string Summe(Stream s) { using (var h = System.Security.Cryptography.SHA256.Create()) { s.Position = 0; return BitConverter.ToString(h.ComputeHash(s)); } }

        // Löscht genau diesen Wert oder diese Datei und den gemerkten Schalter dazu, sonst nichts.
        public static void Loesche(AutostartEintrag e, string id)
        {
            var roh = e.Datei == null ? Registrierung.LiesRoh(e.Pfad, e.Name) : null; var jetzt = e.Datei != null ? DateiStempel(e.Datei) : roh == null ? null : roh.Stempel;
            if (jetzt == null) throw new Veraltet(new Meldung("This entry no longer exists. Nothing was deleted.", "Diesen Eintrag gibt es nicht mehr. Es wurde nichts gelöscht."));
            if (jetzt != e.Stempel) throw new Veraltet(new Meldung("This entry has changed in the meantime. Nothing was deleted. Look at it again and queue it once more if you still want to delete it.", "Dieser Eintrag hat sich inzwischen geändert. Es wurde nichts gelöscht. Sieh ihn dir noch einmal an und merke ihn neu vor, wenn er weg soll."));
            if (e.Defekt && Pruefe(e).Stand != Befund.Defekt) throw new Veraltet(new Meldung("This entry is no longer broken. Nothing was deleted. Queue it once more if you still want to delete it.", "Dieser Eintrag ist nicht mehr defekt. Es wurde nichts gelöscht. Merke ihn neu vor, wenn er trotzdem weg soll."));
            var frei = Registrierung.LiesRoh(e.Freigabe, e.Name);
            var s = new AutostartSicherung { Zeit = Zeit.Jetzt(), Name = e.Name, Befehl = e.Befehl, Freigabe = e.Freigabe, Pfad = e.Pfad, Datei = e.Datei };
            if (frei != null) { s.FreiArt = frei.Art; s.FreiWert = Convert.ToBase64String(frei.Daten); }
            if (e.Datei == null)
            {
                s.Art = roh.Art; s.Wert = Convert.ToBase64String(roh.Daten); Speicher.Lege(id, s);
                try { Registrierung.LoescheWert(e.Pfad, e.Name); } catch { Vergiss(id); throw; }
            }
            else
            {
                Directory.CreateDirectory(Ablage); var kopie = Path.Combine(Ablage, id);
                // Solange die Datei offen ist, kann sie niemand ändern.
                using (var d = new FileStream(e.Datei, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                {
                    s.Summe = Summe(d); File.Copy(e.Datei, kopie, true);
                    using (var k = File.OpenRead(kopie)) if (Summe(k) != s.Summe) throw new IOException(Sprache.T("The backup copy is faulty. Nothing was deleted.", "Die Sicherungskopie ist fehlerhaft. Es wurde nichts gelöscht."));
                    Speicher.Lege(id, s); var a = File.GetAttributes(e.Datei);
                    try { if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(e.Datei, a & ~FileAttributes.ReadOnly); File.Delete(e.Datei); }
                    catch { if (File.Exists(e.Datei)) File.SetAttributes(e.Datei, a); Vergiss(id); throw; }
                }
            }
            // Bleibt der Schalter stehen, käme ein neuer Eintrag mit diesem Namen womöglich ausgeschaltet zur Welt. Dann lieber alles wie vorher.
            try { Registrierung.LoescheWert(e.Freigabe, e.Name); } catch { Hole(id); throw; }
        }

        public static AutostartSicherung Gesichert(string id) { return Speicher.Hole<AutostartSicherung>(id); }
        public static void Hole(string id)
        {
            var s = Gesichert(id); if (s == null) throw new Meldung("There is no backup for this entry anymore.", "Für diesen Eintrag gibt es keine Sicherung mehr.");
            if (s.Datei != null ? File.Exists(s.Datei) || Directory.Exists(s.Datei) : Registrierung.LiesRoh(s.Pfad, s.Name) != null)
                throw new Meldung("There already is a startup entry with this name. It was not overwritten.", "Es gibt schon einen Autostart-Eintrag mit diesem Namen. Er wurde nicht überschrieben.");
            // Zuerst der Schalter, damit ein ausgeschalteter Eintrag nie kurz eingeschaltet ist.
            Action schalter = () => { if (s.FreiWert == null) Registrierung.LoescheWert(s.Freigabe, s.Name); else Registrierung.SchreibRoh(s.Freigabe, s.Name, new RohWert { Art = s.FreiArt, Daten = Convert.FromBase64String(s.FreiWert) }); };
            if (s.Datei == null) { schalter(); Registrierung.SchreibRoh(s.Pfad, s.Name, new RohWert { Art = s.Art, Daten = Convert.FromBase64String(s.Wert) }); }
            else
            {
                var kopie = Path.Combine(Ablage, id); if (!File.Exists(kopie)) throw new Meldung("The backed-up file is missing.", "Die gesicherte Datei fehlt.");
                using (var d = new FileStream(kopie, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (Summe(d) != s.Summe) throw new Meldung("The backed-up file was changed. It was not restored.", "Die gesicherte Datei wurde verändert. Sie wurde nicht zurückgeholt.");
                    schalter(); Directory.CreateDirectory(Path.GetDirectoryName(s.Datei)); File.Copy(kopie, s.Datei, false);
                }
            }
            Vergiss(id);
        }
        // Wirft eine Sicherung weg, wenn der Verlauf sie nicht mehr braucht.
        public static void Vergiss(string id)
        {
            Speicher.Loesche(id); var kopie = Path.Combine(Ablage, id);
            try { if (File.Exists(kopie)) { File.SetAttributes(kopie, FileAttributes.Normal); File.Delete(kopie); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
