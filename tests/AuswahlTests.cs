// Die Auswahl für Installationspaket und Windows-ISO. Das Fenster wird dafür nicht gezeigt und liest nichts von diesem PC.
// Was hier „installiert“ oder „aktiv“ ist, ist erfunden. Geschrieben wird nur unter HKCU\Software\WUT-Test.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        static string Allesauf { get { return T("Expand all", "Alle ausklappen"); } }
        static string Uebernehmen { get { return T("Add queued entries", "Vorgemerkte übernehmen"); } }
        static string Auswahlleeren { get { return T("Clear selection", "Auswahl leeren"); } }

        static void Lege(Fenster f) { var c = (FrameworkElement)f.Content; c.Measure(new Size(1240, 800)); c.Arrange(new Rect(0, 0, 1240, 800)); c.UpdateLayout(); }
        static ButtonBase Suchknopf(Fenster f, string name) { Lege(f); return Alle<ButtonBase>(f.Content as DependencyObject).FirstOrDefault(x => !IstRund(x) && (AutomationProperties.GetName(x) == name || x.Content as string == name)); }
        // Wie Klick, aber ohne sichtbares Fenster.
        static void Druecke(Fenster f, string name)
        {
            var b = Suchknopf(f, name); Ist(b != null && b.IsEnabled, "Auswahl, bedienbar: " + name); if (b == null || !b.IsEnabled) return;
            var t = b as ToggleButton; if (t != null) t.IsChecked = t.IsChecked != true; b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); Lege(f);
        }
        static CheckBox Wahl(Fenster f, string name) { return Alle<CheckBox>(f.Content as DependencyObject).FirstOrDefault(x => AutomationProperties.GetName(x) == name); }
        static bool Liest(Fenster f, string text) { Lege(f); return Alle<TextBlock>(f.Content as DependencyObject).Any(x => x.Text.Contains(text)); }
        static string Sortiert(IEnumerable<string> l) { return string.Join("|", l.OrderBy(x => x, StringComparer.Ordinal)); }

        static void Auswahlen()
        {
            var ort = Fenster.Einstellungen; var de = Sprache.Deutsch; Merker.Schreib(ort, "Sprache", de ? "de" : "en"); // das neue Fenster liest sie
            var f = new Fenster { merkeGruppen = false }; f.iso = new IsoInfo { Pfad = @"C:\ISO\Win11.iso", Groesse = 7730941133, Architektur = "amd64", Editionen = new[] { "Windows 11 Pro" } };
            try { Auswahlliste(f); Auswahltrennung(f); Auswahlinhalt(f); } finally { f.Close(); Sprache.Deutsch = de; }
        }

        // ---------- Was sich anhaken lässt ----------
        static void Auswahlliste(Fenster f)
        {
            var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).ToList(); var ap = Json.Lade<string[][]>("windows-apps.json"); var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(x => x).ToList();
            var direkt = pr.Where(p => GitHub.Ist(p[0]) || Direkt.Ist(p[0])).Select(p => p[1]).ToList(); Func<string, string> weg = n => T("Remove " + n, n + " entfernen");
            foreach (var seite in new[] { "Installationspaket", "Windows-ISO" })
            {
                var paket = seite == "Installationspaket"; var z = paket ? f.fuerPaket : f.fuerIso; f.Oeffne(seite); Lege(f); Ist(z.K.Count == 0 && Liest(f, T("Nothing selected yet", "Noch nichts ausgewählt")), "beginnt leer: " + seite);
                var soll = pr.Select(p => p[1]).Concat(tw.Select(t => t.Name)).Concat(paket ? ap.Select(a => weg(Eintrag.AppName(a))) : new string[0]).ToList(); Druecke(f, Allesauf);
                // Die Installationsprüfung läuft noch, WinGet antwortet nicht, alles ist schon da: Die Liste ist immer dieselbe.
                foreach (var lage in new Action[] { () => { f.installiert = null; f.vorhandeneApps = null; }, () => { f.installiert = new HashSet<string>(); f.vorhandeneApps = new HashSet<string>(); }, () => { f.installiert = new HashSet<string>(pr.Select(p => p[0])); f.vorhandeneApps = new HashSet<string>(ap.Select(a => a[0])); } })
                {
                    lage(); f.Oeffne(seite); Lege(f); var l = soll.Select(n => Wahl(f, n)).ToList(); Ist(l.All(c => c != null), seite + " zeigt alles, es fehlt: " + string.Join(", ", soll.Where(n => Wahl(f, n) == null).Take(5)));
                    Ist(soll.All(n => Wahl(f, n) == null || Wahl(f, n).IsEnabled != direkt.Contains(n)), seite + ": gesperrt ist nur, was technisch nicht geht: " + string.Join(", ", soll.Where(n => Wahl(f, n) != null && Wahl(f, n).IsEnabled == direkt.Contains(n)).Take(5)));
                    Ist(direkt.All(n => AutomationProperties.GetHelpText(Wahl(f, n)).Contains(T("straight from the developer", "direkt vom Hersteller"))) && Liest(f, T("Not possible here. Comes straight", "Hier nicht möglich. Kommt direkt")), "gesperrt mit Grund: " + seite);
                }
                Ist(Alle<CheckBox>(f.Content as DependencyObject).Select(c => AutomationProperties.GetName(c)).GroupBy(n => n).All(g => g.Count() == 1), "jeder Name nur einmal: " + seite); if (!paket) Ist(ap.All(a => Wahl(f, weg(Eintrag.AppName(a))) == null), "die ISO hat für Windows-Apps ihre eigene Option");
                // Suchen klappt auf, danach ist es wie vorher.
                Druecke(f, T("Collapse all", "Alle einklappen")); Ist(Wahl(f, "Brave") == null, "eingeklappt: " + seite); var feld = Alle<TextBox>(f.Content as DependencyObject).First(x => AutomationProperties.GetName(x) == T("Search", "Suchen")); feld.Text = "brave"; Lege(f); Ist(Wahl(f, "Brave") != null && Wahl(f, "Mozilla Firefox") == null && Wahl(f, "Firefox") == null, "Suche findet Eingeklapptes: " + seite); Druecke(f, "Brave"); feld.Text = ""; Lege(f);
                Ist(z.K.SetEquals(new[] { "p:Brave.Brave" }) && Wahl(f, "Brave") == null && Liest(f, T("Selected: 1 program", "Ausgewählt: 1 Programm")) && AutomationProperties.GetItemStatus(Suchknopf(f, Sprache.Name("Browser"))) == T("1 selected", "1 ausgewählt"), "Anzahl steht an der Gruppe und für die Seite: " + seite); Druecke(f, Sprache.Name("Browser")); Ist(Wahl(f, "Brave").IsChecked == true, "eine Gruppe klappt einzeln auf: " + seite);
                Druecke(f, Auswahlleeren); Ist(z.K.Count == 0 && Wahl(f, "Brave").IsChecked == false && Liest(f, T("Nothing selected yet", "Noch nichts ausgewählt")), "Leeren: " + seite); Druecke(f, Sprache.Name("Browser"));
            }
            f.installiert = null; f.vorhandeneApps = null;
        }

        // ---------- Getrennt vom Auftrag und voneinander ----------
        static void Auswahltrennung(Fenster f)
        {
            var tw = Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json"); var standort = tw["Datenschutz"].First(t => t.id == "standort"); var app = Json.Lade<string[][]>("windows-apps.json")[0]; var speichern = T("Save package", "Paket speichern");
            f.Merke(Programmposten("Valve.Steam")); f.Oeffne("Installationspaket"); Ist(f.fuerPaket.K.Count == 0 && !Suchknopf(f, speichern).IsEnabled, "Vorgemerktes kommt nicht von selbst hinein"); Druecke(f, Allesauf); Druecke(f, "Brave"); Druecke(f, standort.Name);
            Ist(Suchknopf(f, speichern).IsEnabled && f.fuerPaket.K.SetEquals(new[] { "p:Brave.Brave", "t:standort" }) && f.fuerIso.K.Count == 0 && f.Ausfuhr().SequenceEqual(new[] { "p:Valve.Steam" }), "Anhaken ändert nur die eigene Auswahl");
            f.Oeffne("Windows-ISO"); Druecke(f, Allesauf); Druecke(f, "Discord"); f.Oeffne("Tweaks"); f.Oeffne("Installationspaket"); Ist(Wahl(f, "Brave") != null && Wahl(f, "Brave").IsChecked == true && Wahl(f, "Discord").IsChecked == false && f.fuerIso.K.SetEquals(new[] { "p:Discord.Discord" }), "bleibt beim Seitenwechsel, jede Seite hat ihre eigene");
            f.Entmerke("p:Valve.Steam"); Ist(f.fuerPaket.K.Count == 2 && f.fuerIso.K.Count == 1 && f.Ausfuhr().Count == 0, "Verwerfen lässt die Auswahl in Ruhe");

            // Übernehmen: Passendes kommt dazu, der Rest steht mit Grund da, der Auftrag bleibt.
            f.Uebernimm(f.fuerPaket); Ist(f.fuerPaket.K.Count == 2 && Liest(f, T("Nothing is queued.", "Es ist nichts vorgemerkt.")), "ohne Auftrag nichts zu übernehmen");
            f.Merke(Programmposten("Valve.Steam")); f.Merke(Programmposten("Brave.Brave")); f.Uebernimm(f.fuerPaket); Ist(f.fuerPaket.K.Count == 3 && Liest(f, T("1 entry added to the selection.", "1 Eintrag in die Auswahl übernommen.")), "zählt nur, was neu ist");
            f.Merke(Programmposten("direkt:nvidia-app")); f.Merke(Fenster.PostenApp(app)); f.Merke(Fenster.PostenModus(tw["Windows Update"][1], tw["Windows Update"])); f.Merke(new Posten { K = "t:werbeid", Name = () => "Probe", Art = () => "Probe" }); var vorher = f.Ausfuhr();
            f.Oeffne("Installationspaket"); Druecke(f, Uebernehmen); Ist(f.fuerPaket.K.SetEquals(new[] { "p:Brave.Brave", "t:standort", "p:Valve.Steam", "a:" + app[0], "u:update-aus" }), "übernommen: " + Sortiert(f.fuerPaket.K));
            Ist(Liest(f, T("Not everything fits", "Nicht alles passt hinein")) && Liest(f, T("Comes straight from the developer", "Kommt direkt vom Hersteller")) && Liest(f, T("Undoing a tweak", "Zum Rückgängigmachen")), "nennt, was nicht passt, auch ein Rückgängigmachen"); f.Taste(System.Windows.Input.Key.Escape, false);
            f.Uebernimm(f.fuerIso); Ist(f.fuerIso.K.SetEquals(new[] { "p:Discord.Discord", "p:Brave.Brave", "p:Valve.Steam", "u:update-aus" }) && Liest(f, T("own option for this", "eine eigene Option")), "in die ISO ohne Windows-Apps: " + Sortiert(f.fuerIso.K)); f.Taste(System.Windows.Input.Key.Escape, false); Ist(f.Ausfuhr().SequenceEqual(vorher), "Übernehmen lässt den Auftrag, wie er ist");
            // Der Link im Popup führt auf die Seite und übernimmt dabei.
            f.Oeffne("Tweaks"); f.fuerPaket.K.Clear(); Druecke(f, Paketknopf); Ist(f.fuerPaket.K.Count == 4 && Suchknopf(f, speichern) != null, "der Link im Popup öffnet die Seite und übernimmt"); f.Taste(System.Windows.Input.Key.Escape, false);

            // Von den Modi für Windows Update gilt nur einer.
            var modi = tw["Windows Update"]; Ist(Wahl(f, modi[1].Name).IsChecked == true, "Modus übernommen"); Druecke(f, modi[0].Name); Ist(f.fuerPaket.K.Contains("u:" + modi[0].id) && !f.fuerPaket.K.Contains("u:" + modi[1].id) && Wahl(f, modi[1].Name).IsChecked == false && Wahl(f, modi[0].Name).IsChecked == true, "der andere Modus geht aus"); Druecke(f, modi[0].Name); Ist(!f.fuerPaket.K.Any(k => k.StartsWith("u:")), "auch keiner geht");
            Druecke(f, Auswahlleeren); Ist(f.fuerPaket.K.Count == 0 && f.fuerIso.K.Count == 4 && f.Ausfuhr().SequenceEqual(vorher), "Leeren trifft nur diese Seite"); f.fuerIso.K.Clear(); foreach (var k in new[] { "p:Valve.Steam", "p:Brave.Brave", "p:direkt:nvidia-app", "a:" + app[0], "u:update-aus", "t:werbeid" }) f.Entmerke(k);
        }

        // ---------- Was am Ende in .bat und Antwortdatei steht ----------
        static void Auswahlinhalt(Fenster f)
        {
            // Dieser Tweak gilt auf dem PC als aktiv: Sein Wert steht schon in der Probe-Registry.
            var t = f.AlleTweaks.First(x => x.id == "standort"); var echt = t.reg; t.reg = new[] { B + @"\Aktiv|Probe|1|" }; Registrierung.Schreib(B + @"\Aktiv", "Probe", 1, Microsoft.Win32.RegistryValueKind.DWord); f.installiert = new HashSet<string>(new[] { "Brave.Brave" }); IsoWahl w; List<string> k;
            try
            {
                Ist(TweakKern.Aktiv(t) && !Fenster.PostenTweak(t).Ausfuhr, "der Tweak gilt hier als aktiv, Vormerken würde ihn zurücknehmen");
                foreach (var seite in new[] { "Installationspaket", "Windows-ISO" }) { f.Oeffne(seite); if (Wahl(f, t.Name) == null) Druecke(f, Allesauf); Druecke(f, t.Name); Druecke(f, "Brave"); }
                var l = f.Gewaehlt(f.fuerPaket); Ist(l.Select(p => p.K).SequenceEqual(new[] { "p:Brave.Brave", "t:standort" }) && l.All(p => p.Ausfuhr && Paket.Grund(p) == null) && l[1].Art() == T("Turn on tweak", "Tweak einschalten"), "Aktives wird eingeschaltet, Installiertes installiert");
                var bat = Paket.Skript(l.Select(p => p.K), new Version(1, 0, 0), false); var e = RegEintrag.Lies(echt[0]); Ist(bat.Contains("'" + Winget.Installation("Brave.Brave") + "'") && bat.Contains(Paket.Text(e.Pfad + "|" + e.Name + "|" + e.Wert + "|" + (e.Text ? "REG_SZ" : "REG_DWORD"))), "die .bat enthält den Wert aus der Liste");
                w = f.IsoAuswahl(); Ist(w.Tweaks.Single() == t && w.Paket.Contains(Winget.Installation("Brave.Brave")) && WindowsIso.Antwortdatei(w, "amd64").Contains(WindowsIso.RegBefehl(RegEintrag.Lies(t.reg[0]))), "die ISO enthält beides");
            }
            finally { t.reg = echt; f.installiert = null; }
            // Der Wert in der Registry dieses PCs ändert am Ergebnis nichts, egal ob passend, fremd oder nicht da.
            Func<string> alles = () => WindowsIso.Antwortdatei(new IsoWahl { Tweaks = f.IsoAuswahl().Tweaks }, "amd64") + System.Text.RegularExpressions.Regex.Replace(Paket.Skript(f.Gewaehlt(f.fuerPaket).Select(p => p.K), new Version(1, 0, 0), false), @"\d\d-\d\d-\d{4} \d\d:\d\d:\d\d", "");
            t.reg = new[] { B + @"\Aktiv|Probe|1|" }; try { var mit = alles(); Registrierung.Schreib(B + @"\Aktiv", "Probe", 7, Microsoft.Win32.RegistryValueKind.DWord); Ist(!TweakKern.Aktiv(t) && alles() == mit, "ein anderer Wert auf diesem PC ändert nichts"); } finally { t.reg = echt; }

            // Alles auf einmal: jede Seite nimmt alles auf, was sie anbietet, und die Grenzen von Windows halten.
            foreach (var x in f.AlleTweaks) foreach (var z in new[] { f.fuerPaket, f.fuerIso }) z.Nimm((f.UpdateTweaks.Contains(x) ? "u:" : "t:") + x.id); var pr = Json.Lade<Dictionary<string, string[][]>>("programme.json").Values.SelectMany(x => x).Where(p => !GitHub.Ist(p[0]) && !Direkt.Ist(p[0])).ToList(); foreach (var p in pr) foreach (var z in new[] { f.fuerPaket, f.fuerIso }) z.Nimm("p:" + p[0]);
            foreach (var a in Json.Lade<string[][]>("windows-apps.json")) f.fuerPaket.Nimm("a:" + a[0]); k = f.Gewaehlt(f.fuerPaket).Select(p => p.K).ToList(); Ist(Sortiert(k) == Sortiert(f.fuerPaket.K) && Paket.Skript(k, new Version(1, 0, 0), false).Length > 10000 && k.Count(x => x.StartsWith("u:")) == 1, "alles auf einmal ins Paket: " + k.Count);
            Ist(string.Concat(k.Select(x => x[0]).Distinct()) == "patu", "Reihenfolge: Programme, Apps, Tweaks");
            w = f.IsoAuswahl(); Ist(w.Tweaks.Length == f.AlleTweaks.Count() - 1 && w.Apps.Length > 0 && pr.All(p => w.Paket.Contains("'" + Winget.Installation(p[0]) + "'")) && !w.Paket.Contains("Art = 'Tweak'; Name"), "alles auf einmal in die ISO, Tweaks nicht doppelt");
            w.Konto = "Max Muster"; w.OhneInternet = w.Datenschutz = w.OhneVerschluesselung = w.OhnePruefung = true; var antwort = WindowsIso.Antwortdatei(w, "amd64"); Ist(w.Tweaks.SelectMany(x => x.reg ?? new string[0]).Select(RegEintrag.Lies).Where(e => e.Pfad.StartsWith("HKLM")).All(e => System.Xml.Linq.XDocument.Parse(antwort).Descendants().Any(d => !d.HasElements && d.Value == WindowsIso.RegBefehl(e))), "jeder Wert steht in der Antwortdatei");
            Func<string, List<string>> befehle = n => System.Xml.Linq.XDocument.Parse(antwort).Descendants().Where(d => d.Name.LocalName == n && !d.HasElements).Select(d => d.Value).ToList(); Ist(befehle("Path").All(b => b.Length <= 259) && befehle("CommandLine").All(b => b.Length <= 1024) && befehle("Path").Count <= 500 && befehle("CommandLine").Count <= 500, "Grenzen von Microsoft mit allem auf einmal: " + befehle("Path").Count);
            f.fuerPaket.K.Clear(); f.fuerIso.K.Clear(); w = f.IsoAuswahl(); Ist(w.Tweaks.Length == 0 && w.Paket == null, "ohne Auswahl weder Tweaks noch Paket");
        }
    }
}
