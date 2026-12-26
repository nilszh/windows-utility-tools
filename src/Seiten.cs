// Die Seiten des Programms und die Daten dahinter.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public class SeitenInfo { public string Icon, Kenn; public Func<string> Name, Kurz; }
    public class Auswahl { public string programm; public int version; public List<string> auswahl; }

    public partial class Fenster
    {
        // Die Seiten heißen im Programm immer wie hier, egal in welcher Sprache. Einige dieser Schlüssel sind auch gespeichert („Eingeklappt“). Angezeigt wird Seite(…).
        static readonly Tuple<Func<string>, string[]>[] Gruppen =
        {
            Tuple.Create<Func<string>, string[]>(() => Sprache.T("Programs", "Programme"), new[] { "Programme", "Deinstallieren", "Programm-Updates", "Windows-Apps", "Autostart" }),
            Tuple.Create<Func<string>, string[]>(() => Sprache.T("Windows", "Windows"), new[] { "Tweaks", "Windows Update", "Werkzeuge", "Aufräumen", "Windows-ISO" }),
            Tuple.Create<Func<string>, string[]>(() => Sprache.T("Your PC", "Dein PC"), new[] { "Hardware", "Verlauf", "Wiederherstellung" })
        }; // Die Einstellungen öffnet das Zahnrad unten links, siehe Unten.cs.
        string Seite(string schluessel) { return Info[schluessel].Name(); }
        Dictionary<string, SeitenInfo> info;
        Dictionary<string, SeitenInfo> Info
        {
            get
            {
                return info ?? (info = new Dictionary<string, SeitenInfo>
                {
                    { "Übersicht", new SeitenInfo { Name = () => Sprache.T("Overview", "Übersicht"), Icon = "M4 11 L12 4 20 11 V20 H4 Z" } },
                    { "Programme", new SeitenInfo { Name = () => Sprache.T("Programs", "Programme"), Kenn = "p:", Icon = "M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M17 14v6 M14 17h6" } },
                    { "Deinstallieren", new SeitenInfo { Name = () => Sprache.T("Uninstall", "Deinstallieren"), Kenn = "d:", Icon = "M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14.5 14.5l5 5 M19.5 14.5l-5 5" } },
                    { "Programm-Updates", new SeitenInfo { Name = () => Sprache.T("Program updates", "Programm-Updates"), Kenn = "v:", Icon = "M20 11 A8 8 0 1 0 18 17 M20 5v6h-6", Kurz = () => updates == null ? Sprache.T("Checking …", "Wird gesucht …") : updates.Count == 0 ? Sprache.T("Everything is up to date", "Alles aktuell") : Sprache.Anzahl(updates.Count, "update available", "updates available", "Update verfügbar", "Updates verfügbar") } },
                    { "Windows-Apps", new SeitenInfo { Name = () => Sprache.T("Windows apps", "Windows-Apps"), Kenn = "a:", Icon = "M4 5h16v14H4z M4 9h16" } },
                    { "Autostart", new SeitenInfo { Name = () => Sprache.T("Startup", "Autostart"), Kenn = "s:", Icon = "M12 3v9 M6.5 7 A8 8 0 1 0 17.5 7", Kurz = () => { if (!autostartDa) return Sprache.T("Reading …", "Wird gelesen …"); var n = autostart.Count(x => x.Defekt); return Sprache.Anzahl(autostart.Count(x => x.An && !x.Defekt), "program starts with Windows", "programs start with Windows", "Programm startet mit", "Programme starten mit") + (n == 0 ? "" : Sprache.T(", " + n + " broken", ", " + n + " defekt")); } } },
                    { "Tweaks", new SeitenInfo { Name = () => Sprache.T("Tweaks", "Tweaks"), Kenn = "t:", Icon = "M4 8h9 M17 8h3 M4 16h3 M11 16h9 M15 6v4 M9 14v4" } },
                    { "Windows Update", new SeitenInfo { Name = () => Sprache.T("Windows Update", "Windows Update"), Kenn = "u:", Icon = "M12 3 L19 6 V11 C19 16 16 19 12 21 8 19 5 16 5 11 V6 Z M9 12l2 2 4-4", Kurz = () => Sprache.T("Mode: ", "Modus: ") + UpdateModus().Name } },
                    { "Werkzeuge", new SeitenInfo { Name = () => Sprache.T("Tools", "Werkzeuge"), Icon = "M20 7 A4.5 4.5 0 0 1 14 12 L8 20 4 16 12 10 A4.5 4.5 0 0 1 17 4 L14.5 6.5 17.5 9.5 Z" } },
                    { "Aufräumen", new SeitenInfo { Name = () => Sprache.T("Cleanup", "Aufräumen"), Kenn = "c:", Icon = "M5 7h14 M10 4h4 M7 7l1 13h8l1-13 M10 11v5 M14 11v5", Kurz = () => muellFertig ? Groesse(muell.Sum(x => x.Groesse)) + Sprache.T(" can be deleted", " löschbar") : Sprache.T("Measuring …", "Wird gemessen …") } },
                    { "Windows-ISO", new SeitenInfo { Name = () => Sprache.T("Windows ISO", "Windows-ISO"), Icon = "M12 3 A9 9 0 1 0 12.01 3 Z M12 10 A2 2 0 1 0 12.01 10 Z" } },
                    { "Hardware", new SeitenInfo { Name = () => Sprache.T("Hardware", "Hardware"), Icon = "M7 7h10v10H7z M10 3v4 M14 3v4 M10 17v4 M14 17v4 M3 10h4 M3 14h4 M17 10h4 M17 14h4", Kurz = () => { if (geraete == null) return Sprache.T("Reading …", "Wird gelesen …"); var n = geraete.Count(g => g.Fehlt); return n == 0 ? Sprache.T("All devices have drivers", "Alle Geräte haben Treiber") : Sprache.Anzahl(n, "device without a driver", "devices without drivers", "Gerät ohne Treiber", "Geräte ohne Treiber"); } } },
                    { "Verlauf", new SeitenInfo { Name = () => Sprache.T("History", "Verlauf"), Icon = "M12 4 A8 8 0 1 0 12.01 4 Z M12 8v4l3 2" } },
                    { "Wiederherstellung", new SeitenInfo { Name = () => Sprache.T("Restore", "Wiederherstellung"), Icon = "M4 13 A8 8 0 1 0 6 7 M4 5v5h5 M12 9v4l3 2" } },
                    { "Einstellungen", new SeitenInfo { Name = () => Sprache.T("Settings", "Einstellungen"), Icon = "M10.5 5.5 L10.6 3.1 L13.4 3.1 L13.5 5.5 L15.6 6.3 L17.3 4.7 L19.3 6.7 L17.7 8.4 L18.5 10.5 L20.9 10.6 L20.9 13.4 L18.5 13.5 L17.7 15.6 L19.3 17.3 L17.3 19.3 L15.6 17.7 L13.5 18.5 L13.4 20.9 L10.6 20.9 L10.5 18.5 L8.4 17.7 L6.7 19.3 L4.7 17.3 L6.3 15.6 L5.5 13.5 L3.1 13.4 L3.1 10.6 L5.5 10.5 L6.3 8.4 L4.7 6.7 L6.7 4.7 L8.4 6.3 Z M12 9 A3 3 0 1 0 12.01 9 Z" } }
                });
            }
        }
        Dictionary<string, Action> seiten;
        Dictionary<string, Action> Seiten
        {
            get
            {
                return seiten ?? (seiten = new Dictionary<string, Action>
                {
                    { "Übersicht", SeiteUebersicht }, { "Programme", SeiteProgramme }, { "Deinstallieren", SeiteDeinstallieren }, { "Programm-Updates", SeiteUpdates }, { "Windows-Apps", SeiteApps }, { "Autostart", SeiteAutostart },
                    { "Tweaks", SeiteTweaks }, { "Windows Update", SeiteWindowsUpdate }, { "Werkzeuge", SeiteWerkzeuge }, { "Aufräumen", SeiteAufraeumen }, { "Windows-ISO", SeiteIso },
                    { "Hardware", SeiteHardware }, { "Verlauf", SeiteVerlauf }, { "Wiederherstellung", SeiteWiederherstellung }, { "Einstellungen", SeiteEinstellungen }
                });
            }
        }
        public IEnumerable<string> SeitenNamen { get { return Seiten.Keys; } }
        public void Oeffne(string s) { Gehe(s); }
        internal void AllesAuf() { zugeklappt.Clear(); Zeichne(); }
        internal IEnumerable<string> OhneIcon() { return programme.Values.SelectMany(x => x).Where(p => !bilder.ContainsKey("p:" + p[0])).Select(p => p[1]).Concat(apps.Where(a => vorhandeneApps != null && vorhandeneApps.Contains(a[0]) && !bilder.ContainsKey("a:" + a[0])).Select(Eintrag.AppName)); }
        internal void OhneLadefehler() { ladefehler.Clear(); }

        // ---------- Daten ----------
        Dictionary<string, string[][]> programme = Json.Lade<Dictionary<string, string[][]>>("programme.json");
        Dictionary<string, Tweak[]> tweaks = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json");
        Dictionary<string, Werkzeug[]> werkzeuge = Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json");
        string[][] apps = Json.Lade<string[][]>("windows-apps.json");
        // Sortiert nach den Namen in der gewählten Sprache, also nach jedem Wechsel neu.
        void Ordne()
        {
            programme = AbisZ.Programme(programme); tweaks = AbisZ.Gruppen(tweaks, t => t.Name, "Windows Update"); werkzeuge = AbisZ.Gruppen(werkzeuge, w => w.Name);
            apps = apps.OrderBy(Eintrag.AppName, AbisZ.Regel).ToArray();
        }
        readonly Dictionary<string, string[]> profile = Json.Lade<Dictionary<string, string[]>>("profile.json");
        readonly Dictionary<string, string> iconQuellen = Json.Lade<Dictionary<string, string>>("icons.json");
        readonly HashSet<string> zugeklappt = new HashSet<string>((Merker.Lies(Einstellungen, "Eingeklappt") ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
        readonly HashSet<string> offen = new HashSet<string>();
        internal HashSet<string> installiert, vorhandeneApps;
        internal List<Installiertes> aufDemPc;
        internal Dictionary<string, Datum> appDaten = new Dictionary<string, Datum>(); // je App-Paket, siehe Entfernbar
        internal bool neuesteZuerst = Merker.Lies(Einstellungen, "Reihenfolge") == "neueste";
        internal List<ProgrammUpdate> updates; internal List<Ungeprueft> updatesOffen = new List<Ungeprueft>();
        internal List<AutostartEintrag> autostart = new List<AutostartEintrag>(); bool autostartDa;
        internal Func<List<AutostartEintrag>> holeAutostart = () => Autostart.Lies(); // Tests setzen Probe-Orte ein.
        List<Muell> muell = Aufraeumen.Liste();
        internal List<Geraet> geraete;
        internal List<Punkt> punkte;
        internal GitHub.Release neueVersion; Func<string> updateStand; bool updateGesucht, sucht; internal bool geprueft;
        bool muellFertig;
        readonly Dictionary<string, Exception> ladefehler = new Dictionary<string, Exception>();
        readonly Dictionary<ImageSource, double> helligkeit = new Dictionary<ImageSource, double>();
        readonly Dictionary<string, ImageSource> bilder = new Dictionary<string, ImageSource>();
        int runde;
        public bool Bereit { get { return ladezahl == 0; } }
        int ladezahl;

        void LadeAlles(bool frisch = false)
        {
            runde++; ladefehler.Clear(); Symbole.Vergiss();
            autostart = new List<AutostartEintrag>(); autostartDa = false;
            muell = Aufraeumen.Liste(); muellFertig = false; installiert = null; aufDemPc = null; updates = null; punkte = null; vorhandeneApps = null;
            Zeichne();
            Lade("Programme", () => { var i = Winget.Installiert(); foreach (var p in AlleProgramme) if (Symbole.Installiert(p[1], !GitHub.Ist(p[0])) || Laufzeit.Da(p[0])) i.Add(p[0]); Erkennung.Korrigiere(i, Installierte.Alle()); return i; }, x => { installiert = x; Bereinige(); }, "Übersicht", "Deinstallieren");
            Lade("Deinstallieren", () => { var l = Installierte.Liste(Installierte.Alle()); return Tuple.Create(l, l.ToDictionary(p => p.K, p => Symbole.Lade(p.Icon))); },
                x => { aufDemPc = x.Item1; foreach (var b in x.Item2) if (b.Value != null) bilder[b.Key] = b.Value; Bereinige(); });
            Lade("Programm-Updates", () => { var offen = new List<Ungeprueft>(); var l = GitHubUpdates.Alle(AlleProgramme, offen, frisch); return Tuple.Create(l, l.ToDictionary(u => u, u => Symbole.Lade(Symbole.PfadFuer(u.Name.TrimEnd('…', ' ')))), offen); },
                x => { updates = x.Item1; updatesOffen = x.Item3; ImageSource b; foreach (var u in x.Item2) if (u.Value != null && !(bilder.TryGetValue("p:" + u.Key.Id, out b) && b != null)) bilder["p:" + u.Key.Id] = u.Value; }, "Übersicht");
            Lade("Windows-Apps", () => { var da = WindowsApps.Vorhanden(Admin()); return Tuple.Create(da, WindowsApps.Daten(AlleProgramme.Select(p => AppPaket(p, da)).Where(a => a != null))); }, x => { vorhandeneApps = x.Item1; appDaten = x.Item2; Bereinige(); }, "Programme", "Deinstallieren");
            Lade("Aufräumen", () => { foreach (var m in muell) m.Groesse = m.Messe(); return true; }, x => muellFertig = true, "Übersicht");
            Lade("Autostart", holeAutostart, x => { autostart = x; autostartDa = true; foreach (var a in x) if (a.Bild != null) bilder["s:" + a.Schluessel] = a.Bild; Bereinige(); }, "Übersicht", "Verlauf");
            Lade("Wiederherstellung", Wiederherstellung.Liste, x => punkte = x);
            if (!updateGesucht && SucheBeimStart) { updateGesucht = true; var y = SucheUpdate(false); }
            if (geraete == null) Lade("Hardware", Hardware.Lies, x => geraete = x, "Übersicht");
            Lade("Icons", () =>
            {
                var d = new Dictionary<string, ImageSource>();
                foreach (var p in programme.Values.SelectMany(x => x)) d["p:" + p[0]] = Symbole.Lade(Symbole.PfadFuer(p[1]));
                foreach (var a in apps) d["a:" + a[0]] = Symbole.App(a[0]);
                return d;
            }, x => { foreach (var k in x) if (k.Value != null) bilder[k.Key] = k.Value; LadeNetzIcons(); }, "Programme", "Windows-Apps");
        }
        // Vorgemerktes, das sich inzwischen erledigt hat, fällt aus dem Auftrag.
        void Bereinige()
        {
            var da = new HashSet<string>(AlleProgramme.Where(IstInstalliert).Select(p => "p:" + p[0]));
            var weg = aufDemPc == null || vorhandeneApps == null ? null : new HashSet<string>(Entfernbar().Select(p => p.K));
            if (auftrag.RemoveAll(p => da.Contains(p.K) || (weg != null && p.K.StartsWith("d:") && !weg.Contains(p.K)) || (autostartDa && p.Start != null && !autostart.Any(e => e.Schluessel == p.Start.Schluessel && e.Stempel == p.Start.Stempel && (p.Loescht || e.An == p.Start.An)))) > 0) { ZeichneNav(); ZeichneUnten(); }
        }
        // Was auf diesem PC kein Icon hat, bekommt eins aus dem Internet.
        void LadeNetzIcons()
        {
            var fehlt = iconQuellen.Where(x => !bilder.ContainsKey("p:" + x.Key)).ToList(); if (fehlt.Count == 0) return;
            Lade("Icons (Internet)", () => Symbole.Netz(fehlt.Select(x => x.Value)), d => { ImageSource b; foreach (var x in fehlt) if (d.TryGetValue(x.Value, out b)) bilder["p:" + x.Key] = b; }, "Programme", "Programm-Updates");
        }
        static bool Admin() { using (var i = System.Security.Principal.WindowsIdentity.GetCurrent()) return new System.Security.Principal.WindowsPrincipal(i).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); }

        string wartetAuf; // Diese Seite zeigte „Wird gelesen …“. Ist sie da, erfährt es auch das Vorleseprogramm.
        async void Lade<T>(string name, Func<T> hole, Action<T> setze, params string[] auch)
        {
            var r = runde; ladezahl++;
            try { var x = await Task.Run(hole); if (r == runde) setze(x); }
            catch (Exception x) { Protokoll.Schreib(Sprache.T("Loading ", "Laden ") + (Info.ContainsKey(name) ? Seite(name) : name) + ": " + x); if (r == runde) ladefehler[name] = x; }
            finally { ladezahl--; }
            // Während jemand tippt, nicht dazwischen neu zeichnen: nur die Ergebnisse erneuern.
            if (r != runde || beschaeftigt || (seite != name && !auch.Contains(seite))) return;
            if (ergebnisse != null && ergebnisse.IsLoaded) Erneuere(); else Zeichne();
            if (wartetAuf == name) { wartetAuf = null; if (seite == name || seite == "Übersicht") Zugang.Ansage(this, Seite(seite) + ": " + (ladefehler.ContainsKey(name) ? Sprache.T("Loading failed", "Laden fehlgeschlagen") : Sprache.T("loaded", "geladen"))); }
        }

        internal IEnumerable<Tweak> AlleTweaks { get { return tweaks.Values.SelectMany(x => x); } }
        IEnumerable<string[]> AlleProgramme { get { return programme.Values.SelectMany(x => x); } }
        bool IstInstalliert(string[] p) { var a = Eintrag.Paket(p); return a != null ? vorhandeneApps != null && vorhandeneApps.Contains(a) : installiert != null && (installiert.Contains(p[0]) || (AppPakete.TryGetValue(p[0], out a) && vorhandeneApps != null && vorhandeneApps.Contains(a))); }

        // Programme aus den Uninstall-Schlüsseln, dazu die aus der eigenen Liste, die als Appx-Paket installiert sind (Xbox zum Beispiel).
        // Das Paket steht fest in der Liste, heißt wie die Kennung oder steht hier. Der Anzeigename allein könnte ein fremdes Paket treffen.
        // iTunes und EarTrumpet gibt es auch im Store, WinGet ordnet diese Fassungen nicht zu.
        static readonly Dictionary<string, string> AppPakete = new Dictionary<string, string>
        {
            { "Anthropic.Claude", "Claude" }, { "Microsoft.Teams", "MSTeams" }, { "SlackTechnologies.Slack", "com.tinyspeck.slackdesktop" }, { "AgileBits.1Password", "Agilebits.1Password" }, { "Proton.ProtonPass", "ProtonPass" },
            { "M2Team.NanaZip", "40174MouriNaruto.NanaZip" }, { "File-New-Project.EarTrumpet", "40459File-New-Project.EarTrumpet" }, { "LocalSend.LocalSend", "11157TienDoNam.LocalSend" }, { "Apple.iTunes", "AppleInc.iTunes" }
        };
        internal static string AppPaket(string[] p, ICollection<string> da)
        {
            var a = Eintrag.Paket(p); if (a == null && !AppPakete.TryGetValue(p[0], out a)) a = p[0];
            return da.Contains(a) ? a : null;
        }
        List<Installiertes> Entfernbar()
        {
            var l = new List<Installiertes>(aufDemPc);
            if (vorhandeneApps != null) foreach (var p in AlleProgramme.Where(IstInstalliert))
            {
                var app = AppPaket(p, vorhandeneApps);
                Datum d; if (app != null) l.Add(new Installiertes { Datum = appDaten.TryGetValue(app, out d) ? d : null, Name = p[1], App = app, Symbol = "p:" + p[0] });
            }
            return Installierte.Sortiert(l, neuesteZuerst);
        }

        // ---------- Posten ----------
        // Jede Art von Änderung erklärt sich selbst: „Was“ in einfachen Worten, „Details“ mit dem Technischen. Hier steht nur, was WUT wirklich tut.
        // Woher ein Programm kommt und wie es installiert wird. Gilt fürs Installieren und für Updates.
        static string Herkunft(string id)
        {
            if (Direkt.Ist(id)) return Direkt.Details(id);
            if (GitHub.Ist(id)) return Sprache.T("WUT downloads the latest installer from the program's GitHub project and checks it against the checksum from GitHub. The installer opens its own window.", "WUT lädt den neuesten Installer aus dem GitHub-Projekt des Programms und vergleicht ihn mit der Prüfsumme von GitHub. Der Installer öffnet ein eigenes Fenster.");
            return (Winget.Quelle(id) == "msstore" ? Sprache.T("WUT gets the latest version from the Microsoft Store, using WinGet from Microsoft.", "WUT holt die neueste Version mit WinGet von Microsoft aus dem Microsoft Store.") : Sprache.T("WUT gets the latest version with WinGet, Microsoft's package manager.", "WUT holt die neueste Version mit WinGet, der Paketverwaltung von Microsoft."))
                + Sprache.T(" It is installed in the background. Some programs still open their own window.", " Installiert wird im Hintergrund. Manche Programme öffnen trotzdem ein eigenes Fenster.");
        }
        static string Kennung(string id)
        {
            if (Direkt.Ist(id)) return Sprache.T("Download: ", "Download: ") + Direkt.Quellen[id].url + Sprache.T("\nSigned by: ", "\nSigniert von: ") + Direkt.Quellen[id].firma;
            if (!GitHub.Ist(id)) return Sprache.T("Package ID: ", "Paketkennung: ") + id + Sprache.T("\nSource: ", "\nQuelle: ") + (Winget.Quelle(id) == "msstore" ? "Microsoft Store (msstore)" : "WinGet (winget)");
            var g = GitHub.Gemerkt(id); return Sprache.T("Installer from ", "Installer von ") + "github.com/" + GitHub.Projekt(id) + (g == null ? "" : Sprache.T("\nLast known version: ", "\nZuletzt bekannte Version: ") + g.tag_name.TrimStart('v', 'V'));
        }
        internal static Posten PostenEntfernen(Installiertes p)
        {
            return new Posten { K = p.K, Name = () => p.Name, Art = () => Sprache.T("Uninstall program", "Programm deinstallieren"), VerlaufArt = () => Sprache.T("Program uninstalled", "Programm deinstalliert"), Tun = z => Installierte.Entferne(p, z),
                Was = () => p.App != null ? Sprache.T("The app is removed for all users. To get it back, you have to install it again.", "Die App wird für alle Benutzer entfernt. Zurück bekommst du sie nur, wenn du sie neu installierst.")
                    : Sprache.T("WUT starts the program's own uninstaller through WinGet. Some programs open their own window for this. To get the program back, you have to install it again.", "WUT startet über WinGet das eigene Deinstallationsprogramm. Manche Programme öffnen dafür ein eigenes Fenster. Zurück bekommst du das Programm nur, wenn du es neu installierst."),
                Details = () => ((p.App != null ? Sprache.T("App package ", "App-Paket ") + p.App + "\n" : "") + (string.IsNullOrEmpty(p.Version) ? "" : "Version " + p.Version + "\n") + (string.IsNullOrEmpty(p.Hersteller) ? "" : Sprache.T("Publisher: ", "Hersteller: ") + p.Hersteller + "\n") + (p.Datum == null ? "" : p.Datum.Text + "\n") + string.Join("\n", p.Arp)).TrimEnd('\n') };
        }
        internal static Posten PostenProgramm(string[] p)
        {
            var id = p[0];
            return new Posten { K = "p:" + id, Name = () => p[1], Ausfuhr = true, Art = () => Sprache.T("Install program", "Programm installieren"), VerlaufArt = () => Sprache.T("Program installed", "Programm installiert"), Tun = z => { if (GitHub.Ist(id)) GitHub.Installiere(id, z); else if (Direkt.Ist(id)) Direkt.Installiere(id, z); else Winget.Installiere(id, z); },
                Was = () => Eintrag.Text(p) + ". " + Herkunft(id), Details = () => Kennung(id), Seite = Direkt.Ist(id) ? () => Direkt.Seite(id) : (Func<string>)null };
        }
        // Manche Programme brauchen ein zweites. Das kommt zuerst in den Auftrag.
        void MerkeProgramm(string[] p)
        {
            var id = Eintrag.Zusatz(p); var dazu = id != null && !IstInstalliert(p) ? AlleProgramme.First(x => x[0] == id) : null;
            if (dazu != null && !IstInstalliert(dazu)) Merke(PostenProgramm(dazu));
            Merke(PostenProgramm(p));
        }
        internal static Posten PostenTweak(Tweak t)
        {
            var an = TweakKern.Aktiv(t);
            return new Posten { K = "t:" + t.id, Name = () => t.Name, Ausfuhr = !an, Art = () => an ? Sprache.T("Undo tweak", "Tweak rückgängig machen") : Sprache.T("Turn on tweak", "Tweak einschalten"), VerlaufArt = () => an ? Sprache.T("Tweak undone", "Tweak rückgängig gemacht") : Sprache.T("Tweak turned on", "Tweak eingeschaltet"), VerlaufSchluessel = "t:" + t.id, Neustart = t.neustart, Risiko = an ? 0 : t.risiko,
                Was = () => !an ? t.Text + Sprache.T(" You can undo this from the history.", " Über den Verlauf machst du das rückgängig.") : t.reg == null && t.dienste == null ? Sprache.T("Windows is set back with the command below.", "Windows wird mit dem Befehl unten zurückgestellt.") : Speicher.Hole(t.id) != null ? Sprache.T("Your previous values are restored from the backup.", "Deine bisherigen Werte werden aus der Sicherung wiederhergestellt.") : Sprache.T("The Windows defaults are set, because there is no backup of your previous values.", "Es werden die Standardwerte von Windows gesetzt, weil es keine Sicherung deiner bisherigen Werte gibt."),
                Details = () => TweakKern.Vorschau(t, !an), Tun = z => { if (an) TweakKern.Ausschalten(t); else TweakKern.Einschalten(t); } };
        }
        internal static Posten PostenApp(string[] a) { return new Posten { K = "a:" + a[0], Name = () => Eintrag.AppName(a), Ausfuhr = true, Art = () => Sprache.T("Remove Windows app for all users", "Windows-App für alle Benutzer entfernen"), VerlaufArt = () => Sprache.T("Windows app removed", "Windows-App entfernt"),
            Was = () => Eintrag.AppText(a) + ". " + Sprache.T("The app is removed for all users and no longer set up for new ones. You can get it back from the Microsoft Store.", "Die App wird für alle Benutzer entfernt und für neue nicht mehr eingerichtet. Über den Microsoft Store bekommst du sie zurück."), Details = () => Sprache.T("App package ", "App-Paket ") + a[0], Tun = z => WindowsApps.Entferne(a[0]) }; }
        internal static Posten PostenAutostart(AutostartEintrag e)
        {
            var an = !e.An;
            return new Posten { K = "s:" + e.Schluessel, Name = () => e.Anzeige, Art = () => an ? Sprache.T("Turn on startup", "Autostart einschalten") : Sprache.T("Turn off startup", "Autostart ausschalten"), VerlaufArt = () => an ? Sprache.T("Startup turned on", "Autostart eingeschaltet") : Sprache.T("Startup turned off", "Autostart ausgeschaltet"), VerlaufSchluessel = "s:" + e.Schluessel, Start = e,
                Was = () => an ? Sprache.T("The entry starts together with Windows again. You can turn it off at any time.", "Der Eintrag startet wieder zusammen mit Windows. Du kannst ihn jederzeit ausschalten.") : Sprache.T("The entry no longer starts together with Windows. The program stays installed and opens normally. You can turn it back on at any time.", "Der Eintrag startet nicht mehr zusammen mit Windows. Das Programm bleibt installiert und lässt sich normal öffnen. Du kannst ihn jederzeit wieder einschalten."),
                Details = () => e.Quelle() + ": " + StartBefehl(e.Befehl) + "\n" + (an ? Sprache.T("Off → On", "Aus → An") : Sprache.T("On → Off", "An → Aus")), Tun = z => Autostart.Setze(e, an) };
        }
        // Dieselbe Kennung wie beim Schalten: Beides zugleich geht nicht.
        internal static Posten PostenLoeschen(AutostartEintrag e)
        {
            var id = "start-" + Guid.NewGuid().ToString("N"); 
            return new Posten { K = "s:" + e.Schluessel, Loescht = true, Start = e, Name = () => e.Anzeige, Art = () => Sprache.T("Delete startup entry", "Autostart-Eintrag löschen"), VerlaufArt = () => Sprache.T("Startup entry deleted", "Autostart-Eintrag gelöscht"), VerlaufSchluessel = "l:" + id,
                Was = () => (e.Defekt ? Sprache.T("Only the broken startup entry is deleted. You can bring it back from the history.", "Nur der defekte Autostart-Eintrag wird gelöscht. Über den Verlauf bekommst du ihn zurück.") : Sprache.T("Only the startup entry is deleted, not the program. Turning it off is often enough. You can bring it back from the history.", "Nur der Autostart-Eintrag wird gelöscht, nicht das Programm. Ausschalten reicht oft. Über den Verlauf bekommst du ihn zurück.")),
                Details = () => (e.Grund == null ? "" : e.Grund() + "\n") + e.Quelle() + ": " + StartBefehl(e.Befehl), Tun = z => Autostart.Loesche(e, id) };
        }
        internal static Posten PostenZurueck(string id, AutostartSicherung s)
        {
            return new Posten { K = "r:" + id, Name = () => new AutostartEintrag { Name = s.Name }.Anzeige, Art = () => Sprache.T("Restore startup entry", "Autostart-Eintrag wiederherstellen"), VerlaufArt = () => Sprache.T("Startup entry restored", "Autostart-Eintrag wiederhergestellt"),
                Was = () => Sprache.T("The deleted entry comes back exactly as it was, turned on or off as before.", "Der gelöschte Eintrag kommt genau so zurück, wie er war, ein- oder ausgeschaltet wie vorher."), Details = () => (s.Pfad == null ? "" : s.Pfad + "\n") + StartBefehl(s.Befehl), Tun = z => Autostart.Hole(id) };
        }
        static string StartBefehl(string s) { return string.IsNullOrWhiteSpace(s) ? Sprache.T("(empty)", "(leer)") : s; }
        internal static Posten PostenUpdate(ProgrammUpdate u) { return new Posten { K = "v:" + u.Id, Name = () => u.Name, Art = () => Sprache.T("Update from " + u.Alt + " to " + u.Neu, "Von " + u.Alt + " auf " + u.Neu + " aktualisieren"), VerlaufArt = () => Sprache.T("Updated from " + u.Alt + " to " + u.Neu, "Aktualisiert von " + u.Alt + " auf " + u.Neu), Tun = z => { if (GitHub.Ist(u.Id)) GitHub.Installiere(u.Id, z); else Winget.Aktualisiere(u, z); },
            Was = () => Sprache.T("Version " + u.Alt + " is replaced with " + u.Neu + ". ", "Version " + u.Alt + " wird durch " + u.Neu + " ersetzt. ") + Herkunft(u.Id), Details = () => Kennung(u.Id) }; }
        internal static Posten PostenMuell(Muell m) { return new Posten { K = "c:" + m.Id, Name = m.Name, Art = () => Sprache.T("Delete, ", "Löschen, ") + Groesse(m.Groesse), VerlaufArt = () => Sprache.T("Deleted, about ", "Gelöscht, etwa ") + Groesse(m.Groesse), Risiko = m.Risiko, Tun = z => m.Loesche(),
            Was = () => m.Text() + ". " + Sprache.T("This frees about " + Groesse(m.Groesse) + ". Deleted files can't be brought back.", "Das gibt etwa " + Groesse(m.Groesse) + " frei. Gelöschte Dateien lassen sich nicht zurückholen."), Details = m.Ort }; }
        // Ein Modus für Windows Update. Was vorher galt, wird zuerst zurückgenommen.
        internal static Posten PostenModus(Tweak x, Tweak[] alle)
        {
            return new Posten
            {
                K = "u:" + x.id, Name = () => x.Name, Art = () => Sprache.T("Change Windows Update", "Windows Update umstellen"), VerlaufArt = () => Sprache.T("Windows Update changed", "Windows Update umgestellt"), Risiko = x.risiko,
                Was = () => x.Text + Sprache.T(" You can switch back at any time on the “Windows Update” page.", " Auf der Seite „Windows Update“ kannst du jederzeit wieder wechseln."),
                Details = () => string.Join("\n", alle.Where(u => u.id != x.id && TweakKern.Aktiv(u)).Select(u => TweakKern.Vorschau(u, false)).Concat(x.reg == null ? new string[0] : new[] { TweakKern.Vorschau(x, true) })),
                Tun = z => { foreach (var u in alle.Where(u => u.id != x.id && (TweakKern.Aktiv(u) || Speicher.Hole(u.id) != null))) TweakKern.Ausschalten(u); if (x.reg != null) TweakKern.Einschalten(x); }
            };
        }
        internal static Posten PostenWerkzeug(Werkzeug w) { return new Posten { K = "w:" + w.id, Name = () => w.Name, Art = () => w.Knopf,
            Was = () => (w.id.StartsWith("dns-") ? Sprache.T("Changes the DNS server of all connected network adapters. ", "Stellt den DNS-Server aller verbundenen Netzwerkadapter um. ") : "") + w.Text.TrimEnd('.') + ".", Risiko = w.risiko, Details = () => Sprache.Setze(w.befehl), Neustart = w.neustart ? "pc" : null, VerlaufArt = () => Sprache.T("Tool run", "Werkzeug ausgeführt"), Tun = z => Ausfuehrer.PowerShell(Sprache.Setze(w.befehl), z) }; }

        // ---------- Zeilen ----------
        internal static string Groesse(long b) { return b >= 1073741824 ? (b / 1073741824.0).ToString("0.0", Sprache.Kultur) + " GB" : Math.Round(b / 1048576.0) + " MB"; }

        void Kopf(string t, string u)
        {
            var h = Text(t, "Text", true); h.FontSize = Kompakt ? 18 : 25; h.Margin = new Thickness(0, 0, 0, 3); AutomationProperties.SetHeadingLevel(h, AutomationHeadingLevel.Level1);
            inhalt.Children.Add(h);
            if (u == null) return;
            var x = Text(u, "Leise"); x.MaxWidth = 720; x.HorizontalAlignment = HorizontalAlignment.Left; x.Margin = new Thickness(0, 0, 0, 14); inhalt.Children.Add(x);
        }

        // Steht über Seiten, auf denen ein Haken für Entfernen steht.
        void HinweisWeg(string s)
        {
            var i = new StackPanel(); i.Children.Add(Text(Sprache.T("This page uninstalls, it doesn't install.", "Hier wird deinstalliert, nicht installiert."), "Rot", true)); i.Children.Add(Text(s, "Text", false, "FsKlein"));
            var b = new Border { Child = i, BorderThickness = new Thickness(1), Padding = Kompakt ? new Thickness(10, 5, 10, 6) : new Thickness(16, 10, 16, 11), Margin = new Thickness(0, 0, 0, Kompakt ? 8 : 14) };
            Farbe(b, Border.BackgroundProperty, "RotZ"); Farbe(b, Border.BorderBrushProperty, "RotRand"); b.SetResourceReference(Border.CornerRadiusProperty, "R3"); inhalt.Children.Add(b);
        }

        UIElement Titel(string s)
        {
            var t = Text(s, "Text", true); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2);
            return Rahmen(t);
        }
        Border Rahmen(UIElement d) { return new Border { Child = d, Margin = new Thickness(0, Kompakt ? 14 : 22, 0, Kompakt ? 3 : 8) }; }
        // Hier hinein kommen die Zeilen einer Liste. Im Stil „technik“ liegen sie zusammen auf einer runden Fläche. Deren Innenabstand hält sie von den Ecken fern.
        StackPanel Liste(Panel p, double oben = 0)
        {
            var i = new StackPanel(); if (stil == "technik") p.Children.Add(Flaeche(i, oben)); else { i.Margin = new Thickness(0, oben, 0, 0); p.Children.Add(i); }
            return i;
        }
        Border Flaeche(UIElement x, double oben)
        {
            var b = new Border { Child = x, Padding = new Thickness(8, 8, 8, 8 - Luft), Margin = new Thickness(0, oben, 0, 0) };
            Farbe(b, Border.BackgroundProperty, "Fl"); b.SetResourceReference(Border.CornerRadiusProperty, "R3"); return b;
        }
        // Überschrift mit Liste. Bei „technik“ steht die Überschrift mit auf der Fläche.
        StackPanel Abschnitt(Panel p, string s)
        {
            if (stil != "technik") { p.Children.Add(Titel(s)); return Liste(p); }
            var i = Liste(p, 14); var t = Text(s, "Text", true); t.Margin = new Thickness(6, 4, 6, 9); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2); i.Children.Add(t); return i;
        }

        // Überschrift zum Auf- und Zuklappen. „gruppe“ ist der Schlüssel aus den Listen.
        // Beim Suchen ist immer alles offen.
        void Gruppe(StackPanel p, string gruppe, int anzahl, UIElement rechts, Action<StackPanel> fuelleSie)
        {
            var k = seite + "/" + gruppe; var name = Sprache.Name(gruppe); var auf = suche != "" || !zugeklappt.Contains(k);
            var t = Text(name, "Text", true);
            var z = Text(anzahl.ToString(), "Leise", false, "FsKlein"); z.Margin = new Thickness(8, 0, 0, 0); z.VerticalAlignment = VerticalAlignment.Center;
            var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(t); s.Children.Add(z);
            var b = new Aufklapper { Style = (Style)FindResource("Gruppe"), Content = s, IsChecked = auf, IsEnabled = suche == "", TabIndex = 0 }; AutomationProperties.SetName(b, name); AutomationProperties.SetHeadingLevel(b, AutomationHeadingLevel.Level2);
            var d = new DockPanel(); KeyboardNavigation.SetTabNavigation(d, KeyboardNavigationMode.Local); if (rechts != null && auf) { DockPanel.SetDock(rechts, Dock.Right); d.Children.Add(rechts); }
            d.Children.Add(b); var i = new StackPanel();
            // Bleibt neben dem Knopf kein Platz für die Überschrift, rückt er darunter.
            if (rechts != null) d.SizeChanged += (o, e) => { var unten = Eng && e.NewSize.Width - rechts.DesiredSize.Width < 230; DockPanel.SetDock(rechts, unten ? Dock.Bottom : Dock.Right); };
            if (stil == "technik") { d.Margin = new Thickness(6, 2, 0, 7); var h = Liste(p, 14); h.Children.Add(d); h.Children.Add(i); } else { p.Children.Add(Rahmen(d)); p.Children.Add(i); }
            if (auf) fuelleSie(i);
            b.Click += (o, e) =>
            {
                if (b.IsChecked == true) { zugeklappt.Remove(k); i.Children.Clear(); fuelleSie(i); } else { zugeklappt.Add(k); i.Children.Clear(); }
                if (rechts != null) { if (!d.Children.Contains(rechts)) { DockPanel.SetDock(rechts, Dock.Right); d.Children.Insert(0, rechts); } rechts.Visibility = b.IsChecked == true ? Visibility.Visible : Visibility.Collapsed; }
                MerkeGruppen();
            };
        }
        void MerkeGruppen() { if (merkeGruppen) Merker.Schreib(Einstellungen, "Eingeklappt", string.Join("|", zugeklappt)); }
        internal bool merkeGruppen = true;
        // Ein Knopf für alle Gruppen der Seite.
        Button AlleKlappen(IEnumerable<string> namen)
        {
            var l = namen.Select(n => seite + "/" + n).ToList(); Button b = null;
            b = Knopf("", () => { if (l.All(zugeklappt.Contains)) zugeklappt.ExceptWith(l); else zugeklappt.UnionWith(l); MerkeGruppen(); FuelleErgebnisse(); }); b.Tag = l;
            Action text = () => b.Content = l.All(zugeklappt.Contains) ? Sprache.T("Expand all", "Alle ausklappen") : Sprache.T("Collapse all", "Alle einklappen"); text();
            ergebnisseNeu = () => { text(); b.IsEnabled = suche == ""; };
            return b;
        }
        Action ergebnisseNeu;

        FrameworkElement Symbol(string k, string name)
        {
            var g = Kompakt ? 20.0 : 32.0; ImageSource b;
            if (bilder.TryGetValue(k, out b) && b != null)
            {
                var i = new StummesBild { Source = b, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
                // Schwarze Icons auf dunklem und weiße auf hellem Grund bekommen eine Fläche dahinter.
                double l; if (!helligkeit.TryGetValue(b, out l)) helligkeit[b] = l = Symbole.Helligkeit((System.Windows.Media.Imaging.BitmapSource)b);
                if (l < 0 || (Dunkel ? l > 55 : l < 225)) return i;
                i.Margin = new Thickness(0); i.Width = i.Height = g * .78;
                var u = new Border { Child = i, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), Background = Dunkel ? Brushes.White : new SolidColorBrush(C("#2b3038")), VerticalAlignment = VerticalAlignment.Center };
                u.SetResourceReference(Border.CornerRadiusProperty, Kompakt ? "R1" : "R2"); return u;
            }
            int h = 7; foreach (var c in name) h = unchecked(h * 31 + c); h = ((h % 360) + 360) % 360;
            var t = new StummerText { Text = name.Substring(0, 1).ToUpper(Sprache.Kultur), Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = g * .47, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var r = new Border { Child = t, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), Background = new SolidColorBrush(Farbton(h)), VerticalAlignment = VerticalAlignment.Center };
            r.SetResourceReference(Border.CornerRadiusProperty, Kompakt ? "R1" : "R2");
            return r;
        }
        static Color Farbton(double h)
        {
            Func<double, byte> f = n => { var k = (n + h / 30) % 12; return (byte)(255 * (.29 - .145 * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))); };
            return Color.FromRgb(f(0), f(8), f(4));
        }

        // Inhalt einer Zeile: Symbol, Name mit Marke, Beschreibung, rechts beliebige Elemente.
        FrameworkElement Zeile(FrameworkElement symbol, string name, string text, int risiko, bool block, params UIElement[] rechts)
        {
            return Zeile(symbol, name, text, risiko > 0 ? Marke(RisikoText(risiko), risiko) : null, block, rechts);
        }
        FrameworkElement Zeile(FrameworkElement symbol, string name, string text, Border m, bool block, params UIElement[] rechts)
        {
            var d = new DockPanel();
            if (symbol != null) d.Children.Add(symbol);
            var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var x in rechts) if (x != null) r.Children.Add(x);
            DockPanel.SetDock(r, Dock.Right); d.Children.Add(r);
            var kopf = new DockPanel { LastChildFill = false }; var n = Text(name, "Text", true);
            if (m != null) { DockPanel.SetDock(m, Dock.Right); kopf.LastChildFill = true; var g = new Grid { HorizontalAlignment = HorizontalAlignment.Left }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); Grid.SetColumn(m, 1); g.Children.Add(n); g.Children.Add(m); kopf.Children.Add(g); }
            else kopf.Children.Add(n);
            if (string.IsNullOrEmpty(text)) { d.Children.Add(kopf); Untereinander(d, r); return d; }
            var t = Text(text, "Leise", false, "FsKlein");
            if (Kompakt && !block)
            {
                // Die Beschreibung steht daneben. Passt sie nicht ganz hin, rutscht sie darunter, statt abgeschnitten zu werden.
                kopf.Margin = new Thickness(0, 0, 9, 0); var w = new WrapPanel { VerticalAlignment = VerticalAlignment.Center }; w.Children.Add(kopf); w.Children.Add(t);
                d.Children.Add(w);
            }
            else { var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(kopf); s.Children.Add(t); d.Children.Add(s); }
            d.Tag = t; Untereinander(d, r); return d;
        }
        // Bleibt neben Knöpfen kaum Platz für den Text, rücken sie darunter. Das kommt nur vor, wenn die eingestellte Größe den Bildschirm sprengt.
        void Untereinander(DockPanel d, StackPanel r)
        {
            if (r.Children.Count == 0) return;
            d.SizeChanged += (o, e) =>
            {
                var unten = Eng && e.NewSize.Width - r.DesiredSize.Width < 230; if (unten == (DockPanel.GetDock(r) == Dock.Bottom)) return;
                DockPanel.SetDock(r, unten ? Dock.Bottom : Dock.Right); r.HorizontalAlignment = unten ? HorizontalAlignment.Right : HorizontalAlignment.Stretch; r.Margin = new Thickness(0, unten ? 6 : 0, 0, 0);
            };
        }

        // „allein“: die einzige Zeile ihres Abschnitts. Bei „technik“ ist die Fläche darunter schon ihre Karte, ein zweiter Rahmen darin wäre doppelt.
        Border Karte(UIElement x, bool allein = false)
        {
            if (allein && stil == "technik") return new Border { Child = x, Padding = new Thickness(6, 0, 6, 5), Margin = new Thickness(0, 0, 0, Luft) };
            return new Border { Child = x, Style = (Style)FindResource("Zeile") };
        }

        // Rechts in der Zeile steht, was ein gesetzter Haken bedeutet. Der Platz dafür bleibt frei, damit nichts springt.
        // In schmalen Kacheln ist rechts kein Platz, dort steht es so lange anstelle der Beschreibung.
        CheckBox Haken(string k, string name, FrameworkElement zeile, Func<Posten> p, Action danach = null, bool kachel = false)
        {
            var weg = Entfernt(seite); var c = new CheckBox { Content = zeile, IsChecked = Vorgemerkt(k), Style = (Style)FindResource("ZeileHaken"), Tag = weg ? "weg" : null };
            AutomationProperties.SetName(c, name);
            var v = Text(weg ? Sprache.T("Will be removed", "Wird entfernt") : Sprache.T("Queued", "Vorgemerkt"), weg ? "Rot" : "Ak", true, "FsKlein"); var t = kachel ? zeile.Tag as TextBlock : null;
            StackPanel r = null;
            if (t == null) { v.Margin = new Thickness(12, 0, 0, 0); r = ((DockPanel)zeile).Children.OfType<StackPanel>().First(x => DockPanel.GetDock(x) == Dock.Right); r.Children.Insert(0, v); foreach (FrameworkElement x in r.Children) x.HorizontalAlignment = HorizontalAlignment.Right; }
            else { var e = (Panel)t.Parent; var i = e.Children.IndexOf(t); e.Children.RemoveAt(i); var g = new Grid(); g.Children.Add(t); g.Children.Add(v); v.VerticalAlignment = VerticalAlignment.Top; e.Children.Insert(i, g); }
            Action zeig = () =>
            {
                var an = c.IsChecked == true; v.Visibility = an ? Visibility.Visible : r != null && r.Orientation == Orientation.Vertical ? Visibility.Collapsed : Visibility.Hidden; if (t != null) t.Visibility = an ? Visibility.Hidden : Visibility.Visible;
                AutomationProperties.SetItemStatus(c, an ? v.Text : ""); AutomationProperties.SetHelpText(c, an ? v.Text : weg ? Sprache.T("Check to remove", "Zum Entfernen anhaken") : "");
            };
            // Im schmalen Fenster rückt es über das, was rechts steht, damit der Name genug Platz behält.
            if (r != null && r.Children.Count > 1) zeile.SizeChanged += (o, e) => { r.Orientation = e.NewSize.Width < 500 ? Orientation.Vertical : Orientation.Horizontal; zeig(); };
            zeig(); c.Click += (o, e) => { if (c.IsChecked == true) Merke(p()); else Entmerke(k); zeig(); if (danach != null) danach(); };
            return c;
        }

        // Graut den Inhalt einer Zeile aus. Was rechts steht, bleibt gut lesbar.
        static void Graue(FrameworkElement zeile) { foreach (FrameworkElement e in ((DockPanel)zeile).Children) if (DockPanel.GetDock(e) != Dock.Right) e.SetResourceReference(OpacityProperty, "Matt"); }

        UIElement Schaltzeile(string k, bool an, FrameworkElement symbol, string name, string text, int risiko, Func<Posten> p, UIElement extra = null)
        {
            var v = Text(Sprache.T("Queued", "Vorgemerkt"), "Ak", true, "FsKlein"); v.Margin = new Thickness(8, 0, 0, 0);
            var s = new CheckBox { Style = (Style)FindResource("Schalter"), IsChecked = an != Vorgemerkt(k), Margin = new Thickness(10, 0, 0, 0) };
            AutomationProperties.SetName(s, name);
            var b = Karte(Zeile(symbol, name, text, risiko, false, v, extra, s));
            Action zeig = () => { var w = Vorgemerkt(k); v.Visibility = w ? Visibility.Visible : Visibility.Hidden; b.Tag = w ? "an" : null; s.IsChecked = an != w; AutomationProperties.SetItemStatus(s, w ? v.Text : ""); AutomationProperties.SetHelpText(s, w ? v.Text : ""); };
            zeig(); s.Click += (o, e) => { if (Vorgemerkt(k)) Entmerke(k); else Merke(p()); zeig(); };
            return b;
        }

        Action startNeu; // frischt den Knopf „Defekte Einträge aufräumen“ auf
        // Eine Zeile im Autostart: Schalten und Löschen schließen sich aus. Was zum Löschen vorgemerkt ist, lässt sich nicht schalten.
        UIElement Startzeile(AutostartEintrag e)
        {
            var k = "s:" + e.Schluessel; var name = e.Anzeige + (e.Defekt ? Sprache.T(", broken", ", defekt") : "");
            // Beide Texte liegen übereinander, damit beim Wechsel nichts springt.
            var an = Text(Sprache.T("Queued", "Vorgemerkt"), "Ak", true, "FsKlein"); var weg = Text(Sprache.T("Will be deleted", "Wird gelöscht"), "Rot", true, "FsKlein"); an.HorizontalAlignment = weg.HorizontalAlignment = HorizontalAlignment.Right;
            var v = new Grid { Margin = new Thickness(12, 0, 0, 0) }; v.Children.Add(an); v.Children.Add(weg);
            var s = new CheckBox { Style = (Style)FindResource("Schalter"), Margin = new Thickness(10, 0, 0, 0) }; AutomationProperties.SetName(s, name);
            var l = Knopf("", () => { }, "LinkWeg"); l.MinWidth = Kompakt ? 70 : 78; l.HorizontalAlignment = HorizontalAlignment.Right;
            var tasten = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; tasten.Children.Add(l); tasten.Children.Add(s);
            var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; r.Children.Add(v); r.Children.Add(tasten);
            var text = (e.Grund == null ? "" : (e.Defekt ? "" : Sprache.T("Can't be checked: ", "Nicht prüfbar: ")) + e.Grund() + "\n") + e.Quelle() + ": " + StartBefehl(e.Befehl);
            var z = Zeile(Symbol(k, e.Anzeige), e.Anzeige, text, e.Defekt ? Marke(Sprache.T("Broken", "Defekt"), 1) : null, false, r); var b = Karte(z);
            Action zeig = () =>
            {
                var p = auftrag.FirstOrDefault(x => x.K == k); var loescht = p != null && p.Loescht; var stand = p == null ? "" : loescht ? weg.Text : an.Text;
                an.Visibility = p != null && !loescht ? Visibility.Visible : Visibility.Hidden; weg.Visibility = loescht ? Visibility.Visible : Visibility.Hidden; v.Visibility = p == null && r.Orientation == Orientation.Vertical ? Visibility.Collapsed : Visibility.Visible;
                b.Tag = p == null ? null : loescht ? "weg" : "an"; s.IsChecked = e.An != (p != null && !loescht); s.IsEnabled = !loescht && e.Name.Length > 0;
                l.Content = loescht ? Sprache.T("Keep", "Behalten") : Sprache.T("Delete", "Löschen"); AutomationProperties.SetName(l, loescht ? Sprache.T("Keep " + e.Anzeige, e.Anzeige + " behalten") : Sprache.T("Delete " + e.Anzeige, e.Anzeige + " löschen"));
                foreach (var c in new Control[] { s, l }) { AutomationProperties.SetItemStatus(c, stand); AutomationProperties.SetHelpText(c, stand != "" ? stand : e.Defekt ? e.Grund() : ""); }
            };
            z.SizeChanged += (o, x) => { r.Orientation = x.NewSize.Width < 560 ? Orientation.Vertical : Orientation.Horizontal; zeig(); };
            zeig(); s.Click += (o, x) => { if (Vorgemerkt(k)) Entmerke(k); else Merke(PostenAutostart(e)); zeig(); };
            l.Click += (o, x) => { var w = auftrag.Any(p => p.K == k && p.Loescht); Entmerke(k); if (!w) Merke(PostenLoeschen(e)); zeig(); if (startNeu != null) startNeu(); };
            return b;
        }

        Panel Gitter(IEnumerable<UIElement> l, double breite = 0)
        {
            // Rechts steht der Abstand der letzten Spalte über, damit alles mit dem Suchfeld abschließt.
            double a = Kompakt ? 6 : Luft; var rand = new Thickness(0, 0, -a, 0);
            if (Kompakt) { var k = GitterFrei(l, breite > 0 ? breite : 340, 1, 2); k.Margin = rand; foreach (FrameworkElement f in k.Children) f.Margin = new Thickness(0, 0, a, Luft); return k; }
            var g = new System.Windows.Controls.Primitives.UniformGrid { VerticalAlignment = VerticalAlignment.Top, Columns = 3, Margin = rand };
            foreach (var x in l) { g.Children.Add(x); var f = x as FrameworkElement; if (f != null) f.Margin = new Thickness(0, 0, a, a); }
            g.SizeChanged += (o, e) => { var n = Math.Max(1, (int)(e.NewSize.Width / (breite > 0 ? breite : 275))); if (breite > 0) n = Halbe(n); if (g.Columns != n) g.Columns = n; };
            return g;
        }

        // Kurze Auswahl aus acht Feldern: 8, 4, 2 oder 1 je Reihe, damit keins allein übrig bleibt.
        static int Halbe(int n) { return n >= 8 ? 8 : n >= 4 ? 4 : Math.Min(n, 2); }
        // Hier hat jede Zeile ihre eigene Höhe, damit eine lange Beschreibung nicht alle anderen streckt.
        static Panel GitterFrei(IEnumerable<UIElement> l, double breite, int mindestens, int zuerst)
        {
            var g = new Grid { VerticalAlignment = VerticalAlignment.Top };
            foreach (var x in l) { g.Children.Add(x); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); }
            Action<int> lege = n =>
            {
                if (g.ColumnDefinitions.Count == n) return;
                g.ColumnDefinitions.Clear(); for (int i = 0; i < n; i++) g.ColumnDefinitions.Add(new ColumnDefinition());
                for (int i = 0; i < g.Children.Count; i++) { Grid.SetColumn(g.Children[i], i % n); Grid.SetRow(g.Children[i], i / n); }
            };
            lege(zuerst); g.SizeChanged += (o, e) => { var n = Math.Max(mindestens, (int)(e.NewSize.Width / breite)); lege(breite < 200 ? Halbe(n) : n); };
            return g;
        }

        // Trennt Abschnitte innerhalb einer Kategorie.
        UIElement Strich() { var b = new Border { Height = 1, Margin = stil == "technik" ? new Thickness(6, 6, 6, 12) : new Thickness(0, 12 - Luft, 0, 12) }; Farbe(b, Border.BackgroundProperty, "Rand"); return b; }

        UIElement Leer(string s) { var t = Text(s, "Leise"); t.Margin = new Thickness(0, 10, 0, 10); return t; }

        // ---------- Suche ----------
        StackPanel ergebnisse; Action fuelle;
        void Suche(Action<StackPanel> f, params FrameworkElement[] knoepfe)
        {
            var d = new DockPanel(); KeyboardNavigation.SetTabNavigation(d, KeyboardNavigationMode.Local); if (!knoepfe.Any(b => b.Tag is List<string>)) ergebnisseNeu = null;
            // Neben den Knöpfen bleibt genug Platz zum Tippen, sonst rutschen sie unter das Suchfeld.
            var r = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right }; foreach (var b in knoepfe) r.Children.Add(b);
            DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); double breite = 0;
            d.SizeChanged += (o, e) =>
            {
                breite = Math.Max(breite, r.Children.Cast<UIElement>().Sum(x => x.DesiredSize.Width)); var eng = e.NewSize.Width - breite < 180;
                DockPanel.SetDock(r, eng ? Dock.Bottom : Dock.Right); foreach (FrameworkElement b in r.Children) b.Margin = new Thickness(8, eng ? 8 : 0, 0, 0);
            };
            var t = Feld(suche, Sprache.T("Search", "Suchen")); t.TabIndex = 0;
            var h = Text(Sprache.T("Search", "Suchen"), "Leise"); h.IsHitTestVisible = false; h.Margin = new Thickness(16, 0, 0, 0); h.Visibility = suche == "" ? Visibility.Visible : Visibility.Hidden;
            var g = new Grid(); g.Children.Add(t); g.Children.Add(h); d.Children.Add(g); inhalt.Children.Add(d);
            var p = new StackPanel(); inhalt.Children.Add(p); ergebnisse = p; fuelle = () => f(p);
            t.TextChanged += (o, e) => { suche = t.Text; h.Visibility = suche == "" ? Visibility.Visible : Visibility.Hidden; FuelleErgebnisse(); trefferUhr.Stop(); if (suche != "") trefferUhr.Start(); };
            FuelleErgebnisse();
        }
        // Wie viele Treffer es gibt, sagt das Vorleseprogramm erst, wenn die Eingabe kurz ruht.
        System.Windows.Threading.DispatcherTimer trefferUhr;
        void SagTreffer()
        {
            trefferUhr.Stop(); if (suche == "" || ergebnisse == null || !ergebnisse.IsLoaded) return;
            var n = Elemente(ergebnisse).Count(x => x.Style != null && (x.Style == FindResource("Zeile") || x.Style == FindResource("ZeileHaken"))); Zugang.Ansage(this, Sprache.Anzahl(n, "result", "results", "Treffer", "Treffer"));
        }
        static IEnumerable<FrameworkElement> Elemente(DependencyObject o) { foreach (var k in LogicalTreeHelper.GetChildren(o).OfType<FrameworkElement>()) { yield return k; foreach (var x in Elemente(k)) yield return x; } }
        void FuelleErgebnisse()
        {
            ergebnisse.Children.Clear(); fuelle(); if (ergebnisseNeu != null) ergebnisseNeu();
            if (ergebnisse.Children.Count == 0) ergebnisse.Children.Add(Leer(suche == "" ? Sprache.T("There is nothing here.", "Hier ist nichts vorhanden.") : Sprache.T("Nothing found for “" + suche + "”.", "Nichts gefunden für „" + suche + "“.")));
        }
        // Nach dem Laden: Fokus und Bildlauf bleiben, auch wenn Zeilen umziehen.
        internal void Erneuere()
        {
            var stand = rolle.VerticalOffset; var alt = System.Windows.Input.FocusManager.GetFocusedElement(this) as Control; if (alt != null && !ergebnisse.IsAncestorOf(alt)) alt = null;
            FuelleErgebnisse(); ergebnisse.UpdateLayout();
            var neu = alt == null ? null : Steuerelemente(ergebnisse).FirstOrDefault(x => x.GetType() == alt.GetType() && Benannt(x) == Benannt(alt) && x.IsEnabled); if (alt != null) (neu ?? Steuerelemente(ergebnisse).FirstOrDefault(x => x.Focusable && x.IsEnabled && x.IsVisible) ?? navHier).Focus();
            rolle.ScrollToVerticalOffset(stand);
        }
        static string Benannt(Control c) { var n = AutomationProperties.GetName(c); var i = c as ContentControl; return n != "" || i == null ? n : i.Content as string ?? ""; }
        static IEnumerable<Control> Steuerelemente(DependencyObject o)
        {
            foreach (var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { if (k is Control) yield return (Control)k; foreach (var x in Steuerelemente(k)) yield return x; }
        }
        bool Passt(params string[] t) { return Sprache.Kultur.CompareInfo.IndexOf(string.Join(" ", t), suche.Trim(), System.Globalization.CompareOptions.IgnoreCase) >= 0; }
        Button NeuVersuchen() { var b = Knopf(Sprache.T("Try again", "Neu versuchen"), () => LadeAlles(true)); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 4, 0, 8); return b; }
        bool Zustand(Panel p, string name, bool da, string wartet)
        {
            Exception f;
            if (ladefehler.TryGetValue(name, out f)) { p.Children.Add(Kasten(Sprache.T("Loading failed: ", "Laden fehlgeschlagen: ") + f.Message)); p.Children.Add(NeuVersuchen()); return false; }
            if (!da) { p.Children.Add(Leer(wartet)); wartetAuf = name; }
            return da;
        }

        // ---------- Seiten ----------
        void SeiteUebersicht()
        {
            Kopf(Seite("Übersicht"), null);
            if (neueVersion != null) { var u = Karte(Zeile(null, Sprache.T("Version " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " is here", "Version " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " ist da"), Sprache.T("You are using version ", "Du benutzt Version ") + laufend + ".", 0, true, Knopf(Sprache.T("Update now", "Jetzt aktualisieren"), () => { var y = Wechsle(neueVersion); }, "Haupt")), true); Liste(inhalt, 12).Children.Add(u); }
            if (Konto.Abweichend) inhalt.Children.Add(Kasten(Sprache.T("The program is running as “" + Environment.UserName + "”, but “" + Konto.Angemeldet() + "” is signed in. Personal settings would be changed in the wrong account.",
                "Das Programm läuft unter dem Konto „" + Environment.UserName + "“, angemeldet ist aber „" + Konto.Angemeldet() + "“. Persönliche Einstellungen würden im falschen Konto geändert.")));
            var k = new Border { Padding = new Thickness(19, 15, 5, 3), BorderThickness = new Thickness(1), Margin = new Thickness(0, 12, 0, 0) };
            Farbe(k, Border.BackgroundProperty, "Fl"); Farbe(k, Border.BorderBrushProperty, "KaRand"); k.SetResourceReference(Border.CornerRadiusProperty, "R3");
            inhalt.Children.Add(k);
            var warte = new StackPanel();
            if (!Zustand(warte, "Hardware", geraete != null, Sprache.T("Reading hardware …", "Hardware wird gelesen …"))) k.Child = warte;
            else
            {
                var g = new List<UIElement>();
                foreach (var x in geraete.Where(x => !x.Fehlt))
                {
                    var s = new StackPanel { Margin = new Thickness(0, 0, 14, 12) };
                    s.Children.Add(Text(x.Art(), "Leise", false, "FsKlein"));
                    var m = Text(x.Titel, stil == "technik" ? "Ak" : "Text", true); s.Children.Add(m);
                    if (x.Angaben() != "") s.Children.Add(Text(x.Angaben(), "Leise", false, "FsKlein"));
                    g.Add(s);
                }
                // Jede Zeile ist nur so hoch wie nötig, sonst bleibt unten eine leere Fläche.
                k.Child = GitterFrei(g, 215, 1, 4);
            }
            inhalt.Children.Add(Titel(Sprache.T("At a glance", "Auf einen Blick")));
            var l = new List<UIElement>();
            foreach (var n in new[] { "Programm-Updates", "Hardware", "Autostart", "Aufräumen", "Windows Update" })
            {
                var s = n; var i = Bild(Info[s].Icon, 22); Farbe(i, Shape.StrokeProperty, "Ak"); i.Margin = new Thickness(0, 0, 13, 0);
                var b = new Button { Content = Zeile(i, Seite(s), ladefehler.ContainsKey(s) ? Sprache.T("Loading failed", "Laden fehlgeschlagen") : Info[s].Kurz(), 0, true), Style = (Style)FindResource("Kachel"), HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(15, 12, 15, 12), VerticalAlignment = VerticalAlignment.Stretch };
                AutomationProperties.SetName(b, Seite(s) + ": " + Info[s].Kurz()); b.Click += (o, e) => Gehe(s); l.Add(b);
            }
            var gi = Gitter(l); gi.Margin = new Thickness(0, 0, -9, 0); foreach (FrameworkElement f in gi.Children) f.Margin = new Thickness(0, 0, 9, 9);
            inhalt.Children.Add(gi);
        }

        void SeiteProgramme()
        {
            Kopf(Seite("Programme"), Sprache.T("Check what you want to install. Installed programs are grayed out. You can remove them under “Uninstall”.", "Hake an, was du installieren möchtest. Installierte Programme sind ausgegraut. Entfernen kannst du sie unter „Deinstallieren“."));
            Suche(p =>
            {
                Exception f; if (ladefehler.TryGetValue("Programme", out f)) p.Children.Add(Kasten(Sprache.T("WinGet is not responding: ", "WinGet antwortet nicht: ") + f.Message));
                if (f != null) p.Children.Add(NeuVersuchen());
                if (f == null && installiert == null) p.Children.Add(Leer(Sprache.T("Still checking what is already installed …", "Es wird noch geprüft, was schon installiert ist …")));
                // Installierte stehen je Abschnitt hinten. Vorher gilt A bis Z, damit nur einmal umsortiert wird.
                var allesGeprueft = (installiert != null || f != null) && (vorhandeneApps != null || ladefehler.ContainsKey("Windows-Apps"));
                foreach (var g in programme)
                {
                    var l = g.Value.Where(x => Passt(x[1], Eintrag.Text(x))).ToList(); if (l.Count == 0) continue;
                    Button alle = null; var vc = l.Where(x => x[0].StartsWith("Microsoft.VCRedist") && !IstInstalliert(x)).ToList();
                    if (vc.Count > 1) alle = Knopf(Sprache.T("Queue all Visual C++ runtimes", "Alle Visual-C++-Runtimes vormerken"), () => { foreach (var x in vc) Merke(PostenProgramm(x)); Erneuere(); });
                    Gruppe(p, g.Key, l.Count, alle, i => { foreach (var teil in l.GroupBy(Eintrag.Abschnitt)) { if (i.Children.Count > 0) i.Children.Add(Strich()); i.Children.Add(Gitter(teil.OrderBy(x => allesGeprueft && IstInstalliert(x)).Select(x =>
                    {
                        var k = "p:" + x[0];
                        var fertig = IstInstalliert(x); UIElement da = null; if (fertig) { var t = Text(Sprache.T("Installed", "Installiert"), "Ak", true, "FsKlein"); t.Margin = new Thickness(8, 0, 0, 0); da = t; }
                        // Bei Installiertem wäre die Version irreführend: Auf dem PC kann eine andere sein.
                        var z = Zeile(Symbol(k, x[1]), x[1], Eintrag.Text(x) + (Direkt.Ist(x[0]) && !fertig ? ". " + Direkt.Stand(x[0]) : ""), 0, false, da);
                        var c = Haken(k, x[1] + (fertig ? Sprache.T(", installed", ", installiert") : ""), z, () => PostenProgramm(x), () => { if (Eintrag.Zusatz(x) != null && Vorgemerkt(k)) { Entmerke(k); MerkeProgramm(x); Erneuere(); } }, true);
                        var geprueft = installiert != null && (Eintrag.Paket(x) == null || vorhandeneApps != null || ladefehler.ContainsKey("Windows-Apps"));
                        c.IsEnabled = geprueft && !fertig; if (!c.IsEnabled) Graue(z); return (UIElement)c;
                    }))); } });
                }
            }, ProfilKnoepfe(programme.Keys));
        }

        Button[] ProfilKnoepfe(IEnumerable<string> gruppen) { return new[] { AlleKlappen(gruppen), Knopf(Sprache.T("Load profile", "Profil laden"), () => { var x = ProfilLaden(); }), Knopf(Sprache.T("Import", "Importieren"), Importieren), Knopf(Sprache.T("Export", "Exportieren"), Exportieren) }; }

        async Task ProfilLaden()
        {
            var s = new StackPanel(); string wahl = null;
            foreach (var p in profile)
            {
                var q = p; var namen = q.Value.Select(NameVon).Where(x => x != null);
                var b = new Button { Content = Zeile(null, Sprache.Name(q.Key), string.Join(", ", namen), 0, true), Style = (Style)FindResource("Option"), HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 9, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
                AutomationProperties.SetName(b, Sprache.Name(q.Key)); b.Click += (o, e) => { wahl = q.Key; abbrechen(); }; s.Children.Add(b);
            }
            var frage = Frage(Sprache.T("Load profile", "Profil laden"), s, null); FokusAuf(s.Children[0]); await frage;
            if (wahl != null) Vormerken(profile[wahl], Sprache.T("Profile “" + Sprache.Name(wahl) + "”", "Profil „" + Sprache.Name(wahl) + "“"));
        }
        string NameVon(string k)
        {
            var id = k.Substring(2);
            if (k.StartsWith("t:")) return AlleTweaks.Where(t => t.id == id).Select(t => t.Name).FirstOrDefault();
            if (k.StartsWith("p:")) return AlleProgramme.Where(p => p[0] == id).Select(p => p[1]).FirstOrDefault();
            return k.StartsWith("a:") ? apps.Where(a => a[0] == id).Select(Eintrag.AppName).FirstOrDefault() : null;
        }
        // Merkt nur vor, was noch fehlt. Unbekannte Einträge werden übergangen.
        internal void Vormerken(IEnumerable<string> l, string quelle)
        {
            if (installiert == null || vorhandeneApps == null) { Melde(Sprache.T("Please wait a moment, the program list is still loading.", "Bitte warte kurz, die Programmliste wird noch geladen.")); return; }
            int neu = 0, fremd = 0;
            foreach (var k in l.Select(Direkt.Heutige).Distinct())
            {
                if (k == null || k.Length < 3 || NameVon(k) == null) { fremd++; continue; }
                var id = k.Substring(2); Posten p = null;
                if (k[0] == 't') { var t = AlleTweaks.First(x => x.id == id); if (!TweakKern.Aktiv(t)) p = PostenTweak(t); }
                else if (k[0] == 'p') { var x = AlleProgramme.First(y => y[0] == id); if (!IstInstalliert(x)) p = PostenProgramm(x); }
                else if (vorhandeneApps.Contains(id)) p = PostenApp(apps.First(x => x[0] == id));
                if (p != null && !Vorgemerkt(p.K)) { Merke(p); neu++; }
            }
            Zeichne();
            Melde(quelle + ": " + Zahl(neu) + Sprache.T(" queued.", " vorgemerkt.") + (fremd > 0 ? " " + Sprache.Anzahl(fremd, "unknown entry skipped.", "unknown entries skipped.", "unbekannter Eintrag übergangen.", "unbekannte Einträge übergangen.") : ""));
        }
        // Das Feld „programm“ wird nicht geprüft, damit auch Dateien unter dem früheren Namen gelten.
        internal static List<string> LiesAuswahl(string json)
        {
            var a = Json.Lies<Auswahl>(json);
            if (a == null || a.auswahl == null) throw new InvalidDataException();
            return a.auswahl;
        }
        void Importieren()
        {
            var d = new OpenFileDialog { Filter = Sprache.T("Selection (*.json)|*.json", "Auswahl (*.json)|*.json"), Title = Sprache.T("Import selection", "Auswahl importieren") };
            if (d.ShowDialog(this) != true) return;
            try
            {
                if (new FileInfo(d.FileName).Length > 1000000) throw new InvalidDataException();
                Vormerken(LiesAuswahl(File.ReadAllText(d.FileName, Encoding.UTF8)), Sprache.T("Import", "Import"));
            }
            catch (Exception x) { Protokoll.Schreib("Import: " + x); Melde(Sprache.T("This file contains no readable selection.", "Diese Datei enthält keine lesbare Auswahl.")); }
        }
        internal List<string> Ausfuhr() { return auftrag.Where(p => p.Ausfuhr).Select(p => p.K).ToList(); }
        void Exportieren()
        {
            var l = Ausfuhr();
            if (l.Count == 0) { Melde(Sprache.T("Queue programs, tweaks, or apps first. They will then be saved.", "Merke zuerst Programme, Tweaks oder Apps vor. Sie werden dann gespeichert.")); return; }
            var d = new SaveFileDialog { Filter = Sprache.T("Selection (*.json)|*.json", "Auswahl (*.json)|*.json"), FileName = Sprache.T("Selection ", "Auswahl ") + Zeit.Datum(DateTime.Now) + ".json", Title = Sprache.T("Export selection", "Auswahl exportieren") };
            if (d.ShowDialog(this) != true) return;
            try { File.WriteAllText(d.FileName, Json.Schreib(new Auswahl { programm = Projekt.Name, version = 1, auswahl = l }), Encoding.UTF8); Melde(Sprache.Anzahl(l.Count, "entry saved.", "entries saved.", "Eintrag gespeichert.", "Einträge gespeichert.")); }
            catch (Exception x) { Protokoll.Schreib("Export: " + x); Melde(Sprache.T("Saving failed: ", "Speichern fehlgeschlagen: ") + x.Message); }
        }

        void SeiteDeinstallieren()
        {
            Kopf(Seite("Deinstallieren"), Sprache.T("All programs on this PC. Check what you want to remove. You can find preinstalled apps under “Windows apps”.", "Alle Programme auf diesem PC. Hake an, was weg soll. Vorinstallierte Apps findest du unter „Windows-Apps“."));
            HinweisWeg(Sprache.T("Checked programs are removed from this PC. To get one back, you have to install it again.", "Angehakte Programme werden von diesem PC entfernt. Zurück bekommst du sie nur, wenn du sie neu installierst."));
            Suche(p =>
            {
                if (!Zustand(p, "Deinstallieren", aufDemPc != null, Sprache.T("Reading installed programs …", "Installierte Programme werden gelesen …"))) return;
                var l = Entfernbar().Where(y => Passt(y.Name, y.Version)).ToList(); if (l.Count == 0) return;
                var i = Liste(p, Kompakt ? 8 : 14);
                foreach (var y in l)
                {
                    var x = y; var v = Text(x.Fest ? Sprache.T("Can't be removed", "Nicht entfernbar") : x.Version ?? "", stil == "technik" && !x.Fest ? "Ak" : "Leise", false, "FsKlein"); v.Margin = new Thickness(12, 0, 0, 0);
                    var am = x.Datum == null ? null : x.Datum.Text;
                    var z = Zeile(Symbol(x.Symbol ?? x.K, x.Name), x.Name, am, 0, false, v); var c = Haken(x.K, (x.Name + " " + x.Version).Trim() + (am == null ? "" : ", " + am), z, () => PostenEntfernen(x));
                    if (x.Fest) { c.IsEnabled = false; Graue(z); } i.Children.Add(c);
                }
            }, Sortierwahl());
        }
        // Neben dem Suchfeld. Nur die Liste wird neu gefüllt: Suche, Vorgemerktes und Fokus bleiben.
        FrameworkElement Sortierwahl()
        {
            var t = Text(Sprache.T("Sort by", "Sortieren"), "Leise", false, "FsKlein"); var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; s.Children.Add(t);
            Func<string, string, bool, Seitenknopf> wahl = (text, name, neueste) =>
            {
                var k = new Seitenknopf { Content = text, Style = (Style)FindResource("Wahl"), Margin = new Thickness(8, 0, 0, 0), Offen = neuesteZuerst == neueste }; AutomationProperties.SetName(k, name); s.Children.Add(k); return k;
            };
            var a = wahl(Sprache.T("Name", "Name"), Sprache.T("Sort by name", "Nach Name sortieren"), false); var n = wahl(Sprache.T("Newest first", "Neueste zuerst"), Sprache.T("Sort by date, newest first", "Nach Datum sortieren, neueste zuerst"), true);
            Action<bool> stelle = neueste => { if (neuesteZuerst == neueste) return; neuesteZuerst = neueste; a.Offen = !neueste; n.Offen = neueste; Merker.Schreib(Einstellungen, "Reihenfolge", neueste ? "neueste" : "name"); FuelleErgebnisse(); };
            a.Click += (o, e) => stelle(false); n.Click += (o, e) => stelle(true); return s;
        }

        void SeiteUpdates()
        {
            Kopf(Seite("Programm-Updates"), Sprache.T("New versions of programs that WinGet knows or that come from GitHub.", "Neue Versionen für Programme, die WinGet kennt oder die von GitHub kommen."));
            if (!Zustand(inhalt, "Programm-Updates", updates != null, Sprache.T("Checking for updates …", "Es wird nach Updates gesucht …"))) return;
            foreach (var g in updatesOffen.GroupBy(x => x.Grund.Message)) inhalt.Children.Add(Kasten(Sprache.T("Not checked on GitHub: ", "Auf GitHub nicht geprüft: ") + string.Join(", ", g.Select(x => x.Name)) + ".\n" + g.Key));
            var neu = Knopf(Sprache.T("Check again", "Neu suchen"), () => LadeAlles(true));
            if (updates.Count == 0) { neu.Margin = new Thickness(0, 0, 0, 12); neu.HorizontalAlignment = HorizontalAlignment.Left; inhalt.Children.Add(neu); inhalt.Children.Add(Leer(updatesOffen.Count > 0 ? Sprache.T("All other programs are up to date.", "Sonst sind alle Programme auf dem neuesten Stand.") : Sprache.T("All programs are up to date.", "Alle Programme sind auf dem neuesten Stand."))); return; }
            var k = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            var alle = Knopf(Sprache.T("Select all", "Alle auswählen"), () => { foreach (var u in updates) Merke(PostenUpdate(u)); Zeichne(); }, "Haupt"); alle.Margin = new Thickness(0); k.Children.Add(alle);
            k.Children.Add(neu); inhalt.Children.Add(k);
            var liste = Liste(inhalt);
            foreach (var u in updates)
            {
                var x = u; var v = Text(x.Alt + " → " + x.Neu, stil == "technik" ? "Ak" : "Leise"); v.Margin = new Thickness(12, 0, 0, 0);
                liste.Children.Add(Haken("v:" + x.Id, x.Name, Zeile(Symbol("p:" + x.Id, x.Name), x.Name, null, 0, false, v), () => PostenUpdate(x)));
            }
        }

        void SeiteApps()
        {
            Kopf(Sprache.T("Remove Windows apps", "Windows-Apps entfernen"), Sprache.T("These apps came with Windows. Check what you want to remove.", "Diese Apps hat Windows mitgebracht. Hake an, was weg soll."));
            HinweisWeg(Sprache.T("Checked apps are removed for all users. You can get them back from the Microsoft Store.", "Angehakte Apps werden für alle Benutzer entfernt. Über den Microsoft Store bekommst du sie zurück."));
            Suche(p =>
            {
                if (!Zustand(p, "Windows-Apps", vorhandeneApps != null, Sprache.T("Looking for installed apps …", "Vorhandene Apps werden gesucht …"))) return;
                var l = apps.Where(a => vorhandeneApps.Contains(a[0]) && Passt(Eintrag.AppName(a), Eintrag.AppText(a))).ToList(); if (l.Count == 0) return;
                var g = Gitter(l.Select(a => (UIElement)Haken("a:" + a[0], Eintrag.AppName(a), Zeile(Symbol("a:" + a[0], Eintrag.AppName(a)), Eintrag.AppName(a), Eintrag.AppText(a), 0, false), () => PostenApp(a), null, true))); Liste(p, 14).Children.Add(g);
            });
        }

        void SeiteAutostart()
        {
            Kopf(Seite("Autostart"), Sprache.T("What starts together with Windows. Programs you turn off stay installed and open normally.", "Was zusammen mit Windows startet. Ausgeschaltete Programme bleiben installiert und lassen sich normal öffnen."));
            if (!Zustand(inhalt, "Autostart", autostartDa, Sprache.T("Reading startup entries …", "Autostart-Einträge werden gelesen …"))) return;
            startNeu = null; var defekt = autostart.Where(e => e.Defekt).ToList(); Func<AutostartEintrag, bool> loescht = e => auftrag.Any(p => p.Loescht && p.K == "s:" + e.Schluessel);
            if (defekt.Count > 0)
            {
                var alle = Knopf(Sprache.T("Clean up broken entries (" + defekt.Count + ")", "Defekte Einträge aufräumen (" + defekt.Count + ")"), () =>
                {
                    foreach (var e in defekt.Where(e => !loescht(e))) { Entmerke("s:" + e.Schluessel); Merke(PostenLoeschen(e)); }
                    Zeichne(); FokusAuf(popupAn);
                });
                alle.Margin = new Thickness(0, 0, 14, 0); startNeu = () => alle.IsEnabled = !defekt.All(loescht); startNeu();
                var t = Text(Sprache.T("Only queues them. They are deleted when you apply it.", "Merkt sie nur vor. Gelöscht wird erst beim Anwenden."), "Leise", false, "FsKlein");
                var d = new DockPanel { Margin = new Thickness(0, 0, 0, 12) }; d.Children.Add(alle); d.Children.Add(t); inhalt.Children.Add(d);
            }
            if (autostart.Count == 0) inhalt.Children.Add(Leer(Sprache.T("Nothing starts on its own.", "Es startet nichts von selbst.")));
            else { var i = Liste(inhalt); foreach (var e in autostart.OrderBy(x => !x.Defekt)) i.Children.Add(Startzeile(e)); }
        }

        void SeiteTweaks()
        {
            Kopf(Seite("Tweaks"), Sprache.T("What you switch is queued first and only changed when you apply it.", "Was du umlegst, wird erst vorgemerkt und beim Anwenden geändert."));
            Suche(p =>
            {
                foreach (var g in tweaks.Where(x => x.Key != "Windows Update"))
                {
                    var l = g.Value.Where(t => Passt(t.Name, t.Text)).ToList(); if (l.Count == 0) continue;
                    Gruppe(p, g.Key, l.Count, null, i => { foreach (var x in l)
                    {
                        var t = x; var an = TweakKern.Aktiv(t); var platz = new Border();
                        Action zeig = () => { platz.Child = offen.Contains(t.id) ? Kasten(TweakKern.Vorschau(t, !an)) : null; platz.Margin = platz.Child == null ? new Thickness(0) : new Thickness(0, 0, 0, Luft); };
                        var b = new Aufklapper { Content = "Details", Style = (Style)FindResource("LinkKlapp"), IsChecked = offen.Contains(t.id), Margin = new Thickness(8, 0, 0, 0) }; b.Click += (o, e) => { if (b.IsChecked == true) offen.Add(t.id); else offen.Remove(t.id); zeig(); }; AutomationProperties.SetName(b, Sprache.T("Details about ", "Details zu ") + t.Name);
                        i.Children.Add(Schaltzeile("t:" + t.id, an, null, t.Name, t.Text, t.risiko, () => PostenTweak(t), b)); i.Children.Add(platz); zeig();
                    } });
                }
            }, ProfilKnoepfe(tweaks.Keys.Where(x => x != "Windows Update")));
        }

        internal Tweak[] UpdateTweaks { get { return tweaks["Windows Update"]; } }
        static readonly Tweak UpdateStandard = new Tweak { id = "standard", name = new[] { "Default", "Standard" }, text = new[] { "Windows installs all updates as intended.", "Windows installiert alle Updates wie vorgesehen." } };
        Tweak UpdateModus() { return UpdateTweaks.Reverse().FirstOrDefault(TweakKern.Aktiv) ?? UpdateStandard; }
        void SeiteWindowsUpdate()
        {
            Kopf(Seite("Windows Update"), Sprache.T("Choose how your PC gets updates.", "Lege fest, wie dein PC Updates bekommt."));
            var jetzt = UpdateModus().id; var vor = auftrag.FirstOrDefault(p => p.K.StartsWith("u:")); var wahl = vor == null ? jetzt : vor.K.Substring(2);
            var liste = Liste(inhalt);
            foreach (var t in new[] { UpdateStandard }.Concat(UpdateTweaks))
            {
                var x = t; UIElement a = null; if (x.id == jetzt) { var s = Text(Sprache.T("Current", "Aktuell"), "Ak", true, "FsKlein"); s.Margin = new Thickness(12, 0, 0, 0); a = s; }
                var r = new RadioButton { Style = (Style)FindResource("ZeileWahl"), GroupName = "update", IsChecked = x.id == wahl, Content = Zeile(null, x.Name, x.Text, x.risiko, false, a) };
                AutomationProperties.SetName(r, x.Name); if (x.id == jetzt) AutomationProperties.SetItemStatus(r, Sprache.T("Current", "Aktuell"));
                r.Click += (o, e) =>
                {
                    auftrag.RemoveAll(p => p.K.StartsWith("u:"));
                    if (x.id != jetzt) auftrag.Add(PostenModus(x, UpdateTweaks));
                    ZeichneNav(); ZeichneUnten();
                };
                liste.Children.Add(r);
            }
        }

        void SeiteWerkzeuge()
        {
            Kopf(Seite("Werkzeuge"), Sprache.T("Single actions that start right after you confirm.", "Einzelne Aktionen, die nach einer Rückfrage sofort starten."));
            Suche(p =>
            {
                foreach (var g in werkzeuge)
                {
                    var l = g.Value.Where(w => Passt(w.Name, w.Text)).ToList(); if (l.Count == 0) continue;
                    Gruppe(p, g.Key, l.Count, null, i => { foreach (var x in l) { var w = x; var b = Knopf(w.Knopf, () => { var y = Starte(w); }); AutomationProperties.SetName(b, w.Name + ": " + w.Knopf); i.Children.Add(Karte(Zeile(null, w.Name, w.Text, w.risiko, false, b))); } });
                }
            }, AlleKlappen(werkzeuge.Keys));
        }
        async Task Starte(Werkzeug w)
        {
            if (w.starten != null)
            {
                if (w.starten.StartsWith("shell:")) { Ausfuehrer.Oeffne(w.starten); return; } // Ordner von Windows, zum Beispiel „Drucker“
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Ausfuehrer.System32(w.starten)) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception x) { Melde(Sprache.T("Could not be opened: ", "Ließ sich nicht öffnen: ") + x.Message); }
                return;
            }
            await Fuehre(new List<Posten> { PostenWerkzeug(w) }, true);
        }

        void SeiteAufraeumen()
        {
            Kopf(Seite("Aufräumen"), Sprache.T("Deleted items can't be brought back. Your own files and downloads stay untouched unless they are in the Recycle Bin.", "Gelöschtes lässt sich nicht zurückholen. Deine eigenen Dateien und Downloads bleiben unberührt, solange sie nicht im Papierkorb liegen."));
            if (!Zustand(inhalt, "Aufräumen", muellFertig, Sprache.T("Measuring disk space …", "Der Speicherplatz wird gemessen …"))) return;
            var l = muell.Where(m => m.Groesse > 0).ToList(); if (l.Count == 0) { inhalt.Children.Add(Leer(Sprache.T("There is nothing to clean up here.", "Hier gibt es nichts aufzuräumen."))); return; }
            var s = Text("", "Text", true); s.Margin = new Thickness(0, 14, 0, 0); AutomationProperties.SetLiveSetting(s, AutomationLiveSetting.Polite);
            Action summe = () => Zugang.Sag(s, Groesse(l.Where(m => Vorgemerkt("c:" + m.Id)).Sum(m => m.Groesse)) + Sprache.T(" selected", " ausgewählt"));
            var liste = Liste(inhalt);
            foreach (var x in l) { var m = x; var g = Text(Groesse(m.Groesse), stil == "technik" ? "Ak" : "Leise"); g.Margin = new Thickness(12, 0, 0, 0); liste.Children.Add(Haken("c:" + m.Id, m.Name(), Zeile(null, m.Name(), m.Text(), m.Risiko, false, g), () => PostenMuell(m), summe)); }
            summe(); inhalt.Children.Add(s);
        }

        void SeiteHardware()
        {
            Kopf(Seite("Hardware"), Sprache.T("What is inside your PC and which driver is installed. The buttons open the manufacturer's site in your browser.", "Was in deinem PC steckt und welcher Treiber installiert ist. Die Knöpfe öffnen die Seite des Herstellers im Browser."));
            Suche(p =>
            {
                if (!Zustand(p, "Hardware", geraete != null, Sprache.T("Reading hardware …", "Hardware wird gelesen …"))) return;
                foreach (var teil in new[] { true, false })
                {
                    var l = geraete.Where(g => g.Fehlt == teil && Passt(g.Art(), g.Titel, g.Angaben())).ToList(); if (l.Count == 0) continue;
                    var i = Abschnitt(p, teil ? Sprache.T("Without a driver", "Ohne Treiber") : Sprache.T("Detected devices", "Erkannte Geräte"));
                    foreach (var x in l)
                    {
                        var g = x; Button b = null;
                        if (g.Url != null) { b = Knopf(g.Fehlt ? Sprache.T("Search at Microsoft", "Bei Microsoft suchen") : (g.Laufwerk ? Sprache.T("Firmware from ", "Firmware bei ") : Sprache.T("Drivers from ", "Treiber bei ")) + g.Hersteller, () => Ausfuehrer.Oeffne(Sprache.Setze(g.Url))); AutomationProperties.SetName(b, b.Content + ", " + g.Titel); }
                        var t = string.Join("\n", new[] { g.Art() + (g.Angaben() == "" ? "" : ", " + g.Angaben()), g.Treiber == null ? null : g.Treiber() }.Where(s => !string.IsNullOrEmpty(s)));
                        i.Children.Add(Karte(Zeile(null, g.Titel, t, 0, true, g.Fehlt ? Marke(Sprache.T("Driver missing", "Treiber fehlt"), 1) : null, b)));
                    }
                }
            }, Knopf(Sprache.T("Copy all", "Alles kopieren"), () =>
            {
                if (geraete == null) return;
                try { Clipboard.SetText(string.Join(Environment.NewLine, geraete.Select(g => g.Art() + ": " + g.Titel + (g.Angaben() == "" ? "" : ", " + g.Angaben()) + (g.Treiber == null ? "" : ", " + g.Treiber())))); Melde(Sprache.T("All details copied.", "Alle Angaben sind kopiert.")); }
                catch (System.Runtime.InteropServices.COMException) { Melde(Sprache.T("The clipboard is busy. Please try again.", "Die Zwischenablage ist gerade belegt. Versuch es noch einmal.")); }
            }));
        }

        void SeiteVerlauf()
        {
            Kopf(Seite("Verlauf"), Sprache.T("Your previous values are backed up before every tweak. You can restore them here, and deleted startup entries too.", "Vor jedem Tweak werden deine bisherigen Werte gesichert. Hier stellst du sie wieder her, auch gelöschte Autostart-Einträge."));
            var l = Speicher.Verlauf(); if (l.Count == 0) { inhalt.Children.Add(Leer(Sprache.T("No changes yet.", "Noch keine Änderungen."))); return; }
            var i = Liste(inhalt);
            var gesehen = new HashSet<string>();
            foreach (var x in l)
            {
                var v = x; Button b = null; Func<Posten> zurueck = null;
                if (v.Schluessel != null && gesehen.Add(v.Schluessel))
                {
                    var id = v.Schluessel.Substring(2);
                    if (v.Schluessel.StartsWith("t:")) { var t = AlleTweaks.FirstOrDefault(y => y.id == id); if (t != null && TweakKern.Aktiv(t)) zurueck = () => PostenTweak(t); }
                    else if (v.Schluessel.StartsWith("l:")) { var s = Autostart.Gesichert(id); if (s != null) zurueck = () => PostenZurueck(id, s); }
                    else { var a = autostart.FirstOrDefault(y => y.Schluessel == id); if (a != null && !a.An) zurueck = () => PostenAutostart(a); }
                }
                if (zurueck != null) { b = Knopf(Sprache.T("Undo", "Rückgängig"), () => { var y = Fuehre(new List<Posten> { zurueck() }, true); }); AutomationProperties.SetName(b, Sprache.T("Undo: " + v.Name, v.Name + " rückgängig machen")); }
                i.Children.Add(Karte(Zeile(null, v.Name, v.Art + ", " + v.Zeit, 0, false, b)));
            }
        }

        void SeiteWiederherstellung()
        {
            Kopf(Seite("Wiederherstellung"), Sprache.T("A restore point remembers system files, settings, and installed programs. Your own files stay unchanged when you restore it.", "Ein Wiederherstellungspunkt merkt sich Systemdateien, Einstellungen und installierte Programme. Deine eigenen Dateien bleiben beim Laden unverändert."));
            var k = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) }; inhalt.Children.Add(k);
            if (!Wiederherstellung.SchutzAn)
            {
                var an = Knopf(Sprache.T("Turn on system protection", "Systemschutz einschalten"), () => { var y = PunktArbeit(Sprache.T("Turn on system protection", "Systemschutz einschalten"), Sprache.T("Turning on system protection …", "Der Systemschutz wird eingeschaltet …"), Wiederherstellung.SchutzEinschalten); }, "Haupt"); an.Margin = new Thickness(0); k.Children.Add(an);
                inhalt.Children.Add(Hinweis(Sprache.T("System protection is turned off, so Windows can't create new restore points.", "Der Systemschutz ist ausgeschaltet. Windows kann deshalb keine neuen Punkte anlegen.")));
            }
            else { var neu = Knopf(Sprache.T("Create restore point", "Punkt erstellen"), () => { var y = PunktErstellen(); }, "Haupt"); neu.Margin = new Thickness(0); k.Children.Add(neu); }
            if (!Zustand(inhalt, "Wiederherstellung", punkte != null, Sprache.T("Reading restore points …", "Wiederherstellungspunkte werden gelesen …"))) return;
            if (punkte.Count == 0) { inhalt.Children.Add(Leer(Sprache.T("There are no restore points yet.", "Es gibt noch keine Wiederherstellungspunkte."))); return; }
            var i = Liste(inhalt);
            foreach (var x in punkte)
            {
                var p = x; var zeit = Zeit.Voll(p.Zeitpunkt);
                var laden = Knopf(Sprache.T("Restore", "Laden"), () => { var y = PunktLaden(p, zeit); }); AutomationProperties.SetName(laden, Sprache.T("Restore " + p.Name + " from " + zeit, p.Name + " vom " + zeit + " laden"));
                var weg = Knopf(Sprache.T("Delete", "Löschen"), () => { var y = PunktLoeschen(p, zeit); }); AutomationProperties.SetName(weg, Sprache.T("Delete " + p.Name + " from " + zeit, p.Name + " vom " + zeit + " löschen"));
                i.Children.Add(Karte(Zeile(null, p.Name, zeit, 0, false, laden, weg)));
            }
        }
        async Task PunktArbeit(string titel, string text, Action tu)
        {
            var gut = await Warte(titel, text, z => tu()); LadeAlles();
            if (gut) Melde(titel + Sprache.T(": done.", ": erledigt."));
        }
        async Task PunktErstellen()
        {
            var t = Feld(Sprache.T("My restore point", "Eigener Punkt"), Sprache.T("Restore point name", "Name des Punktes")); t.MaxLength = 100; t.Margin = new Thickness(0, 6, 0, 0);
            var s = new StackPanel(); s.Children.Add(Text(Sprache.T("Name", "Name"))); s.Children.Add(t);
            var frage = Frage(Sprache.T("Create a restore point", "Wiederherstellungspunkt erstellen"), s, Sprache.T("Create", "Erstellen")); t.SelectAll(); FokusAuf(t);
            if (!await frage) return;
            var n = t.Text.Trim(); if (n == "") n = Sprache.T("My restore point", "Eigener Punkt");
            await PunktArbeit(Sprache.T("Create restore point", "Punkt erstellen"), Sprache.T("Creating the restore point …", "Der Wiederherstellungspunkt wird erstellt …"), () => Wiederherstellung.Erstelle(n));
        }
        async Task PunktLoeschen(Punkt p, string zeit)
        {
            if (!await Frage(Sprache.T("Delete restore point?", "Wiederherstellungspunkt löschen?"), Text(Sprache.T("“" + p.Name + "” from " + zeit + " will be deleted permanently. This can't be undone.", "„" + p.Name + "“ vom " + zeit + " wird endgültig gelöscht. Das lässt sich nicht rückgängig machen.")), Sprache.T("Delete", "Löschen"))) return;
            await PunktArbeit(Sprache.T("Delete restore point", "Punkt löschen"), Sprache.T("Deleting the restore point …", "Der Wiederherstellungspunkt wird gelöscht …"), () => Wiederherstellung.Loesche(p));
        }
        async Task PunktLaden(Punkt p, string zeit)
        {
            var s = new StackPanel(); s.Children.Add(Text(Sprache.T("Windows will be returned to the state of “" + p.Name + "” from " + zeit + ".", "Windows wird auf den Stand von „" + p.Name + "“ vom " + zeit + " zurückgesetzt.")));
            s.Children.Add(Hinweis(Sprache.T("Your PC will restart for this. Save all open files first.", "Der PC startet dafür neu. Speichere vorher alle offenen Dateien.")));
            s.Children.Add(Hinweis(Sprache.T("Programs, drivers, and tweaks added after that will be gone. Don't turn off your PC while this is running.", "Programme, Treiber und Tweaks, die danach dazukamen, sind dann wieder weg. Schalte den PC währenddessen nicht aus.")));
            if (!await Frage(Sprache.T("Restore to this point?", "Wiederherstellungspunkt laden?"), s, Sprache.T("Restore and restart", "Laden und neu starten"))) return;
            if (await Warte(Sprache.T("Restore", "Punkt laden"), Sprache.T("Preparing the restore …", "Die Wiederherstellung wird vorbereitet …"), z => Wiederherstellung.Lade(p))) Melde(Sprache.T("Your PC will restart in 15 seconds.", "Der PC startet in 15 Sekunden neu."));
        }

        // ---------- Eigene Updates ----------
        static bool SucheBeimStart { get { return Merker.Lies(Einstellungen, "UpdateSuche") != "aus"; } }
        async Task SucheUpdate(bool melden)
        {
            if (sucht) return;
            GitHub.Release gefunden = null; var fokus = FocusManager.GetFocusedElement(this) == suchen;
            sucht = true; updateStand = () => Sprache.T("Checking for updates …", "Es wird nach Updates gesucht …"); ZeichneUnten(); if (seite == "Einstellungen") Zeichne();
            try { neueVersion = gefunden = await Task.Run(() => Aktualisierung.Suche(melden)); var v = neueVersion == null ? null : Aktualisierung.LiesVersion(neueVersion.tag_name); updateStand = () => v == null ? Sprache.T("You have the latest version.", "Du hast die neueste Version.") : Sprache.T("Version " + v + " is available.", "Version " + v + " ist verfügbar."); geprueft = true; }
            // Ein Fehler verdeckt kein Update, das schon bekannt ist.
            catch (Exception x) { geprueft = false; neueVersion = neueVersion ?? Aktualisierung.Gemerkt(); Protokoll.Schreib(Sprache.T("Update check: ", "Update-Suche: ") + x); updateStand = () => x is InvalidOperationException ? x.Message : Sprache.T("The check failed: ", "Die Suche ist fehlgeschlagen: ") + x.Message; }
            sucht = false; ZeichneUnten();
            if (beschaeftigt) return;
            if (seite == "Einstellungen" || (seite == "Übersicht" && neueVersion != null)) Zeichne();
            // Der gesperrte Knopf hat den Fokus verloren. Er bekommt ihn zurück, wenn inzwischen nichts anderes ihn hat.
            if (fokus) { var hier = FocusManager.GetFocusedElement(this); if (hier == null || hier == this || hier == suchen) suchen.Focus(); }
            if (!melden) return;
            // Über einem offenen Dialog, auch einem von Windows, erscheint nur die kurze Meldung.
            if (gefunden == null || decke.Visibility == Visibility.Visible || ComponentDispatcher.IsThreadModal) Melde(updateStand());
            else if (await FrageWechsel(gefunden, true)) await Wechsle(gefunden, true);
        }
        // Update und ältere Version laufen über denselben Weg: frisch bei GitHub nachsehen, laden, Prüfsumme vergleichen, austauschen, neu starten.
        // „gefragt“: Der Nutzer hat schon zugestimmt.
        async Task Wechsle(GitHub.Release gewaehlt, bool gefragt = false)
        {
            if (beschaeftigt) return; if (isoHalt != null) { Melde(Sprache.T("Please stop the Windows download first. You can continue it afterwards.", "Bitte halte zuerst den Windows-Download an. Danach kannst du ihn fortsetzen.")); return; }
            var v = Aktualisierung.LiesVersion(gewaehlt.tag_name); var zurueck = v < laufend; GitHub.Release r = null;
            if (!await Warte(zurueck ? Sprache.T("Switch version", "Version wechseln") : Sprache.T("Update", "Update"), Sprache.T("Getting version " + v + " from GitHub …", "Version " + v + " wird bei GitHub abgefragt …"), z => r = holeVersion(gewaehlt.tag_name))) return;
            if (!gefragt && !await FrageWechsel(r, false)) return;
            if (await Warte(zurueck ? Sprache.T("Switch version", "Version wechseln") : Sprache.T("Update", "Update"), Sprache.T("Downloading version " + v + " …", "Version " + v + " wird geladen …"), z => installiere(r, z))) Close();
        }
        // „gefunden“: Die Frage kommt direkt nach der Suche.
        Task<bool> FrageWechsel(GitHub.Release r, bool gefunden)
        {
            var v = Aktualisierung.LiesVersion(r.tag_name); var zurueck = v < laufend; var s = new StackPanel();
            if (gefunden) { var t = Text(Sprache.T("You are using version ", "Du benutzt Version ") + laufend + ".", "Text", true); t.Margin = new Thickness(0, 0, 0, 8); s.Children.Add(t); }
            s.Children.Add(Text((zurueck ? Sprache.T("The older version", "Die ältere Version") : Sprache.T("The new version", "Die neue Version")) + Sprache.T(" is downloaded from GitHub, checked against its checksum, and replaces this file. The program then restarts.", " wird von GitHub geladen, mit der Prüfsumme verglichen und ersetzt diese Datei. Danach startet das Programm neu.")));
            if (zurueck) s.Children.Add(Hinweis(Sprache.T("Newer features will be missing. You will still be offered the update, but it won't be installed on its own.", "Neuere Funktionen fehlen dann. Das Update wird dir weiter angeboten, aber nicht von selbst installiert.")));
            if (auftrag.Count > 0) s.Children.Add(Hinweis(Zahl(auftrag.Count) + Sprache.T(" queued. The queue is lost when the program restarts.", " vorgemerkt. Der Auftrag geht beim Neustart verloren.")));
            if (!string.IsNullOrWhiteSpace(r.body)) s.Children.Add(Kasten(r.body.Length > 1500 ? r.body.Substring(0, 1500) + " …" : r.body.Trim()));
            if (gefunden) return Frage(Sprache.T("Version " + v + " is available", "Version " + v + " ist verfügbar"), s, Sprache.T("Install now", "Jetzt installieren"), Sprache.T("Later", "Später"));
            return Frage(zurueck ? Sprache.T("Switch to version " + v + "?", "Zu Version " + v + " wechseln?") : Sprache.T("Update to version " + v + "?", "Auf Version " + v + " aktualisieren?"), s, zurueck ? Sprache.T("Switch", "Wechseln") : Sprache.T("Update", "Aktualisieren"));
        }
        // Tests setzen erfundene Releases und eine andere laufende Version ein.
        internal Func<List<GitHub.Release>> holeReleases = Aktualisierung.Alle;
        internal Func<string, GitHub.Release> holeVersion = Aktualisierung.Hole;
        internal Action<GitHub.Release, Action<string>> installiere = Aktualisierung.Installiere;
        internal Version laufend = Aktualisierung.Jetzige;
        async Task AeltereVersion()
        {
            List<GitHub.Release> l = null; var frueher = false;
            if (!await Warte(Sprache.T("Older versions", "Ältere Versionen"), Sprache.T("Getting the versions from GitHub …", "Die Versionen werden von GitHub geholt …"), z => { var alle = holeReleases(); l = Aktualisierung.Aeltere(alle, laufend); frueher = Aktualisierung.GibtFruehere(alle); })) return;
            var s = new StackPanel(); GitHub.Release wahl = null; Button erster = null;
            if (l.Count == 0) s.Children.Add(Text(Sprache.T("There is no older version that can be downloaded with a checksum.", "Es gibt keine ältere Version, die sich mit Prüfsumme laden lässt.")));
            else { var h = Hinweis(Sprache.T("Older versions don't have newer features. You are using version ", "Ältere Versionen kennen neuere Funktionen nicht. Du benutzt Version ") + laufend + "."); ((FrameworkElement)h).Margin = new Thickness(0, 0, 0, 12); s.Children.Add(h); }
            foreach (var x in l)
            {
                var r = x; var name = "Version " + Aktualisierung.LiesVersion(r.tag_name); var d = Text(Aktualisierung.Datum(r), "Leise"); d.Margin = new Thickness(24, 0, 0, 0);
                var b = new Button { Content = Zeile(null, name, null, 0, true, d), Style = (Style)FindResource("Option"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(14, 9, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
                AutomationProperties.SetName(b, name + Sprache.T(" from ", " vom ") + Aktualisierung.Datum(r)); b.Click += (o, e) => { wahl = r; abbrechen(); }; s.Children.Add(b);
                erster = erster ?? b;
            }
            if (Lage.Art == Laufart.Portabel) s.Children.Add(Hinweis(Sprache.T("Only versions from " + Aktualisierung.ErstePortable + " are listed here. Earlier ones don't know the portable version and would save their data on this PC.",
                "Hier stehen nur Versionen ab " + Aktualisierung.ErstePortable + ". Frühere kennen die portable Art nicht und würden ihre Daten auf diesem PC ablegen.")));
            else if (frueher) s.Children.Add(Hinweis(Sprache.T("Versions before " + Aktualisierung.Erste + " were released under the old name “" + Projekt.FrueherName + "”. You can only download them manually from GitHub.",
                "Versionen vor " + Aktualisierung.Erste + " sind noch unter dem alten Namen „" + Projekt.FrueherName + "“ erschienen. Du kannst sie nur von Hand über GitHub laden.")));
            var frage = Frage(Sprache.T("Older version", "Ältere Version"), s, null, l.Count == 0 ? Sprache.T("Close", "Schließen") : Sprache.T("Cancel", "Abbrechen")); if (erster != null) FokusAuf(erster);
            await frage;
            if (wahl != null) await Wechsle(wahl);
        }

        void SeiteEinstellungen()
        {
            Kopf(Seite("Einstellungen"), Sprache.T("Applies right away and stays saved after you close the program.", "Gilt sofort und bleibt nach dem Schließen gespeichert."));
            var texte = new Dictionary<string, string> { { "technik", Sprache.T("Dark background with a strong accent color", "Dunkler Grund mit kräftiger Akzentfarbe") }, { "win", Sprache.T("Rounded cards like in Windows Settings", "Abgerundete Karten wie in den Windows-Einstellungen") }, { "kompakt", Sprache.T("More entries at a glance, hardly any color", "Mehr Einträge auf einen Blick, kaum Farbe") } };
            Func<string, string, string, bool, FrameworkElement, Action, RadioButton> wahl = (gruppe, n, t, an, sym, tu) =>
            {
                var r = new RadioButton { Style = (Style)FindResource("ZeileWahl"), GroupName = gruppe, IsChecked = an, Content = Zeile(sym, n, t, 0, false) };
                AutomationProperties.SetName(r, n); if (t != null) AutomationProperties.SetHelpText(r, t); r.Click += (o, e) => tu(); return r;
            };
            // Beide Sprachen stehen immer in ihrer eigenen Sprache da, damit jeder zurückfindet.
            Func<string, UIElement> dazu = s => { var t = Leer(s); if (stil == "technik") ((FrameworkElement)t).Margin = new Thickness(6, 0, 6, 9); return t; };
            Abschnitt(inhalt, "Language / Sprache").Children.Add(Gitter(new UIElement[] { wahl("sprache", "English", null, !Sprache.Deutsch, null, () => Sprich(false, true)), wahl("sprache", "Deutsch", null, Sprache.Deutsch, null, () => Sprich(true, true)) }));
            var i = Abschnitt(inhalt, Sprache.T("Style", "Stil"));
            foreach (var s in Stile) { var k = s.Key; i.Children.Add(wahl("stil", s.Value(), texte[k], stil == k, null, () => Stelle(k, null, null, true))); }
            var system = Zugang.Systemfarben() != null; var vonWindows = Sprache.T("Comes from the contrast theme in Windows.", "Kommt vom Kontrastdesign in Windows.");
            i = Abschnitt(inhalt, Sprache.T("Accent color", "Akzentfarbe"));
            if (system) i.Children.Add(dazu(vonWindows)); else if (Kompakt) i.Children.Add(dazu(Sprache.T("The compact style has no accent color.", "Der kompakte Stil kommt ohne Akzentfarbe aus.")));
            else i.Children.Add(Gitter(Akzente.Select(a =>
            {
                var k = a.Key; var f = new Ellipse { Width = 18, Height = 18, Fill = new SolidColorBrush(C((kontrast ? KontrastAkzente[k] : a.Value)[Dunkel ? 0 : 1])), Margin = new Thickness(0, 0, 10, 0) };
                return (UIElement)wahl("akzent", Sprache.T(a.Value[2], a.Value[3]), null, akzent == k, f, () => Stelle(null, k, null, true));
            })));
            i = Abschnitt(inhalt, Sprache.T("Brightness", "Helligkeit"));
            if (system) i.Children.Add(dazu(vonWindows)); else if (stil == "technik") i.Children.Add(dazu(Sprache.T("This style is always dark.", "Dieser Stil ist immer dunkel.")));
            else { i.Children.Add(wahl("hell", Sprache.T("Light", "Hell"), null, hell == "light", null, () => Stelle(null, null, "light", true))); i.Children.Add(wahl("hell", Sprache.T("Dark", "Dunkel"), null, hell == "dark", null, () => Stelle(null, null, "dark", true))); }
            Groessenwahl(wahl, dazu); Zugangswahl();
            i = Abschnitt(inhalt, Sprache.T("Updates", "Updates"));
            var knopf = neueVersion != null ? Knopf(Sprache.T("Update now", "Jetzt aktualisieren"), () => { var y = Wechsle(neueVersion); }, "Haupt") : Knopf(Sprache.T("Check for updates", "Nach Updates suchen"), () => { var y = SucheUpdate(true); });
            i.Children.Add(Karte(Zeile(null, "Version " + laufend, updateStand != null ? updateStand() : Sprache.T("New versions come from GitHub.", "Neue Versionen kommen von GitHub."), 0, true, knopf)));
            var auto = new CheckBox { Style = (Style)FindResource("Schalter"), IsChecked = SucheBeimStart }; AutomationProperties.SetName(auto, Sprache.T("Check for updates at startup", "Beim Start nach Updates suchen"));
            auto.Click += (o, e) => Merker.Schreib(Einstellungen, "UpdateSuche", auto.IsChecked == true ? "an" : "aus");
            i.Children.Add(Karte(Zeile(null, Sprache.T("Check for updates at startup", "Beim Start nach Updates suchen"), Sprache.T("Only asks GitHub for the latest version.", "Fragt nur die neueste Version bei GitHub ab."), 0, false, auto)));
            var ordner = Knopf(Sprache.T("Open folder", "Ordner öffnen"), () => oeffne(Lage.Ordner)); AutomationProperties.SetName(ordner, Sprache.T("Open the program folder", "Programmordner öffnen"));
            i = Abschnitt(inhalt, Sprache.T("About this copy", "Diese Kopie"));
            i.Children.Add(Karte(Zeile(null, Lage.ArtName, Lage.ArtText, 0, false, ordner)));
            i.Children.Add(Karte(Zeile(null, Sprache.T("Where the data is stored", "Wo die Daten liegen"), Lage.DatenText, 0, true)));
            inhalt.Children.Add(Hinweis(Sprache.T("WUT is a private project and is not affiliated with Microsoft. Windows is a trademark of Microsoft.", "WUT ist ein privates Projekt und gehört nicht zu Microsoft. Windows ist eine Marke von Microsoft.")));
            var protokolle = Knopf(Sprache.T("Open folder", "Ordner öffnen"), () => { Directory.CreateDirectory(Protokoll.Ordner); Ausfuehrer.Oeffne(Protokoll.Ordner); }); AutomationProperties.SetName(protokolle, Sprache.T("Open the logs folder", "Protokollordner öffnen"));
            Abschnitt(inhalt, Sprache.T("Logs", "Protokolle")).Children.Add(Karte(Zeile(null, Sprache.T("Logs", "Protokolle"), Protokoll.Ordner, 0, true, protokolle), true));
        }
    }
}
