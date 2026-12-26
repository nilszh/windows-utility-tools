// Reste nach dem Deinstallieren: suchen, sichern, löschen und aus der Sicherung zurückholen. Das Fenster dazu steht in ResteSeite.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml.Linq;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace WinUtilityTools
{
    // Die Reihenfolge ist auch die beim Löschen: erst was startet, Ordner zuletzt.
    public enum RestArt { Autostart, Dienst, Aufgabe, Regel, Verknuepfung, Schluessel, Ordner }

    public class Rest
    {
        public RestArt Art; public string Wurzel, Unter, Programm; // Wurzel: fester Schlüssel, Unter: der Teil dahinter
        public string Pfad; public bool Sicher; public long Groesse;
        public Func<string> Grund, NurZeigen; // NurZeigen: warum WUT das nicht löscht
        public AutostartEintrag Start; public Aufgabe Aufgabe;
        public string K { get { return Art + "|" + Pfad.ToUpperInvariant(); } }
        public string ArtName
        {
            get
            {
                switch (Art)
                {
                    case RestArt.Autostart: return Sprache.T("Startup entry", "Autostart-Eintrag");
                    case RestArt.Dienst: return Sprache.T("Service", "Dienst");
                    case RestArt.Aufgabe: return Sprache.T("Scheduled task", "Geplante Aufgabe");
                    case RestArt.Regel: return Sprache.T("Firewall rule", "Firewall-Regel");
                    case RestArt.Verknuepfung: return Sprache.T("Shortcut", "Verknüpfung");
                    case RestArt.Schluessel: return Sprache.T("Registry key", "Registry-Schlüssel");
                    default: return Sprache.T("Folder", "Ordner");
                }
            }
        }
    }

    // Was vor dem Deinstallieren über ein Programm gemerkt wird. Danach steht es nirgends mehr.
    public class Spur
    {
        public string Name, Hersteller; public string[] Arp;
        public bool NurBenutzer; // Eintrag nur unter HKCU: Den kann jeder Benutzer schreiben, er führt deshalb nie zu geschützten Orten.
        public List<string> Ordner = new List<string>(), Nebenbei = new List<string>(), Direkt = new List<string>(), Exen = new List<string>(); // Installationsordner, andere Ordner aus Icon und Befehl, Ordner mit dem eigenen Icon oder Uninstaller
        public bool Da(IEnumerable<ArpEintrag> alle) { return alle.Any(e => Arp.Contains(e.Arp, StringComparer.OrdinalIgnoreCase) || (Name != "" && string.Equals(e.Name, Name, StringComparison.OrdinalIgnoreCase))); }
    }

    // Wo gesucht wird. Tests setzen eigene Ordner und Schlüssel ein.
    public class Restorte
    {
        public class Ort { public string Pfad; public bool Benutzer, Programme; } // Benutzer: gehört nur diesem Benutzer. Programme: Hier hat jedes Programm einen eigenen Ordner.
        public Ort[] Ordner = new Ort[0], Software = new Ort[0]; public string[] AppPaths = new string[0], Verweise = new string[0];
        public AutostartOrt[] Autostart = new AutostartOrt[0]; public string Dienste, Regeln; public bool Aufgaben;

        internal static string Pfad(Environment.SpecialFolder x) { return Environment.GetFolderPath(x, Environment.SpecialFolderOption.DoNotVerify); }
        internal static string LocalLow { get { return Path.Combine(Path.GetDirectoryName(Pfad(Environment.SpecialFolder.LocalApplicationData)), "LocalLow"); } }
        public static Restorte Echt()
        {
            const string app = @"\Microsoft\Windows\CurrentVersion\App Paths"; Func<string, bool, bool, Ort> o = (p, b, g) => new Ort { Pfad = p, Benutzer = b, Programme = g }; var lokal = Pfad(Environment.SpecialFolder.LocalApplicationData);
            return new Restorte
            {
                Ordner = new[] { o(Pfad(Environment.SpecialFolder.ProgramFiles), false, true), o(Pfad(Environment.SpecialFolder.ProgramFilesX86), false, true), o(Pfad(Environment.SpecialFolder.CommonApplicationData), false, false), o(lokal, true, false), o(Path.Combine(lokal, "Programs"), true, true), o(LocalLow, true, false), o(Pfad(Environment.SpecialFolder.ApplicationData), true, false), o(Pfad(Environment.SpecialFolder.Programs), true, false), o(Pfad(Environment.SpecialFolder.CommonPrograms), false, false) },
                Verweise = new[] { Pfad(Environment.SpecialFolder.StartMenu), Pfad(Environment.SpecialFolder.CommonStartMenu), Pfad(Environment.SpecialFolder.DesktopDirectory), Pfad(Environment.SpecialFolder.CommonDesktopDirectory) },
                Software = new[] { o(@"HKCU\Software", true, false), o(@"HKLM\SOFTWARE", false, false), o(@"HKLM\SOFTWARE\WOW6432Node", false, false) },
                AppPaths = new[] { @"HKCU\Software" + app, @"HKLM\SOFTWARE" + app, @"HKLM\SOFTWARE\WOW6432Node" + app },
                Autostart = WinUtilityTools.Autostart.Orte(), Dienste = @"HKLM\SYSTEM\CurrentControlSet\Services", Regeln = @"HKLM\SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules", Aufgaben = true
            };
        }
    }

    // Was nie zum Treffer wird, egal was ein Uninstall-Eintrag behauptet.
    public class Sperrliste
    {
        // Genau: der Ordner selbst und alles darüber. Baum: dazu alles darin.
        readonly List<string> genau = new List<string>(), baum = new List<string>(), dach = new List<string>();
        readonly string profil, benutzer;
        static readonly HashSet<string> Namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Common Files", "Internet Explorer", "dotnet", "Reference Assemblies", "MSBuild", "Uninstall Information", "InstallShield Installation Information", "ModifiableWindowsApps", "Package Cache", "Packages", "ssh", "USOShared", "USOPrivate", "Comms", "ConnectedDevicesPlatform", "CrashDumps", "D3DSCache", "Diagnostics", "VirtualStore", "Publishers", "SoftwareDistribution", "Application Data", "History", "Temporary Internet Files", "regid.1991-06.com.microsoft" };
        static readonly HashSet<string> Oben = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "$Recycle.Bin", "System Volume Information", "Recovery", "Boot", "EFI", "PerfLogs", "Config.Msi", "MSOCache", "Windows", "Windows.old", "$WinREAgent", "$Windows.~BT", "$Windows.~WS", "inetpub", "Documents and Settings" };
        static readonly HashSet<string> Schluessel = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Classes", "Policies", "Microsoft", "WOW6432Node", "Clients", "RegisteredApplications", "ODBC", "AppDataLow", "Khronos", "OEM", "Partner", "Setup", "dotnet", "OpenSSH", "DefaultUserEnvironment", "CVSM", "WinUtilityTools" };

        public Sperrliste()
        {
            Func<Environment.SpecialFolder, string> o = Restorte.Pfad; profil = Reste.Normal(o(Environment.SpecialFolder.UserProfile)); benutzer = Path.GetDirectoryName(profil);
            foreach (var x in Restorte.Echt().Ordner) { Dazu(genau, x.Pfad); Dazu(dach, x.Pfad); }
            foreach (var x in Restorte.Echt().Verweise) Dazu(genau, x);
            foreach (var x in new[] { Environment.SpecialFolder.Startup, Environment.SpecialFolder.CommonStartup, Environment.SpecialFolder.UserProfile }) Dazu(genau, o(x));
            Dazu(genau, Path.GetTempPath()); Dazu(genau, Path.Combine(o(Environment.SpecialFolder.LocalApplicationData), "Temp"));
            foreach (var x in new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.CommonProgramFiles, Environment.SpecialFolder.CommonProgramFilesX86, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Favorites, Environment.SpecialFolder.Templates, Environment.SpecialFolder.SendTo, Environment.SpecialFolder.Recent }) Dazu(baum, o(x));
            foreach (var x in new[] { "Documents", "Desktop", "Downloads", "Pictures", "Music", "Videos", "Favorites", "Contacts", "Links", "Searches", "Saved Games", "3D Objects", "OneDrive" }) Dazu(baum, Path.Combine(profil, x));
            // Verschobene Ordner für Downloads und gespeicherte Spiele kennt nur die Registry.
            foreach (var x in new[] { "{374DE290-123F-4565-9164-39C4925E467B}", "{4C5C32FF-BB9D-43B0-B5B4-2D72E54EAAA4}" }) Dazu(baum, Registrierung.Lies(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders", x) as string);
            Dazu(baum, Environment.GetEnvironmentVariable("OneDrive")); foreach (var x in new[] { Lage.Ordner, Lage.Daten, Lage.JePc }) Dazu(baum, x);
        }
        static void Dazu(List<string> l, string p) { p = Reste.Normal(p); if (p != null) l.Add(p); }
        static bool Windows(string s) { return s.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase) || s.StartsWith("Windows", StringComparison.OrdinalIgnoreCase); }

        // „p“ kommt aus Reste.Normal. null heißt: kein gewöhnlicher Pfad, also gesperrt.
        public bool Zu(string p)
        {
            if (p == null || p.Length < 4 || new DriveInfo(p.Substring(0, 1)).DriveType != DriveType.Fixed) return true;
            if (genau.Any(x => Reste.In(x, p)) || baum.Any(x => Reste.In(x, p) || Reste.In(p, x))) return true;
            if (Oben.Contains(p.Split('\\')[1]) || (Reste.In(p, benutzer) && !Reste.In(p, profil))) return true;
            return dach.Where(x => Reste.In(p, x)).Any(x => { var s = p.Substring(x.Length + 1).Split('\\')[0]; return Namen.Contains(s) || Windows(s); });
        }
        // Unter „Software“ höchstens zwei Ebenen tief, unter „App Paths“ genau eine.
        public static bool SchluesselZu(string wurzel, string unter, Restorte o)
        {
            var t = (unter ?? "").Split('\\'); if (t.Any(string.IsNullOrWhiteSpace)) return true;
            if (o.AppPaths.Contains(wurzel, StringComparer.OrdinalIgnoreCase)) return t.Length != 1;
            return !o.Software.Any(x => x.Pfad.Equals(wurzel, StringComparison.OrdinalIgnoreCase)) || t.Length > 2 || Schluessel.Contains(t[0]) || Windows(t[0]) || Projekt.Eigenes(t[0]);
        }
    }

    // Alle Programme, die noch installiert sind: ihre Namen, Hersteller und Ordner.
    public class Umfeld
    {
        readonly HashSet<string> namen = new HashSet<string>(); readonly List<string> ordner = new List<string>(); readonly string text; public readonly Sperrliste Sperrliste = new Sperrliste();
        public Umfeld(IEnumerable<ArpEintrag> alle)
        {
            var t = new StringBuilder();
            foreach (var e in alle)
            {
                var h = Reste.Hersteller(e.Hersteller);
                foreach (var w in new[] { h, Reste.Woerter(e.Name, true), Reste.Woerter(e.Name, false), Reste.OhneHersteller(Reste.Woerter(e.Name, false), h) }) for (int i = 1; i <= w.Length; i++) namen.Add(Reste.Kern(string.Concat(w.Take(i))));
                foreach (var p in new[] { Reste.Normal(e.Ort), Reste.OrdnerVon(e.Icon), Reste.OrdnerVon(Reste.Programmdatei(e.Weg)) }) if (p != null) ordner.Add(p);
                foreach (var p in new[] { e.Ort, e.Icon, e.Weg }) t.Append(Environment.ExpandEnvironmentVariables(p ?? "").Replace('/', '\\')).Append('\n');
            }
            text = t.ToString();
        }
        // Beginnt der Name oder Hersteller eines anderen Programms mit diesen ganzen Wörtern, gehört der Ordner vielleicht dazu.
        public bool Beansprucht(string kern) { return namen.Contains(kern); }
        // Enthält ein anderes Programm, liegt in einem oder kommt in dessen Eintrag vor.
        public bool Fremd(string p) { return ordner.Any(x => Reste.In(x, p) || (Reste.In(p, x) && !Sperrliste.Zu(x))) || text.IndexOf(p + "\\", StringComparison.OrdinalIgnoreCase) >= 0; }
    }

    public class WertAlt { public string Name, Daten; public int Art; }
    public class SchluesselAlt { public string Unter, Rechte; public List<WertAlt> Werte = new List<WertAlt>(); }
    // Alles, was nötig ist, um einen gelöschten Eintrag genau so zurückzuholen.
    public class RestSicherung { public string Art, Wurzel, Unter, Xml, Rechte, Konto; public int Anmeldung; public WertAlt Wert; public List<SchluesselAlt> Schluessel; }

    public class RestErgebnis { public int Weg; public bool Korb; public List<string> Fehler = new List<string>(); }

    public static class Reste
    {
        public const string Kenn = "x:"; // so beginnt der Schlüssel im Verlauf
        const int Hoechstens = 2 * 1024 * 1024; // Bytes je Registry-Sicherung

        // ---------- Pfade ----------
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetLongPathNameW(string kurz, StringBuilder lang, int laenge);

        public static bool In(string p, string ordner) { return p.Equals(ordner, StringComparison.OrdinalIgnoreCase) || p.StartsWith(ordner + "\\", StringComparison.OrdinalIgnoreCase); }

        // Ein eindeutiger Pfad ohne „..“, kurze Namen und Backslash am Ende. null, wenn es kein Pfad auf einem Laufwerk ist.
        public static string Normal(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            s = Environment.ExpandEnvironmentVariables(s).Trim(' ', '\t', '"').Replace('/', '\\');
            if (s.StartsWith(@"\\?\") || s.StartsWith(@"\??\")) s = s.Substring(4);
            if (!Regex.IsMatch(s, @"^[A-Za-z]:\\") || s.IndexOf(':', 2) >= 0 || s.IndexOfAny(new[] { '*', '?', '"', '<', '>', '|', '\0' }) >= 0) return null;
            try { s = Path.GetFullPath(s); } catch (ArgumentException) { return null; } catch (NotSupportedException) { return null; } catch (IOException) { return null; }
            return (s.IndexOf('~') < 0 ? s : Lang(s)).TrimEnd('\\');
        }
        // Löst kurze Namen auf, soweit es den Weg noch gibt.
        static string Lang(string s)
        {
            for (var p = s; p != null; p = Path.GetDirectoryName(p))
            {
                var b = new StringBuilder(32768); if (GetLongPathNameW(p, b, b.Capacity) > 0) return b + s.Substring(p.Length);
            }
            return s;
        }
        public static string OrdnerVon(string datei) { var p = Normal(datei); return p == null || p.Length < 4 ? null : Path.GetDirectoryName(p).TrimEnd('\\'); }

        // Die Datei am Anfang eines Befehls.
        public static string Programmdatei(string befehl)
        {
            var s = Environment.ExpandEnvironmentVariables(befehl ?? "").Trim(); var m = Regex.Match(s, "^\"([^\"]+)\""); if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(s, @"^(.+?\.(?:exe|com|bat|cmd|dll|sys|scr|vbs|ps1|msi))(?=[\s,""]|$)", RegexOptions.IgnoreCase); return m.Success ? m.Groups[1].Value : s;
        }

        // Zeigt der Ordner selbst oder einer darüber woandershin? Was sich nicht prüfen lässt, zählt als ja.
        public static bool HatLink(string p)
        {
            for (var o = p; o != null; o = Path.GetDirectoryName(o))
                try { if (o.Length > 3 && (File.GetAttributes(o) & FileAttributes.ReparsePoint) != 0) return true; }
                catch (FileNotFoundException) { } catch (DirectoryNotFoundException) { } catch (IOException) { return true; } catch (UnauthorizedAccessException) { return true; }
            return false;
        }
        static List<string> Unterordner(string p)
        {
            try { return new DirectoryInfo(p).GetDirectories().Where(d => (d.Attributes & FileAttributes.ReparsePoint) == 0).Select(d => d.Name).ToList(); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            return new List<string>();
        }

        // ---------- Namen ----------
        // Verglichen werden nur ganze Namen. Diese hier sagen nichts über ein bestimmtes Programm.
        static readonly HashSet<string> Allgemein = new HashSet<string>(("update updater updates player apps application setup install installer uninstall uninstaller launcher client server desktop software tool tools toolbox driver drivers data common shared temp cache program programs windows microsoft system service services game games studio office browser editor viewer reader manager helper test user users public default packages plugins runtime core main start home media video music audio photo photos camera mail chat calendar notes explorer notepad paint terminal console control panel security backup recovery network internet online free utility utilities config settings logs bin lib python java javaw node ffmpeg curl git unzip crashpad crashhandler crashreporter engine framework library documents downloads pictures unins000 local roaming google adobe intel amd nvidia realtek").Split(' '));
        static readonly HashSet<string> Rechtsform = new HashSet<string>("inc incorporated llc ltd limited gmbh corp corporation co company ag kg ug mbh se sa sas sarl srl spa bv nv ab as oy aps plc pty pte sro zoo ev foundation the".Split(' '));
        static readonly HashSet<string> Bauart = new HashSet<string>("x64 x86 64bit 32bit win64 win32 version".Split(' '));

        public static string Kern(string s) { return Regex.Replace(Regex.Replace((s ?? "").ToLowerInvariant(), @"(?<!\d)\.|\.(?!\d)", ""), @"[^\p{L}\p{N}+#.]", ""); }
        public static bool Brauchbar(string kern) { return kern.Length >= 4 && kern.Count(char.IsLetter) >= 3 && !Allgemein.Contains(kern); }
        // Die Wörter eines Namens ohne Klammern, auf Wunsch auch ohne Version und Bauart.
        public static string[] Woerter(string name, bool mitVersion)
        {
            var w = Regex.Replace(name ?? "", @"\([^)]*\)|\[[^\]]*\]", " ").Split(new[] { ' ', '\t', '\u00a0' }, StringSplitOptions.RemoveEmptyEntries).Where(x => Kern(x) != "").ToArray();
            return mitVersion ? w : w.Where((x, i) => i == 0 || !(Bauart.Contains(Kern(x)) || Regex.IsMatch(x, @"^v?\d+(\.\d+)*[a-z]?,?$", RegexOptions.IgnoreCase))).ToArray();
        }
        public static string[] Hersteller(string s) { return Woerter(s, true).Where(x => !Rechtsform.Contains(Kern(x))).ToArray(); }
        public static string[] OhneHersteller(string[] name, string[] hersteller)
        {
            var h = Kern(string.Concat(hersteller)); if (h != "") for (int i = 1; i < name.Length; i++) if (Kern(string.Concat(name.Take(i))) == h) return name.Skip(i).ToArray();
            return name;
        }
        static HashSet<string> NamenVon(Spur s)
        {
            var kurz = Woerter(s.Name, false); var l = new List<string> { string.Concat(kurz), string.Concat(Woerter(s.Name, true)), string.Concat(OhneHersteller(kurz, Hersteller(s.Hersteller))) };
            return new HashSet<string>(l.Concat(s.Exen).Select(Kern));
        }

        // ---------- Vorher merken ----------
        public static Spur Merke(Installiertes p, IEnumerable<ArpEintrag> alle)
        {
            var s = new Spur { Name = p.Name ?? "", Hersteller = p.Hersteller ?? "", Arp = p.Arp, NurBenutzer = p.Arp.All(a => a.StartsWith(@"ARP\User\", StringComparison.OrdinalIgnoreCase)) }; Action<List<string>, string> dazu = (l, x) => { if (x != null && !l.Contains(x, StringComparer.OrdinalIgnoreCase)) l.Add(x); };
            var echt = Restorte.Echt(); foreach (var e in alle.Where(e => p.Arp.Contains(e.Arp, StringComparer.OrdinalIgnoreCase)))
            {
                // Auch neben einem Eintrag für alle Benutzer zählt der unter HKCU nur für Orte des Benutzers.
                var nur = e.Arp.StartsWith(@"ARP\User\", StringComparison.OrdinalIgnoreCase); Func<string, string> erlaubt = x => x != null && nur && !FuerBenutzer(x, echt) ? null : x;
                dazu(s.Ordner, erlaubt(Normal(e.Ort))); var icon = Normal(e.Icon); if (icon != null && icon.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) dazu(s.Exen, Path.GetFileNameWithoutExtension(icon));
                foreach (var o in new[] { OrdnerVon(e.Icon), OrdnerVon(Programmdatei(e.Weg)) }) dazu(s.Direkt, erlaubt(o));
            }
            var namen = NamenVon(s);
            foreach (var o in s.Direkt.Where(o => !s.Ordner.Any(x => In(o, x)))) dazu(namen.Contains(Kern(Path.GetFileName(o))) ? s.Ordner : s.Nebenbei, o);
            // Steht im Ordner genau ein Programm mit eigenem Namen, kann auch dieser Name zu Resten führen.
            foreach (var o in s.Ordner)
                try { var n = Directory.GetFiles(o, "*.exe").Select(Path.GetFileNameWithoutExtension).Where(x => Brauchbar(Kern(x)) && !Regex.IsMatch(x, "^unins|setup|update|crash|helper", RegexOptions.IgnoreCase)).Take(2).ToList(); if (n.Count == 1) dazu(s.Exen, n[0]); }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            return s;
        }

        // Manche Deinstallierer löschen im Hintergrund weiter, wenn der Eintrag schon weg ist. Gewartet wird, bis sich in den Ordnern nichts mehr ändert.
        public static void WarteAufRuhe(IEnumerable<Spur> spuren, int pause, Action pruefe)
        {
            var sperre = new Sperrliste(); var l = spuren.SelectMany(s => s.Ordner).Where(o => !sperre.Zu(o)).ToList(); Func<string> stand = () => string.Join("|", l.Select(o => Messe(o, pruefe)));
            var alt = stand(); for (int i = 0; i < 15; i++) { for (int j = 0; j < 10; j++) { pruefe(); Thread.Sleep(pause / 10); } var neu = stand(); if (neu == alt) return; alt = neu; }
        }
        // Größe in Bytes. Verknüpfte Ordner werden nie betreten.
        public static long Messe(string ordner, Action pruefe)
        {
            pruefe(); long g = 0; var o = new DirectoryInfo(ordner);
            try
            {
                if (!o.Exists || (o.Attributes & FileAttributes.ReparsePoint) != 0) return 0;
                foreach (var f in o.EnumerateFiles()) g += f.Length;
                foreach (var u in o.EnumerateDirectories()) if ((u.Attributes & FileAttributes.ReparsePoint) == 0) g += Messe(u.FullName, pruefe);
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            return g;
        }

        // ---------- Suchen ----------
        // Liest nur. „pruefe“ bricht mit OperationCanceledException ab. Dieselbe Suche läuft vor dem Löschen noch einmal: Was sie nicht mehr findet, bleibt liegen.
        public static List<Rest> Suche(IEnumerable<Spur> spuren, Restorte o, List<ArpEintrag> alle, Action pruefe)
        {
            var d = new Dictionary<string, Rest>(); var um = new Umfeld(alle); Action<Rest> dazu = r => { Rest da; if (!d.TryGetValue(r.K, out da) || (r.Sicher && !da.Sicher)) d[r.K] = r; };
            foreach (var s in spuren.Where(s => !s.Da(alle)))
            {
                pruefe(); var anker = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); var namen = NamenVon(s); var firma = Kern(string.Concat(Hersteller(s.Hersteller))); var name = s.Name;
                Func<string, bool> frei = p => !um.Sperrliste.Zu(p) && !um.Fremd(p) && !HatLink(p) && (!s.NurBenutzer || FuerBenutzer(p, o));
                foreach (var p in s.Ordner.Where(frei)) { var k = Kern(Path.GetFileName(p)); if (k != firma || !um.Beansprucht(firma)) anker[p] = Eigen(p, s, o, namen, firma); }
                Action<string, bool, Func<string>> ordner = (p, sicher, grund) => { if (Directory.Exists(p) && frei(p)) dazu(new Rest { Art = RestArt.Ordner, Pfad = p, Sicher = sicher, Grund = grund, Programm = name }); };
                foreach (var a in anker) ordner(a.Key, a.Value, () => Sprache.T("The program was installed here.", "Hier war das Programm installiert."));
                foreach (var p in s.Nebenbei) ordner(p, false, () => Sprache.T("The icon or uninstaller was here.", "Hier lag das Icon oder der Deinstallierer."));

                Func<string> gleich = () => Sprache.T("Same name as the program.", "Heißt wie das Programm."), vomHersteller = () => Sprache.T("Same name as the publisher. No other installed program is from there.", "Heißt wie der Hersteller. Kein anderes installiertes Programm ist von dort.");
                foreach (var w in o.Ordner.Where(w => w.Benutzer || !s.NurBenutzer)) { pruefe(); NachNamen(Unterordner(w.Pfad), n => Unterordner(Path.Combine(w.Pfad, n)), namen, firma, um, (u, h) => ordner(Path.Combine(w.Pfad, u), false, h ? vomHersteller : gleich)); }
                foreach (var w in o.Software.Where(w => w.Benutzer || !s.NurBenutzer))
                {
                    pruefe(); var x = w.Pfad;
                    NachNamen(Unterschluessel(x, null), n => Unterschluessel(x, n), namen, firma, um, (u, h) => { if (!Sperrliste.SchluesselZu(x, u, o)) dazu(new Rest { Art = RestArt.Schluessel, Wurzel = x, Unter = u, Pfad = x + "\\" + u, Grund = h ? vomHersteller : gleich, Programm = name }); });
                }
                if (anker.Count > 0) Verweise(o, anker, name, dazu, pruefe);
            }
            return d.Values.OrderByDescending(r => r.Sicher).ThenByDescending(r => r.Art).ThenBy(r => r.Pfad, AbisZ.Regel).ToList();
        }

        // Ein Eintrag unter HKCU darf nur zu Orten führen, die ohnehin dem Benutzer gehören, oder auf ein anderes Laufwerk.
        static bool FuerBenutzer(string p, Restorte o)
        {
            if (o.Ordner.Any(x => x.Benutzer && In(p, Normal(x.Pfad)))) return true; if (o.Ordner.Any(x => !x.Benutzer && In(p, Normal(x.Pfad)))) return false;
            return In(p, Restorte.Pfad(Environment.SpecialFolder.UserProfile)) || !In(p, Path.GetPathRoot(Restorte.Pfad(Environment.SpecialFolder.Windows)).TrimEnd('\\'));
        }

        // Gehört der Installationsordner nur diesem Programm? Manche Einträge nennen einen Sammelordner wie D:\Spiele oder den Ordner des Herstellers.
        // Allgemeine und zu kurze Namen wie D:\Tools belegen nichts, auch wenn darin eine tools.exe liegt.
        static bool Eigen(string p, Spur s, Restorte o, HashSet<string> namen, string firma)
        {
            var k = Kern(Path.GetFileName(p)); if (!Brauchbar(k)) return false; if (namen.Contains(k)) return true; if (k == firma) return false;
            var w = o.Ordner.Where(x => x.Programme).Select(x => Normal(x.Pfad)).FirstOrDefault(x => x != null && In(p, x)); if (w == null) return false;
            return p.Substring(w.Length).Count(c => c == '\\') > 1 || s.Direkt.Contains(p, StringComparer.OrdinalIgnoreCase);
        }

        // Für Ordner und Schlüssel gleich: Name, Hersteller\Name und Hersteller. „fund“ bekommt den Weg und ob es der Hersteller ist.
        static void NachNamen(List<string> hier, Func<string, List<string>> darin, HashSet<string> namen, string firma, Umfeld um, Action<string, bool> fund)
        {
            Func<string, bool> passt = n => { var k = Kern(n); return namen.Contains(k) && Brauchbar(k) && !um.Beansprucht(k); };
            foreach (var n in hier)
            {
                if (passt(n)) fund(n, false);
                if (firma == "" || Kern(n) != firma || firma == "microsoft") continue;
                var l = darin(n); foreach (var u in l.Where(passt)) fund(n + "\\" + u, false);
                if (Brauchbar(firma) && !um.Beansprucht(firma) && !l.Any(u => um.Beansprucht(Kern(u)))) fund(n, true);
            }
        }

        // Alles, was auf eine Datei im alten Installationsordner zeigt.
        static void Verweise(Restorte o, Dictionary<string, bool> anker, string programm, Action<Rest> dazu, Action pruefe)
        {
            Func<string, bool?> trifft = befehl => { var p = Normal(Programmdatei(befehl)); if (p == null) return null; foreach (var a in anker) if (p.Length > a.Key.Length && In(p, a.Key)) return a.Value; return null; };
            Func<string> grund = () => Sprache.T("Points to the old installation folder.", "Zeigt auf den alten Installationsordner."), portabel = () => Sprache.T("The portable version can't back this up securely.", "Die portable Version kann das nicht sicher genug sichern."); var offen = Merker.InDatei(Speicher.Basis); // Die Datei daneben kann jeder Benutzer ändern.
            foreach (var w in o.Verweise) foreach (var f in Links(w, o, pruefe))
            {
                try
                {
                    if (new FileInfo(f).Length > 1048576) continue; var z = Autostart.Ziele(File.ReadAllBytes(f)).Select(trifft).ToList();
                    if (z.Count > 0 && z.All(x => x != null)) dazu(new Rest { Art = RestArt.Verknuepfung, Pfad = f, Sicher = z.All(x => x == true), Grund = grund, Programm = programm });
                }
                catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            foreach (var w in o.AppPaths) foreach (var n in Unterschluessel(w, null))
            {
                var t = trifft(Registrierung.Lies(w + "\\" + n, "") as string); if (t != null && !Sperrliste.SchluesselZu(w, n, o)) dazu(new Rest { Art = RestArt.Schluessel, Wurzel = w, Unter = n, Pfad = w + "\\" + n, Sicher = t.Value, Grund = grund, Programm = programm });
            }
            pruefe();
            foreach (var x in Autostart.Lies(o.Autostart, 5000, y => new Pruefung { Stand = Befund.Offen }))
            {
                var e = x; bool? t; if (e.Datei == null) t = trifft(e.Befehl); else { try { var z = Autostart.Ziele(File.ReadAllBytes(e.Datei)).Select(trifft).ToList(); t = z.Count > 0 && z.All(y => y != null) ? z.All(y => y == true) : (bool?)null; } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; } }
                if (t != null) dazu(new Rest { Art = RestArt.Autostart, Pfad = e.Datei ?? e.Pfad + "\\" + e.Name, Start = e, Sicher = t.Value, Grund = grund, Programm = programm });
            }
            pruefe();
            if (o.Dienste != null) foreach (var n in Unterschluessel(o.Dienste, null))
            {
                var p = o.Dienste + "\\" + n; var t = trifft(Registrierung.Lies(p, "ImagePath") as string); if (t == null) continue;
                dazu(new Rest { Art = RestArt.Dienst, Wurzel = o.Dienste, Unter = n, Pfad = p, Sicher = t.Value, Grund = grund, Programm = programm, NurZeigen = offen ? portabel : DienstFest(n, Registrierung.Lies(p, "Type"), Registrierung.Lies(p, "ObjectName") as string) });
            }
            if (o.Regeln != null) foreach (var n in Werte(o.Regeln))
            {
                var m = Regex.Match(Registrierung.Lies(o.Regeln, n) as string ?? "", @"\|App=([^|]+)\|", RegexOptions.IgnoreCase); var t = m.Success ? trifft("\"" + m.Groups[1].Value + "\"") : null; if (t == null) continue;
                dazu(new Rest { Art = RestArt.Regel, Wurzel = o.Regeln, Unter = n, Pfad = n + " → " + m.Groups[1].Value, Sicher = t.Value, Grund = grund, Programm = programm, NurZeigen = offen ? portabel : RegelGueltig(n) ? (Func<string>)null : () => Sprache.T("The name of the rule is unusual.", "Der Name der Regel ist ungewöhnlich.") });
            }
            pruefe();
            if (o.Aufgaben) foreach (var a in Aufgabe.Alle(pruefe))
            {
                var t = a.Befehle.Select(trifft).ToList(); if (t.Count == 0 || t.Any(x => x == null)) continue;
                dazu(new Rest { Art = RestArt.Aufgabe, Pfad = a.Pfad, Aufgabe = a, Sicher = t.All(x => x == true), Grund = grund, Programm = programm, NurZeigen = offen ? portabel : a.Fest });
            }
        }
        static IEnumerable<string> Links(string ordner, Restorte o, Action pruefe)
        {
            pruefe(); if (HatLink(ordner) || o.Autostart.Any(x => x.Ordner != null && Installation.Gleich(x.Ordner, ordner))) yield break; // Der Autostart-Ordner kommt mit dem Autostart.
            var l = new string[0]; try { l = Directory.GetFiles(ordner, "*.lnk"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            foreach (var f in l.Where(f => f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))) yield return f;
            foreach (var u in Unterordner(ordner)) foreach (var f in Links(Path.Combine(ordner, u), o, pruefe)) yield return f;
        }

        // Treiber und Dienste mit eigenem Konto lassen sich aus der Registry allein nicht verlässlich zurückholen.
        internal static Func<string> DienstFest(string name, object typ, string konto)
        {
            if (!Regex.IsMatch(name, @"^[\w .\-{}()$@+]+\z")) return () => Sprache.T("The name of the service is unusual.", "Der Name des Dienstes ist ungewöhnlich.");
            if (!(typ is int) || ((int)typ & 0x30) == 0 || ((int)typ & 0xC0) != 0) return () => Sprache.T("Drivers can't be restored reliably.", "Treiber lassen sich nicht verlässlich zurückholen.");
            if (!string.IsNullOrEmpty(konto) && !Regex.IsMatch(konto, @"^(LocalSystem|(\.|NT AUTHORITY)\\(System|LocalSystem|LocalService|NetworkService|Local Service|Network Service))\z", RegexOptions.IgnoreCase)) return () => Sprache.T("It uses its own account, and its password can't be backed up.", "Er nutzt ein eigenes Konto, dessen Passwort sich nicht sichern lässt.");
            return null;
        }
        internal static bool RegelGueltig(string name) { return name.Length > 0 && !name.Any(char.IsControl) && name.IndexOfAny("'‘’‚‛`*?[]".ToCharArray()) < 0; }

        // ---------- Registry, ohne Verknüpfungen zu folgen ----------
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegOpenKeyExW(SafeRegistryHandle k, string name, int art, int rechte, out SafeRegistryHandle neu);

        static RegistryKey Fest(string wurzel, bool schreiben) { string rest; using (var w = Registrierung.Wurzel(wurzel, out rest)) return w.OpenSubKey(rest, schreiben); }
        // null, wenn es den Schlüssel nicht gibt. Verweist er auf einen anderen, wird er nie geöffnet.
        static RegistryKey Kind(RegistryKey k, string name, bool schreiben)
        {
            SafeRegistryHandle h; var c = RegOpenKeyExW(k.Handle, name, 8, (schreiben ? 0xF003F : 0x20019) | 0x100, out h); if (c == 2) return null; if (c != 0) throw new System.ComponentModel.Win32Exception(c);
            var n = RegistryKey.FromHandle(h, RegistryView.Registry64);
            if (Registrierung.LiesRoh(n, "SymbolicLinkValue") != null) { n.Dispose(); throw new Meldung("This key points to another one. It was left alone.", "Dieser Schlüssel verweist auf einen anderen. Er blieb unverändert."); }
            return n;
        }
        // Geht den Weg unter „wurzel“ Schritt für Schritt. „anlegen“ legt an, was fehlt.
        static RegistryKey Weg(string wurzel, string unter, bool schreiben, bool anlegen = false)
        {
            var k = Fest(wurzel, schreiben); if (string.IsNullOrEmpty(unter)) return k;
            foreach (var t in unter.Split('\\'))
            {
                if (k == null) return null;
                using (var alt = k) { k = Kind(alt, t, schreiben); if (k == null && anlegen) { alt.CreateSubKey(t).Dispose(); k = Kind(alt, t, schreiben); } }
            }
            return k;
        }
        static bool Zugriff(Exception x) { return x is UnauthorizedAccessException || x is System.Security.SecurityException || x is IOException || x is System.ComponentModel.Win32Exception || x is Meldung; }
        static List<string> Unterschluessel(string wurzel, string unter) { try { using (var k = Weg(wurzel, unter, false)) if (k != null) return k.GetSubKeyNames().ToList(); } catch (Exception x) { if (!Zugriff(x)) throw; } return new List<string>(); }
        static List<string> Werte(string wurzel) { try { using (var k = Fest(wurzel, false)) if (k != null) return k.GetValueNames().ToList(); } catch (Exception x) { if (!Zugriff(x)) throw; } return new List<string>(); }

        static void Lies(RegistryKey k, string unter, List<SchluesselAlt> l, ref int bytes)
        {
            var s = new SchluesselAlt { Unter = unter }; l.Add(s); s.Rechte = EigeneRechte(k);
            foreach (var n in k.GetValueNames())
            {
                var w = n.IndexOf('\0') >= 0 ? null : Registrierung.LiesRoh(k, n); if (w == null) throw new Meldung("A value could not be backed up. Nothing was deleted here.", "Ein Wert ließ sich nicht sichern. Hier wurde nichts gelöscht.");
                s.Werte.Add(new WertAlt { Name = n, Art = w.Art, Daten = Convert.ToBase64String(w.Daten) }); bytes += w.Daten.Length + n.Length * 2 + 16;
            }
            if ((bytes += 64) > Hoechstens) throw new Meldung("This is too large to back up. Nothing was deleted here.", "Das ist zu groß für die Sicherung. Hier wurde nichts gelöscht.");
            foreach (var n in k.GetSubKeyNames()) using (var u = Kind(k, n, false)) { if (u == null) throw new Meldung("A key could not be backed up. Nothing was deleted here.", "Ein Schlüssel ließ sich nicht sichern. Hier wurde nichts gelöscht."); Lies(u, unter + "\\" + n, l, ref bytes); }
        }
        static string EigeneRechte(RegistryKey k)
        {
            var r = k.GetAccessControl(AccessControlSections.Access);
            // Geerbte Rechte entstehen beim Zurückholen von selbst.
            return r.AreAccessRulesProtected || r.GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier)).Count > 0 ? r.GetSecurityDescriptorSddlForm(AccessControlSections.Access) : null;
        }
        // Ergänzt nur, was fehlt. „anders“ zählt, was da ist, aber von der Sicherung abweicht. Das bleibt, wie es ist.
        // Ein gesperrter Schlüssel hält die übrigen nicht auf, der erste Fehler kommt am Ende.
        static int Schreib(RestSicherung s, out int anders)
        {
            int neu = 0, ab = 0; Exception fehler = null; var frisch = new HashSet<string>(); Action<Action> versuche = tu => { try { tu(); } catch (Exception x) { if (!Zugriff(x)) throw; fehler = fehler ?? x; } };
            foreach (var y in s.Schluessel)
            {
                var x = y;
                versuche(() =>
                {
                    var fehlt = new List<WertAlt>(); bool da;
                    using (var k = Weg(s.Wurzel, x.Unter, false))
                    {
                        da = k != null;
                        foreach (var w in x.Werte) { var j = da ? Registrierung.LiesRoh(k, w.Name) : null; if (j == null) fehlt.Add(w); else if (j.Art != w.Art || Convert.ToBase64String(j.Daten) != w.Daten) ab++; }
                    }
                    if (da && fehlt.Count == 0) return;
                    using (var k = Weg(s.Wurzel, x.Unter, true, true)) { if (!da) { neu++; frisch.Add(x.Unter); } foreach (var w in fehlt) { Registrierung.SchreibRoh(k, w.Name, new RohWert { Art = w.Art, Daten = Convert.FromBase64String(w.Daten) }); neu++; } }
                });
            }
            // Rechte zuletzt und von innen nach außen, sonst sperrt sich WUT womöglich selbst aus.
            foreach (var y in Enumerable.Reverse(s.Schluessel).Where(x => x.Rechte != null))
            {
                var x = y;
                versuche(() =>
                {
                    string jetzt; using (var k = Weg(s.Wurzel, x.Unter, false)) { if (k == null) return; jetzt = EigeneRechte(k); }
                    if (jetzt == x.Rechte) return; if (jetzt != null && !frisch.Contains(x.Unter)) { ab++; return; }
                    using (var k = Weg(s.Wurzel, x.Unter, true)) { var r = new RegistrySecurity(); r.SetSecurityDescriptorSddlForm(x.Rechte, AccessControlSections.Access); k.SetAccessControl(r); neu++; }
                });
            }
            anders = ab; if (fehler != null) throw new Meldung(fehler.Message, fehler.Message); return neu;
        }
        static void LoescheBaum(RegistryKey eltern, string name)
        {
            using (var k = Kind(eltern, name, true)) { if (k == null) return; foreach (var n in k.GetSubKeyNames()) LoescheBaum(k, n); }
            eltern.DeleteSubKey(name, false);
        }
        static void LoescheBaum(string wurzel, string unter)
        {
            var i = unter.LastIndexOf('\\'); using (var k = Weg(wurzel, i < 0 ? null : unter.Substring(0, i), true)) if (k != null) LoescheBaum(k, unter.Substring(i + 1));
        }
        static bool GibtSchluessel(string wurzel, string unter) { using (var k = Weg(wurzel, unter, false)) return k != null; }

        // ---------- Sichern, löschen, zurückholen ----------
        // Tests setzen hier etwas anderes ein: Sie ändern nie echte Dienste oder Firewall-Regeln.
        internal static Action<string> dienstWeg = name =>
        {
            try { using (var d = new System.ServiceProcess.ServiceController(name)) if (d.Status != System.ServiceProcess.ServiceControllerStatus.Stopped && d.CanStop) { d.Stop(); d.WaitForStatus(System.ServiceProcess.ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); } }
            catch (InvalidOperationException x) { Protokoll.Schreib(name + ": " + x.Message); } catch (System.ServiceProcess.TimeoutException x) { Protokoll.Schreib(name + ": " + x.Message); }
            var r = Ausfuehrer.Starte(Ausfuehrer.System32("sc.exe"), "delete \"" + name + "\"", null); if (r.Code != 0) throw new Meldung("The service could not be deleted (code " + r.Code + ").", "Der Dienst ließ sich nicht löschen (Code " + r.Code + ").");
        };
        internal static Action<string, string> baumWeg = LoescheBaum;
        internal static Action<string> regelWeg = name => Ausfuehrer.PowerShell("Remove-NetFirewallRule -Name '" + name + "'", null);
        internal static Func<List<ArpEintrag>> alle = Installierte.Alle;
        internal static Func<string, string> inDenKorb = Papierkorb.Lege;

        internal static RestSicherung Sichere(Rest r)
        {
            var s = new RestSicherung { Art = r.Art.ToString(), Wurzel = r.Wurzel, Unter = r.Unter };
            if (r.Art == RestArt.Aufgabe) { s.Unter = r.Pfad; r.Aufgabe.Sichere(s); return s; }
            if (r.Art == RestArt.Regel) { var w = Registrierung.LiesRoh(r.Wurzel, r.Unter); if (w == null) throw Fehlt(); s.Wert = new WertAlt { Name = r.Unter, Art = w.Art, Daten = Convert.ToBase64String(w.Daten) }; return s; }
            using (var k = Weg(r.Wurzel, r.Unter, false)) { if (k == null) throw Fehlt(); int bytes = 0; Lies(k, r.Unter, s.Schluessel = new List<SchluesselAlt>(), ref bytes); }
            return s;
        }
        static Meldung Fehlt() { return new Meldung("It is no longer there or has changed. It was left alone.", "Es ist nicht mehr da oder hat sich geändert. Es blieb unverändert."); }
        static bool Gibt(RestSicherung s)
        {
            if (s.Art == RestArt.Aufgabe.ToString()) return Aufgabe.Gibt(s.Unter);
            return s.Art == RestArt.Regel.ToString() ? Registrierung.LiesRoh(s.Wurzel, s.Unter) != null : GibtSchluessel(s.Wurzel, s.Unter);
        }

        // Steht alles nachweislich noch oder wieder so da wie in der Sicherung? Was sich nicht lesen lässt, zählt als nein.
        static bool Unveraendert(Rest r, string text) { try { return Json.Schreib(Sichere(r)) == text; } catch (Exception x) { Protokoll.Schreib(r.Pfad + ": " + x.Message); return false; } }

        // Liefert den Schlüssel für den Verlauf oder null, wenn der Papierkorb die Sicherung ist.
        static string Entferne(Rest r)
        {
            if (r.Art == RestArt.Ordner || r.Art == RestArt.Verknuepfung) { inDenKorb(r.Pfad); return null; }
            var id = "rest-" + Guid.NewGuid().ToString("N"); if (r.Art == RestArt.Autostart) { Autostart.Loesche(r.Start, id); return "l:" + id; }
            var s = Sichere(r); var text = Json.Schreib(s); Speicher.Lege(id, s);
            try
            {
                // Die Sicherung muss lesbar sein und noch genau dem entsprechen, was jetzt da ist.
                var zurueck = Speicher.Hole<RestSicherung>(id); if (zurueck == null || Json.Schreib(zurueck) != text) throw new Meldung("The backup is faulty. Nothing was deleted here.", "Die Sicherung ist fehlerhaft. Hier wurde nichts gelöscht."); if (Json.Schreib(Sichere(r)) != text) throw Fehlt();
                try
                {
                    if (r.Art == RestArt.Schluessel) baumWeg(r.Wurzel, r.Unter); else if (r.Art == RestArt.Dienst) dienstWeg(r.Unter); else if (r.Art == RestArt.Regel) regelWeg(r.Unter); else r.Aufgabe.Loesche();
                    // Einen Dienst, den noch jemand offen hält, entfernt Windows erst beim Neustart.
                    if (r.Art != RestArt.Dienst && Gibt(s)) throw new Meldung("Windows did not delete it.", "Windows hat es nicht gelöscht.");
                }
                catch (Exception x)
                {
                    // Halb gelöscht wäre schlechter als gar nicht.
                    int anders; if (r.Art == RestArt.Schluessel) try { Schreib(s, out anders); } catch (Exception y) { Protokoll.Schreib(r.Pfad + ": " + x); throw new Meldung(x.Message + " It could not be put back completely: " + y.Message, x.Message + " Es ließ sich nicht ganz zurückschreiben: " + y.Message); }
                    throw;
                }
            }
            catch (Exception x)
            {
                if (Unveraendert(r, text)) { Speicher.Loesche(id); throw; }
                Protokoll.Schreib(r.Pfad + ": " + x); Speicher.Vermerke(r.Pfad, Sprache.T("Deleting stopped, backup kept", "Löschen abgebrochen, Sicherung behalten"), Kenn + id);
                throw new Meldung(x.Message + " The backup is in the history.", x.Message + " Die Sicherung steht im Verlauf.");
            }
            return Kenn + id;
        }

        // Liegt etwas in einem Ordner oder Schlüssel, der auch weg soll, reicht der äußere.
        static List<Rest> OhneInneres(List<Rest> l) { return l.Where(r => !l.Any(x => x != r && x.Pfad.Length < r.Pfad.Length && In(r.Pfad, x.Pfad) && (x.Art == RestArt.Ordner || (x.Art == RestArt.Schluessel && r.Art == RestArt.Schluessel)))).ToList(); }

        // Ohne frischen Punkt wird nichts gelöscht. Dafür gibt es keinen Schalter.
        public static RestErgebnis Loesche(List<Spur> spuren, List<Rest> auswahl, Restorte o, Action<string> punkt, Action<string> zeile)
        {
            var e = new RestErgebnis(); if (auswahl.Count == 0) return e; var programme = string.Join(", ", auswahl.Select(r => r.Programm).Distinct());
            zeile(Sprache.T("Creating a restore point …", "Wiederherstellungspunkt wird erstellt …"));
            try { punkt(Projekt.Name + Sprache.T(": before deleting leftovers of ", ": vor dem Löschen der Reste von ") + programme); }
            catch (Exception x) { Protokoll.Schreib(Sprache.T("Restore point: ", "Wiederherstellungspunkt: ") + x); throw new Meldung("Nothing was deleted, because there is no fresh restore point. " + x.Message, "Es wurde nichts gelöscht, weil es keinen frischen Wiederherstellungspunkt gibt. " + x.Message); }
            zeile(Sprache.T("Checking the leftovers again …", "Die Reste werden noch einmal geprüft …"));
            var jetzt = Suche(spuren, o, alle(), () => { }).ToDictionary(r => r.K);
            foreach (var r in OhneInneres(auswahl).OrderBy(r => r.Art))
            {
                zeile(r.Pfad);
                try
                {
                    Rest q; var da = alle(); if (spuren.Any(s => s.Name == r.Programm && s.Da(da))) throw new Meldung("The program is installed again. Nothing was deleted here.", "Das Programm ist wieder installiert. Hier wurde nichts gelöscht.");
                    if (!jetzt.TryGetValue(r.K, out q)) throw Fehlt(); if (q.NurZeigen != null) throw new Meldung(q.NurZeigen(), q.NurZeigen());
                    var k = Entferne(q); e.Weg++; if (k == null) e.Korb = true;
                    Speicher.Vermerke(r.Pfad, k == null ? Sprache.T("Leftover moved to the Recycle Bin", "Rest in den Papierkorb verschoben") : Sprache.T("Leftover deleted", "Rest gelöscht"), k); Protokoll.Schreib(Sprache.T("Leftover deleted: ", "Rest gelöscht: ") + r.Pfad);
                }
                catch (Exception x) { Protokoll.Schreib(r.Pfad + ": " + x); e.Fehler.Add(r.Pfad + "\n" + x.Message); }
            }
            return e;
        }

        public static RestSicherung Gesichert(string id) { return Speicher.Hole<RestSicherung>(id); }
        public static bool BrauchtNeustart(RestSicherung s) { return s.Art == RestArt.Dienst.ToString() || s.Art == RestArt.Regel.ToString(); }
        public static void Hole(string id, Restorte o)
        {
            var s = Gesichert(id); if (s == null) throw new Meldung("There is no backup for this entry anymore.", "Für diesen Eintrag gibt es keine Sicherung mehr.");
            var art = (RestArt)Enum.Parse(typeof(RestArt), s.Art); var system = art == RestArt.Dienst || art == RestArt.Regel || art == RestArt.Aufgabe;
            // Auch eine veränderte Sicherung darf nur dorthin schreiben, wo WUT gelöscht haben kann.
            if ((system && Merker.InDatei(Speicher.Basis)) || (art == RestArt.Schluessel && Sperrliste.SchluesselZu(s.Wurzel, s.Unter, o)) || (art == RestArt.Dienst && (s.Wurzel != o.Dienste || DienstFest(s.Unter, 16, null) != null)) || (art == RestArt.Regel && s.Wurzel != o.Regeln) || (s.Schluessel != null && s.Schluessel.Any(x => !In(x.Unter, s.Unter)))) throw new Meldung("The backup is not valid.", "Die Sicherung ist nicht gültig.");
            int anders = 0; var da = Gibt(s);
            // Von einem Schlüssel kann nach einem abgebrochenen Löschen ein Teil fehlen. Dann kommt nur das Fehlende dazu.
            if (da && (art != RestArt.Schluessel || Schreib(s, out anders) == 0)) throw new Meldung("It already exists again and was not overwritten. If it was a service, restart your PC first.", "Es ist schon wieder da und wurde nicht überschrieben. War es ein Dienst, starte erst den PC neu.");
            if (da) { if (anders > 0) throw new Meldung("What was missing is back. Anything that is different now was not overwritten, and the backup is kept.", "Was fehlte, ist wieder da. Was jetzt anders ist, wurde nicht überschrieben, und die Sicherung bleibt."); Speicher.Loesche(id); return; }
            if (art == RestArt.Aufgabe) Aufgabe.Hole(s);
            else if (art == RestArt.Regel) Registrierung.SchreibRoh(s.Wurzel, s.Wert.Name, new RohWert { Art = s.Wert.Art, Daten = Convert.FromBase64String(s.Wert.Daten) });
            else try { Schreib(s, out anders); } catch { LoescheBaum(s.Wurzel, s.Unter); throw; }
            Speicher.Loesche(id);
        }
    }

    // Eine geplante Aufgabe über die Schnittstelle von Windows. Ihr XML ist dieselbe Sicherung wie beim Exportieren in der Aufgabenplanung.
    public class Aufgabe
    {
        public string Pfad, Xml, Konto; public List<string> Befehle = new List<string>(); public int Anmeldung; public Func<string> Fest;
        dynamic aufgabe;

        public static Aufgabe Lies(string pfad, string xml)
        {
            var a = new Aufgabe { Pfad = pfad, Xml = xml }; var x = XDocument.Parse(xml).Root; Func<XElement, string, XElement> kind = (e, n) => e == null ? null : e.Elements().FirstOrDefault(y => y.Name.LocalName == n);
            var tun = kind(x, "Actions"); if (tun == null || tun.Elements().Any(e => e.Name.LocalName != "Exec")) return a; // Startet auch etwas anderes als Programme.
            a.Befehle = tun.Elements().Select(e => kind(e, "Command")).Select(e => e == null ? "" : e.Value).ToList();
            var wer = kind(kind(x, "Principals"), "Principal"); var konto = kind(wer, "UserId"); var art = kind(wer, "LogonType"); a.Konto = konto == null ? null : konto.Value;
            if (kind(wer, "GroupId") != null) a.Anmeldung = 4;
            else if (a.Konto != null && Regex.IsMatch(a.Konto, @"^(S-1-5-(18|19|20)|(NT AUTHORITY\\)?(SYSTEM|LOCAL SERVICE|NETWORK SERVICE|LocalService|NetworkService))\z", RegexOptions.IgnoreCase)) a.Anmeldung = 5;
            else if (art != null && art.Value == "InteractiveToken") a.Anmeldung = 3;
            else a.Fest = () => Sprache.T("It runs with a saved sign-in that can't be backed up.", "Sie läuft mit einer gespeicherten Anmeldung, die sich nicht sichern lässt.");
            return a;
        }

        static dynamic Planer() { dynamic p = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); p.Connect(); return p; }
        public static List<Aufgabe> Alle(Action pruefe)
        {
            var l = new List<Aufgabe>();
            try { Sammle(Planer().GetFolder("\\"), l, pruefe); }
            catch (OperationCanceledException) { throw; } catch (Exception x) { Protokoll.Schreib(Sprache.T("Scheduled tasks: ", "Geplante Aufgaben: ") + x.Message); }
            return l;
        }
        static void Sammle(dynamic ordner, List<Aufgabe> l, Action pruefe)
        {
            pruefe();
            foreach (dynamic t in ordner.GetTasks(1))
                try { Aufgabe a = Lies((string)t.Path, (string)t.Xml); a.aufgabe = t; l.Add(a); } catch (System.Xml.XmlException) { } catch (COMException) { } catch (IOException) { } catch (UnauthorizedAccessException) { }
            foreach (dynamic o in ordner.GetFolders(0)) if (!((string)o.Path).Equals(@"\Microsoft", StringComparison.OrdinalIgnoreCase)) Sammle(o, l, pruefe);
        }
        static string Ordner(string pfad) { var i = pfad.LastIndexOf('\\'); return i < 1 ? "\\" : pfad.Substring(0, i); }
        static string Name(string pfad) { return pfad.Substring(pfad.LastIndexOf('\\') + 1); }

        internal void Sichere(RestSicherung s)
        {
            s.Xml = (string)aufgabe.Xml; s.Rechte = (string)aufgabe.GetSecurityDescriptor(4); s.Konto = Konto; s.Anmeldung = Anmeldung; if (s.Xml != Xml) throw new Meldung("The task has changed. It was left alone.", "Die Aufgabe hat sich geändert. Sie blieb unverändert.");
            Pruefe(s); // Windows sagt vorab, ob es diese Sicherung wieder annimmt.
        }
        internal static void Pruefe(RestSicherung s) { Registriere(Planer().GetFolder("\\"), Name(s.Unter), s, 1); }
        // 1 prüft nur, 2 legt an und überschreibt nie.
        static void Registriere(dynamic ordner, string name, RestSicherung s, int art) { ordner.RegisterTask(name, s.Xml, art, s.Anmeldung == 5 ? s.Konto : null, null, s.Anmeldung, art == 1 ? null : s.Rechte); }
        internal void Loesche() { Planer().GetFolder(Ordner(Pfad)).DeleteTask(Name(Pfad), 0); }
        internal static bool Gibt(string pfad)
        {
            try { return Planer().GetFolder(Ordner(pfad)).GetTask(Name(pfad)) != null; } catch (FileNotFoundException) { return false; } catch (DirectoryNotFoundException) { return false; }
        }
        internal static void Hole(RestSicherung s)
        {
            var p = Planer(); dynamic o; try { o = p.GetFolder(Ordner(s.Unter)); } catch (IOException) { o = p.GetFolder("\\").CreateFolder(Ordner(s.Unter), null); }
            Registriere(o, Name(s.Unter), s, 2);
        }
    }

    // Verschiebt in den Papierkorb und löscht nie endgültig.
    public static class Papierkorb
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFileW(string pfad, uint zugriff, int teilen, IntPtr sicherheit, int art, uint attribute, IntPtr vorlage);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern int GetFinalPathNameByHandleW(SafeFileHandle h, StringBuilder pfad, int laenge, int art);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string pfad, IntPtr bind, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        // Hält alle Ordner über einem Eintrag fest: Sie lassen sich so lange weder umbenennen noch löschen, und die eigene Datei im innersten verhindert, dass daraus eine Verknüpfung wird.
        // Sonst könnte ein Programm ohne Adminrechte zwischen Prüfen und Löschen einen Ordner austauschen und WUT auf geschützte Dateien lenken.
        internal sealed class Halt : IDisposable
        {
            readonly List<SafeFileHandle> griffe = new List<SafeFileHandle>();
            public Halt(string pfad)
            {
                try
                {
                    var eltern = Path.GetDirectoryName(pfad); var l = new List<string>(); for (var o = eltern; o != null; o = Path.GetDirectoryName(o)) l.Insert(0, o);
                    foreach (var o in l) { Nimm(CreateFileW(o, 1, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero)); if (o.Length > 3 && (File.GetAttributes(o) & FileAttributes.ReparsePoint) != 0) throw Umgelenkt(); }
                    var datei = Path.Combine(eltern, "wut-" + Guid.NewGuid().ToString("N") + ".tmp"); var h = Nimm(CreateFileW(datei, 0x40010000, 0, IntPtr.Zero, 1, 0x04000102, IntPtr.Zero));
                    var b = new StringBuilder(32768); if (GetFinalPathNameByHandleW(h, b, b.Capacity, 0) == 0 || !b.ToString().Equals(@"\\?\" + datei, StringComparison.OrdinalIgnoreCase)) throw Umgelenkt();
                }
                catch { Dispose(); throw; }
            }
            SafeFileHandle Nimm(SafeFileHandle h) { var c = Marshal.GetLastWin32Error(); if (h.IsInvalid) throw new System.ComponentModel.Win32Exception(c); griffe.Add(h); return h; }
            public void Dispose() { for (int i = griffe.Count - 1; i >= 0; i--) griffe[i].Dispose(); }
        }
        static Meldung Umgelenkt() { return new Meldung("The path leads somewhere else. It was left alone.", "Der Pfad führt woandershin. Es blieb unverändert."); }

        // Liefert den neuen Ort im Papierkorb.
        public static string Lege(string pfad)
        {
            var p = Reste.Normal(pfad); var link = p != null && p.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && File.Exists(p);
            if (p == null || (!link && new Sperrliste().Zu(p))) throw new Meldung("This place is protected. It was left alone.", "Dieser Ort ist geschützt. Er blieb unverändert.");
            string ort = null; Exception fehler = null;
            var t = new Thread(() => { try { using (new Halt(p)) { if (Reste.HatLink(p)) throw Umgelenkt(); ort = Verschiebe(p); } } catch (Exception x) { fehler = x; } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); t.Join();
            if (fehler != null) { if (fehler is Meldung) throw fehler; throw new InvalidOperationException(fehler.Message, fehler); }
            return ort;
        }
        static string Verschiebe(string p)
        {
            IShellItem item; var iid = typeof(IShellItem).GUID; SHCreateItemFromParsingName(p, IntPtr.Zero, ref iid, out item);
            var tu = (IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"))); var horch = new Horcher(); int hr;
            try
            {
                tu.SetOperationFlags(0x00080000 | 0x2000 | 0x40 | 0x10 | 0x400 | 0x4); // nur Papierkorb, ohne verbundene Dateien, Rückgängig, ohne Rückfragen, Fehlerfenster und Fortschritt
                tu.DeleteItem(item, horch); hr = tu.PerformOperations();
            }
            finally { Marshal.FinalReleaseComObject(tu); Marshal.FinalReleaseComObject(item); }
            if (horch.Endgueltig) throw new Meldung("It doesn't fit into the Recycle Bin, or the Recycle Bin is turned off. WUT never deletes it for good, so it was left alone.", "Es passt nicht in den Papierkorb, oder der Papierkorb ist ausgeschaltet. Endgültig löscht WUT es nie, deshalb blieb es liegen.");
            if (File.Exists(p) || Directory.Exists(p) || horch.Ort == null) throw new Meldung("It could not be moved to the Recycle Bin completely. A file may still be in use. (code 0x" + (horch.Code != 0 ? horch.Code : hr).ToString("X8") + ")", "Es ließ sich nicht vollständig in den Papierkorb verschieben. Vielleicht ist noch eine Datei in Benutzung. (Code 0x" + (horch.Code != 0 ? horch.Code : hr).ToString("X8") + ")");
            return horch.Ort;
        }

        // Windows fragt hier vor jedem Löschen nach. Ohne das Kennzeichen für den Papierkorb wäre es endgültig, dann bricht WUT ab.
        internal class Horcher : IFileOperationProgressSink
        {
            public bool Endgueltig; public int Code; public string Ort;
            public int PreDeleteItem(uint art, IShellItem x) { if ((art & 0x80) != 0) return 0; Endgueltig = true; return unchecked((int)0x80004004); }
            public int PostDeleteItem(uint art, IShellItem x, int hr, IShellItem neu) { if (hr < 0) Code = hr; if (neu != null) { string s; if (neu.GetDisplayName(0x80058000, out s) == 0) Ort = s; } return 0; }
            public int StartOperations() { return 0; } public int FinishOperations(int hr) { return 0; }
            public int PreRenameItem(uint art, IShellItem x, string n) { return 0; } public int PostRenameItem(uint art, IShellItem x, string n, int hr, IShellItem neu) { return 0; }
            public int PreMoveItem(uint art, IShellItem x, IShellItem ziel, string n) { return 0; } public int PostMoveItem(uint art, IShellItem x, IShellItem ziel, string n, int hr, IShellItem neu) { return 0; }
            public int PreCopyItem(uint art, IShellItem x, IShellItem ziel, string n) { return 0; } public int PostCopyItem(uint art, IShellItem x, IShellItem ziel, string n, int hr, IShellItem neu) { return 0; }
            public int PreNewItem(uint art, IShellItem ziel, string n) { return 0; } public int PostNewItem(uint art, IShellItem ziel, string n, string vorlage, uint attribute, int hr, IShellItem neu) { return 0; }
            public int UpdateProgress(uint alles, uint fertig) { return 0; } public int ResetTimer() { return 0; } public int PauseTimer() { return 0; } public int ResumeTimer() { return 0; }
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IShellItem
        {
            [PreserveSig] int BindToHandler(IntPtr bind, ref Guid was, ref Guid iid, out IntPtr p);
            [PreserveSig] int GetParent(out IShellItem x);
            [PreserveSig] int GetDisplayName(uint art, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            [PreserveSig] int GetAttributes(uint maske, out uint attribute);
            [PreserveSig] int Compare(IShellItem x, uint art, out int ergebnis);
        }
        [ComImport, Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        internal interface IFileOperationProgressSink
        {
            [PreserveSig] int StartOperations();
            [PreserveSig] int FinishOperations(int hr);
            [PreserveSig] int PreRenameItem(uint art, IShellItem x, [MarshalAs(UnmanagedType.LPWStr)] string n);
            [PreserveSig] int PostRenameItem(uint art, IShellItem x, [MarshalAs(UnmanagedType.LPWStr)] string n, int hr, IShellItem neu);
            [PreserveSig] int PreMoveItem(uint art, IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n);
            [PreserveSig] int PostMoveItem(uint art, IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n, int hr, IShellItem neu);
            [PreserveSig] int PreCopyItem(uint art, IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n);
            [PreserveSig] int PostCopyItem(uint art, IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n, int hr, IShellItem neu);
            [PreserveSig] int PreDeleteItem(uint art, IShellItem x);
            [PreserveSig] int PostDeleteItem(uint art, IShellItem x, int hr, IShellItem neu);
            [PreserveSig] int PreNewItem(uint art, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n);
            [PreserveSig] int PostNewItem(uint art, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n, [MarshalAs(UnmanagedType.LPWStr)] string vorlage, uint attribute, int hr, IShellItem neu);
            [PreserveSig] int UpdateProgress(uint alles, uint fertig);
            [PreserveSig] int ResetTimer();
            [PreserveSig] int PauseTimer();
            [PreserveSig] int ResumeTimer();
        }
        [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOperation
        {
            uint Advise(IFileOperationProgressSink horch);
            void Unadvise(uint nummer);
            void SetOperationFlags(uint art);
            void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetProgressDialog(IntPtr dialog);
            void SetProperties(IntPtr werte);
            void SetOwnerWindow(IntPtr fenster);
            void ApplyPropertiesToItem(IShellItem x);
            void ApplyPropertiesToItems(IntPtr l);
            void RenameItem(IShellItem x, [MarshalAs(UnmanagedType.LPWStr)] string n, IFileOperationProgressSink horch);
            void RenameItems(IntPtr l, [MarshalAs(UnmanagedType.LPWStr)] string n);
            void MoveItem(IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n, IFileOperationProgressSink horch);
            void MoveItems(IntPtr l, IShellItem ziel);
            void CopyItem(IShellItem x, IShellItem ziel, [MarshalAs(UnmanagedType.LPWStr)] string n, IFileOperationProgressSink horch);
            void CopyItems(IntPtr l, IShellItem ziel);
            void DeleteItem(IShellItem x, IFileOperationProgressSink horch);
            void DeleteItems(IntPtr l);
            void NewItem(IShellItem ziel, uint attribute, [MarshalAs(UnmanagedType.LPWStr)] string n, [MarshalAs(UnmanagedType.LPWStr)] string vorlage, IFileOperationProgressSink horch);
            [PreserveSig] int PerformOperations();
            [PreserveSig] int GetAnyOperationsAborted(out bool ja);
        }
    }
}
