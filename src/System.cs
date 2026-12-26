// Zugriff auf Programme, Apps, Speicherplatz und Hardware dieses PCs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public class ProgrammUpdate { public string Id, Name, Alt, Neu; }

    public static class Winget
    {
        internal static string Exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
        const string Still = " --accept-source-agreements --disable-interactivity";
        // Kennungen wie 9MV0B5HZVK9Z und XPDCJ80KGNRVSS stehen im Microsoft Store.
        internal static string Quelle(string id) { return Regex.IsMatch(id, "^(9[A-Z0-9]{11}|XP[A-Z0-9]{12})$") ? "msstore" : "winget"; }
        public static bool Da { get { return File.Exists(Exe); } }
        static readonly Regex IdMuster = new Regex(@"^[A-Za-z0-9][A-Za-z0-9.+_-]*\z");
        public static bool Gueltig(string id) { return IdMuster.IsMatch(id); }

        // Schon aktuell und schon installiert sind kein Fehler.
        internal static readonly int[] Fertig = { 0, unchecked((int)0x8A15002B), unchecked((int)0x8A150061) };
        internal const int NeustartFehlt = unchecked((int)0x8A150109); // installiert, ein Neustart schließt es ab

        internal const int NurOhneRechte = unchecked((int)0x8A150056); // der Installer verweigert Administratorrechte, zum Beispiel Spotify

        // Diese Befehle ruft WUT auf, und dieselben stehen im Installationspaket.
        static string Argumente(string a, string quelle) { return a + Still + (quelle == null ? "" : " --source " + quelle); }
        static string Befehl(string a, string id) { if (!Gueltig(id)) throw new ArgumentException(Sprache.T("Invalid ID: ", "Ungültige Kennung: ") + id); return a + " --id " + id + " --exact"; }
        const string Neu = "install --accept-package-agreements";
        internal static string Installation(string id) { return Argumente(Befehl(Neu, id) + " --silent", Quelle(id)); }
        internal static string Suche(string id) { return Argumente(Befehl("list", id), Quelle(id)); }

        static Lauf Rufe(string a, string quelle, Action<string> zeile, Action<System.Diagnostics.Process> gestartet = null)
        {
            if (!Da) throw new Meldung("WinGet is missing. You can repair it under “Tools”.", "WinGet fehlt. Unter „Werkzeuge“ kannst du es reparieren.");
            var r = Ausfuehrer.Starte(Exe, Argumente(a, quelle), zeile, null, gestartet);
            return r.Code == NurOhneRechte ? OhneAdmin(Argumente(a, quelle), r, zeile) : r;
        }

        // WUT läuft immer mit Administratorrechten, und WinGet gibt sie nicht selbst ab. Deshalb derselbe Befehl noch genau einmal ohne sie. Es zählt dann dieses Ergebnis.
        internal static Func<string, string, Action<string>, int, OhneRechte.Ergebnis> ohneRechte = OhneRechte.Starte; // Tests setzen hier etwas anderes ein.
        internal static Func<bool> anderesKonto = () => Konto.Abweichend;
        static Lauf OhneAdmin(string argumente, Lauf erster, Action<string> zeile)
        {
            Protokoll.Schreib(erster.Text); var text = Sprache.T("This program doesn't allow administrator rights. WinGet starts again without them …", "Dieses Programm erlaubt keine Administratorrechte. WinGet startet noch einmal ohne …");
            Protokoll.Schreib(text); if (zeile != null) zeile(text);
            OhneRechte.Ergebnis e;
            try { e = anderesKonto() ? new OhneRechte.Ergebnis { Grund = "account" } : ohneRechte(Exe, argumente, zeile, 10); }
            catch (System.ComponentModel.Win32Exception x) { throw new Meldung("This program doesn't allow administrator rights, and WinGet could not be started without them: " + x.Message, "Dieses Programm erlaubt keine Administratorrechte, und ohne sie ließ sich WinGet nicht starten: " + x.Message); }
            if (e.Grund == "account") throw new Meldung("This program doesn't allow administrator rights and would end up in the wrong account, because WUT is running under a different one than you signed in with. Nothing was installed. Sign in with an administrator account and start WUT there.", "Dieses Programm erlaubt keine Administratorrechte und würde im falschen Konto landen, denn WUT läuft unter einem anderen als dem angemeldeten. Es wurde nichts installiert. Melde dich mit einem Administratorkonto an und starte WUT dort.");
            if (e.Grund == "elevated") throw new Meldung("This program doesn't allow administrator rights, but Windows gives them to every program here. Either User Account Control (UAC) is turned off, or this is the built-in Administrator account. Turn UAC on and restart the PC, or use a different account.", "Dieses Programm erlaubt keine Administratorrechte, aber Windows gibt sie hier jedem Programm. Entweder ist die Benutzerkontensteuerung (UAC) ausgeschaltet, oder das ist das eingebaute Administratorkonto. Schalte UAC ein und starte den PC neu, oder nimm ein anderes Konto.");
            if (e.Grund != null) throw new Meldung("This program doesn't allow administrator rights. To start it without them, WUT needs the Windows desktop, and that isn't running. Sign in to Windows normally and try again.", "Dieses Programm erlaubt keine Administratorrechte. Um es ohne sie zu starten, braucht WUT den Windows-Desktop, und der läuft nicht. Melde dich normal bei Windows an und versuch es noch einmal.");
            Protokoll.Schreib(Sprache.T("End: code ", "Ende: Code ") + e.Code);
            return new Lauf { Code = e.Code, Text = e.Text };
        }

        public static HashSet<string> Installiert()
        {
            HashSet<string> l = null;
            // Jeder Versuch bekommt eine neue Datei: Verschwindet der Ordner zwischendurch, legt ihn der nächste wieder an.
            Geduldig(() =>
            {
                using (var datei = new Zwischendatei(".json"))
                {
                    var r = Rufe("export -o \"" + datei.Pfad + "\"", "winget", null, datei.Gestartet);
                    if (File.Exists(datei.Pfad)) l = LiesExport(File.ReadAllText(datei.Pfad));
                    return r;
                }
            }, r => l != null || r.Code == NichtGefunden, QuelleErneuern, System.Threading.Thread.Sleep);
            return l ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        // Auf einem frischen Windows ist WinGet in den ersten Minuten oft noch nicht bereit. Dann wird seine Paketliste neu geholt und noch dreimal gefragt.
        static void QuelleErneuern() { Ausfuehrer.Starte(Exe, "source update --name winget --disable-interactivity", null); }
        internal static Lauf Geduldig(Func<Lauf> rufe, Func<Lauf, bool> gut, Action erneuern, Action<int> pause)
        {
            for (int i = 0; ; i++)
            {
                var r = rufe(); if (gut(r)) return r;
                if (i == 3) throw Fehler(r);
                Protokoll.Schreib(r.Text); if (i == 0) erneuern();
                pause(new[] { 2000, 5000, 10000 }[i]);
            }
        }

        public static HashSet<string> LiesExport(string json)
        {
            return new HashSet<string>(Regex.Matches(json, "\"PackageIdentifier\"\\s*:\\s*\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value), StringComparer.OrdinalIgnoreCase);
        }

        public static List<ProgrammUpdate> Updates() { return LiesTabelle(Geduldig(() => Rufe("upgrade", "winget", null), r => Fertig.Contains(r.Code) || r.Code == NichtGefunden || LiesTabelle(r.Text).Count > 0, QuelleErneuern, System.Threading.Thread.Sleep).Text).OrderBy(u => u.Name, AbisZ.Regel).ToList(); }

        // Chinesische, japanische und koreanische Zeichen sind in der Tabelle zwei Spalten breit. Ein Füllzeichen dahinter bringt alles wieder untereinander.
        static string Spalten(string s) { return Regex.Replace(s, @"[\u1100-\u115F\u2E80-\uA4CF\uAC00-\uD7A3\uF900-\uFAFF\uFE30-\uFE6F\uFF00-\uFF60\uFFE0-\uFFE6]", "$0\0"); }

        // WinGet gibt nur eine Texttabelle aus. Die Spalten stehen unter den Wörtern der Kopfzeile.
        public static List<ProgrammUpdate> LiesTabelle(string text)
        {
            var l = new List<ProgrammUpdate>();
            var z = text.Replace("\r", "").Split('\n').Where(s => s.Trim().Length > 0).Select(Spalten).ToArray();
            int[] sp = null;
            for (int i = 0; i < z.Length; i++)
            {
                if (i + 1 < z.Length && Regex.IsMatch(z[i + 1], "^-{20,}$"))
                {
                    sp = Regex.Matches(z[i], @"\S+").Cast<Match>().Select(m => m.Index).ToArray();
                    i++; continue;
                }
                if (sp == null || sp.Length < 4 || z[i].Length <= sp[3] || Enumerable.Range(1, 3).Any(n => z[i][sp[n] - 1] != ' ')) continue;
                Func<int, string> t = n => (n + 1 < sp.Length && z[i].Length > sp[n + 1] ? z[i].Substring(sp[n], sp[n + 1] - sp[n]) : z[i].Substring(sp[n])).Replace("\0", "").Trim();
                if (Gueltig(t(1)) && t(3).Length > 0) l.Add(new ProgrammUpdate { Name = t(0), Id = t(1), Alt = t(2), Neu = t(3) });
            }
            return l;
        }

        static void Fuehre(string a, string id, Action<string> zeile)
        {
            var r = Rufe(Befehl(a, id) + " --silent", Quelle(id), zeile);
            if (!Fertig.Contains(r.Code)) throw Fehler(r);
        }
        static Exception Fehler(Lauf r)
        {
            Protokoll.Schreib(r.Text);
            var letzte = r.Text.Split('\n').Select(s => s.Trim()).LastOrDefault(s => s.Any(char.IsLetter));
            return new InvalidOperationException((letzte ?? Sprache.T("WinGet reported an error.", "WinGet meldet einen Fehler.")) + Sprache.T(" (code 0x", " (Code 0x") + r.Code.ToString("X8") + ")");
        }
        public static void Installiere(string id, Action<string> z) { Fuehre(Neu, id, z); }
        // Manche Programme, zum Beispiel Opera GX, bietet WinGet zum Aktualisieren an, findet sie unter der Paket-Kennung aber nicht wieder.
        // Dann zählt ihr eigener Uninstall-Eintrag, aber nur, wenn er eindeutig ist und WinGet ihn demselben Paket zuordnet.
        const string Erneuern = "upgrade --accept-package-agreements"; internal const int NichtGefunden = unchecked((int)0x8A150014);
        public static void Aktualisiere(ProgrammUpdate u, Action<string> z) { Aktualisiere(u, z, (a, q, l) => Rufe(a, q, l), Installierte.Alle); }
        internal static void Aktualisiere(ProgrammUpdate u, Action<string> z, Func<string, string, Action<string>, Lauf> rufe, Func<List<ArpEintrag>> alle)
        {
            var quelle = Quelle(u.Id); var r = rufe(Befehl(Erneuern, u.Id) + " --silent", quelle, z);
            if (r.Code == NichtGefunden)
            {
                var e = alle().Where(x => x.Name == u.Name).ToArray();
                if (e.Length == 1 && ArpGueltig(e[0].Arp))
                {
                    var wahl = " --id \"" + e[0].Arp + "\" --exact"; var da = LiesTabelle(rufe("list" + wahl, quelle, null).Text);
                    if (da.Count == 1 && da[0].Id == u.Id) r = rufe(Erneuern + wahl + " --silent", quelle, z);
                }
            }
            if (!Fertig.Contains(r.Code)) throw Fehler(r);
        }

        // Die ARP-Kennung meint genau einen Uninstall-Schlüssel, und WinGet ruft dessen Befehl auf. Die Paket-Kennung taugt dafür nicht:
        // WinGet rät sie teils nur nach dem Namen und kann ein fremdes Programm meinen. Eine Quelle darf hier nicht stehen.
        // Der Name des Schlüssels kommt aus der Registry. Anführungszeichen, Schrägstriche und Steuerzeichen sind deshalb verboten.
        static readonly Regex ArpMuster = new Regex(@"^ARP\\(Machine\\X64|Machine\\X86|User\\X64)\\[\p{L}\p{N}{(][\p{L}\p{N} ._+(){}\[\],:;&'!@#~=-]{0,254}\z");
        public static bool ArpGueltig(string arp) { return ArpMuster.IsMatch(arp); }
        public static string EntferneBefehl(string arp)
        {
            if (!ArpGueltig(arp)) throw new ArgumentException(Sprache.T("Invalid ID: ", "Ungültige Kennung: ") + arp);
            return "uninstall --id \"" + arp + "\" --exact --silent";
        }
        public static void Entferne(string arp, Action<string> z)
        {
            var r = Rufe(EntferneBefehl(arp), null, z);
            // Manche Programme melden sich zurück, bevor sie weg sind. Es zählt, ob der Eintrag verschwindet.
            for (int i = 0; r.Code == 0 && i < 60 && Installierte.Gibt(arp); i++)
            {
                if (i == 3) z(Sprache.T("Is a window of the program open? Then finish removing it there.", "Ist ein Fenster des Programms offen? Dann schließe das Entfernen dort ab."));
                System.Threading.Thread.Sleep(1000);
            }
            if (!Installierte.Gibt(arp)) return;
            if (r.Code != 0) throw Fehler(r);
            throw new Meldung("The program is still there. A window may be waiting for you, or the removal was canceled.", "Das Programm ist noch da. Vielleicht wartet ein Fenster auf dich, oder das Entfernen wurde abgebrochen.");
        }
    }

    // Wann ein Programm installiert wurde. Ersatz: Das ist nicht bekannt, der Tag ist die letzte Änderung des Eintrags oder des Ordners.
    public class Datum
    {
        public readonly DateTime Tag; public readonly bool Ersatz;
        Datum(DateTime tag, bool ersatz) { Tag = tag; Ersatz = ersatz; }
        public string Text { get { return (Ersatz ? Sprache.T("Last changed on ", "Zuletzt geändert am ") : Sprache.T("Installed on ", "Installiert am ")) + Zeit.Datum(Tag); } }

        // Vor 1995 gab es kein Windows mit dieser Liste, und in der Zukunft hat niemand etwas installiert. Beides ist ein Fehler des Installers.
        public static Datum Aus(DateTime d, bool ersatz) { return d.Year >= 1995 && d <= DateTime.Now ? new Datum(d.Date, ersatz) : null; }
        // „InstallDate“ schreibt jeder Installer selbst: JJJJMMTT, manche als Sekunden seit 1970 oder als M/TT/JJJJ.
        public static Datum Lies(string wert)
        {
            DateTime d;
            if (Regex.IsMatch(wert, @"^[0-9]{10}\z")) return Aus(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(long.Parse(wert)).ToLocalTime(), false);
            return DateTime.TryParseExact(wert, new[] { "yyyyMMdd", "M/d/yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) ? Aus(d, false) : null;
        }
        // Aus mehreren Einträgen eines Programms: die älteste Installation, sonst die neueste Änderung.
        public static Datum Aus(IEnumerable<Datum> alle)
        {
            var l = alle.Where(d => d != null).OrderBy(d => d.Tag).ToList();
            return l.FirstOrDefault(d => !d.Ersatz) ?? l.LastOrDefault();
        }
    }

    // Ein Eintrag aus den Uninstall-Schlüsseln, so wie er in der Registry steht. Ort: Installationsordner, Weg: Befehl zum Deinstallieren.
    public class ArpEintrag { public Datum Datum; public string Arp, Name, Version, Hersteller, Icon, Ort, Weg; public bool Versteckt, Fest, Msi; }
    // Ein Programm auf der Seite „Deinstallieren“. App ist gesetzt, wenn es ein Appx-Paket ist.
    public class Installiertes { public Datum Datum; public string Name, Version, Hersteller, Icon, App, Symbol; public string[] Arp = new string[0]; public bool Fest; public string K { get { return "d:" + (App ?? Arp[0]); } } }

    public static class Installierte
    {
        static readonly Dictionary<string, string> Zweige = new Dictionary<string, string>
        {
            { @"ARP\Machine\X64\", @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" },
            { @"ARP\Machine\X86\", @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" },
            { @"ARP\User\X64\", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall" }
        };
        public static bool Gibt(string arp) { var z = Zweige.First(x => arp.StartsWith(x.Key)); return Registrierung.Gibt(z.Value + "\\" + arp.Substring(z.Key.Length)); }

        public static List<ArpEintrag> Alle()
        {
            var l = new List<ArpEintrag>();
            foreach (var z in Zweige)
            {
                string rest;
                using (var w = Registrierung.Wurzel(z.Value, out rest))
                using (var k = w.OpenSubKey(rest))
                    if (k != null) foreach (var n in k.GetSubKeyNames()) using (var u = k.OpenSubKey(n)) if (u != null) l.Add(Lies(u, z.Key + n));
            }
            return l;
        }
        public static ArpEintrag Lies(RegistryKey u, string arp)
        {
            Func<string, string> t = n => Convert.ToString(u.GetValue(n)).Trim();
            var msi = t("WindowsInstaller") == "1"; var i = Regex.Replace(t("DisplayIcon"), @",\s*-?\d+\s*$", "").Trim('"', ' ');
            if (i.Length == 0) i = AusOrdner(t("InstallLocation").Trim('"', ' '));
            if (i.Length == 0 && msi) i = MsiIcon(arp.Substring(arp.LastIndexOf('\\') + 1));
            return new ArpEintrag { Datum = Datum.Lies(t("InstallDate")) ?? Datum.Aus(Registrierung.Geaendert(u), true), Arp = arp, Name = t("DisplayName"), Version = t("DisplayVersion"), Hersteller = t("Publisher"), Icon = Regex.IsMatch(i, @"\.(exe|ico)$", RegexOptions.IgnoreCase) ? i : null, Msi = msi, Ort = t("InstallLocation"), Weg = t("UninstallString"),
                Versteckt = t("SystemComponent") == "1" || t("ParentKeyName") != "", Fest = t("NoRemove") == "1" || (!msi && t("UninstallString") == "" && t("QuietUninstallString") == "") };
        }
        static string AusOrdner(string o) { try { var p = o.Length == 0 ? "" : Path.Combine(o, "app.ico"); return p.Length > 0 && File.Exists(p) ? p : ""; } catch (ArgumentException) { return ""; } }

        // Der Windows Installer merkt sich Icons unter der Produktnummer mit vertauschten Ziffern.
        public static string Gepackt(string guid)
        {
            Guid g; if (!Guid.TryParseExact(guid, "B", out g)) return null;
            var s = g.ToString("N").ToUpperInvariant(); int i = 0;
            return string.Concat(new[] { 8, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2 }.Select(n => { var x = new string(s.Substring(i, n).Reverse().ToArray()); i += n; return x; }));
        }
        static string MsiIcon(string guid) { var p = Gepackt(guid); return p == null ? "" : Registrierung.Lies(@"HKLM\SOFTWARE\Classes\Installer\Products\" + p, "ProductIcon") as string ?? ""; }

        // Was sich entfernen lässt. Nur gleicher Name, gleiche Version und gleicher Hersteller gelten als ein Programm, das Paket vor seinen MSI-Teilen.
        public static List<Installiertes> Liste(IEnumerable<ArpEintrag> alle)
        {
            return alle.Where(e => e.Name != "" && !e.Versteckt && !Projekt.Eigenes(e.Name))
                .GroupBy(e => e.Name.ToUpperInvariant() + "\n" + e.Version + "\n" + e.Hersteller)
                .Select(g => { var t = g.OrderBy(e => e.Msi).ToList(); return new Installiertes { Datum = Datum.Aus(t.Select(e => e.Datum)), Name = t[0].Name, Version = t[0].Version, Hersteller = t[0].Hersteller, Icon = t.Select(e => e.Icon).FirstOrDefault(x => x != null), Arp = t.Select(e => e.Arp).ToArray(), Fest = t.Any(e => e.Fest || !Winget.ArpGueltig(e.Arp)) }; })
                .OrderBy(p => p.Name, AbisZ.Regel).ThenBy(p => p.Version, AbisZ.Regel).ToList();
        }

        // Bei gleichem Tag und ohne Datum gilt der Name.
        public static List<Installiertes> Sortiert(IEnumerable<Installiertes> l, bool neueste)
        {
            return l.OrderByDescending(p => neueste && p.Datum != null ? p.Datum.Tag : DateTime.MinValue).ThenBy(p => p.Name, AbisZ.Regel).ThenBy(p => p.Version, AbisZ.Regel).ToList();
        }

        public static void Entferne(Installiertes p, Action<string> z)
        {
            if (p.App != null) { WindowsApps.Entferne(p.App); return; }
            foreach (var a in p.Arp) if (Gibt(a)) Winget.Entferne(a, z);
        }
    }

    // Programme, die es nur als Installer in einem GitHub-Release gibt: "github:Besitzer/Projekt#Muster der Datei".
    public static class GitHub
    {
        public class Datei { public string name, browser_download_url, digest; }
        public class Release { public string tag_name, body, published_at; public bool draft, prerelease; public Datei[] assets; }
        static readonly Regex Form = new Regex(@"^github:([\w.-]+/[\w.-]+)#(.+)$");
        public static bool Ist(string id) { return Form.IsMatch(id); }
        public static string Projekt(string id) { return Form.Match(id).Groups[1].Value; }

        internal static Func<string, string> Umleitung = u => u; // Tests laden von einem Ersatz auf diesem PC.
        internal static Stream Hole(string url, int warten = 30000) { return Anfrage(Umleitung(url), warten).GetResponse().GetResponseStream(); }
        internal static System.Net.HttpWebRequest Anfrage(string url, int warten = 30000)
        {
            var a = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
            a.UserAgent = "WinUtilityTools"; a.Timeout = warten; a.ReadWriteTimeout = warten * 2; a.ServicePoint.ConnectionLimit = 8;
            return a;
        }

        public static Datei Waehle(Release r, string id)
        {
            var m = new Regex(Form.Match(id).Groups[2].Value, RegexOptions.IgnoreCase);
            var d = (r.assets ?? new Datei[0]).FirstOrDefault(x => m.IsMatch(x.name));
            if (d == null) throw new Meldung("The latest version has no matching installer.", "Die neueste Version enthält keinen passenden Installer.");
            if (!d.browser_download_url.StartsWith("https://github.com/" + Projekt(id) + "/", StringComparison.OrdinalIgnoreCase)) throw new Meldung("The download is not in the expected GitHub project.", "Der Download liegt nicht im erwarteten GitHub-Projekt.");
            if (d.digest == null || !Regex.IsMatch(d.digest, "^sha256:[0-9a-f]{64}$")) throw new Meldung("GitHub gives no checksum for the installer.", "GitHub nennt keine Prüfsumme für den Installer.");
            return d;
        }

        // Fragt immer frisch und merkt sich die Version für NeuesteOderGemerkt.
        public static Release Neueste(string id, int warten = 30000)
        {
            var r = Frage<Release>("repos/" + Projekt(id) + "/releases/latest", warten);
            // Ohne passenden Installer nicht merken: Vielleicht wird er gerade erst hochgeladen.
            try { Waehle(r, id); Merke(Projekt(id), Jetzt + "|" + r.tag_name); } catch (InvalidOperationException) { }
            return r;
        }
        // Für die Suche von selbst. Höchstens eine Abfrage je Projekt und Stunde.
        public static Release NeuesteOderGemerkt(string id, int warten = 30000) { return Gemerkt(id, MerkDauer) ?? Neueste(id, warten); }

        // Die letzten 100 Veröffentlichungen, neueste zuerst.
        public static List<Release> Alle(string id, int warten = 30000) { return Frage<List<Release>>("repos/" + Projekt(id) + "/releases?per_page=100", warten); }
        public static Release Mit(string id, string tag, int warten = 30000) { return Frage<Release>("repos/" + Projekt(id) + "/releases/tags/" + Uri.EscapeDataString(tag), warten); }

        // ---------- Abfragen an die GitHub-API ----------
        // Ohne Anmeldung erlaubt GitHub 60 Abfragen je Stunde und Internetanschluss. Auch eine Antwort „unverändert“ (304) zählt dabei mit.
        internal static string Api = "https://api.github.com/"; // Tests setzen einen lokalen Ersatz ein.
        internal const int MerkDauer = 3600, LaengsteSperre = 86400;
        internal static long Jetzt { get { return DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

        // Gemerkt werden je Projekt nur Zeitpunkt und Version, nie Prüfsumme oder Adresse: Diesen Ort kann jedes Programm ohne Adminrechte ändern.
        internal static string Merkort { get { return Fenster.Einstellungen + @"\GitHub"; } }
        static void Merke(string name, string wert) { try { Merker.Schreib(Merkort, name, wert); } catch (Exception x) { Protokoll.Schreib("GitHub: " + x.Message); } }
        static string LiesGemerkt(string name) { try { return Merker.Lies(Merkort, name) ?? ""; } catch (Exception x) { Protokoll.Schreib("GitHub: " + x.Message); return ""; } }

        // null, wenn nichts Lesbares da ist oder es zu alt ist. Das Ergebnis hat keine Dateien und lässt sich deshalb nicht installieren.
        public static Release Gemerkt(string id, long hoechstens = long.MaxValue)
        {
            var m = Regex.Match(LiesGemerkt(Projekt(id)), @"^([0-9]{1,11})\|(v?[0-9][0-9.]{0,40})\z", RegexOptions.IgnoreCase); if (!m.Success) return null;
            var alter = Jetzt - long.Parse(m.Groups[1].Value);
            return alter >= 0 && alter < hoechstens ? new Release { tag_name = m.Groups[2].Value } : null;
        }

        // Bis wann GitHub nichts mehr annimmt, sonst 0. Ein unsinnig später Zeitpunkt gilt nicht, etwa nach dem Umstellen der Uhr.
        static long GesperrtBis { get { long bis; return long.TryParse(LiesGemerkt("Limit"), out bis) && bis > Jetzt && bis <= Jetzt + LaengsteSperre + 1 ? bis : 0; } }
        static Meldung ZuViele(long bis)
        {
            var z = Zeit.Voll(DateTimeOffset.FromUnixTimeSeconds(bis).LocalDateTime);
            return new Meldung("Too many requests to GitHub came from your internet connection. You can try again from " + z + ".", "Von deinem Internetanschluss kamen zu viele Abfragen an GitHub. Ab " + z + " geht es wieder.");
        }

        static T Frage<T>(string pfad, int warten) where T : class
        {
            var bis = GesperrtBis; if (bis > 0) throw ZuViele(bis);
            string text;
            try { using (var l = new StreamReader(Hole(Api + pfad, warten), Encoding.UTF8)) text = l.ReadToEnd(); }
            catch (System.Net.WebException x) { Protokoll.Schreib("GitHub, " + pfad + ": " + x.Message); using (var a = x.Response as System.Net.HttpWebResponse) throw Deute(x, a); }
            catch (IOException x) { throw NichtErreichbar(x); }
            T r = null; try { r = Json.Lies<T>(text); } catch (ArgumentException) { } catch (InvalidOperationException) { }
            if (r == null) throw new Meldung("GitHub's answer is not readable.", "Die Antwort von GitHub ist nicht lesbar.");
            return r;
        }
        static Meldung NichtErreichbar(Exception x) { return new Meldung("GitHub can't be reached: " + x.Message, "GitHub ist nicht erreichbar: " + x.Message); }
        static Meldung Deute(System.Net.WebException x, System.Net.HttpWebResponse a)
        {
            if (a == null) return x.Status == System.Net.WebExceptionStatus.Timeout ? new Meldung("GitHub did not answer in time.", "GitHub hat nicht rechtzeitig geantwortet.") : NichtErreichbar(x);
            var code = (int)a.StatusCode; var warten = code == 403 || code == 429 ? Wartezeit(a) : 0;
            if (warten > 0) { var bis = Jetzt + warten + 1; Merke("Limit", bis.ToString()); return ZuViele(bis); }
            if (code == 404) return new Meldung("There is no public version on GitHub.", "Auf GitHub gibt es keine öffentliche Version.");
            return new Meldung("GitHub rejected the request (error " + code + ").", "GitHub hat die Abfrage abgelehnt (Fehler " + code + ").");
        }
        // Sekunden bis zur nächsten erlaubten Abfrage, 0 bei einem anderen Fehler. Gerechnet wird mit der Uhr von GitHub, weil die des PCs falsch gehen kann.
        static long Wartezeit(System.Net.HttpWebResponse a)
        {
            var kultur = System.Globalization.CultureInfo.InvariantCulture; DateTimeOffset d; long n, warten = 0;
            var jetzt = DateTimeOffset.TryParse(a.Headers["Date"], kultur, System.Globalization.DateTimeStyles.None, out d) ? d.ToUnixTimeSeconds() : Jetzt;
            var nach = a.Headers["Retry-After"]; var leer = a.Headers["X-RateLimit-Remaining"] == "0";
            if (nach != null) warten = long.TryParse(nach, out n) ? n : DateTimeOffset.TryParse(nach, kultur, System.Globalization.DateTimeStyles.None, out d) ? d.ToUnixTimeSeconds() - jetzt : 0;
            if (leer && long.TryParse(a.Headers["X-RateLimit-Reset"], out n)) warten = Math.Max(warten, n - jetzt);
            if (nach == null && !leer && (int)a.StatusCode != 429)
                try { using (var l = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) if (l.ReadToEnd().IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) < 0) return 0; }
                catch (IOException) { return 0; } catch (System.Net.WebException) { return 0; }
            // Nennt GitHub keine Zeit, verlangt die Doku mindestens eine Minute Pause.
            return warten <= 0 ? 60 : Math.Min(warten, LaengsteSperre);
        }

        // Lädt in eine Datei und prüft sie. Der zurückgegebene Zugriff verhindert, dass sie vor dem Start jemand austauscht.
        public static FileStream LadeGeprueft(Datei d, string ziel, FileShare teilen)
        {
            using (var q = Hole(d.browser_download_url)) using (var z = File.Create(ziel)) q.CopyTo(z);
            return Pruefe(d, ziel, teilen);
        }
        public static FileStream Pruefe(Datei d, string ziel, FileShare teilen)
        {
            var f = new FileStream(ziel, FileMode.Open, FileAccess.Read, teilen);
            string h; using (var s = System.Security.Cryptography.SHA256.Create()) h = "sha256:" + BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
            if (h == d.digest) return f;
            f.Dispose();
            throw new Meldung("The checksum does not match. Nothing was started.", "Die Prüfsumme stimmt nicht. Es wurde nichts gestartet.");
        }

        public static void Installiere(string id, Action<string> zeile)
        {
            var r = Neueste(id); var d = Waehle(r, id);
            ImOrdner(datei =>
            {
                zeile(Sprache.T("Downloading " + d.name + " …", d.name + " wird geladen …"));
                using (LadeGeprueft(d, datei, FileShare.Read))
                {
                    Protokoll.Schreib("GitHub: " + Projekt(id) + " " + r.tag_name + " " + d.digest);
                    Starte(datei, zeile);
                }
            });
        }

        // Ein eigener Ordner für einen Installer. Danach ist er weg, auch nach einem Fehler.
        internal static void ImOrdner(Action<string> tu)
        {
            var ordner = Lage.NeuerOrdner("wut-" + Guid.NewGuid().ToString("N"), 60);
            try { tu(Path.Combine(ordner, "setup.exe")); }
            finally { try { Directory.Delete(ordner, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        internal static Func<string, int> Fuehre = datei => // Tests starten nie einen Installer.
        {
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(datei) { UseShellExecute = false })) { p.WaitForExit(); return p.ExitCode; }
        };
        internal static void Starte(string datei, Action<string> zeile)
        {
            zeile(Sprache.T("The installer is open. Follow the steps there.", "Der Installer ist geöffnet. Folge dort den Schritten."));
            var code = Fuehre(datei);
            // 3010 und 1641 heißen in Windows: fertig, ein Neustart fehlt noch.
            if (code != 0 && code != 3010 && code != 1641) throw new Meldung("The installer was canceled or reported an error (code " + code + ").", "Der Installer wurde abgebrochen oder meldet einen Fehler (Code " + code + ").");
        }
    }

    // Ein Programm, dessen Version sich auf GitHub nicht prüfen ließ, und warum.
    public class Ungeprueft { public string Name; public Exception Grund; }

    // Updates für die Programme mit GitHub-Kennung. WinGet kennt sie nicht und ordnet sie teils nur nach dem Namen einem fremden Paket zu.
    public static class GitHubUpdates
    {
        // Woran der Installer eines Projekts zu erkennen ist: Name des Uninstall-Schlüssels, wenn er eindeutig ist, und Hersteller, wenn er einen einträgt.
        // Der Hersteller muss genau stimmen: "Battery Hub contributors" ist das fremde Battery Hub.
        static readonly Dictionary<string, string[]> Kennzeichen = new Dictionary<string, string[]>
        {
            { "krisgfx9/Wireless-Device-Battery-Monitor", new[] { "{7E0B5C2A-3F4D-4C8E-9B61-2D5A8F1C4E93}_is1", "BatteryHub contributors" } },
            { "LewisOrton/tailremote", new[] { null, "TailRemote" } },
            { "nilszh/AirMirror", new[] { "{31AFA3D8-EA36-40DE-BA17-94CC616BF8D7}_is1", "AirMirror" } },
            { "PilzNagel/Sidekick-Monitor", new[] { "aae8d241-3176-5e88-b5ce-91816d5c40f7", null } }
        };
        public static bool Bekannt(string id) { return Kennzeichen.ContainsKey(GitHub.Projekt(id)); }

        // true: der Eintrag gehört zu diesem Programm, false: er gehört nicht dazu, null: gleicher Name ohne Hersteller, also unklar.
        public static bool? Gehoert(ArpEintrag e, string[] p)
        {
            var k = Kennzeichen[GitHub.Projekt(p[0])];
            if (k[0] != null && e.Arp.EndsWith("\\" + k[0], StringComparison.OrdinalIgnoreCase)) return true;
            if (!e.Name.StartsWith(p[1], StringComparison.OrdinalIgnoreCase)) return false;
            if (string.IsNullOrEmpty(e.Hersteller)) return null;
            return k[1] != null && e.Hersteller.Equals(k[1], StringComparison.OrdinalIgnoreCase);
        }

        // Verwirft WinGet-Zeilen, die eines dieser Programme meinen. WinGet nennt Namen und Version des installierten Eintrags.
        // Heißt ein fremdes Programm genauso, zählt die Version. Ist auch sie gleich oder unbekannt, bleibt die Zeile weg.
        public static List<ProgrammUpdate> Bereinige(IEnumerable<ProgrammUpdate> winget, IEnumerable<ArpEintrag> alle, IEnumerable<string[]> programme)
        {
            var eigene = programme.Where(p => GitHub.Ist(p[0])).ToList(); var da = alle.Where(e => e.Name != "" && !e.Versteckt).ToList();
            return winget.Where(u =>
            {
                var gekuerzt = u.Name.EndsWith("…"); var name = u.Name.TrimEnd('…', ' ');
                var gleich = da.Where(e => gekuerzt ? e.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase) : e.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToLookup(e => eigene.Any(p => Gehoert(e, p) != false));
                return !gleich[true].Any() || (gleich[false].Any(e => Vergleiche(e.Version, u.Alt) == 0) && !gleich[true].Any(e => Vergleiche(e.Version, u.Alt) == 0));
            }).ToList();
        }

        // Vergleicht Zahl für Zahl, fehlende Stellen zählen als 0. null, wenn eine Version nicht lesbar ist.
        public static int? Vergleiche(string a, string b)
        {
            var x = Zahlen(a); var y = Zahlen(b); if (x == null || y == null) return null;
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                var c = (i < x.Length ? x[i] : 0).CompareTo(i < y.Length ? y[i] : 0); if (c != 0) return c;
            }
            return 0;
        }
        static int[] Zahlen(string s)
        {
            var m = Regex.Match((s ?? "").Trim(), @"^v?([0-9]{1,9}(\.[0-9]{1,9})*)\z", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Split('.').Select(int.Parse).ToArray() : null;
        }

        // Fragt nur für installierte Programme nach, alle gleichzeitig. Was nicht klappt oder zu lange dauert, landet in „offen“.
        public static List<ProgrammUpdate> Suche(IEnumerable<ArpEintrag> alle, IEnumerable<string[]> programme, Func<string, GitHub.Release> neueste, int warten, List<Ungeprueft> offen)
        {
            var da = alle.ToList();
            var l = programme.Where(p => GitHub.Ist(p[0])).Select(p => new { P = p, Alt = da.Where(e => Gehoert(e, p) == true).Select(e => e.Version).Aggregate((string)null, (a, b) => a == null || Vergleiche(b, a) > 0 ? b : a) })
                .Where(x => x.Alt != null).Select(x => new { x.P, Frage = System.Threading.Tasks.Task.Run(() => Pruefe(x.P, x.Alt, neueste)) }).ToList();
            System.Threading.Tasks.Task.WaitAll(l.Select(x => (System.Threading.Tasks.Task)x.Frage).ToArray(), warten);
            var gut = new List<ProgrammUpdate>();
            foreach (var x in l)
            {
                var r = x.Frage.IsCompleted ? x.Frage.Result : Tuple.Create((Exception)new Meldung("GitHub did not answer in time.", "GitHub hat nicht rechtzeitig geantwortet."), (ProgrammUpdate)null);
                if (r.Item1 != null) offen.Add(new Ungeprueft { Name = x.P[1], Grund = r.Item1 });
                if (r.Item2 != null) gut.Add(r.Item2);
            }
            return gut;
        }
        // Der Fehler oder null, dazu das Update oder null. Nach einem Fehler gilt ein Update weiter, das schon bekannt war.
        static Tuple<Exception, ProgrammUpdate> Pruefe(string[] p, string alt, Func<string, GitHub.Release> neueste)
        {
            try
            {
                return Tuple.Create((Exception)null, Neuer(p, alt, neueste(p[0])));
            }
            // Ein Fehler hier darf die übrige Liste nie verhindern.
            catch (Exception x)
            {
                Protokoll.Schreib("GitHub-Update " + p[1] + ": " + x.Message); var g = GitHub.Gemerkt(p[0]);
                return Tuple.Create(x, g == null || Vergleiche(g.tag_name, alt) == null ? null : Neuer(p, alt, g));
            }
        }
        static ProgrammUpdate Neuer(string[] p, string alt, GitHub.Release r)
        {
            var c = Vergleiche(r.tag_name, alt);
            if (c == null) throw new Meldung("Version not readable: " + alt + " and " + r.tag_name, "Version nicht lesbar: " + alt + " und " + r.tag_name);
            if (c <= 0) return null;
            // Gemerkt wird nur, was einen passenden Installer hatte. Vor dem Installieren wird ohnehin neu gefragt.
            if (r.assets != null) GitHub.Waehle(r, p[0]);
            return new ProgrammUpdate { Id = p[0], Name = p[1], Alt = alt, Neu = r.tag_name.Trim().TrimStart('v', 'V') };
        }

        // Alles für die Seite „Programm-Updates“. GitHub wird gefragt, während WinGet noch sucht. „frisch“: Der Nutzer hat die Suche selbst gestartet.
        public static List<ProgrammUpdate> Alle(IEnumerable<string[]> programme, List<Ungeprueft> offen, bool frisch)
        {
            var da = Installierte.Alle(); var liste = programme.ToList();
            var g = System.Threading.Tasks.Task.Run(() => Suche(da, liste, id => frisch ? GitHub.Neueste(id, 8000) : GitHub.NeuesteOderGemerkt(id, 8000), 12000, offen));
            var w = Bereinige(Winget.Updates(), da, liste);
            return w.Concat(g.Result).OrderBy(u => u.Name, AbisZ.Regel).ToList();
        }
    }

    // Das .NET SDK bringt die Desktop-Laufzeit mit, trägt sie aber nicht unter den Programmen ein. Dann zählt der Ordner.
    public static class Laufzeit
    {
        const string Kennung = "Microsoft.DotNet.DesktopRuntime.";
        public static readonly string Ordner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"dotnet\shared\Microsoft.WindowsDesktop.App");
        public static bool Da(string id, string ordner = null)
        {
            ordner = ordner ?? Ordner;
            return id.StartsWith(Kennung) && Directory.Exists(ordner) && Directory.GetDirectories(ordner, id.Substring(Kennung.Length) + ".*").Length > 0;
        }
    }

    public static class WindowsApps
    {
        public static HashSet<string> Vorhanden(bool alleNutzer)
        {
            var t = Ausfuehrer.PowerShell("Get-AppxPackage " + (alleNutzer ? "-AllUsers " : "") + "| ForEach-Object Name | Sort-Object -Unique", null);
            return new HashSet<string>(t.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()), StringComparer.OrdinalIgnoreCase);
        }
        // Wann die Pakete installiert wurden. Windows nennt es je Paket, sonst zählt die letzte Änderung des Paketordners.
        public static Dictionary<string, Datum> Daten(IEnumerable<string> namen)
        {
            var l = new HashSet<string>(namen, StringComparer.OrdinalIgnoreCase); var zeiten = Zeiten(l);
            return l.ToDictionary(n => n, n => Datum.Aus(zeiten[n].Select(z => Datum.Aus(z, false)).Concat(Ordner(n).Select(OrdnerDatum))), StringComparer.OrdinalIgnoreCase);
        }
        internal static Datum OrdnerDatum(string ordner)
        {
            // Fehlt der Ordner, nennt Windows das Jahr 1601. Das fällt in Datum.Aus heraus.
            try { return Datum.Aus(Directory.GetLastWriteTime(ordner), true); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } catch (ArgumentException) { return null; } catch (NotSupportedException) { return null; }
        }
        static IEnumerable<string> Ordner(string name)
        {
            var l = new List<string>();
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Symbole.Pakete))
                    if (k != null) foreach (var n in k.GetSubKeyNames().Where(x => x.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase))) using (var u = k.OpenSubKey(n)) { var o = u == null ? null : u.GetValue("PackageRootFolder") as string; if (!string.IsNullOrEmpty(o)) l.Add(o); }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { } catch (System.Security.SecurityException) { }
            return l;
        }
        // Die Paketverwaltung von Windows, ohne Verweis beim Bauen angesprochen. Klappt etwas nicht, fehlt nur das Datum.
        static ILookup<string, DateTime> Zeiten(ICollection<string> namen)
        {
            var l = new List<KeyValuePair<string, DateTime>>();
            try
            {
                Func<string, string, Type> art = (raum, name) => Type.GetType(raum + "." + name + ", " + raum + ", ContentType=WindowsRuntime", true);
                var verwaltung = art("Windows.Management.Deployment", "PackageManager"); var paket = art("Windows.ApplicationModel", "Package"); var kennung = art("Windows.ApplicationModel", "PackageId");
                foreach (var p in (System.Collections.IEnumerable)verwaltung.GetMethod("FindPackagesForUser", new[] { typeof(string) }).Invoke(Activator.CreateInstance(verwaltung), new object[] { "" }))
                {
                    try { var n = (string)kennung.GetProperty("Name").GetValue(paket.GetProperty("Id").GetValue(p, null), null); if (namen.Contains(n)) l.Add(new KeyValuePair<string, DateTime>(n, ((DateTimeOffset)paket.GetProperty("InstalledDate").GetValue(p, null)).LocalDateTime)); }
                    catch (System.Reflection.TargetInvocationException) { } // ein beschädigtes Paket
                }
            }
            catch (Exception x) { Protokoll.Schreib(Sprache.T("Install dates of the apps: ", "Installationsdaten der Apps: ") + x.Message); }
            return l.ToLookup(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
        }
        public static void Entferne(string name) { Ausfuehrer.PowerShell(Skript(name), null); }
        // Steht genauso im Installationspaket. Jede Zeile ist eine ganze Anweisung.
        internal static string Skript(string name)
        {
            if (!Winget.Gueltig(name)) throw new ArgumentException(Sprache.T("Invalid app name: ", "Ungültiger App-Name: ") + name);
            return "Get-AppxPackage -AllUsers -Name '" + name + "' | Remove-AppxPackage -AllUsers\nGet-AppxProvisionedPackage -Online | Where-Object DisplayName -eq '" + name + "' | Remove-AppxProvisionedPackage -Online -AllUsers | Out-Null\nif (Get-AppxPackage -Name '" + name + "') { throw '" + Sprache.T("Windows does not allow removing this app.", "Windows lässt diese App nicht entfernen.") + "' }";
        }
    }

    public class Muell { public string Id; public Func<string> Name, Text, Ort; public int Risiko; public long Groesse; public Func<long> Messe; public Action Loesche; }

    public static class Aufraeumen
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Korb { public int Laenge; public long Groesse; public long Anzahl; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHQueryRecycleBin(string pfad, ref Korb k);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr fenster, string pfad, int flags);

        public static List<Muell> Liste()
        {
            var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var temp = new[] { Path.GetTempPath(), Path.Combine(win, "Temp") };
            var update = Path.Combine(win, @"SoftwareDistribution\Download");
            var bilder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer");
            var alt = Path.Combine(Path.GetPathRoot(win), "Windows.old");
            var gestern = DateTime.Now.AddDays(-1);
            return new List<Muell>
            {
                new Muell { Id = "temp", Name = () => Sprache.T("Temporary files", "Temporäre Dateien"), Text = () => Sprache.T("Program leftovers, older than one day", "Reste von Programmen, älter als ein Tag"), Ort = () => string.Join("\n", temp),
                    Messe = () => temp.Sum(o => Gehe(o, "*", gestern, false)), Loesche = () => { foreach (var o in temp) Gehe(o, "*", gestern, true); } },
                new Muell { Id = "update", Name = () => Sprache.T("Update leftovers", "Update-Reste"), Text = () => Sprache.T("Downloaded installation files from Windows Update", "Heruntergeladene Installationsdateien von Windows Update"), Ort = () => update + Sprache.T("\nStopped for this: ", "\nDafür angehalten: ") + "wuauserv, bits",
                    Messe = () => Gehe(update, "*", DateTime.MaxValue, false),
                    Loesche = () => { Ausfuehrer.PowerShell("Stop-Service wuauserv,bits -Force", null); try { Gehe(update, "*", DateTime.MaxValue, true); } finally { Ausfuehrer.PowerShell("Start-Service bits -ErrorAction SilentlyContinue", null); } } },
                new Muell { Id = "bilder", Name = () => Sprache.T("Thumbnails", "Miniaturansichten"), Text = () => Sprache.T("Windows creates them again when needed", "Windows legt sie bei Bedarf neu an"), Ort = () => Path.Combine(bilder, "thumbcache_*.db"),
                    Messe = () => Gehe(bilder, "thumbcache_*.db", DateTime.MaxValue, false), Loesche = () => Gehe(bilder, "thumbcache_*.db", DateTime.MaxValue, true) },
                new Muell { Id = "korb", Name = () => Sprache.T("Recycle Bin", "Papierkorb"), Text = () => Sprache.T("Its contents can't be recovered afterwards", "Der Inhalt lässt sich danach nicht wiederherstellen"), Ort = () => Sprache.T("Recycle Bin on all drives", "Papierkorb auf allen Laufwerken"), Risiko = 1,
                    Messe = () => { var k = new Korb { Laenge = Marshal.SizeOf(typeof(Korb)) }; return SHQueryRecycleBin(null, ref k) == 0 ? k.Groesse : 0; },
                    Loesche = () => { var r = SHEmptyRecycleBin(IntPtr.Zero, null, 7); if (r != 0) throw new Meldung("The Recycle Bin could not be emptied (code 0x" + r.ToString("X8") + ").", "Der Papierkorb ließ sich nicht leeren (Code 0x" + r.ToString("X8") + ")."); } },
                new Muell { Id = "windowsalt", Name = () => Sprache.T("Previous Windows version", "Vorherige Windows-Version"), Text = () => Sprache.T("You can't go back to the old version afterwards", "Danach kannst du nicht mehr zur alten Version zurück"), Ort = () => alt + Sprache.T("\nCommand: ", "\nBefehl: ") + "cleanmgr.exe /sagerun:417", Risiko = 1,
                    Messe = () => Gehe(alt, "*", DateTime.MaxValue, false),
                    Loesche = () => { // Die Datenträgerbereinigung hat als Einzige die nötigen Rechte dafür.
                        Registrierung.Schreib(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches\Previous Installations", "StateFlags0417", 2, RegistryValueKind.DWord);
                        Ausfuehrer.Starte(Ausfuehrer.System32("cleanmgr.exe"), "/sagerun:417", null);
                        if (Directory.Exists(alt)) throw new Meldung("Windows did not delete the old version completely.", "Windows hat die alte Version nicht vollständig gelöscht."); } }
            };
        }

        // Misst oder löscht. Verknüpfte Ordner werden nie betreten, Dateien in Benutzung bleiben liegen.
        public static long Gehe(string ordner, string muster, DateTime vor, bool loeschen)
        {
            long summe = 0;
            var o = new DirectoryInfo(ordner);
            if (!o.Exists || (o.Attributes & FileAttributes.ReparsePoint) != 0) return 0;
            try
            {
                foreach (var f in o.GetFiles(muster))
                {
                    try
                    {
                        if ((f.Attributes & FileAttributes.ReparsePoint) != 0 || f.LastWriteTime >= vor || f.CreationTime >= vor) continue;
                        var g = f.Length;
                        if (loeschen) { f.IsReadOnly = false; f.Delete(); }
                        summe += g;
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                if (muster == "*") foreach (var u in o.GetDirectories())
                {
                    if ((u.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    var alt = u.CreationTime < vor;
                    summe += Gehe(u.FullName, muster, vor, loeschen);
                    if (loeschen && alt) try { u.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return summe;
        }
    }

    public class Geraet { public string Modell, Hersteller, Url; public Func<string> Art, Angaben, Treiber; public bool Fehlt, Laufwerk; public string Titel { get { return Modell ?? Sprache.T("Unknown device", "Unbekanntes Gerät"); } } }

    public static class Hardware
    {
        static List<Dictionary<string, object>> Frage(string bereich, string wql)
        {
            var l = new List<Dictionary<string, object>>();
            try
            {
                using (var s = new ManagementObjectSearcher(bereich, wql))
                using (var c = s.Get())
                    foreach (ManagementBaseObject o in c) using (o)
                        l.Add(o.Properties.Cast<PropertyData>().ToDictionary(p => p.Name, p => p.Value));
            }
            catch (ManagementException x) { Protokoll.Schreib("Hardware: " + x.Message + " " + wql); }
            return l;
        }
        static string T(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? Regex.Replace(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), @"\s+", " ").Trim() : ""; }
        static double Z(Dictionary<string, object> d, string k) { double v; return double.TryParse(T(d, k), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0; }
        static Func<string> Fest(string s) { return () => s; } // in beiden Sprachen gleich
        static string Kurz(string s) { return Regex.Replace(Regex.Replace(s, @"\((R|TM|C)\)|®|™", "", RegexOptions.IgnoreCase), @"\s+", " ").Trim(); }

        public static string NvidiaVersion(string v)
        {
            var z = v.Replace(".", "");
            return z.Length < 5 ? v : z.Substring(z.Length - 5, 3) + "." + z.Substring(z.Length - 2);
        }

        public static void Verlinke(Geraet g, string hersteller, Hersteller[] liste)
        {
            var h = liste.FirstOrDefault(x => Regex.IsMatch(hersteller, @"\b" + Regex.Escape(x.suche), RegexOptions.IgnoreCase));
            if (h == null) return;
            g.Hersteller = h.name;
            g.Url = h.url.Replace("{0}", Uri.EscapeDataString(g.Modell));
        }

        public static List<Geraet> Lies()
        {
            var hl = Json.Lade<Hersteller[]>("hersteller.json");
            var l = new List<Geraet>();
            Action<Geraet, string> dazu = (g, h) => { Verlinke(g, h, hl); l.Add(g); };
            var treiber = Frage(@"root\cimv2", "SELECT DeviceID,DriverVersion,DriverDate FROM Win32_PnPSignedDriver WHERE DeviceClass='DISPLAY' OR DeviceClass='NET' OR DeviceClass='MEDIA'")
                .GroupBy(d => T(d, "DeviceID").ToUpperInvariant()).ToDictionary(g => g.Key, g => g.First());
            Func<string, string> vom = dat => dat.Length > 7 ? Sprache.T(" from ", " vom ") + Zeit.Datum(ManagementDateTimeConverter.ToDateTime(dat)) : "";
            Func<string, bool, Func<string>> stand = (id, nv) =>
            {
                Dictionary<string, object> d;
                if (!treiber.TryGetValue(id.ToUpperInvariant(), out d) || T(d, "DriverVersion") == "") return null;
                var v = T(d, "DriverVersion"); var dat = T(d, "DriverDate");
                if (nv) v = NvidiaVersion(v); return () => Sprache.T("Driver ", "Treiber ") + v + vom(dat);
            };

            foreach (var d in Frage(@"root\cimv2", "SELECT Caption,OSArchitecture FROM Win32_OperatingSystem"))
                l.Add(new Geraet { Art = () => Sprache.T("System", "System"), Modell = T(d, "Caption").Replace("Microsoft ", ""), Angaben = () => "Version " + Registrierung.Lies(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion") + ", " + (T(d, "OSArchitecture").StartsWith("ARM") ? "ARM, " : "") + (Environment.Is64BitOperatingSystem ? "64" : "32") + Sprache.T("-bit", "-Bit") });

            var bios = Frage(@"root\cimv2", "SELECT SMBIOSBIOSVersion,ReleaseDate FROM Win32_BIOS").FirstOrDefault();
            Func<string> biosText = () => bios == null ? "" : "BIOS " + T(bios, "SMBIOSBIOSVersion") + vom(T(bios, "ReleaseDate"));
            foreach (var d in Frage(@"root\cimv2", "SELECT Manufacturer,Product FROM Win32_BaseBoard").Take(1))
            {
                var g = new Geraet { Art = () => Sprache.T("Motherboard", "Mainboard"), Modell = T(d, "Product"), Angaben = biosText };
                dazu(g, T(d, "Manufacturer"));
                g.Modell = (g.Hersteller ?? T(d, "Manufacturer")) + " " + g.Modell;
            }
            var speicher = new Dictionary<string, double>();
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                if (k != null) foreach (var n in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$")))
                    try { using (var u = k.OpenSubKey(n)) { var q = u.GetValue("HardwareInformation.qwMemorySize"); if (q is long) speicher[Convert.ToString(u.GetValue("DriverDesc"))] = (long)q; } }
                    catch (System.Security.SecurityException) { }
            foreach (var d in Frage(@"root\cimv2", "SELECT Name,AdapterCompatibility,PNPDeviceID,AdapterRAM FROM Win32_VideoController").Where(x => T(x, "PNPDeviceID").StartsWith("PCI", StringComparison.OrdinalIgnoreCase)))
            {
                double b; if (!speicher.TryGetValue(T(d, "Name"), out b)) b = Z(d, "AdapterRAM");
                var nv = T(d, "Name").IndexOf("nvidia", StringComparison.OrdinalIgnoreCase) >= 0;
                dazu(new Geraet { Art = () => Sprache.T("Graphics card", "Grafikkarte"), Modell = Kurz(T(d, "Name")), Angaben = () => b > 0 ? Math.Round(b / 1073741824, 1).ToString(Sprache.Kultur) + Sprache.T(" GB memory", " GB Speicher") : "", Treiber = stand(T(d, "PNPDeviceID"), nv) }, T(d, "AdapterCompatibility") + " " + T(d, "Name"));
            }
            foreach (var d in Frage(@"root\cimv2", "SELECT Name,Manufacturer,NumberOfCores,NumberOfLogicalProcessors,SocketDesignation FROM Win32_Processor"))
                dazu(new Geraet { Art = () => Sprache.T("Processor", "Prozessor"), Modell = Regex.Replace(Kurz(T(d, "Name")), @" (\d+-Core Processor|CPU @.*)$", ""), Angaben = () => Sprache.Anzahl((int)Z(d, "NumberOfCores"), "core", "cores", "Kern", "Kerne") + ", " + T(d, "NumberOfLogicalProcessors") + Sprache.T(" threads, socket ", " Threads, Sockel ") + T(d, "SocketDesignation") }, T(d, "Name") + " " + T(d, "Manufacturer"));
            foreach (var g in Frage(@"root\cimv2", "SELECT Manufacturer,PartNumber,Capacity,ConfiguredClockSpeed,SMBIOSMemoryType FROM Win32_PhysicalMemory").GroupBy(d => T(d, "Manufacturer") + "|" + T(d, "PartNumber") + "|" + T(d, "Capacity")))
            {
                var d = g.First(); var typ = (int)Z(d, "SMBIOSMemoryType");
                l.Add(new Geraet { Art = () => Sprache.T("Memory", "Arbeitsspeicher"), Modell = (T(d, "Manufacturer") + " " + T(d, "PartNumber")).Trim(), Angaben = Fest(g.Count() + " × " + Math.Round(Z(d, "Capacity") / 1073741824) + " GB" + (typ == 26 ? " DDR4" : typ == 34 ? " DDR5" : typ == 24 ? " DDR3" : "") + (Z(d, "ConfiguredClockSpeed") > 0 ? ", " + T(d, "ConfiguredClockSpeed") + " MT/s" : "")) });
            }
            foreach (var d in Frage(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName,Size,BusType,FirmwareVersion FROM MSFT_PhysicalDisk"))
            {
                var bus = (int)Z(d, "BusType"); if (bus == 7) continue; // USB-Laufwerke auslassen
                dazu(new Geraet { Laufwerk = true, Art = () => Sprache.T("Drive", "Laufwerk"), Modell = T(d, "FriendlyName"), Angaben = Fest(Math.Round(Z(d, "Size") / 1e9) + " GB" + (bus == 17 ? ", NVMe" : bus == 11 ? ", SATA" : "") + (T(d, "FirmwareVersion") == "" ? "" : ", Firmware " + T(d, "FirmwareVersion"))) }, T(d, "FriendlyName"));
            }
            foreach (var d in Frage(@"root\cimv2", "SELECT Name,Manufacturer,PNPDeviceID,NetConnectionID FROM Win32_NetworkAdapter WHERE PhysicalAdapter=TRUE").Where(x => Regex.IsMatch(T(x, "PNPDeviceID"), "^(PCI|USB)", RegexOptions.IgnoreCase)))
                dazu(new Geraet { Art = () => Sprache.T("Network", "Netzwerk"), Modell = Kurz(T(d, "Name")), Angaben = Fest(T(d, "NetConnectionID")), Treiber = stand(T(d, "PNPDeviceID"), false) }, T(d, "Name") + " " + T(d, "Manufacturer"));
            foreach (var d in Frage(@"root\cimv2", "SELECT Name,Manufacturer,PNPDeviceID FROM Win32_SoundDevice").Where(x => Regex.IsMatch(T(x, "PNPDeviceID"), "^(HDAUDIO|INTELAUDIO|USB)", RegexOptions.IgnoreCase)).GroupBy(x => T(x, "Name")).Select(x => x.First()))
                dazu(new Geraet { Art = () => Sprache.T("Audio", "Audio"), Modell = Kurz(T(d, "Name")), Angaben = Fest(""), Treiber = stand(T(d, "PNPDeviceID"), false) }, T(d, "Name") + " " + T(d, "Manufacturer"));
            foreach (var d in Frage(@"root\cimv2", "SELECT Name,PNPDeviceID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode=28"))
            {
                var id = Regex.Match(T(d, "PNPDeviceID"), @"^[^\\]+\\[^\\]*?((VEN|VID)_[0-9A-F]{4}&(DEV|PID)_[0-9A-F]{4})", RegexOptions.IgnoreCase);
                l.Insert(0, new Geraet { Art = () => Sprache.T("Device", "Gerät"), Modell = T(d, "Name") == "" ? null : T(d, "Name"), Angaben = () => Sprache.T("Hardware ID ", "Hardware-ID ") + (id.Success ? id.Groups[1].Value : T(d, "PNPDeviceID")), Fehlt = true, Url = id.Success ? "https://www.catalog.update.microsoft.com/Search.aspx?q=" + Uri.EscapeDataString(id.Groups[1].Value) : null });
            }
            return l;
        }
    }

    public static class Symbole
    {
        static volatile Dictionary<string, string> anzeige;
        // Das Programm bringt keine fremden Logos mit. Sie kommen von diesem PC, sonst aus dem Internet (siehe Netz).
        static Dictionary<string, string> Anzeige()
        {
            var fertig = anzeige;
            if (fertig == null)
            {
                var neu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in Installierte.Alle()) if (e.Name != "" && (!neu.ContainsKey(e.Name) || neu[e.Name] == null)) neu[e.Name] = e.Icon;
                anzeige = fertig = neu;
            }
            return fertig;
        }
        // Manches ordnet WinGet nicht zu, zum Beispiel Spiele. Dann zählt der genaue Name.
        public static bool Installiert(string name, bool genau = false) { return genau ? Anzeige().ContainsKey(name) : Anzeige().Keys.Any(x => x.StartsWith(name, StringComparison.OrdinalIgnoreCase)); }
        public static string PfadFuer(string name) { return Anzeige().Where(x => x.Value != null && x.Key.StartsWith(name, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Key.Length).Select(x => x.Value).FirstOrDefault(); }
        public static void Vergiss() { anzeige = null; }

        internal const string Pakete = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
        // Icon einer Windows-App aus ihrem Paketordner.
        public static ImageSource App(string name)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Pakete))
                {
                    if (k == null) return null;
                    foreach (var n in k.GetSubKeyNames().Where(x => x.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase)))
                    using (var u = k.OpenSubKey(n))
                    {
                        var o = u.GetValue("PackageRootFolder") as string; if (o == null || !File.Exists(Path.Combine(o, "AppxManifest.xml"))) continue;
                        var m = Regex.Match(File.ReadAllText(Path.Combine(o, "AppxManifest.xml")), "Square44x44Logo=\"([^\"]+)\""); if (!m.Success) continue;
                        var bild = Path.Combine(o, m.Groups[1].Value); var ordner = Path.GetDirectoryName(bild); if (!Directory.Exists(ordner)) continue;
                        var d = Directory.GetFiles(ordner, Path.GetFileNameWithoutExtension(bild) + "*.png").Where(x => !Regex.IsMatch(x, "contrast|lightunplated", RegexOptions.IgnoreCase))
                            .OrderBy(x => { var g = Regex.Match(x, @"targetsize-(\d+)"); return g.Success ? Math.Abs(int.Parse(g.Groups[1].Value) - 64) : 1000; }).ThenBy(x => x.Contains("unplated") ? 0 : 1).ThenByDescending(x => new FileInfo(x).Length).FirstOrDefault();
                        if (d != null) return Dekodiere(File.ReadAllBytes(d));
                    }
                }
            }
            catch (IOException) { } catch (UnauthorizedAccessException) { } catch (System.Security.SecurityException) { }
            return null;
        }

        public static string Zwischenspeicher { get { return Path.Combine(Lage.Daten, "Icons"); } }

        // Quelle ist eine Domain (Icon-Dienst von Google, ersatzweise DuckDuckGo) oder eine feste Adresse.
        public static string[] Adressen(string quelle)
        {
            if (quelle.StartsWith("https://")) return new[] { quelle };
            return new[] { "https://www.google.com/s2/favicons?sz=64&domain_url=" + Uri.EscapeDataString("https://" + quelle), "https://icons.duckduckgo.com/ip3/" + quelle.Split('/')[0] + ".ico" };
        }

        // Lädt fehlende Icons gleichzeitig und merkt sie sich auf der Festplatte. Was nicht klappt, fehlt im Ergebnis.
        public static Dictionary<string, ImageSource> Netz(IEnumerable<string> quellen)
        {
            var d = new System.Collections.Concurrent.ConcurrentDictionary<string, ImageSource>();
            System.Net.ServicePointManager.DefaultConnectionLimit = Math.Max(8, System.Net.ServicePointManager.DefaultConnectionLimit);
            try { Directory.CreateDirectory(Zwischenspeicher); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            int fehler = 0;
            System.Threading.Tasks.Parallel.ForEach(quellen.Distinct(), new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 8 }, q =>
            {
                string name; using (var s = System.Security.Cryptography.SHA256.Create()) name = BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(q))).Replace("-", "").Substring(0, 32);
                var datei = Path.Combine(Zwischenspeicher, name + ".img"); ImageSource b = null;
                try { if (File.Exists(datei)) b = Dekodiere(File.ReadAllBytes(datei)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                foreach (var a in Adressen(q))
                {
                    // Nach vielen Fehlschlägen gibt es wohl kein Internet. Dann nicht weiter warten.
                    if (b != null || System.Threading.Volatile.Read(ref fehler) > 12) break;
                    try
                    {
                        var roh = Bytes(a); b = Dekodiere(roh);
                        if (b != null) File.WriteAllBytes(datei, roh);
                    }
                    catch (System.Net.WebException x) { System.Threading.Interlocked.Increment(ref fehler); Protokoll.Schreib("Icon " + q + ": " + x.Message); }
                    catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
                if (b != null) d[q] = b;
            });
            return new Dictionary<string, ImageSource>(d);
        }
        static byte[] Bytes(string url)
        {
            using (var q = GitHub.Hole(url, 8000)) using (var z = new MemoryStream())
            {
                var p = new byte[16384]; int n;
                while ((n = q.Read(p, 0, p.Length)) > 0) { z.Write(p, 0, n); if (z.Length > 1048576) throw new IOException(Sprache.T("The image is too large.", "Das Bild ist zu groß.")); }
                return z.ToArray();
            }
        }

        public static ImageSource Dekodiere(byte[] roh)
        {
            try
            {
                using (var m = new MemoryStream(roh))
                {
                    var bilder = BitmapDecoder.Create(m, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(x => x.PixelWidth).ToList();
                    var b = bilder.FirstOrDefault(x => x.PixelWidth >= 64) ?? bilder.LastOrDefault();
                    if (b == null || b.PixelWidth > 2048 || b.PixelHeight > 2048) return null;
                    b.Freeze(); return b;
                }
            }
            catch (NotSupportedException) { return null; }
            catch (FileFormatException) { return null; }
            catch (ArgumentException) { return null; }
            catch (OverflowException) { return null; }
            catch (COMException) { return null; }
            catch (IOException) { return null; }
        }

        // Mittlere Helligkeit (0 bis 255) eines freigestellten Icons, -1 wenn es einen eigenen Hintergrund hat.
        public static double Helligkeit(BitmapSource b)
        {
            var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); var w = c.PixelWidth; var p = new byte[w * 4 * c.PixelHeight]; c.CopyPixels(p, w * 4, 0);
            double summe = 0; int deckend = 0, frei = 0;
            for (int i = 0; i < p.Length; i += 4)
                if (p[i + 3] < 40) frei++; else if (p[i + 3] > 160) { deckend++; summe += .114 * p[i] + .587 * p[i + 1] + .299 * p[i + 2]; }
            return deckend == 0 || frei * 6 < p.Length / 4 ? -1 : summe / deckend;
        }

        public static ImageSource Lade(string datei)
        {
            try
            {
                if (datei == null || datei.StartsWith(@"\\") || !File.Exists(datei)) return null;
                using (var i = Icon.ExtractAssociatedIcon(datei))
                {
                    if (i == null) return null;
                    var b = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    b.Freeze();
                    return b;
                }
            }
            catch (ArgumentException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }
    }

    public static class Konto
    {
        [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode)]
        static extern bool WTSQuerySessionInformation(IntPtr server, int sitzung, int klasse, out IntPtr puffer, out int laenge);
        [DllImport("wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr p);

        // Wer am PC angemeldet ist. Weicht das vom ausführenden Konto ab, träfen Benutzer-Tweaks das falsche Konto.
        public static string Angemeldet()
        {
            IntPtr p; int n;
            if (!WTSQuerySessionInformation(IntPtr.Zero, -1, 5, out p, out n)) return null;
            try { return Marshal.PtrToStringUni(p); } finally { WTSFreeMemory(p); }
        }
        public static bool Abweichend { get { var a = Angemeldet(); return !string.IsNullOrEmpty(a) && !a.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase); } }
    }
}
