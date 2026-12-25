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
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public class SeitenInfo { public string Icon, Kenn; public Func<string> Kurz; }
    public class Auswahl { public string programm; public int version; public List<string> auswahl; }

    public partial class Fenster
    {
        static readonly Dictionary<string, string[]> Gruppen = new Dictionary<string, string[]>
        {
            { "Programme", new[] { "Programme", "Deinstallieren", "Programm-Updates", "Windows-Apps", "Autostart" } },
            { "Windows", new[] { "Tweaks", "Windows Update", "Werkzeuge", "Aufräumen" } },
            { "Dein PC", new[] { "Hardware", "Verlauf", "Wiederherstellung", "Einstellungen" } }
        };
        Dictionary<string, SeitenInfo> info;
        Dictionary<string, SeitenInfo> Info
        {
            get
            {
                return info ?? (info = new Dictionary<string, SeitenInfo>
                {
                    { "Übersicht", new SeitenInfo { Icon = "M4 11 L12 4 20 11 V20 H4 Z" } },
                    { "Programme", new SeitenInfo { Kenn = "p:", Icon = "M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M17 14v6 M14 17h6" } },
                    { "Deinstallieren", new SeitenInfo { Kenn = "d:", Icon = "M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14.5 14.5l5 5 M19.5 14.5l-5 5" } },
                    { "Programm-Updates", new SeitenInfo { Kenn = "v:", Icon = "M20 11 A8 8 0 1 0 18 17 M20 5v6h-6", Kurz = () => updates == null ? "Wird gesucht …" : updates.Count == 0 ? "Alles aktuell" : updates.Count + " Updates verfügbar" } },
                    { "Windows-Apps", new SeitenInfo { Kenn = "a:", Icon = "M4 5h16v14H4z M4 9h16" } },
                    { "Autostart", new SeitenInfo { Kenn = "s:", Icon = "M12 3v9 M6.5 7 A8 8 0 1 0 17.5 7", Kurz = () => autostart.Count(x => x.An) + " Programme starten mit" } },
                    { "Tweaks", new SeitenInfo { Kenn = "t:", Icon = "M4 8h9 M17 8h3 M4 16h3 M11 16h9 M15 6v4 M9 14v4" } },
                    { "Windows Update", new SeitenInfo { Kenn = "u:", Icon = "M12 3 L19 6 V11 C19 16 16 19 12 21 8 19 5 16 5 11 V6 Z M9 12l2 2 4-4", Kurz = () => "Modus: " + UpdateModus() } },
                    { "Werkzeuge", new SeitenInfo { Icon = "M20 7 A4.5 4.5 0 0 1 14 12 L8 20 4 16 12 10 A4.5 4.5 0 0 1 17 4 L14.5 6.5 17.5 9.5 Z" } },
                    { "Aufräumen", new SeitenInfo { Kenn = "c:", Icon = "M5 7h14 M10 4h4 M7 7l1 13h8l1-13 M10 11v5 M14 11v5", Kurz = () => muellFertig ? Groesse(muell.Sum(x => x.Groesse)) + " löschbar" : "Wird gemessen …" } },
                    { "Hardware", new SeitenInfo { Icon = "M7 7h10v10H7z M10 3v4 M14 3v4 M10 17v4 M14 17v4 M3 10h4 M3 14h4 M17 10h4 M17 14h4", Kurz = () => { if (geraete == null) return "Wird gelesen …"; var n = geraete.Count(g => g.Fehlt); return n == 0 ? "Alle Geräte haben Treiber" : n == 1 ? "1 Gerät ohne Treiber" : n + " Geräte ohne Treiber"; } } },
                    { "Verlauf", new SeitenInfo { Icon = "M12 4 A8 8 0 1 0 12.01 4 Z M12 8v4l3 2" } },
                    { "Wiederherstellung", new SeitenInfo { Icon = "M4 13 A8 8 0 1 0 6 7 M4 5v5h5 M12 9v4l3 2" } },
                    { "Einstellungen", new SeitenInfo { Icon = "M12 9 A3 3 0 1 0 12.01 9 Z M12 3v3 M12 18v3 M3 12h3 M18 12h3 M5.6 5.6l2.1 2.1 M16.3 16.3l2.1 2.1 M18.4 5.6l-2.1 2.1 M7.7 16.3l-2.1 2.1" } }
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
                    { "Tweaks", SeiteTweaks }, { "Windows Update", SeiteWindowsUpdate }, { "Werkzeuge", SeiteWerkzeuge }, { "Aufräumen", SeiteAufraeumen },
                    { "Hardware", SeiteHardware }, { "Verlauf", SeiteVerlauf }, { "Wiederherstellung", SeiteWiederherstellung }, { "Einstellungen", SeiteEinstellungen }
                });
            }
        }
        public IEnumerable<string> SeitenNamen { get { return Seiten.Keys; } }
        public void Oeffne(string s) { Gehe(s); }
        internal void AllesAuf() { zugeklappt.Clear(); Zeichne(); }
        internal IEnumerable<string> OhneIcon() { return programme.Values.SelectMany(x => x).Where(p => !bilder.ContainsKey("p:" + p[0])).Select(p => p[1]).Concat(apps.Where(a => vorhandeneApps != null && vorhandeneApps.Contains(a[0]) && !bilder.ContainsKey("a:" + a[0])).Select(a => a[1])); }
        internal void OhneLadefehler() { ladefehler.Clear(); }

        // ---------- Daten ----------
        readonly Dictionary<string, string[][]> programme = AbisZ.Programme(Json.Lade<Dictionary<string, string[][]>>("programme.json"));
        readonly Dictionary<string, Tweak[]> tweaks = AbisZ.Gruppen(Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"), t => t.name, "Windows Update");
        readonly Dictionary<string, Werkzeug[]> werkzeuge = AbisZ.Gruppen(Json.Lade<Dictionary<string, Werkzeug[]>>("werkzeuge.json"), w => w.name);
        readonly string[][] apps = Json.Lade<string[][]>("windows-apps.json").OrderBy(a => a[1], AbisZ.Regel).ToArray();
        readonly Dictionary<string, string[]> profile = Json.Lade<Dictionary<string, string[]>>("profile.json");
        readonly Dictionary<string, string> iconQuellen = Json.Lade<Dictionary<string, string>>("icons.json");
        readonly HashSet<string> zugeklappt = new HashSet<string>((Registrierung.Lies(Einstellungen, "Eingeklappt") as string ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
        readonly HashSet<string> offen = new HashSet<string>();
        internal HashSet<string> installiert, vorhandeneApps;
        internal List<Installiertes> aufDemPc;
        internal List<ProgrammUpdate> updates; internal List<string> updatesOffen = new List<string>();
        List<AutostartEintrag> autostart = new List<AutostartEintrag>();
        List<Muell> muell = Aufraeumen.Liste();
        List<Geraet> geraete;
        internal List<Punkt> punkte;
        internal GitHub.Release neueVersion; string updateStand; bool updateGesucht, sucht; internal bool geprueft;
        bool muellFertig;
        readonly Dictionary<string, string> ladefehler = new Dictionary<string, string>();
        readonly Dictionary<ImageSource, double> helligkeit = new Dictionary<ImageSource, double>();
        readonly Dictionary<string, ImageSource> bilder = new Dictionary<string, ImageSource>();
        int runde;
        public bool Bereit { get { return ladezahl == 0; } }
        int ladezahl;

        void LadeAlles()
        {
            runde++; ladefehler.Clear(); Symbole.Vergiss();
            autostart = Autostart.Lies();
            muell = Aufraeumen.Liste(); muellFertig = false; installiert = null; aufDemPc = null; updates = null; punkte = null; vorhandeneApps = null;
            Zeichne();
            Lade("Programme", () => { var i = Winget.Installiert(); foreach (var p in AlleProgramme) if (Symbole.Installiert(p[1], !GitHub.Ist(p[0]))) i.Add(p[0]); return i; }, x => { installiert = x; Bereinige(); }, "Übersicht", "Deinstallieren");
            Lade("Deinstallieren", () => { var l = Installierte.Liste(Installierte.Alle()); return Tuple.Create(l, l.ToDictionary(p => p.K, p => Symbole.Lade(p.Icon))); },
                x => { aufDemPc = x.Item1; foreach (var b in x.Item2) if (b.Value != null) bilder[b.Key] = b.Value; Bereinige(); });
            Lade("Programm-Updates", () => { var offen = new List<string>(); var l = GitHubUpdates.Alle(AlleProgramme, offen); return Tuple.Create(l, l.ToDictionary(u => u, u => Symbole.Lade(Symbole.PfadFuer(u.Name.TrimEnd('…', ' ')))), offen); },
                x => { updates = x.Item1; updatesOffen = x.Item3; ImageSource b; foreach (var u in x.Item2) if (u.Value != null && !(bilder.TryGetValue("p:" + u.Key.Id, out b) && b != null)) bilder["p:" + u.Key.Id] = u.Value; }, "Übersicht");
            Lade("Windows-Apps", () => WindowsApps.Vorhanden(Admin()), x => { vorhandeneApps = x; Bereinige(); }, "Programme", "Deinstallieren");
            Lade("Aufräumen", () => { foreach (var m in muell) m.Groesse = m.Messe(); return true; }, x => muellFertig = true, "Übersicht");
            Lade("Wiederherstellung", Wiederherstellung.Liste, x => punkte = x);
            if (!updateGesucht && SucheBeimStart) { updateGesucht = true; var y = SucheUpdate(false); }
            if (geraete == null) Lade("Hardware", Hardware.Lies, x => geraete = x, "Übersicht");
            Lade("Icons", () =>
            {
                var d = new Dictionary<string, ImageSource>();
                foreach (var p in programme.Values.SelectMany(x => x)) d["p:" + p[0]] = Symbole.Lade(Symbole.PfadFuer(p[1]));
                foreach (var a in autostart) d["s:" + a.Schluessel] = Symbole.Lade(Environment.ExpandEnvironmentVariables(a.Exe));
                foreach (var a in apps) d["a:" + a[0]] = Symbole.App(a[0]);
                return d;
            }, x => { foreach (var k in x) if (k.Value != null) bilder[k.Key] = k.Value; LadeNetzIcons(); }, "Programme", "Autostart", "Windows-Apps");
        }
        // Vorgemerktes, das sich inzwischen erledigt hat, fällt aus dem Auftrag.
        void Bereinige()
        {
            var da = new HashSet<string>(AlleProgramme.Where(IstInstalliert).Select(p => "p:" + p[0]));
            var weg = aufDemPc == null || vorhandeneApps == null ? null : new HashSet<string>(Entfernbar().Select(p => p.K));
            if (auftrag.RemoveAll(p => da.Contains(p.K) || (weg != null && p.K.StartsWith("d:") && !weg.Contains(p.K))) > 0) { ZeichneNav(); ZeichneUnten(); }
        }
        // Was auf diesem PC kein Icon hat, bekommt eins aus dem Internet.
        void LadeNetzIcons()
        {
            var fehlt = iconQuellen.Where(x => !bilder.ContainsKey("p:" + x.Key)).ToList(); if (fehlt.Count == 0) return;
            Lade("Icons aus dem Internet", () => Symbole.Netz(fehlt.Select(x => x.Value)), d => { ImageSource b; foreach (var x in fehlt) if (d.TryGetValue(x.Value, out b)) bilder["p:" + x.Key] = b; }, "Programme", "Programm-Updates");
        }
        static bool Admin() { using (var i = System.Security.Principal.WindowsIdentity.GetCurrent()) return new System.Security.Principal.WindowsPrincipal(i).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); }

        async void Lade<T>(string name, Func<T> hole, Action<T> setze, params string[] auch)
        {
            var r = runde; ladezahl++;
            try { var x = await Task.Run(hole); if (r == runde) setze(x); }
            catch (Exception x) { Protokoll.Schreib("Laden " + name + ": " + x); if (r == runde) ladefehler[name] = x.Message; }
            finally { ladezahl--; }
            // Während jemand tippt, nicht dazwischen neu zeichnen: nur die Ergebnisse erneuern.
            if (r != runde || beschaeftigt || (seite != name && !auch.Contains(seite))) return;
            if (ergebnisse != null && ergebnisse.IsLoaded) Erneuere(); else Zeichne();
        }

        IEnumerable<Tweak> AlleTweaks { get { return tweaks.Values.SelectMany(x => x); } }
        IEnumerable<string[]> AlleProgramme { get { return programme.Values.SelectMany(x => x).Where(p => !IstSeite(p)); } }
        static bool IstSeite(string[] p) { return p[0].StartsWith("https://"); }
        bool IstInstalliert(string[] p) { return p.Length > 3 && p[3] != null ? vorhandeneApps != null && vorhandeneApps.Contains(p[3]) : installiert != null && installiert.Contains(p[0]); }

        // Programme aus den Uninstall-Schlüsseln, dazu die aus der eigenen Liste, die als Appx-Paket installiert sind (Xbox zum Beispiel).
        // Das Paket steht fest in der Liste, heißt wie die Kennung oder steht hier. Der Anzeigename allein könnte ein fremdes Paket treffen.
        static readonly Dictionary<string, string> AppPakete = new Dictionary<string, string> { { "Anthropic.Claude", "Claude" } };
        internal static string AppPaket(string[] p, ICollection<string> da)
        {
            string a; if (p.Length > 3 && p[3] != null) a = p[3]; else if (!AppPakete.TryGetValue(p[0], out a)) a = p[0];
            return da.Contains(a) ? a : null;
        }
        List<Installiertes> Entfernbar()
        {
            var l = new List<Installiertes>(aufDemPc);
            if (vorhandeneApps != null) foreach (var p in AlleProgramme.Where(IstInstalliert))
            {
                var app = AppPaket(p, vorhandeneApps);
                if (app != null) l.Add(new Installiertes { Name = p[1], App = app, Symbol = "p:" + p[0] });
            }
            return l.OrderBy(p => p.Name, AbisZ.Regel).ToList();
        }

        // ---------- Posten ----------
        Posten PostenEntfernen(Installiertes p)
        {
            return new Posten { K = p.K, Name = p.Name, Art = "Programm deinstallieren", VerlaufArt = "Programm deinstalliert", Tun = z => Installierte.Entferne(p, z),
                Details = () => p.App != null ? "App-Paket " + p.App + "\nWird für alle Benutzer entfernt." : (string.IsNullOrEmpty(p.Version) ? "" : "Version " + p.Version + "\n") + (string.IsNullOrEmpty(p.Hersteller) ? "" : "Hersteller: " + p.Hersteller + "\n") + string.Join("\n", p.Arp) + "\nManche Programme öffnen dafür ein eigenes Fenster." };
        }
        Posten PostenProgramm(string[] p)
        {
            var id = p[0];
            return new Posten { K = "p:" + id, Name = p[1], Art = "Programm installieren", VerlaufArt = "Programm installiert", Tun = z => { if (GitHub.Ist(id)) GitHub.Installiere(id, z); else Winget.Installiere(id, z); }, Details = GitHubDetails(id) };
        }
        static Func<string> GitHubDetails(string id) { return !GitHub.Ist(id) ? (Func<string>)null : () => "Installer von github.com/" + GitHub.Projekt(id) + "\nWird mit der Prüfsumme von GitHub verglichen und öffnet ein eigenes Fenster."; }
        // Manche Programme brauchen ein zweites. Das kommt zuerst in den Auftrag.
        void MerkeProgramm(string[] p)
        {
            var dazu = p.Length > 4 && p[4] != null && !IstInstalliert(p) ? AlleProgramme.First(x => x[0] == p[4]) : null;
            if (dazu != null && !IstInstalliert(dazu)) Merke(PostenProgramm(dazu));
            Merke(PostenProgramm(p));
        }
        Posten PostenTweak(Tweak t)
        {
            var an = TweakKern.Aktiv(t);
            return new Posten { K = "t:" + t.id, Name = t.name, Art = an ? "Tweak rückgängig machen" : "Tweak einschalten", VerlaufArt = an ? "Tweak rückgängig gemacht" : "Tweak eingeschaltet", VerlaufSchluessel = "t:" + t.id, Neustart = t.neustart, Risiko = an ? 0 : t.risiko, Details = () => TweakKern.Vorschau(t, !an), Tun = z => { if (an) TweakKern.Ausschalten(t); else TweakKern.Einschalten(t); } };
        }
        Posten PostenApp(string[] a) { return new Posten { K = "a:" + a[0], Name = a[1], Art = "Windows-App für alle Benutzer entfernen", VerlaufArt = "Windows-App entfernt", Tun = z => WindowsApps.Entferne(a[0]) }; }
        Posten PostenAutostart(AutostartEintrag e)
        {
            var an = !e.An;
            return new Posten { K = "s:" + e.Schluessel, Name = e.Name, Art = an ? "Autostart einschalten" : "Autostart ausschalten", VerlaufArt = an ? "Autostart eingeschaltet" : "Autostart ausgeschaltet", VerlaufSchluessel = "s:" + e.Schluessel, Details = () => e.Quelle + ": " + e.Befehl + "\n" + (an ? "Aus → An" : "An → Aus"), Tun = z => Autostart.Setze(e, an) };
        }
        Posten PostenUpdate(ProgrammUpdate u) { return new Posten { K = "v:" + u.Id, Name = u.Name, Art = "Von " + u.Alt + " auf " + u.Neu + " aktualisieren", VerlaufArt = "Aktualisiert von " + u.Alt + " auf " + u.Neu, Tun = z => { if (GitHub.Ist(u.Id)) GitHub.Installiere(u.Id, z); else Winget.Aktualisiere(u.Id, z); }, Details = GitHubDetails(u.Id) }; }
        Posten PostenMuell(Muell m) { return new Posten { K = "c:" + m.Id, Name = m.Name, Art = "Löschen, " + Groesse(m.Groesse), VerlaufArt = "Gelöscht, etwa " + Groesse(m.Groesse), Risiko = m.Risiko, Tun = z => m.Loesche() }; }

        // ---------- Zeilen ----------
        static string Groesse(long b) { return b >= 1073741824 ? (b / 1073741824.0).ToString("0.0") + " GB" : Math.Round(b / 1048576.0) + " MB"; }

        void Kopf(string t, string u)
        {
            var h = Text(t, "Text", true); h.FontSize = Kompakt ? 18 : 25; h.Margin = new Thickness(0, 0, 0, 3); AutomationProperties.SetHeadingLevel(h, AutomationHeadingLevel.Level1);
            inhalt.Children.Add(h);
            if (u == null) return;
            var x = Text(u, "Leise"); x.MaxWidth = 720; x.HorizontalAlignment = HorizontalAlignment.Left; x.Margin = new Thickness(0, 0, 0, 14); inhalt.Children.Add(x);
        }

        UIElement Titel(string s, UIElement rechts = null)
        {
            var t = Text(s, "Text", true); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2);
            var d = new DockPanel(); if (rechts != null) { DockPanel.SetDock(rechts, Dock.Right); d.Children.Add(rechts); }
            d.Children.Add(t);
            return Rahmen(d);
        }
        Border Rahmen(UIElement d)
        {
            var b = new Border { Child = d, Margin = new Thickness(0, Kompakt ? 14 : 22, 0, Kompakt ? 3 : 8) };
            if (stil != "technik") return b;
            b.Margin = new Thickness(0, 22, 0, 0); b.Padding = new Thickness(12, 7, 12, 7); b.BorderThickness = new Thickness(3, 0, 0, 0);
            Farbe(b, Border.BackgroundProperty, "Fl2"); Farbe(b, Border.BorderBrushProperty, "Ak");
            return b;
        }

        // Überschrift zum Auf- und Zuklappen. Beim Suchen ist immer alles offen.
        void Gruppe(StackPanel p, string name, int anzahl, UIElement rechts, Action<StackPanel> fuelleSie)
        {
            var k = seite + "/" + name; var auf = suche != "" || !zugeklappt.Contains(k);
            var t = Text(name, "Text", true); AutomationProperties.SetHeadingLevel(t, AutomationHeadingLevel.Level2);
            var z = Text(anzahl.ToString(), "Leise", false, "FsKlein"); z.Margin = new Thickness(8, 0, 0, 0); z.VerticalAlignment = VerticalAlignment.Center;
            var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(t); s.Children.Add(z);
            var b = new System.Windows.Controls.Primitives.ToggleButton { Style = (Style)FindResource("Gruppe"), Content = s, IsChecked = auf, IsEnabled = suche == "" }; AutomationProperties.SetName(b, name);
            var d = new DockPanel(); if (rechts != null && auf) { DockPanel.SetDock(rechts, Dock.Right); d.Children.Add(rechts); }
            d.Children.Add(b); p.Children.Add(Rahmen(d));
            var i = new StackPanel(); p.Children.Add(i); if (auf) fuelleSie(i);
            b.Click += (o, e) =>
            {
                if (b.IsChecked == true) { zugeklappt.Remove(k); i.Children.Clear(); fuelleSie(i); } else { zugeklappt.Add(k); i.Children.Clear(); }
                if (rechts != null) { if (!d.Children.Contains(rechts)) { DockPanel.SetDock(rechts, Dock.Right); d.Children.Insert(0, rechts); } rechts.Visibility = b.IsChecked == true ? Visibility.Visible : Visibility.Collapsed; }
                MerkeGruppen();
            };
        }
        void MerkeGruppen() { if (merkeGruppen) Registrierung.Schreib(Einstellungen, "Eingeklappt", string.Join("|", zugeklappt), RegistryValueKind.String); }
        internal bool merkeGruppen = true;
        // Ein Knopf für alle Gruppen der Seite.
        Button AlleKlappen(IEnumerable<string> namen)
        {
            var l = namen.Select(n => seite + "/" + n).ToList(); Button b = null;
            b = Knopf("", () => { if (l.All(zugeklappt.Contains)) zugeklappt.ExceptWith(l); else zugeklappt.UnionWith(l); MerkeGruppen(); FuelleErgebnisse(); });
            Action text = () => b.Content = l.All(zugeklappt.Contains) ? "Alle ausklappen" : "Alle einklappen"; text();
            ergebnisseNeu = () => { text(); b.IsEnabled = suche == ""; };
            return b;
        }
        Action ergebnisseNeu;

        FrameworkElement Symbol(string k, string name)
        {
            var g = Kompakt ? 20.0 : 32.0; ImageSource b;
            if (bilder.TryGetValue(k, out b) && b != null)
            {
                var i = new Image { Source = b, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
                // Schwarze Icons auf dunklem und weiße auf hellem Grund bekommen eine Fläche dahinter.
                double l; if (!helligkeit.TryGetValue(b, out l)) helligkeit[b] = l = Symbole.Helligkeit((System.Windows.Media.Imaging.BitmapSource)b);
                if (l < 0 || (Dunkel ? l > 55 : l < 225)) return i;
                i.Margin = new Thickness(0); i.Width = i.Height = g * .78;
                var u = new Border { Child = i, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), Background = Dunkel ? Brushes.White : new SolidColorBrush(C("#2b3038")), VerticalAlignment = VerticalAlignment.Center };
                u.SetResourceReference(Border.CornerRadiusProperty, "R"); return u;
            }
            int h = 7; foreach (var c in name) h = unchecked(h * 31 + c); h = ((h % 360) + 360) % 360;
            var t = new TextBlock { Text = name.Substring(0, 1).ToUpper(), Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = g * .47, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var r = new Border { Child = t, Width = g, Height = g, Margin = new Thickness(0, 0, 12, 0), Background = new SolidColorBrush(Farbton(h)), VerticalAlignment = VerticalAlignment.Center };
            r.SetResourceReference(Border.CornerRadiusProperty, "R");
            return r;
        }
        static Color Farbton(double h)
        {
            Func<double, byte> f = n => { var k = (n + h / 30) % 12; return (byte)(255 * (.36 - .18 * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))); };
            return Color.FromRgb(f(0), f(8), f(4));
        }

        // Inhalt einer Zeile: Symbol, Name mit Marke, Beschreibung, rechts beliebige Elemente.
        FrameworkElement Zeile(FrameworkElement symbol, string name, string text, int risiko, bool block, params UIElement[] rechts)
        {
            var d = new DockPanel();
            if (symbol != null) d.Children.Add(symbol);
            var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var x in rechts) if (x != null) r.Children.Add(x);
            DockPanel.SetDock(r, Dock.Right); d.Children.Add(r);
            var kopf = new DockPanel { LastChildFill = false }; var n = Text(name, "Text", true);
            if (risiko > 0) { var m = Marke(RisikoText(risiko), risiko); DockPanel.SetDock(m, Dock.Right); kopf.LastChildFill = true; var g = new Grid { HorizontalAlignment = HorizontalAlignment.Left }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); Grid.SetColumn(m, 1); g.Children.Add(n); g.Children.Add(m); kopf.Children.Add(g); }
            else kopf.Children.Add(n);
            if (string.IsNullOrEmpty(text)) { d.Children.Add(kopf); return d; }
            var t = Text(text, "Leise", false, "FsKlein");
            if (Kompakt && !block)
            {
                kopf.LastChildFill = true; t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new Thickness(9, 0, 9, 0); t.ToolTip = text;
                kopf.Children.Add(t); if (risiko > 0) DockPanel.SetDock(kopf.Children[0], Dock.Left);
                d.Children.Add(kopf);
            }
            else { var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(kopf); s.Children.Add(t); d.Children.Add(s); }
            return d;
        }

        Border Karte(UIElement x)
        {
            var b = new Border { Child = x };
            Farbe(b, Border.BackgroundProperty, "Fl"); Farbe(b, Border.BorderBrushProperty, "Rand");
            b.SetResourceReference(Border.BorderThicknessProperty, "Zr"); b.SetResourceReference(Border.PaddingProperty, "Zp"); b.SetResourceReference(Border.MarginProperty, "Zm"); b.SetResourceReference(Border.CornerRadiusProperty, "Rz");
            return b;
        }

        CheckBox Haken(string k, string name, FrameworkElement zeile, Func<Posten> p, Action danach = null)
        {
            var c = new CheckBox { Content = zeile, IsChecked = Vorgemerkt(k), Style = (Style)FindResource("ZeileHaken") };
            AutomationProperties.SetName(c, name);
            c.Click += (o, e) => { if (c.IsChecked == true) Merke(p()); else Entmerke(k); if (danach != null) danach(); };
            return c;
        }

        // Graut den Inhalt einer Zeile aus. Was rechts steht, bleibt gut lesbar.
        static void Graue(FrameworkElement zeile) { foreach (UIElement e in ((DockPanel)zeile).Children) if (DockPanel.GetDock(e) != Dock.Right) e.Opacity = .45; }

        UIElement Schaltzeile(string k, bool an, FrameworkElement symbol, string name, string text, int risiko, Func<Posten> p, UIElement extra = null)
        {
            var v = Text("Vorgemerkt", "Ak", true, "FsKlein"); v.Margin = new Thickness(12, 0, 0, 0); v.Visibility = Vorgemerkt(k) ? Visibility.Visible : Visibility.Hidden;
            var s = new CheckBox { Style = (Style)FindResource("Schalter"), IsChecked = an != Vorgemerkt(k), Margin = new Thickness(12, 0, 0, 0) };
            AutomationProperties.SetName(s, name);
            s.Click += (o, e) => { if (Vorgemerkt(k)) Entmerke(k); else Merke(p()); var w = Vorgemerkt(k); v.Visibility = w ? Visibility.Visible : Visibility.Hidden; s.IsChecked = an != w; };
            return Karte(Zeile(symbol, name, text, risiko, false, v, extra, s));
        }

        Panel Gitter(IEnumerable<UIElement> l)
        {
            var g = new System.Windows.Controls.Primitives.UniformGrid { VerticalAlignment = VerticalAlignment.Top, Columns = 3 };
            foreach (var x in l) { g.Children.Add(x); var f = x as FrameworkElement; if (f != null) f.Margin = Kompakt ? new Thickness(0, 0, 20, 0) : stil == "technik" ? new Thickness(0, 0, -1, -1) : new Thickness(0, 0, 4, 4); }
            g.SizeChanged += (o, e) => { var n = Math.Max(1, (int)(e.NewSize.Width / (Kompakt ? 340 : 275))); if (g.Columns != n) g.Columns = n; };
            return g;
        }

        // Trennt Abschnitte innerhalb einer Kategorie.
        UIElement Strich() { var b = new Border { Height = 2, Margin = new Thickness(0, 14, 0, 14) }; Farbe(b, Border.BackgroundProperty, "Rand"); return b; }

        UIElement Leer(string s) { var t = Text(s, "Leise"); t.Margin = new Thickness(0, 10, 0, 10); return t; }

        // ---------- Suche ----------
        StackPanel ergebnisse; Action fuelle;
        void Suche(Action<StackPanel> f, params Button[] knoepfe)
        {
            var d = new DockPanel(); if (!knoepfe.Any(b => (b.Content as string ?? "").StartsWith("Alle "))) ergebnisseNeu = null;
            foreach (var b in knoepfe.Reverse()) { DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); }
            var t = new TextBox { Text = suche }; AutomationProperties.SetName(t, "Suchen");
            var h = Text("Suchen", "Leise"); h.IsHitTestVisible = false; h.Margin = new Thickness(16, 0, 0, 0); h.Visibility = suche == "" ? Visibility.Visible : Visibility.Hidden;
            var g = new Grid(); g.Children.Add(t); g.Children.Add(h); d.Children.Add(g); inhalt.Children.Add(d);
            var p = new StackPanel(); inhalt.Children.Add(p); ergebnisse = p; fuelle = () => f(p);
            t.TextChanged += (o, e) => { suche = t.Text; h.Visibility = suche == "" ? Visibility.Visible : Visibility.Hidden; FuelleErgebnisse(); };
            FuelleErgebnisse();
        }
        void FuelleErgebnisse()
        {
            ergebnisse.Children.Clear(); fuelle(); if (ergebnisseNeu != null) ergebnisseNeu();
            if (ergebnisse.Children.Count == 0) ergebnisse.Children.Add(Leer(suche == "" ? "Hier ist nichts vorhanden." : "Nichts gefunden für „" + suche + "“."));
        }
        // Nach dem Laden: Fokus und Bildlauf bleiben, auch wenn Zeilen umziehen.
        internal void Erneuere()
        {
            var stand = rolle.VerticalOffset; var alt = System.Windows.Input.FocusManager.GetFocusedElement(this) as Control; if (alt != null && !ergebnisse.IsAncestorOf(alt)) alt = null;
            FuelleErgebnisse(); ergebnisse.UpdateLayout();
            var neu = alt == null ? null : Steuerelemente(ergebnisse).FirstOrDefault(x => x.GetType() == alt.GetType() && Benannt(x) == Benannt(alt)); if (neu != null) neu.Focus();
            rolle.ScrollToVerticalOffset(stand);
        }
        static string Benannt(Control c) { var n = AutomationProperties.GetName(c); var i = c as ContentControl; return n != "" || i == null ? n : i.Content as string ?? ""; }
        static IEnumerable<Control> Steuerelemente(DependencyObject o)
        {
            foreach (var k in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) { if (k is Control) yield return (Control)k; foreach (var x in Steuerelemente(k)) yield return x; }
        }
        bool Passt(params string[] t) { return string.Join(" ", t).IndexOf(suche.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0; }
        bool Zustand(Panel p, string name, bool da, string wartet)
        {
            string f;
            if (ladefehler.TryGetValue(name, out f)) { p.Children.Add(Kasten("Laden fehlgeschlagen: " + f)); return false; }
            if (!da) p.Children.Add(Leer(wartet));
            return da;
        }

        // ---------- Seiten ----------
        void SeiteUebersicht()
        {
            Kopf("Übersicht", null);
            if (neueVersion != null) { var u = Karte(Zeile(null, "Version " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " ist da", "Du benutzt Version " + laufend + ".", 0, true, Knopf("Jetzt aktualisieren", () => { var y = Wechsle(neueVersion); }, "Haupt"))); u.Margin = new Thickness(0, 12, 0, 0); inhalt.Children.Add(u); }
            if (Konto.Abweichend) inhalt.Children.Add(Kasten("Das Programm läuft unter dem Konto „" + Environment.UserName + "“, angemeldet ist aber „" + Konto.Angemeldet() + "“. Persönliche Einstellungen würden im falschen Konto geändert."));
            var g = new System.Windows.Controls.Primitives.UniformGrid { Columns = 4 };
            g.SizeChanged += (o, e) => { var n = Math.Max(2, (int)(e.NewSize.Width / 215)); if (g.Columns != n) g.Columns = n; };
            var k = new Border { Padding = new Thickness(18, 14, 4, 4), BorderThickness = new Thickness(1), Margin = new Thickness(0, 12, 0, 0) };
            Farbe(k, Border.BackgroundProperty, "Fl"); Farbe(k, Border.BorderBrushProperty, "Rand"); k.SetResourceReference(Border.CornerRadiusProperty, "R");
            inhalt.Children.Add(k);
            var warte = new StackPanel();
            if (!Zustand(warte, "Hardware", geraete != null, "Hardware wird gelesen …")) k.Child = warte;
            else
            {
                k.Child = g;
                foreach (var x in geraete.Where(x => !x.Fehlt))
                {
                    var s = new StackPanel { Margin = new Thickness(0, 0, 14, 12) };
                    s.Children.Add(Text(x.Art, "Leise", false, "FsKlein"));
                    var m = Text(x.Modell, stil == "technik" ? "Ak" : "Text", true); s.Children.Add(m);
                    if (x.Angaben != "") s.Children.Add(Text(x.Angaben, "Leise", false, "FsKlein"));
                    g.Children.Add(s);
                }
            }
            inhalt.Children.Add(Titel("Auf einen Blick"));
            var l = new List<UIElement>();
            foreach (var n in new[] { "Programm-Updates", "Hardware", "Autostart", "Aufräumen", "Windows Update" })
            {
                var s = n; var i = Bild(Info[s].Icon, 22); Farbe(i, Shape.StrokeProperty, "Ak"); i.Margin = new Thickness(0, 0, 13, 0);
                var b = new Button { Content = Zeile(i, s, ladefehler.ContainsKey(s) ? "Laden fehlgeschlagen" : Info[s].Kurz(), 0, true), HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(15, 12, 15, 12), VerticalAlignment = VerticalAlignment.Stretch };
                AutomationProperties.SetName(b, s + ": " + Info[s].Kurz()); b.Click += (o, e) => Gehe(s); l.Add(b);
            }
            var gi = Gitter(l); if (stil == "technik") gi.Margin = new Thickness(0, 10, 0, 0); foreach (FrameworkElement f in gi.Children) f.Margin = new Thickness(0, 0, 9, 9);
            inhalt.Children.Add(gi);
        }

        void SeiteProgramme()
        {
            Kopf("Programme", "Hake an, was du installieren möchtest. Installierte Programme sind ausgegraut. Entfernen kannst du sie unter „Deinstallieren“.");
            Suche(p =>
            {
                string f; if (ladefehler.TryGetValue("Programme", out f)) p.Children.Add(Kasten("WinGet antwortet nicht: " + f));
                else if (installiert == null) p.Children.Add(Leer("Es wird noch geprüft, was schon installiert ist …"));
                // Installierte stehen je Abschnitt hinten. Vorher gilt A bis Z, damit nur einmal umsortiert wird.
                var allesGeprueft = (installiert != null || f != null) && (vorhandeneApps != null || ladefehler.ContainsKey("Windows-Apps"));
                foreach (var g in programme)
                {
                    var l = g.Value.Where(x => Passt(x[1], x[2])).ToList(); if (l.Count == 0) continue;
                    Button alle = null; var vc = l.Where(x => x[0].StartsWith("Microsoft.VCRedist") && !IstInstalliert(x)).ToList();
                    if (vc.Count > 1) alle = Knopf("Alle Visual-C++-Runtimes vormerken", () => { foreach (var x in vc) Merke(PostenProgramm(x)); FuelleErgebnisse(); });
                    Gruppe(p, g.Key, l.Count, alle, i => { foreach (var teil in l.GroupBy(x => x.Length > 5 ? x[5] : null)) { if (i.Children.Count > 0) i.Children.Add(Strich()); i.Children.Add(Gitter(teil.OrderBy(x => allesGeprueft && IstInstalliert(x)).Select(x =>
                    {
                        var k = "p:" + x[0];
                        if (IstSeite(x)) { var b = Knopf("Website", () => Ausfuehrer.Oeffne(x[0])); AutomationProperties.SetName(b, x[1] + ": Website öffnen"); return Karte(Zeile(Symbol(k, x[1]), x[1], x[2], 0, false, b)); }
                        var fertig = IstInstalliert(x); UIElement da = null; if (fertig) { var t = Text("Installiert", "Ak", true, "FsKlein"); t.Margin = new Thickness(8, 0, 0, 0); da = t; }
                        var z = Zeile(Symbol(k, x[1]), x[1], x[2], 0, false, da);
                        var c = Haken(k, x[1] + (fertig ? ", installiert" : ""), z, () => PostenProgramm(x), () => { if (x.Length > 4 && x[4] != null && Vorgemerkt(k)) { Entmerke(k); MerkeProgramm(x); FuelleErgebnisse(); } });
                        var geprueft = installiert != null && (x.Length < 4 || x[3] == null || vorhandeneApps != null || ladefehler.ContainsKey("Windows-Apps"));
                        c.IsEnabled = geprueft && !fertig; if (!c.IsEnabled) Graue(z); return (UIElement)c;
                    }))); } });
                }
            }, ProfilKnoepfe(programme.Keys));
        }

        Button[] ProfilKnoepfe(IEnumerable<string> gruppen) { return new[] { AlleKlappen(gruppen), Knopf("Profil laden", () => { var x = ProfilLaden(); }), Knopf("Importieren", Importieren), Knopf("Exportieren", Exportieren) }; }

        async Task ProfilLaden()
        {
            var s = new StackPanel(); string wahl = null;
            foreach (var p in profile)
            {
                var q = p; var namen = q.Value.Select(NameVon).Where(x => x != null);
                var b = new Button { Content = Zeile(null, q.Key, string.Join(", ", namen), 0, true), HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 9, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
                AutomationProperties.SetName(b, q.Key); b.Click += (o, e) => { wahl = q.Key; abbrechen(); }; s.Children.Add(b);
            }
            await Frage("Profil laden", s, null);
            if (wahl != null) Vormerken(profile[wahl], "Profil „" + wahl + "“");
        }
        string NameVon(string k)
        {
            var id = k.Substring(2);
            if (k.StartsWith("t:")) return AlleTweaks.Where(t => t.id == id).Select(t => t.name).FirstOrDefault();
            if (k.StartsWith("p:")) return AlleProgramme.Where(p => p[0] == id).Select(p => p[1]).FirstOrDefault();
            return k.StartsWith("a:") ? apps.Where(a => a[0] == id).Select(a => a[1]).FirstOrDefault() : null;
        }
        // Merkt nur vor, was noch fehlt. Unbekannte Einträge werden übergangen.
        void Vormerken(IEnumerable<string> l, string quelle)
        {
            if (installiert == null || vorhandeneApps == null) { Melde("Bitte warte kurz, die Programmliste wird noch geladen."); return; }
            int neu = 0, fremd = 0;
            foreach (var k in l.Distinct())
            {
                if (k == null || k.Length < 3 || NameVon(k) == null) { fremd++; continue; }
                var id = k.Substring(2); Posten p = null;
                if (k[0] == 't') { var t = AlleTweaks.First(x => x.id == id); if (!TweakKern.Aktiv(t)) p = PostenTweak(t); }
                else if (k[0] == 'p') { var x = AlleProgramme.First(y => y[0] == id); if (!IstInstalliert(x)) p = PostenProgramm(x); }
                else if (vorhandeneApps.Contains(id)) p = PostenApp(apps.First(x => x[0] == id));
                if (p != null && !Vorgemerkt(p.K)) { Merke(p); neu++; }
            }
            Zeichne();
            Melde(quelle + ": " + Zahl(neu) + " vorgemerkt." + (fremd > 0 ? " " + fremd + " unbekannte Einträge übergangen." : ""));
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
            var d = new OpenFileDialog { Filter = "Auswahl (*.json)|*.json", Title = "Auswahl importieren" };
            if (d.ShowDialog(this) != true) return;
            try
            {
                if (new FileInfo(d.FileName).Length > 1000000) throw new InvalidDataException();
                Vormerken(LiesAuswahl(File.ReadAllText(d.FileName, Encoding.UTF8)), "Import");
            }
            catch (Exception x) { Protokoll.Schreib("Import: " + x); Melde("Diese Datei enthält keine lesbare Auswahl."); }
        }
        void Exportieren()
        {
            var l = auftrag.Where(p => (p.K.StartsWith("p:") && p.Art == "Programm installieren") || (p.K.StartsWith("t:") && p.Art == "Tweak einschalten") || p.K.StartsWith("a:")).Select(p => p.K).ToList();
            if (l.Count == 0) { Melde("Merke zuerst Programme, Tweaks oder Apps vor. Sie werden dann gespeichert."); return; }
            var d = new SaveFileDialog { Filter = "Auswahl (*.json)|*.json", FileName = "Auswahl " + Zeit.Datum(DateTime.Now) + ".json", Title = "Auswahl exportieren" };
            if (d.ShowDialog(this) != true) return;
            try { File.WriteAllText(d.FileName, Json.Schreib(new Auswahl { programm = Projekt.Name, version = 1, auswahl = l }), Encoding.UTF8); Melde(l.Count + " Einträge gespeichert."); }
            catch (Exception x) { Protokoll.Schreib("Export: " + x); Melde("Speichern fehlgeschlagen: " + x.Message); }
        }

        void SeiteDeinstallieren()
        {
            Kopf("Deinstallieren", "Alle Programme auf diesem PC. Hake an, was weg soll. Vorinstallierte Apps findest du unter „Windows-Apps“.");
            Suche(p =>
            {
                if (!Zustand(p, "Deinstallieren", aufDemPc != null, "Installierte Programme werden gelesen …")) return;
                var i = new StackPanel { Margin = new Thickness(0, Kompakt ? 8 : 14, 0, 0) };
                foreach (var y in Entfernbar().Where(y => Passt(y.Name, y.Version)))
                {
                    var x = y; var v = Text(x.Fest ? "Nicht entfernbar" : x.Version ?? "", stil == "technik" && !x.Fest ? "Ak" : "Leise", false, "FsKlein"); v.Margin = new Thickness(12, 0, 0, 0);
                    var z = Zeile(Symbol(x.Symbol ?? x.K, x.Name), x.Name, null, 0, false, v); var c = Haken(x.K, (x.Name + " " + x.Version).Trim(), z, () => PostenEntfernen(x));
                    if (x.Fest) { c.IsEnabled = false; Graue(z); } i.Children.Add(c);
                }
                if (i.Children.Count > 0) p.Children.Add(i);
            });
        }

        void SeiteUpdates()
        {
            Kopf("Programm-Updates", "Neue Versionen für Programme, die WinGet kennt oder die von GitHub kommen.");
            if (!Zustand(inhalt, "Programm-Updates", updates != null, "Es wird nach Updates gesucht …")) return;
            if (updatesOffen.Count > 0) inhalt.Children.Add(Kasten("Auf GitHub nicht geprüft: " + string.Join(", ", updatesOffen) + ". Versuche es später noch einmal."));
            if (updates.Count == 0) { inhalt.Children.Add(Leer(updatesOffen.Count > 0 ? "Sonst sind alle Programme auf dem neuesten Stand." : "Alle Programme sind auf dem neuesten Stand.")); return; }
            var k = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            var alle = Knopf("Alle auswählen", () => { foreach (var u in updates) Merke(PostenUpdate(u)); Zeichne(); }, "Haupt"); alle.Margin = new Thickness(0); k.Children.Add(alle);
            k.Children.Add(Knopf("Neu suchen", LadeAlles)); inhalt.Children.Add(k);
            foreach (var u in updates)
            {
                var x = u; var v = Text(x.Alt + " → " + x.Neu, stil == "technik" ? "Ak" : "Leise"); v.Margin = new Thickness(12, 0, 0, 0);
                inhalt.Children.Add(Haken("v:" + x.Id, x.Name, Zeile(Symbol("p:" + x.Id, x.Name), x.Name, null, 0, false, v), () => PostenUpdate(x)));
            }
        }

        void SeiteApps()
        {
            Kopf("Windows-Apps", "Diese Apps sind vorinstalliert. Sie werden für alle Benutzer entfernt. Über den Microsoft Store bekommst du sie zurück.");
            Suche(p =>
            {
                if (!Zustand(p, "Windows-Apps", vorhandeneApps != null, "Vorhandene Apps werden gesucht …")) return;
                var l = apps.Where(a => vorhandeneApps.Contains(a[0]) && Passt(a[1], a[2])).ToList(); if (l.Count == 0) return;
                var g = Gitter(l.Select(a => (UIElement)Haken("a:" + a[0], a[1], Zeile(Symbol("a:" + a[0], a[1]), a[1], a[2], 0, false), () => PostenApp(a)))); g.Margin = new Thickness(0, 14, 0, 0); p.Children.Add(g);
            });
        }

        void SeiteAutostart()
        {
            Kopf("Autostart", "Was zusammen mit Windows startet. Ausgeschaltete Programme bleiben installiert und lassen sich normal öffnen.");
            if (autostart.Count == 0) inhalt.Children.Add(Leer("Es startet nichts von selbst."));
            foreach (var a in autostart) { var e = a; var k = "s:" + e.Schluessel; inhalt.Children.Add(Schaltzeile(k, e.An, Symbol(k, e.Name), e.Name, e.Quelle + ": " + e.Befehl, 0, () => PostenAutostart(e))); }
        }

        void SeiteTweaks()
        {
            Kopf("Tweaks", "Was du umlegst, wird erst vorgemerkt und beim Anwenden geändert.");
            Suche(p =>
            {
                foreach (var g in tweaks.Where(x => x.Key != "Windows Update"))
                {
                    var l = g.Value.Where(t => Passt(t.name, t.text)).ToList(); if (l.Count == 0) continue;
                    Gruppe(p, g.Key, l.Count, null, i => { foreach (var x in l)
                    {
                        var t = x; var an = TweakKern.Aktiv(t); var platz = new Border();
                        Action zeig = () => platz.Child = offen.Contains(t.id) ? Kasten(TweakKern.Vorschau(t, !an)) : null;
                        var b = Knopf("Details", () => { if (!offen.Remove(t.id)) offen.Add(t.id); zeig(); }, "Link"); AutomationProperties.SetName(b, "Details zu " + t.name);
                        i.Children.Add(Schaltzeile("t:" + t.id, an, null, t.name, t.text, t.risiko, () => PostenTweak(t), b)); i.Children.Add(platz); zeig();
                    } });
                }
            }, ProfilKnoepfe(tweaks.Keys.Where(x => x != "Windows Update")));
        }

        Tweak[] UpdateTweaks { get { return tweaks["Windows Update"]; } }
        string UpdateModus() { var t = UpdateTweaks.Reverse().FirstOrDefault(TweakKern.Aktiv); return t == null ? "Standard" : t.name; }
        void SeiteWindowsUpdate()
        {
            Kopf("Windows Update", "Lege fest, wie dein PC Updates bekommt.");
            var jetzt = UpdateModus(); var vor = auftrag.FirstOrDefault(p => p.K.StartsWith("u:")); var wahl = vor == null ? jetzt : vor.Name;
            foreach (var t in new[] { new Tweak { id = "standard", name = "Standard", text = "Windows installiert alle Updates wie vorgesehen." } }.Concat(UpdateTweaks))
            {
                var x = t; UIElement a = null; if (x.name == jetzt) { var s = Text("Aktuell", "Ak", true, "FsKlein"); s.Margin = new Thickness(12, 0, 0, 0); a = s; }
                var r = new RadioButton { Style = (Style)FindResource("ZeileWahl"), GroupName = "update", IsChecked = x.name == wahl, Content = Zeile(null, x.name, x.text, x.risiko, false, a) };
                AutomationProperties.SetName(r, x.name);
                r.Click += (o, e) =>
                {
                    auftrag.RemoveAll(p => p.K.StartsWith("u:"));
                    if (x.name != jetzt) auftrag.Add(new Posten
                    {
                        K = "u:" + x.id, Name = x.name, Art = "Windows Update umstellen", VerlaufArt = "Windows Update umgestellt", Risiko = x.risiko,
                        Details = () => string.Join("\n", UpdateTweaks.Where(u => u.id != x.id && TweakKern.Aktiv(u)).Select(u => TweakKern.Vorschau(u, false)).Concat(x.reg == null ? new string[0] : new[] { TweakKern.Vorschau(x, true) })),
                        Tun = z => { foreach (var u in UpdateTweaks.Where(u => u.id != x.id && (TweakKern.Aktiv(u) || Speicher.Hole(u.id) != null))) TweakKern.Ausschalten(u); if (x.reg != null) TweakKern.Einschalten(x); }
                    });
                    ZeichneNav(); ZeichneUnten();
                };
                inhalt.Children.Add(r);
            }
        }

        void SeiteWerkzeuge()
        {
            Kopf("Werkzeuge", "Einzelne Aktionen, die nach einer Rückfrage sofort starten.");
            Suche(p =>
            {
                foreach (var g in werkzeuge)
                {
                    var l = g.Value.Where(w => Passt(w.name, w.text)).ToList(); if (l.Count == 0) continue;
                    Gruppe(p, g.Key, l.Count, null, i => { foreach (var x in l) { var w = x; var b = Knopf(w.knopf, () => { var y = Starte(w); }); AutomationProperties.SetName(b, w.name + ": " + w.knopf); i.Children.Add(Karte(Zeile(null, w.name, w.text, w.risiko, false, b))); } });
                }
            }, AlleKlappen(werkzeuge.Keys));
        }
        async Task Starte(Werkzeug w)
        {
            if (w.starten != null)
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Ausfuehrer.System32(w.starten)) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception x) { Melde("Ließ sich nicht öffnen: " + x.Message); }
                return;
            }
            await Fuehre(new List<Posten> { new Posten { K = "w:" + w.id, Name = w.name, Art = w.knopf, Text = w.text, Risiko = w.risiko, Details = () => w.befehl, Neustart = w.neustart ? "pc" : null, VerlaufArt = "Werkzeug ausgeführt", Tun = z => Ausfuehrer.PowerShell(w.befehl, z) } }, true);
        }

        void SeiteAufraeumen()
        {
            Kopf("Aufräumen", "Gelöschtes lässt sich nicht zurückholen. Deine eigenen Dateien und Downloads bleiben unberührt, solange sie nicht im Papierkorb liegen.");
            if (!Zustand(inhalt, "Aufräumen", muellFertig, "Der Speicherplatz wird gemessen …")) return;
            var l = muell.Where(m => m.Groesse > 0).ToList(); if (l.Count == 0) { inhalt.Children.Add(Leer("Hier gibt es nichts aufzuräumen.")); return; }
            var s = Text("", "Text", true); s.Margin = new Thickness(0, 14, 0, 0);
            Action summe = () => s.Text = Groesse(l.Where(m => Vorgemerkt("c:" + m.Id)).Sum(m => m.Groesse)) + " ausgewählt";
            foreach (var x in l) { var m = x; var g = Text(Groesse(m.Groesse), stil == "technik" ? "Ak" : "Leise"); g.Margin = new Thickness(12, 0, 0, 0); inhalt.Children.Add(Haken("c:" + m.Id, m.Name, Zeile(null, m.Name, m.Text, m.Risiko, false, g), () => PostenMuell(m), summe)); }
            summe(); inhalt.Children.Add(s);
        }

        void SeiteHardware()
        {
            Kopf("Hardware", "Was in deinem PC steckt und welcher Treiber installiert ist. Die Knöpfe öffnen die Seite des Herstellers im Browser.");
            Suche(p =>
            {
                if (!Zustand(p, "Hardware", geraete != null, "Hardware wird gelesen …")) return;
                foreach (var teil in new[] { true, false })
                {
                    var l = geraete.Where(g => g.Fehlt == teil && Passt(g.Art, g.Modell, g.Angaben)).ToList(); if (l.Count == 0) continue;
                    p.Children.Add(Titel(teil ? "Ohne Treiber" : "Erkannte Geräte"));
                    foreach (var x in l)
                    {
                        var g = x; Button b = null;
                        if (g.Url != null) { b = Knopf(g.Fehlt ? "Bei Microsoft suchen" : (g.Art == "Laufwerk" ? "Firmware bei " : "Treiber bei ") + g.Hersteller, () => Ausfuehrer.Oeffne(g.Url)); AutomationProperties.SetName(b, b.Content + ", " + g.Modell); }
                        var t = string.Join("\n", new[] { g.Art + (string.IsNullOrEmpty(g.Angaben) ? "" : ", " + g.Angaben), g.Treiber }.Where(s => !string.IsNullOrEmpty(s)));
                        p.Children.Add(Karte(Zeile(null, g.Modell, t, 0, true, g.Fehlt ? Marke("Treiber fehlt", 1) : null, b)));
                    }
                }
            }, Knopf("Alles kopieren", () =>
            {
                if (geraete == null) return;
                try { Clipboard.SetText(string.Join(Environment.NewLine, geraete.Select(g => g.Art + ": " + g.Modell + (string.IsNullOrEmpty(g.Angaben) ? "" : ", " + g.Angaben) + (g.Treiber == null ? "" : ", " + g.Treiber)))); Melde("Alle Angaben sind kopiert."); }
                catch (System.Runtime.InteropServices.COMException) { Melde("Die Zwischenablage ist gerade belegt. Versuch es noch einmal."); }
            }));
        }

        void SeiteVerlauf()
        {
            Kopf("Verlauf", "Vor jedem Tweak werden deine bisherigen Werte gesichert. Hier stellst du sie wieder her.");
            var l = Speicher.Verlauf(); if (l.Count == 0) inhalt.Children.Add(Leer("Noch keine Änderungen."));
            var gesehen = new HashSet<string>();
            foreach (var x in l)
            {
                var v = x; Button b = null; Func<Posten> zurueck = null;
                if (v.Schluessel != null && gesehen.Add(v.Schluessel))
                {
                    var id = v.Schluessel.Substring(2);
                    if (v.Schluessel.StartsWith("t:")) { var t = AlleTweaks.FirstOrDefault(y => y.id == id); if (t != null && TweakKern.Aktiv(t)) zurueck = () => PostenTweak(t); }
                    else { var a = autostart.FirstOrDefault(y => y.Schluessel == id); if (a != null && !a.An) zurueck = () => PostenAutostart(a); }
                }
                if (zurueck != null) { b = Knopf("Rückgängig", () => { var y = Fuehre(new List<Posten> { zurueck() }, true); }); AutomationProperties.SetName(b, v.Name + " rückgängig machen"); }
                inhalt.Children.Add(Karte(Zeile(null, v.Name, v.Art + ", " + v.Zeit, 0, false, b)));
            }
        }

        void SeiteWiederherstellung()
        {
            Kopf("Wiederherstellung", "Ein Wiederherstellungspunkt merkt sich Systemdateien, Einstellungen und installierte Programme. Deine eigenen Dateien bleiben beim Laden unverändert.");
            var k = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) }; inhalt.Children.Add(k);
            if (!Wiederherstellung.SchutzAn)
            {
                var an = Knopf("Systemschutz einschalten", () => { var y = PunktArbeit("Systemschutz einschalten", "Der Systemschutz wird eingeschaltet …", Wiederherstellung.SchutzEinschalten); }, "Haupt"); an.Margin = new Thickness(0); k.Children.Add(an);
                inhalt.Children.Add(Hinweis("Der Systemschutz ist ausgeschaltet. Windows kann deshalb keine neuen Punkte anlegen."));
            }
            else { var neu = Knopf("Punkt erstellen", () => { var y = PunktErstellen(); }, "Haupt"); neu.Margin = new Thickness(0); k.Children.Add(neu); }
            if (!Zustand(inhalt, "Wiederherstellung", punkte != null, "Wiederherstellungspunkte werden gelesen …")) return;
            if (punkte.Count == 0) inhalt.Children.Add(Leer("Es gibt noch keine Wiederherstellungspunkte."));
            foreach (var x in punkte)
            {
                var p = x; var zeit = p.Zeitpunkt.ToString("dd-MM-yyyy HH:mm:ss");
                var laden = Knopf("Laden", () => { var y = PunktLaden(p, zeit); }); AutomationProperties.SetName(laden, p.Name + " vom " + zeit + " laden");
                var weg = Knopf("Löschen", () => { var y = PunktLoeschen(p, zeit); }); AutomationProperties.SetName(weg, p.Name + " vom " + zeit + " löschen");
                inhalt.Children.Add(Karte(Zeile(null, p.Name, zeit, 0, false, laden, weg)));
            }
        }
        async Task PunktArbeit(string titel, string text, Action tu)
        {
            var gut = await Warte(titel, text, z => tu()); LadeAlles();
            if (gut) Melde(titel + ": erledigt.");
        }
        async Task PunktErstellen()
        {
            var t = new TextBox { Text = "Eigener Punkt", MaxLength = 100, Margin = new Thickness(0, 6, 0, 0) }; AutomationProperties.SetName(t, "Name des Punktes");
            var s = new StackPanel(); s.Children.Add(Text("Name")); s.Children.Add(t);
            if (!await Frage("Wiederherstellungspunkt erstellen", s, "Erstellen")) return;
            var n = t.Text.Trim(); if (n == "") n = "Eigener Punkt";
            await PunktArbeit("Punkt erstellen", "Der Wiederherstellungspunkt wird erstellt …", () => Wiederherstellung.Erstelle(n));
        }
        async Task PunktLoeschen(Punkt p, string zeit)
        {
            if (!await Frage("Wiederherstellungspunkt löschen?", Text("„" + p.Name + "“ vom " + zeit + " wird endgültig gelöscht. Das lässt sich nicht rückgängig machen."), "Löschen")) return;
            await PunktArbeit("Punkt löschen", "Der Wiederherstellungspunkt wird gelöscht …", () => Wiederherstellung.Loesche(p));
        }
        async Task PunktLaden(Punkt p, string zeit)
        {
            var s = new StackPanel(); s.Children.Add(Text("Windows wird auf den Stand von „" + p.Name + "“ vom " + zeit + " zurückgesetzt."));
            s.Children.Add(Hinweis("Der PC startet dafür neu. Speichere vorher alle offenen Dateien."));
            s.Children.Add(Hinweis("Programme, Treiber und Tweaks, die danach dazukamen, sind dann wieder weg. Schalte den PC währenddessen nicht aus."));
            if (!await Frage("Wiederherstellungspunkt laden?", s, "Laden und neu starten")) return;
            if (await Warte("Punkt laden", "Die Wiederherstellung wird vorbereitet …", z => Wiederherstellung.Lade(p))) Melde("Der PC startet in 15 Sekunden neu.");
        }

        // ---------- Eigene Updates ----------
        static bool SucheBeimStart { get { return Registrierung.Lies(Einstellungen, "UpdateSuche") as string != "aus"; } }
        async Task SucheUpdate(bool melden)
        {
            if (sucht) return;
            sucht = true; updateStand = "Es wird nach Updates gesucht …"; ZeichneUnten(); if (seite == "Einstellungen") Zeichne();
            try { neueVersion = await Task.Run(new Func<GitHub.Release>(Aktualisierung.Suche)); updateStand = neueVersion == null ? "Du hast die neueste Version." : "Version " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " ist verfügbar."; geprueft = true; }
            catch (Exception x) { geprueft = false; Protokoll.Schreib("Update-Suche: " + x); updateStand = x is InvalidOperationException ? x.Message : "Die Suche ist fehlgeschlagen: " + x.Message; }
            sucht = false; ZeichneUnten();
            if (beschaeftigt) return;
            if (seite == "Einstellungen" || (seite == "Übersicht" && neueVersion != null)) Zeichne();
            if (melden) Melde(updateStand);
        }
        // Update und ältere Version laufen über denselben Weg: laden, Prüfsumme vergleichen, austauschen, neu starten.
        async Task Wechsle(GitHub.Release r)
        {
            if (beschaeftigt) return;
            var v = Aktualisierung.LiesVersion(r.tag_name); var zurueck = v < laufend; var s = new StackPanel();
            s.Children.Add(Text((zurueck ? "Die ältere Version" : "Die neue Version") + " wird von GitHub geladen, mit der Prüfsumme verglichen und ersetzt diese Datei. Danach startet das Programm neu."));
            if (zurueck) s.Children.Add(Hinweis("Neuere Funktionen fehlen dann. Das Update wird dir weiter angeboten, aber nicht von selbst installiert."));
            if (auftrag.Count > 0) s.Children.Add(Hinweis(Zahl(auftrag.Count) + " vorgemerkt. Der Auftrag geht beim Neustart verloren."));
            if (!string.IsNullOrWhiteSpace(r.body)) s.Children.Add(Kasten(r.body.Length > 1500 ? r.body.Substring(0, 1500) + " …" : r.body.Trim()));
            if (!await Frage(zurueck ? "Zu Version " + v + " wechseln?" : "Auf Version " + v + " aktualisieren?", s, zurueck ? "Wechseln" : "Aktualisieren")) return;
            if (await Warte(zurueck ? "Version wechseln" : "Update", "Version " + v + " wird geladen …", z => Aktualisierung.Installiere(r, z))) Close();
        }
        // Tests setzen erfundene Releases und eine andere laufende Version ein.
        internal Func<List<GitHub.Release>> holeReleases = Aktualisierung.Alle;
        internal Version laufend = Aktualisierung.Jetzige;
        async Task AeltereVersion()
        {
            List<GitHub.Release> l = null; var frueher = false;
            if (!await Warte("Ältere Versionen", "Die Versionen werden von GitHub geholt …", z => { var alle = holeReleases(); l = Aktualisierung.Aeltere(alle, laufend); frueher = Aktualisierung.GibtFruehere(alle); })) return;
            var s = new StackPanel(); GitHub.Release wahl = null; Button erster = null;
            if (l.Count == 0) s.Children.Add(Text("Es gibt keine ältere Version, die sich mit Prüfsumme laden lässt."));
            else { var h = Hinweis("Ältere Versionen kennen neuere Funktionen nicht. Du benutzt Version " + laufend + "."); ((FrameworkElement)h).Margin = new Thickness(0, 0, 0, 12); s.Children.Add(h); }
            foreach (var x in l)
            {
                var r = x; var name = "Version " + Aktualisierung.LiesVersion(r.tag_name); var d = Text(Aktualisierung.Datum(r), "Leise"); d.Margin = new Thickness(24, 0, 0, 0);
                var b = new Button { Content = Zeile(null, name, null, 0, true, d), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(14, 9, 14, 10), Margin = new Thickness(0, 0, 0, 8) };
                AutomationProperties.SetName(b, name + " vom " + Aktualisierung.Datum(r)); b.Click += (o, e) => { wahl = r; abbrechen(); }; s.Children.Add(b);
                erster = erster ?? b;
            }
            if (frueher) s.Children.Add(Hinweis("Versionen vor " + Aktualisierung.Erste + " sind noch unter dem alten Namen „" + Projekt.FrueherName + "“ erschienen. Du kannst sie nur von Hand über GitHub laden."));
            var frage = Frage("Ältere Version", s, null, l.Count == 0 ? "Schließen" : "Abbrechen"); if (erster != null) FokusAuf(erster);
            await frage;
            if (wahl != null) await Wechsle(wahl);
        }

        void SeiteEinstellungen()
        {
            Kopf("Einstellungen", "Gilt sofort und bleibt nach dem Schließen gespeichert.");
            var texte = new Dictionary<string, string> { { "technik", "Dunkler Grund mit kräftiger Akzentfarbe" }, { "win", "Abgerundete Karten wie in den Windows-Einstellungen" }, { "kompakt", "Mehr Einträge auf einen Blick, kaum Farbe" } };
            Func<string, string, string, bool, FrameworkElement, Action, RadioButton> wahl = (gruppe, n, t, an, sym, tu) =>
            {
                var r = new RadioButton { Style = (Style)FindResource("ZeileWahl"), GroupName = gruppe, IsChecked = an, Content = Zeile(sym, n, t, 0, false) };
                AutomationProperties.SetName(r, n); r.Click += (o, e) => tu(); return r;
            };
            inhalt.Children.Add(Titel("Stil"));
            foreach (var s in Stile) { var k = s.Key; inhalt.Children.Add(wahl("stil", s.Value, texte[k], stil == k, null, () => Stelle(k, null, null, true))); }
            inhalt.Children.Add(Titel("Akzentfarbe"));
            if (Kompakt) inhalt.Children.Add(Leer("Der kompakte Stil kommt ohne Akzentfarbe aus."));
            else inhalt.Children.Add(Gitter(Akzente.Select(a =>
            {
                var k = a.Key; var f = new Ellipse { Width = 18, Height = 18, Fill = new SolidColorBrush(C(a.Value[Dunkel ? 0 : 1])), Margin = new Thickness(0, 0, 10, 0) };
                return (UIElement)wahl("akzent", k, null, akzent == k, f, () => Stelle(null, k, null, true));
            })));
            inhalt.Children.Add(Titel("Helligkeit"));
            if (stil == "technik") inhalt.Children.Add(Leer("Dieser Stil ist immer dunkel."));
            else { inhalt.Children.Add(wahl("hell", "Hell", null, hell == "light", null, () => Stelle(null, null, "light", true))); inhalt.Children.Add(wahl("hell", "Dunkel", null, hell == "dark", null, () => Stelle(null, null, "dark", true))); }
            inhalt.Children.Add(Titel("Updates"));
            var knopf = neueVersion != null ? Knopf("Jetzt aktualisieren", () => { var y = Wechsle(neueVersion); }, "Haupt") : Knopf("Nach Updates suchen", () => { var y = SucheUpdate(true); });
            inhalt.Children.Add(Karte(Zeile(null, "Version " + laufend, updateStand ?? "Neue Versionen kommen von GitHub.", 0, true, knopf)));
            var auto = new CheckBox { Style = (Style)FindResource("Schalter"), IsChecked = SucheBeimStart }; AutomationProperties.SetName(auto, "Beim Start nach Updates suchen");
            auto.Click += (o, e) => Registrierung.Schreib(Einstellungen, "UpdateSuche", auto.IsChecked == true ? "an" : "aus", RegistryValueKind.String);
            inhalt.Children.Add(Karte(Zeile(null, "Beim Start nach Updates suchen", "Fragt nur die neueste Version bei GitHub ab.", 0, false, auto)));
            inhalt.Children.Add(Hinweis("WUT ist ein privates Projekt und gehört nicht zu Microsoft. Windows ist eine Marke von Microsoft."));
            inhalt.Children.Add(Titel("Protokolle"));
            inhalt.Children.Add(Karte(Zeile(null, "Protokolle", Protokoll.Ordner, 0, true, Knopf("Ordner öffnen", () => { Directory.CreateDirectory(Protokoll.Ordner); Ausfuehrer.Oeffne(Protokoll.Ordner); }))));
        }
    }
}
