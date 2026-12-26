// Kern: Listen laden, Registry und Dienste ändern, vorher sichern, Programme ausführen.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public class Tweak
    {
        public string id, neustart, befehl, rueck, pruefen;
        public string[] name, text; // englisch, deutsch
        public string Name { get { return Sprache.T(name); } }
        public string Text { get { return Sprache.T(text); } }
        public int risiko;
        public string[] reg, dienste;
    }

    public class Werkzeug
    {
        public string id, befehl, starten;
        public string[] name, text, knopf; // englisch, deutsch
        public string Name { get { return Sprache.T(name); } }
        public string Text { get { return Sprache.T(text); } }
        public string Knopf { get { return Sprache.T(knopf); } }
        public int risiko;
        public bool neustart;
    }

    // Ein Programm in der Liste: Kennung, Name, Beschreibung englisch, Beschreibung deutsch, App-Paket, Zusatzprogramm, Abschnitt. Die letzten drei dürfen fehlen.
    public static class Eintrag
    {
        static string Feld(string[] p, int i) { return p.Length > i ? p[i] : null; }
        public static string Text(string[] p) { return Sprache.T(p[2], p[3]); }
        public static string Paket(string[] p) { return Feld(p, 4); }
        public static string Zusatz(string[] p) { return Feld(p, 5); }
        public static string Abschnitt(string[] p) { return Feld(p, 6); }
        // Eine Windows-App: Kennung, Name englisch und deutsch, Beschreibung englisch und deutsch.
        public static string AppName(string[] a) { return Sprache.T(a[1], a[2]); }
        public static string AppText(string[] a) { return Sprache.T(a[3], a[4]); }
    }

    public class Hersteller { public string suche, name, url; }

    public class RegAlt { public bool Da; public string Pfad, Name, Wert, Art, NeuAb; }
    public class DienstAlt { public string Name, Start; }
    public class Sicherung
    {
        public string Zeit;
        public List<RegAlt> Registry = new List<RegAlt>();
        public List<DienstAlt> Dienste = new List<DienstAlt>();
    }

    public class VerlaufEintrag { public string Zeit, Name, Art, Schluessel; }

    public static class Json
    {
        static readonly JavaScriptSerializer S = new JavaScriptSerializer { MaxJsonLength = 20000000 };
        public static T Lies<T>(string text) { return S.Deserialize<T>(text); }
        public static string Schreib(object o) { return S.Serialize(o); }

        public static string Ressource(string name)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new FileNotFoundException(Sprache.T("Missing resource: ", "Ressource fehlt: ") + name);
                using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
            }
        }
        public static T Lade<T>(string name) { return Lies<T>(Ressource(name)); }
    }

    public static class Zeit
    {
        public static string Jetzt() { return Voll(DateTime.Now); }
        public static string Voll(DateTime d) { return d.ToString("dd-MM-yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture); }
        public static string Datum(DateTime d) { return d.ToString("dd-MM-yyyy", System.Globalization.CultureInfo.InvariantCulture); }
    }

    // Sortiert von A bis Z nach den Regeln der gewählten Sprache, ohne Groß und Klein zu unterscheiden. Zahlen zählen als Zahl: 9 kommt vor 10.
    public class AbisZ : IComparer<string>
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int CompareStringEx(string sprache, uint art, string a, int la, string b, int lb, IntPtr v, IntPtr r, IntPtr p);
        public static readonly AbisZ Regel = new AbisZ();
        public int Compare(string a, string b) { return CompareStringEx(Sprache.Kultur.Name, 0x10 | 0x8, a ?? "", -1, b ?? "", -1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) - 2; }

        // Programme je Kategorie. Abgetrennte Abschnitte wie „Spiele“ bleiben hinten.
        public static Dictionary<string, string[][]> Programme(Dictionary<string, string[][]> d)
        {
            return d.ToDictionary(g => g.Key, g => g.Value.GroupBy(Eintrag.Abschnitt).OrderBy(t => t.Key != null).SelectMany(t => t.OrderBy(p => p[1], Regel)).ToArray());
        }
        public static Dictionary<string, T[]> Gruppen<T>(Dictionary<string, T[]> d, Func<T, string> name, string ausser = null)
        {
            return d.ToDictionary(g => g.Key, g => g.Key == ausser ? g.Value : g.Value.OrderBy(name, Regel).ToArray());
        }
    }

    public static class Projekt
    {
        public const string Name = "Win Utility Tools", FrueherName = "Windows Utility Tools"; // So hieß WUT vor 0.4.0.
        public static bool Eigenes(string name) { return new[] { Name, FrueherName }.Any(n => name.StartsWith(n, StringComparison.OrdinalIgnoreCase)); }
    }

    public static class Protokoll
    {
        static readonly object Sperre = new object();
        public static string Ordner { get { return Path.Combine(Lage.Daten, "Logs"); } }
        static readonly string Datei = DateTime.Now.ToString("dd-MM-yyyy_HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture) + ".log";
        internal static bool Aus { get; set; } // Nach dem Löschen aller Daten soll kein neues Protokoll entstehen.
        public static void Schreib(string text)
        {
            if (Aus) return;
            lock (Sperre)
            {
                try
                {
                    Directory.CreateDirectory(Ordner);
                    File.AppendAllText(Path.Combine(Ordner, Datei), Zeit.Jetzt() + "  " + text + Environment.NewLine, Encoding.UTF8);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    // Ein Registry-Eintrag aus den Listen: "Pfad|Name|neuer Wert|Windows-Standard|Typ".
    // Leerer Standard heißt: Wert gibt es normalerweise nicht. Typ s = Text, sonst DWORD.
    public class RegEintrag
    {
        public string Pfad, Name, Wert, Standard;
        public bool Text;

        static readonly Dictionary<string, string> Kurz = new Dictionary<string, string>
        {
            { "{CV}", @"HKCU\Software\Microsoft\Windows\CurrentVersion" },
            { "{ADV}", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced" },
            { "{CDM}", @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager" },
            { "{POL}", @"HKLM\SOFTWARE\Policies\Microsoft\Windows" }
        };

        public static RegEintrag Lies(string s)
        {
            var t = s.Split('|');
            if (t.Length < 4) throw new FormatException(Sprache.T("Incomplete registry entry: ", "Registry-Eintrag unvollständig: ") + s);
            var p = t[0];
            foreach (var k in Kurz) if (p.StartsWith(k.Key)) p = k.Value + p.Substring(k.Key.Length);
            if (p.Contains("{POL}") || p.Contains("{CV}")) throw new FormatException(Sprache.T("Unknown abbreviation: ", "Unbekanntes Kürzel: ") + s);
            return new RegEintrag { Pfad = p, Name = t[1], Wert = t[2], Standard = t[3].Length == 0 ? null : t[3], Text = t.Length > 4 && t[4] == "s" };
        }

        public object AlsWert(string s) { return Text ? (object)s : unchecked((int)uint.Parse(s)); }
        public string Anzeige { get { return Name.Length == 0 ? Sprache.T("(Default)", "(Standard)") : Name; } }
    }

    // Ein Wert mit Typnummer und rohen Bytes, damit auch seltene oder fehlerhafte Werte genau erhalten bleiben.
    public class RohWert
    {
        public int Art; public byte[] Daten;
        public string Stempel { get { return Art + ":" + Convert.ToBase64String(Daten); } }
        // Nur bei REG_SZ und REG_EXPAND_SZ, sonst null. Umgebungsvariablen bleiben stehen.
        public string Text { get { return Art == 1 || Art == 2 ? Encoding.Unicode.GetString(Daten, 0, Daten.Length & ~1).Split('\0')[0] : null; } }
    }

    public static class Registrierung
    {
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegQueryValueExW(Microsoft.Win32.SafeHandles.SafeRegistryHandle k, string name, IntPtr frei, out int art, byte[] daten, ref int laenge);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegSetValueExW(Microsoft.Win32.SafeHandles.SafeRegistryHandle k, string name, int frei, int art, byte[] daten, int laenge);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegQueryInfoKeyW(Microsoft.Win32.SafeHandles.SafeRegistryHandle k, IntPtr klasse, IntPtr klasseLaenge, IntPtr frei, IntPtr schluessel, IntPtr schluesselLaenge, IntPtr klassenLaenge, IntPtr werte, IntPtr namenLaenge, IntPtr datenLaenge, IntPtr rechte, out long geaendert);
        // Wann sich zuletzt ein Wert oder Unterschlüssel geändert hat. Liest nur. Unbekannt ist DateTime.MinValue.
        public static DateTime Geaendert(RegistryKey k)
        {
            long t; var n = IntPtr.Zero;
            return RegQueryInfoKeyW(k.Handle, n, n, n, n, n, n, n, n, n, n, out t) == 0 && t > 0 ? DateTime.FromFileTime(t) : DateTime.MinValue;
        }
        static void Pruefe(int code) { if (code != 0) throw new System.ComponentModel.Win32Exception(code); }

        // null, wenn es den Wert nicht gibt.
        public static RohWert LiesRoh(string pfad, string name)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.OpenSubKey(rest)) return k == null ? null : LiesRoh(k, name);
        }
        internal static RohWert LiesRoh(RegistryKey k, string name)
        {
            int art, l = 0; var c = RegQueryValueExW(k.Handle, name, IntPtr.Zero, out art, null, ref l); if (c == 2) return null; Pruefe(c);
            var d = new byte[l]; c = RegQueryValueExW(k.Handle, name, IntPtr.Zero, out art, d, ref l); if (c == 2) return null; Pruefe(c);
            Array.Resize(ref d, l); return new RohWert { Art = art, Daten = d };
        }
        public static void SchreibRoh(string pfad, string name, RohWert wert)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.CreateSubKey(rest)) SchreibRoh(k, name, wert);
        }
        internal static void SchreibRoh(RegistryKey k, string name, RohWert wert) { Pruefe(RegSetValueExW(k.Handle, name, 0, wert.Art, wert.Daten, wert.Daten.Length)); }

        public static RegistryKey Wurzel(string pfad, out string rest)
        {
            int i = pfad.IndexOf('\\');
            rest = pfad.Substring(i + 1);
            RegistryHive h;
            switch (pfad.Substring(0, i))
            {
                case "HKCU": h = RegistryHive.CurrentUser; break;
                case "HKLM": h = RegistryHive.LocalMachine; break;
                case "HKU": h = RegistryHive.Users; break;
                default: throw new FormatException(Sprache.T("Unknown registry hive: ", "Unbekannter Registry-Zweig: ") + pfad);
            }
            return RegistryKey.OpenBaseKey(h, RegistryView.Registry64);
        }

        public static object Lies(string pfad, string name)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.OpenSubKey(rest))
                return k == null ? null : k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        public static void Schreib(string pfad, string name, object wert, RegistryValueKind art)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.CreateSubKey(rest)) k.SetValue(name, wert, art);
        }

        public static void LoescheWert(string pfad, string name)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.OpenSubKey(rest, true)) if (k != null) k.DeleteValue(name, false);
        }

        // Löscht den Schlüssel nur, wenn er leer ist.
        public static bool LoescheLeeren(string pfad)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            {
                using (var k = w.OpenSubKey(rest))
                {
                    if (k == null) return true;
                    if (k.ValueCount > 0 || k.SubKeyCount > 0) return false;
                }
                w.DeleteSubKey(rest, false);
                return true;
            }
        }

        public static bool Gibt(string pfad)
        {
            string rest;
            using (var w = Wurzel(pfad, out rest))
            using (var k = w.OpenSubKey(rest)) return k != null;
        }

        // Oberster Schlüssel auf dem Weg, den es noch nicht gibt. Sonst null.
        public static string ErsterFehlender(string pfad)
        {
            string fehlt = null;
            while (pfad.IndexOf('\\') > 0 && !Gibt(pfad)) { fehlt = pfad; pfad = pfad.Substring(0, pfad.LastIndexOf('\\')); }
            return fehlt;
        }

        public static string AlsText(object v)
        {
            if (v == null) return null;
            if (v is int) return unchecked((uint)(int)v).ToString();
            if (v is long) return unchecked((ulong)(long)v).ToString();
            if (v is byte[]) return Convert.ToBase64String((byte[])v);
            if (v is string[]) return string.Join("\0", (string[])v);
            return v.ToString();
        }

        public static object VonText(string s, RegistryValueKind art)
        {
            switch (art)
            {
                case RegistryValueKind.DWord: return unchecked((int)uint.Parse(s));
                case RegistryValueKind.QWord: return unchecked((long)ulong.Parse(s));
                case RegistryValueKind.Binary: case RegistryValueKind.None: return Convert.FromBase64String(s);
                case RegistryValueKind.MultiString: return s.Length == 0 ? new string[0] : s.Split('\0');
                default: return s;
            }
        }

        public static RegAlt Merke(RegEintrag e)
        {
            var a = new RegAlt { Pfad = e.Pfad, Name = e.Name, NeuAb = ErsterFehlender(e.Pfad) };
            string rest;
            using (var w = Wurzel(e.Pfad, out rest))
            using (var k = w.OpenSubKey(rest))
            {
                var v = k == null ? null : k.GetValue(e.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (v != null) { a.Da = true; a.Art = k.GetValueKind(e.Name).ToString(); a.Wert = AlsText(v); }
            }
            return a;
        }

        public static void Stelle(RegEintrag e, RegAlt a)
        {
            if (a != null && a.Da)
            {
                var art = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), a.Art);
                Schreib(e.Pfad, e.Name, VonText(a.Wert, art), art);
                return;
            }
            if (a == null && e.Standard != null) { Setze(e, e.Standard); return; }
            LoescheWert(e.Pfad, e.Name);
            // Nur Schlüssel wegräumen, die wir selbst angelegt haben. Ohne Sicherung höchstens den innersten.
            var bis = a == null ? e.Pfad : a.NeuAb;
            if (bis == null || !(e.Pfad + "\\").StartsWith(bis + "\\", StringComparison.OrdinalIgnoreCase)) return;
            var p = e.Pfad;
            while (p.Length >= bis.Length && LoescheLeeren(p)) p = p.Substring(0, p.LastIndexOf('\\'));
        }

        public static void Setze(RegEintrag e, string wert)
        {
            Schreib(e.Pfad, e.Name, e.AlsWert(wert), e.Text ? RegistryValueKind.String : RegistryValueKind.DWord);
        }
    }

    public static class Dienste
    {
        const string Pfad = @"HKLM\SYSTEM\CurrentControlSet\Services\";
        static readonly Dictionary<string, string> Sc = new Dictionary<string, string> { { "Automatic", "auto" }, { "AutomaticDelayed", "delayed-auto" }, { "Manual", "demand" }, { "Disabled", "disabled" } };
        static readonly Dictionary<string, Func<string>> Namen = new Dictionary<string, Func<string>> { { "Automatic", () => Sprache.T("Automatic", "Automatisch") }, { "AutomaticDelayed", () => Sprache.T("Automatic (Delayed Start)", "Automatisch (verzögert)") }, { "Manual", () => Sprache.T("Manual", "Manuell") }, { "Disabled", () => Sprache.T("Disabled", "Deaktiviert") } };
        public static string Anzeige(string start) { return start != null && Namen.ContainsKey(start) ? Namen[start]() : Sprache.T("unknown", "unbekannt"); }
        public static bool Bekannt(string start) { return Sc.ContainsKey(start); }

        public static string Start(string name)
        {
            var v = Registrierung.Lies(Pfad + name, "Start");
            if (!(v is int)) return null;
            switch ((int)v)
            {
                case 2: var d = Registrierung.Lies(Pfad + name, "DelayedAutostart"); return d is int && (int)d == 1 ? "AutomaticDelayed" : "Automatic";
                case 3: return "Manual";
                case 4: return "Disabled";
                default: return null;
            }
        }

        public static string Argumente(string name, string start) { return "config \"" + name + "\" start= " + Sc[start]; }
        // So steht die Startart in der Registry.
        internal static int Nummer(string start) { return start == "Disabled" ? 4 : start == "Manual" ? 3 : 2; }
        public static void Setze(string name, string start)
        {
            var r = Ausfuehrer.Starte(Ausfuehrer.System32("sc.exe"), Argumente(name, start), null);
            if (r.Code != 0) throw new Meldung("The " + name + " service could not be changed (code " + r.Code + ").", "Dienst " + name + " ließ sich nicht umstellen (Code " + r.Code + ").");
            try
            {
                using (var d = new ServiceController(name))
                {
                    if (start == "Disabled" && d.Status == ServiceControllerStatus.Running && d.CanStop)
                    {
                        d.Stop(); d.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                    }
                    else if (start.StartsWith("Automatic") && d.Status == ServiceControllerStatus.Stopped) d.Start();
                }
            }
            // Startart ist gesetzt; anhalten oder starten klappt spätestens beim nächsten Neustart.
            catch (InvalidOperationException x) { Protokoll.Schreib(Sprache.T("Service ", "Dienst ") + name + ": " + x.Message); }
            catch (System.ServiceProcess.TimeoutException x) { Protokoll.Schreib(Sprache.T("Service ", "Dienst ") + name + ": " + x.Message); }
        }
    }

    // Sicherungen und Verlauf liegen unter HKLM. Dort können nur Administratoren schreiben. Bei der portablen Art liegen sie in einer Datei je PC, siehe Lage.
    public static class Speicher
    {
        public static string Basis = @"HKLM\SOFTWARE\" + Projekt.Name;
        static string Sid { get { return System.Security.Principal.WindowsIdentity.GetCurrent().User.Value; } }
        static string SicherungPfad { get { return Merker.InDatei(Basis) ? Basis : Basis + @"\Sicherung\" + Sid; } }

        public static Sicherung Hole(string id) { return Hole<Sicherung>(id); }
        public static T Hole<T>(string id) where T : class
        {
            var s = Merker.Lies(SicherungPfad, id);
            return s == null ? null : Json.Lies<T>(s);
        }
        public static void Lege(string id, object s) { Merker.Schreib(SicherungPfad, id, Json.Schreib(s)); }
        public static void Loesche(string id) { Merker.Loesche(SicherungPfad, id); }

        public static List<VerlaufEintrag> Verlauf()
        {
            var s = Merker.Lies(SicherungPfad, "Verlauf");
            return s == null ? new List<VerlaufEintrag>() : Json.Lies<List<VerlaufEintrag>>(s);
        }
        public static void Vermerke(string name, string art, string schluessel)
        {
            var l = Verlauf();
            l.Insert(0, new VerlaufEintrag { Zeit = Zeit.Jetzt(), Name = name, Art = art, Schluessel = schluessel });
            // Was aus dem Verlauf fällt, braucht auch keine Sicherung mehr.
            foreach (var x in l.Skip(200).Where(x => x.Schluessel != null && x.Schluessel.StartsWith("l:"))) Autostart.Vergiss(x.Schluessel.Substring(2));
            foreach (var x in l.Skip(200).Where(x => x.Schluessel != null && x.Schluessel.StartsWith(Reste.Kenn))) Loesche(x.Schluessel.Substring(2));
            Merker.Schreib(SicherungPfad, "Verlauf", Json.Schreib(l.Take(200).ToList()));
        }
    }

    public static class TweakKern
    {
        static IEnumerable<RegEintrag> Eintraege(Tweak t) { return (t.reg ?? new string[0]).Select(RegEintrag.Lies); }
        static IEnumerable<string[]> DienstListe(Tweak t) { return (t.dienste ?? new string[0]).Select(s => s.Split('|')).Where(d => Dienste.Start(d[0]) != null); }
        static bool Stimmt(RegEintrag e) { return Registrierung.AlsText(Registrierung.Lies(e.Pfad, e.Name)) == e.Wert; }

        public static bool Aktiv(Tweak t)
        {
            var r = Eintraege(t).ToList();
            if (t.pruefen != null) r.Add(RegEintrag.Lies(t.pruefen));
            var d = DienstListe(t).ToList();
            return r.Count + d.Count > 0 && r.All(Stimmt) && d.All(x => Dienste.Start(x[0]) == x[1]);
        }

        // Zeigt für die Vorschau alten und neuen Wert.
        public static string Vorschau(Tweak t, bool einschalten)
        {
            var z = new List<string>();
            var s = einschalten ? null : Speicher.Hole(t.id);
            foreach (var e in Eintraege(t))
            {
                var alt = s == null ? null : s.Registry.FirstOrDefault(a => a.Pfad == e.Pfad && a.Name == e.Name);
                var neu = einschalten ? e.Wert : alt != null ? (alt.Da ? alt.Wert : null) : e.Standard;
                z.Add(e.Pfad + "\n    " + e.Anzeige + ": " + Wert(Registrierung.AlsText(Registrierung.Lies(e.Pfad, e.Name))) + " → " + Wert(neu));
            }
            foreach (var d in DienstListe(t))
            {
                var alt = s == null ? null : s.Dienste.FirstOrDefault(a => a.Name == d[0]);
                z.Add(Sprache.T("Service ", "Dienst ") + d[0] + ": " + Dienste.Anzeige(Dienste.Start(d[0])) + " → " + Dienste.Anzeige(einschalten ? d[1] : alt != null ? alt.Start : d[2]));
            }
            var b = Sprache.Setze(einschalten ? t.befehl : t.rueck);
            if (b != null) z.Add(Sprache.T("Command: ", "Befehl: ") + b);
            if (!einschalten && s == null && t.befehl == null) z.Add(Sprache.T("No backup available, the Windows defaults apply.", "Keine Sicherung vorhanden, es gelten die Standardwerte von Windows."));
            return string.Join("\n", z);
        }
        static string Wert(string s) { return s == null ? Sprache.T("not set", "nicht gesetzt") : s.Length == 0 ? Sprache.T("(empty)", "(leer)") : s; }

        public static void Einschalten(Tweak t)
        {
            var e = Eintraege(t).ToList();
            var d = DienstListe(t).ToList();
            var alt = Speicher.Hole(t.id);
            var s = alt ?? new Sicherung { Zeit = Zeit.Jetzt(), Registry = e.Select(Registrierung.Merke).ToList(), Dienste = d.Select(x => new DienstAlt { Name = x[0], Start = Dienste.Start(x[0]) }).ToList() };
            if (alt == null) Speicher.Lege(t.id, s);
            try
            {
                foreach (var x in e) Registrierung.Setze(x, x.Wert);
                foreach (var x in d) Dienste.Setze(x[0], x[1]);
                if (t.befehl != null) Ausfuehrer.PowerShell(Sprache.Setze(t.befehl), null);
            }
            catch (Exception fehler)
            {
                Protokoll.Schreib(t.Name + ": " + fehler);
                if (alt == null)
                {
                    try { Ausschalten(t); }
                    catch (Exception x) { throw new InvalidOperationException(fehler.Message + Sprache.T(" Undoing it failed too: ", " Auch das Zurücksetzen ging schief: ") + x.Message); }
                }
                throw;
            }
        }

        public static void Ausschalten(Tweak t)
        {
            var s = Speicher.Hole(t.id);
            foreach (var e in Eintraege(t).Reverse())
                Registrierung.Stelle(e, s == null ? null : s.Registry.FirstOrDefault(a => a.Pfad == e.Pfad && a.Name == e.Name));
            foreach (var d in DienstListe(t))
            {
                var a = s == null ? null : s.Dienste.FirstOrDefault(x => x.Name == d[0]);
                var ziel = a != null && a.Start != null && Dienste.Bekannt(a.Start) ? a.Start : d[2];
                if (Dienste.Start(d[0]) != ziel) Dienste.Setze(d[0], ziel);
            }
            if (t.rueck != null) Ausfuehrer.PowerShell(Sprache.Setze(t.rueck), null);
            Speicher.Loesche(t.id);
        }
    }

    public class Lauf { public int Code; public string Text; }

    // Eine Datei im Temp-Ordner, die ein anderes Programm füllt. Endet WUT vorher, wird dieses Programm beendet,
    // sonst schriebe es die Datei erst danach und niemand räumte sie weg.
    public sealed class Zwischendatei : IDisposable
    {
        public readonly string Pfad;
        readonly string eigener; // Ordner nur für diese Datei, wenn Lage.Temp nicht taugt
        readonly object schloss = new object(); Process laeuft; bool zu;
        public Zwischendatei(string endung)
        {
            var name = "wut-" + Guid.NewGuid().ToString("N"); if (!Lage.TempTaugt(name.Length + endung.Length)) eigener = Lage.Ersatz(name);
            Pfad = Path.Combine(eigener ?? Lage.Temp, name + endung);
            AppDomain.CurrentDomain.ProcessExit += Ende;
        }
        public void Gestartet(Process p) { lock (schloss) { laeuft = p; if (zu) Halte(); } }
        void Ende(object o, EventArgs e)
        {
            lock (schloss) { zu = true; Halte(); }
            // Windows gibt die Datei manchmal erst einen Moment später frei. Für alles zusammen bleiben beim Beenden zwei Sekunden.
            for (int i = 0; i < 10; i++) try { Loesche(); return; } catch (IOException) { System.Threading.Thread.Sleep(50); } catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(50); }
        }
        void Halte()
        {
            try { if (laeuft != null && !laeuft.HasExited) { laeuft.Kill(); laeuft.WaitForExit(1000); } }
            catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        }
        public void Dispose() { AppDomain.CurrentDomain.ProcessExit -= Ende; Loesche(); }
        // Ist der Ordner selbst schon weg, gibt es nichts mehr zu tun.
        void Loesche() { try { File.Delete(Pfad); if (eigener != null) Directory.Delete(eigener, true); } catch (DirectoryNotFoundException) { } }
    }

    public static class Ausfuehrer
    {
        public static string System32(string datei) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), datei); }

        public static Lauf Starte(string exe, string argumente, Action<string> zeile, Func<bool> halt = null, Action<Process> gestartet = null)
        {
            Protokoll.Schreib("Start: " + Path.GetFileName(exe) + " " + (argumente.Contains("-EncodedCommand") ? Sprache.T("(script)", "(Skript)") : argumente));
            var alles = new StringBuilder();
            var i = new ProcessStartInfo(exe, argumente) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            using (var p = new Process { StartInfo = i })
            {
                DataReceivedEventHandler h = (o, e) =>
                {
                    if (e.Data == null) return;
                    var z = e.Data.Replace("\0", "").TrimEnd();
                    if (!z.Any(char.IsLetter)) { if (z.Length > 0) lock (alles) alles.AppendLine(z); return; }
                    lock (alles) alles.AppendLine(z);
                    if (zeile != null) zeile(z.Trim());
                };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Start(); if (gestartet != null) gestartet(p); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                while (halt != null && !p.WaitForExit(200)) if (halt()) { try { p.Kill(); } catch (InvalidOperationException) { } break; }
                p.WaitForExit();
                Protokoll.Schreib(Sprache.T("End: code ", "Ende: Code ") + p.ExitCode);
                return new Lauf { Code = p.ExitCode, Text = alles.ToString() };
            }
        }

        // Führt ein Skript aus. Ein Fehler darin wird zur Ausnahme mit der Meldung aus dem Skript.
        public static string PowerShell(string skript, Action<string> zeile)
        {
            const string marke = "##FEHLER##";
            var s = "[Console]::OutputEncoding=[Text.Encoding]::UTF8;$ProgressPreference='SilentlyContinue';$ErrorActionPreference='Stop';try{\n" + skript + "\n}catch{Write-Output ('" + marke + "'+$_.Exception.Message);exit 1};exit 0";
            var r = Starte(System32(@"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(s)), z => { if (zeile != null && !z.StartsWith(marke)) zeile(z); });
            if (r.Code != 0)
            {
                Protokoll.Schreib(r.Text);
                int i = r.Text.IndexOf(marke);
                if (i < 0) throw new Meldung("The command failed (code " + r.Code + ").", "Der Befehl ist fehlgeschlagen (Code " + r.Code + ").");
                throw new InvalidOperationException(r.Text.Substring(i + marke.Length).Trim());
            }
            return r.Text;
        }

        // Über den Explorer geöffnet, damit Browser und Ordner nicht mit Administratorrechten laufen.
        public static void Oeffne(string ziel)
        {
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + ziel + "\"") { UseShellExecute = false });
        }

        public static void ExplorerNeu()
        {
            foreach (var p in Process.GetProcessesByName("explorer")) using (p)
                if (p.SessionId == Process.GetCurrentProcess().SessionId) try { p.Kill(); p.WaitForExit(5000); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            // Windows startet die Oberfläche selbst neu. Nur falls nicht, helfen wir nach.
            for (int i = 0; i < 20; i++) { System.Threading.Thread.Sleep(250); if (Process.GetProcessesByName("explorer").Length > 0) return; }
            Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
        }
    }
}
