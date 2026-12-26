// Tests für „Installiert am“ auf der Seite „Deinstallieren“ und für Zwischendateien.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        static string Kurz(Datum d) { return d == null ? "nichts" : Zeit.Datum(d.Tag) + (d.Ersatz ? " Ersatz" : ""); }

        static void Installationsdatum()
        {
            var heute = DateTime.Today; Func<DateTime, string> unix = d => ((long)(d.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds).ToString();
            Action<string, string> lies = (wert, soll) => Ist(Kurz(Datum.Lies(wert)) == soll, "Datum „" + wert + "“: " + Kurz(Datum.Lies(wert)) + " statt " + soll);
            // Die drei Schreibweisen, unabhängig von der Sprache.
            lies("20260412", "12-04-2026"); lies("20240229", "29-02-2024"); lies("19950101", "01-01-1995"); lies(heute.ToString("yyyyMMdd"), Zeit.Datum(heute));
            lies("4/12/2026", "12-04-2026"); lies("04/12/2026", "12-04-2026"); lies("4/2/2026", "02-04-2026"); lies("12/31/2025", "31-12-2025");
            lies(unix(new DateTime(2026, 4, 12, 0, 0, 1)), "12-04-2026"); lies(unix(new DateTime(2026, 4, 12, 23, 59, 59)), "12-04-2026"); lies(unix(DateTime.Now.AddSeconds(-1)), Zeit.Datum(DateTime.Now.AddSeconds(-1)));
            // Unmögliches, zu Altes und Künftiges
            foreach (var w in new[] { "", "0", "Probe", "20260230", "20251301", "20260400", "20230229", "00000000", "99999999", "2026041", "202604120", "2026-04-12", "12.04.2026", "13/12/2025", "2/30/2026", "4/12/26", "19941231", "12/31/1994", "0788800000", "0000000000", "9999999999", "-776649600", "20260412\n", "1775995201\n", "٢٠٢٦٠٤١٢",
                heute.AddDays(1).ToString("yyyyMMdd"), heute.AddDays(1).ToString("M/d/yyyy", System.Globalization.CultureInfo.InvariantCulture), unix(DateTime.Now.AddHours(1)) }) lies(w, "nichts");
            Ist(Datum.Aus(DateTime.MinValue, true) == null && Datum.Aus(DateTime.FromFileTime(0), true) == null && Datum.Aus(DateTime.Now.AddHours(1), true) == null, "Ersatz: auch hier nichts Unmögliches");
            Ist(Datum.Lies("20260412").Text == T("Installed on 12-04-2026", "Installiert am 12-04-2026") && Datum.Aus(new DateTime(2026, 4, 12, 8, 0, 0), true).Text == T("Last changed on 12-04-2026", "Zuletzt geändert am 12-04-2026"), "Beschriftung");

            // Einträge aus dem Testzweig. Der Schlüssel entsteht jetzt, also ist der Ersatz von heute.
            Func<string, object, ArpEintrag> eintrag = (k, w) =>
            {
                var p = B + @"\Datum\" + k; Registrierung.Schreib(p, "DisplayName", "Probe", RegistryValueKind.String); if (w != null) Registrierung.Schreib(p, "InstallDate", w, w is int ? RegistryValueKind.DWord : RegistryValueKind.String);
                using (var u = Registry.CurrentUser.OpenSubKey(p.Substring(5))) { var t = Registrierung.Geaendert(u); var e = Installierte.Lies(u, @"ARP\User\X64\" + k); Ist(Math.Abs((DateTime.Now - t).TotalMinutes) < 2 && Registrierung.Geaendert(u) == t, "Änderungszeit des Schlüssels, Lesen ändert sie nicht"); return e; }
            };
            var ersatz = new[] { Zeit.Datum(DateTime.Now) + " Ersatz", Zeit.Datum(heute) + " Ersatz" }; // kurz nach Mitternacht gelten beide
            foreach (var x in new[] { Tuple.Create<string, object>("jjjjmmtt", "20260412"), Tuple.Create<string, object>("rand", " 20260412 "), Tuple.Create<string, object>("zahl", 20260412), Tuple.Create<string, object>("unix", unix(new DateTime(2026, 4, 12, 12, 0, 0))), Tuple.Create<string, object>("unixzahl", int.Parse(unix(new DateTime(2026, 4, 12, 12, 0, 0)))), Tuple.Create<string, object>("us", "4/12/2026") })
                Ist(Kurz(eintrag(x.Item1, x.Item2).Datum) == "12-04-2026", "aus der Registry: " + x.Item1);
            foreach (var x in new[] { Tuple.Create<string, object>("ohne", null), Tuple.Create<string, object>("leer", ""), Tuple.Create<string, object>("falsch", "20261399"), Tuple.Create<string, object>("alt", "19800101"), Tuple.Create<string, object>("morgen", heute.AddDays(2).ToString("yyyyMMdd")) })
                Ist(ersatz.Contains(Kurz(eintrag(x.Item1, x.Item2).Datum)), "Ersatz aus der Registry: " + x.Item1);

            // Zusammengefasste Einträge
            var a = Datum.Lies("20260412"); var frueh = Datum.Lies("20251103"); var e1 = Datum.Aus(new DateTime(2024, 1, 5), true); var e2 = Datum.Aus(new DateTime(2025, 6, 7), true);
            Action<string, Datum[]> gruppe = (soll, l) =>
            {
                foreach (var reihe in new[] { l, l.Reverse().ToArray() }) { int i = 0; var r = Installierte.Liste(reihe.Select(d => new ArpEintrag { Arp = @"ARP\Machine\X64\P" + i++, Name = "Probe", Version = "1", Hersteller = "x", Datum = d })); Ist(r.Count == 1 && Kurz(r[0].Datum) == soll, "zusammengefasst: " + Kurz(r[0].Datum) + " statt " + soll); }
            };
            gruppe("03-11-2025", new[] { a, frueh }); gruppe("12-04-2026", new[] { a, e1 }); gruppe("12-04-2026", new[] { null, a, e1 }); gruppe("07-06-2025 Ersatz", new[] { e1, e2, null }); gruppe("nichts", new Datum[] { null, null });

            // Reihenfolge. Ohne Datum steht hinten, bei gleichem Tag gilt der Name.
            Func<string, Datum, Installiertes> p1 = (n, d) => new Installiertes { Name = n, Version = "1", Datum = d, Arp = new[] { "x" + n } };
            var liste = new[] { p1("Zebra", a), p1("beta", null), p1("Mitte", e2), p1("Alt", e1), p1("Anfang", a), p1("Alpha", null), p1("Frueh", frueh) }; Func<bool, string> reihenfolge = neu => string.Join("|", Installierte.Sortiert(liste, neu).Select(p => p.Name));
            Ist(reihenfolge(false) == "Alpha|Alt|Anfang|beta|Frueh|Mitte|Zebra", "nach Name: " + reihenfolge(false)); Ist(reihenfolge(true) == "Anfang|Zebra|Frueh|Mitte|Alt|Alpha|beta", "neueste zuerst: " + reihenfolge(true));

            // Details im Popup und in der Nachfrage
            var det = Fenster.PostenEntfernen(new Installiertes { Name = "Probe", Version = "2.0", Hersteller = "Probe GmbH", Datum = a, Arp = new[] { @"ARP\User\X64\P" } }).Details();
            Ist(det == "Version 2.0\n" + T("Publisher: ", "Hersteller: ") + "Probe GmbH\n" + T("Installed on ", "Installiert am ") + "12-04-2026\n" + @"ARP\User\X64\P", "Details mit Datum: " + det);
            Ist(Fenster.PostenEntfernen(new Installiertes { Name = "Probe", App = "Probe.App", Datum = e2 }).Details() == T("App package ", "App-Paket ") + "Probe.App\n" + T("Last changed on ", "Zuletzt geändert am ") + "07-06-2025" && Fenster.PostenEntfernen(new Installiertes { Name = "Probe", App = "Probe.App" }).Details() == T("App package ", "App-Paket ") + "Probe.App", "Details einer Store-App mit und ohne Datum");

            // Store-Apps: Ordner als Ersatz, dazu die echte Paketverwaltung (nur lesend).
            var o = NeuerOrdner(); try { Directory.SetLastWriteTime(o, new DateTime(2025, 6, 7, 8, 9, 10)); Ist(Kurz(WindowsApps.OrdnerDatum(o)) == "07-06-2025 Ersatz" && WindowsApps.OrdnerDatum(o + "x") == null && WindowsApps.OrdnerDatum("") == null && WindowsApps.OrdnerDatum("a\0b") == null, "Paketordner als Ersatz"); } finally { Directory.Delete(o, true); }
            string[] echte; using (var k = Registry.CurrentUser.OpenSubKey(Symbole.Pakete)) echte = k == null ? new string[0] : k.GetSubKeyNames().Select(n => n.Split('_')[0]).Distinct(StringComparer.OrdinalIgnoreCase).Take(40).ToArray();
            var uhr = Stopwatch.StartNew(); var daten = WindowsApps.Daten(echte.Concat(new[] { "WUT.Gibt.Es.Nicht" })); Console.WriteLine("Store-Apps: " + echte.Length + " Pakete in " + uhr.ElapsedMilliseconds + " ms, " + daten.Values.Count(d => d != null && !d.Ersatz) + " mit Installationszeit, " + daten.Values.Count(d => d != null && d.Ersatz) + " mit Ersatz");
            Ist(daten["wut.gibt.es.nicht"] == null && daten.Count == echte.Length + 1, "unbekanntes Paket ohne Datum"); if (echte.Length > 0) Ist(daten.Values.Any(d => d != null && !d.Ersatz), "Installationszeit aus den Paketen");

            // Dieser PC: jeder Eintrag bekommt ein Datum, denn der Schlüssel hat immer eine Änderungszeit. Das Lesen kostet nichts Spürbares.
            var alle = Installierte.Alle(); Ist(alle.All(e => e.Datum != null), "jeder Eintrag dieses PCs hat ein Datum");
            uhr.Restart(); for (int i = 0; i < 10; i++) Installierte.Alle(); var lang = uhr.ElapsedMilliseconds / 10.0;
            uhr.Restart(); for (int i = 0; i < 10; i++) using (var k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) foreach (var n in k.GetSubKeyNames()) using (var u = k.OpenSubKey(n)) Datum.Aus(Registrierung.Geaendert(u), true);
            Console.WriteLine("Uninstall-Einträge: " + alle.Count + " in " + lang.ToString("0.0") + " ms, davon Änderungszeiten höchstens " + (uhr.ElapsedMilliseconds / 10.0).ToString("0.0") + " ms");
        }

        // ---------- Zwischendatei ----------
        // Läuft als eigener Prozess: Das fremde Programm schreibt erst nach dem Ende von Main.
        static int DateiProbe(string merkzettel)
        {
            var bereit = new System.Threading.ManualResetEvent(false);
            System.Threading.Tasks.Task.Run(() =>
            {
                using (var d = new Zwischendatei(".json"))
                {
                    File.WriteAllText(merkzettel, d.Pfad);
                    Ausfuehrer.Starte(Ausfuehrer.System32("cmd.exe"), "/c ping -n 3 127.0.0.1 >nul & echo x> \"" + d.Pfad + "\"", null, null, p => { d.Gestartet(p); bereit.Set(); });
                }
            });
            return bereit.WaitOne(10000) ? 0 : 1;
        }
        static void Zwischendateien()
        {
            string pfad; using (var d = new Zwischendatei(".json")) { pfad = d.Pfad; File.WriteAllText(pfad, "x"); Ist(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(pfad), "^wut-[0-9a-f]{32}\\.json$") && pfad.StartsWith(Lage.Temp), "Name der Zwischendatei"); } Ist(!File.Exists(pfad), "Zwischendatei nach Gebrauch weg");
            var o = NeuerOrdner();
            try
            {
                var zettel = Path.Combine(o, "pfad.txt"); Ist(Prozess(System.Reflection.Assembly.GetExecutingAssembly().Location, "--datei-probe \"" + zettel + "\"") == 0, "Probe lief"); pfad = File.ReadAllText(zettel);
                System.Threading.Thread.Sleep(3500); Ist(!File.Exists(pfad), "nach dem Ende bleibt keine Zwischendatei liegen"); if (File.Exists(pfad)) File.Delete(pfad);
            }
            finally { Directory.Delete(o, true); }
        }

        // ---------- Die Seite ----------
        static List<Installiertes> Datumsbeispiele()
        {
            var heute = DateTime.Today; Func<string, string, Datum, Installiertes> p = (n, v, d) => new Installiertes { Name = n, Version = v, Hersteller = "Probe GmbH", Datum = d, Arp = new[] { @"ARP\Machine\X64\WUT-Probe-" + n } }; Func<int, bool, Datum> vor = (tage, ersatz) => Datum.Aus(heute.AddDays(-tage), ersatz);
            var l = new List<Installiertes> { p("7-Zip 26.01", "26.01", vor(300, false)), p("Audacity", "3.7.7", vor(12, false)), p("Blender", "5.0.1", vor(45, true)), p("GIMP", "3.0.6", null), p("Inkscape", "1.4.3", vor(0, false)), p("Microsoft Visual C++ 2015-2022 Redistributable (x64)", "14.50.35719.0", vor(700, false)), p("Notepad++", "8.9", vor(45, false)), p("WinSCP", "6.5.5", vor(3, true)) };
            l[0].Fest = true; return l;
        }
        static List<string> Zeilen(Fenster f) { return Alle<CheckBox>(f).Where(x => x.IsVisible && x.Style == f.FindResource("ZeileHaken")).Select(x => ((DockPanel)x.Content).Children.OfType<Panel>().SelectMany(Alle<TextBlock>).First(t => t.FontWeight == FontWeights.SemiBold && t.IsVisible && t.Text != T("Will be removed", "Wird entfernt")).Text).ToList(); }

        static void Datumsseite(Fenster f, string bild)
        {
            var warte = DateTime.Now.AddSeconds(90); do Pumpe(300); while (!f.Bereit && DateTime.Now < warte); f.OhneLadefehler();
            var pc = f.aufDemPc; var inst = f.installiert; var da = f.vorhandeneApps; var ad = f.appDaten; var ort = Fenster.Einstellungen; var datei = Path.Combine(NeuerOrdner(), "Einstellungen");
            try
            {
                f.aufDemPc = Datumsbeispiele(); f.installiert = new HashSet<string>(StringComparer.OrdinalIgnoreCase); f.vorhandeneApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Claude" }; f.appDaten = new Dictionary<string, Datum> { { "Claude", Datum.Aus(DateTime.Today.AddDays(-20), false) } };
                var name = T("Sort by name", "Nach Name sortieren"); var neueste = T("Sort by date, newest first", "Nach Datum sortieren, neueste zuerst"); const string redist = "Microsoft Visual C++ 2015-2022 Redistributable (x64)";
                const string nachName = "7-Zip 26.01|Audacity|Blender|Claude|GIMP|Inkscape|" + redist + "|Notepad++|WinSCP", nachDatum = "Inkscape|WinSCP|Audacity|Claude|Blender|Notepad++|7-Zip 26.01|" + redist + "|GIMP";
                Func<string, Seitenknopf> knopf = n => Alle<Seitenknopf>(f).Single(x => x.IsVisible && AutomationProperties.GetName(x) == n); Func<string, ISelectionItemProvider> leser = n => (ISelectionItemProvider)UIElementAutomationPeer.CreatePeerForElement(knopf(n)).GetPattern(PatternInterface.SelectionItem);
                Action<bool, string, string> stand = (neu, soll, wo) =>
                {
                    Pumpe(80); var ist = string.Join("|", Zeilen(f)); Ist(ist == soll, "Reihenfolge, " + wo + ": " + ist); Ist(knopf(neueste).Offen == neu && knopf(name).Offen == !neu && leser(neueste).IsSelected == neu && leser(name).IsSelected == !neu, "gewählt für Auge und Vorleseprogramm, " + wo);
                    Ist(Farbton(knopf(neu ? neueste : name).BorderBrush) == Farbton((Brush)f.Resources["Ak"]) && Farbton(knopf(neu ? name : neueste).BorderBrush) == Farbton((Brush)f.Resources["KnRand"]), "Wahl hervorgehoben, " + wo);
                };
                Func<int, string> tag = tage => Zeit.Datum(DateTime.Today.AddDays(-tage)); var audacity = "Audacity 3.7.7, " + T("Installed on ", "Installiert am ") + tag(12); var blender = "Blender 5.0.1, " + T("Last changed on ", "Zuletzt geändert am ") + tag(45);

                f.Oeffne("Deinstallieren"); stand(false, nachName, "Vorgabe"); Ist(Merker.Lies(Fenster.Einstellungen, "Reihenfolge") == null, "Vorgabe speichert nichts");
                Ist(Steht(f, T("Installed on ", "Installiert am ") + tag(12)) && Steht(f, T("Last changed on ", "Zuletzt geändert am ") + tag(45)) && Steht(f, T("Installed on ", "Installiert am ") + tag(20)), "Datum je Eintrag, Ersatz und Store-App");
                Ist(Haken(f, audacity) != null && Haken(f, blender) != null && Haken(f, "GIMP 3.0.6") != null && string.Join("|", Alle<TextBlock>(Haken(f, "GIMP 3.0.6")).Where(t => t.IsVisible).Select(t => t.Text).OrderBy(t => t, StringComparer.Ordinal)) == "3.0.6|G|GIMP", "Datum für Vorleseprogramme, ohne Quelle steht nichts da");
                Knips(f, bild + "-name.png");

                // Umsortieren mit Suche, Haken und Vorgemerktem
                Klick(f, audacity); Klick(f, blender); Klick(f, neueste); stand(true, nachDatum, "nach dem Klick"); Ist(Fokus(f) == neueste, "Fokus bleibt auf dem Knopf"); Ist(Merker.Lies(Fenster.Einstellungen, "Reihenfolge") == "neueste", "Wahl gespeichert");
                Action<string> gemerkt = wo => Ist(Haken(f, audacity).IsChecked == true && Haken(f, blender).IsChecked == true && Alle<CheckBox>(f).Count(x => x.IsVisible && x.IsChecked == true) == 2 && Da(f, T("Remove 2 programs", "2 Programme entfernen")), "Vorgemerktes bleibt, " + wo); gemerkt("neueste zuerst"); Knips(f, bild + "-neueste.png");
                var feld = Alle<TextBox>(f).Single(x => x.IsVisible); feld.Text = "in"; stand(true, "Inkscape|WinSCP", "mit Suche"); Klick(f, name); stand(false, "Inkscape|WinSCP", "mit Suche nach Name"); feld.Text = "e"; stand(false, "Blender|Claude|Inkscape|" + redist + "|Notepad++", "andere Suche"); Klick(f, neueste); stand(true, "Inkscape|Claude|Blender|Notepad++|" + redist, "Suche bleibt"); Ist(feld.IsVisible && feld.Text == "e", "Suchtext bleibt"); feld.Text = ""; stand(true, nachDatum, "ohne Suche"); gemerkt("nach der Suche");
                f.Oeffne("Tweaks"); f.Oeffne("Deinstallieren"); stand(true, nachDatum, "nach Seitenwechsel");

                // Tasten und Vorleseprogramm
                Ist(new[] { name, neueste }.All(n => knopf(n).Focusable && knopf(n).IsTabStop && knopf(n).FocusVisualStyle == f.FindResource("Fokus")), "mit Tab erreichbar, Fokus sichtbar"); knopf(name).Focus(); knopf(name).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)); Ist(Fokus(f) == neueste, "Tab-Reihenfolge: " + Fokus(f));
                Action<string> enter = n => { var k = knopf(n); k.Focus(); k.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(f), 0, Key.Enter) { RoutedEvent = Keyboard.KeyDownEvent }); };
                enter(name); stand(false, nachName, "Eingabetaste"); Ist(Merker.Lies(Fenster.Einstellungen, "Reihenfolge") == "name", "zurück auf Name gespeichert"); leser(neueste).Select(); stand(true, nachDatum, "Vorleseprogramm");
                var de = Sprache.Deutsch; f.Sprich(!de, false); Pumpe(100); Ist(Steht(f, T("Installed on ", "Installiert am ") + tag(12)) && Steht(f, T("Newest first", "Neueste zuerst")), "folgt der Sprache"); Lesbar(f, "datum-andere-sprache"); f.Sprich(de, false); Pumpe(100); stand(true, nachDatum, "nach dem Sprachwechsel");

                // Details im Popup, kleinstes Fenster
                Klick(f, T("2 changes queued", "2 Änderungen vorgemerkt")); Klick(f, T("Details about ", "Details zu ") + "Audacity"); Ist(Alle<TextBlock>(f).Any(x => x.IsVisible && x.Text.Contains(T("Publisher: ", "Hersteller: ") + "Probe GmbH\n" + T("Installed on ", "Installiert am ") + tag(12))), "Datum in den Details"); Knips(f, bild + "-details.png"); Klick(f, T("Discard all", "Alle verwerfen"));
                var b = f.Width; var h = f.Height; f.Width = f.MinWidth; f.Height = f.MinHeight; f.Oeffne("Deinstallieren"); Pumpe(200); stand(true, nachDatum, "kleinstes Fenster"); Klick(f, audacity);
                var platz = Ort(f, knopf(neueste)); var links = Ort(f, knopf(name)); var suche = Ort(f, Alle<TextBox>(f).Single(x => x.IsVisible)); Ist(suche.Width > 150 && !suche.IntersectsWith(links) && links.Right < platz.Left && platz.Right <= suche.Right + 300 && platz.Right <= ((FrameworkElement)f.Content).ActualWidth, "Suchfeld und Reihenfolge passen nebeneinander oder untereinander: " + suche + " " + links + " " + platz);
                Knips(f, bild + "-klein.png"); Alle<ScrollViewer>(f).First(x => x.IsVisible && x.ScrollableHeight > 0 && Ort(f, x).Left > 200).ScrollToVerticalOffset(330); Pumpe(150); Knips(f, bild + "-klein-liste.png");
                var zeilen = Alle<CheckBox>(f).Where(x => x.IsVisible && x.Style == f.FindResource("ZeileHaken")).ToList(); var schief = zeilen.SelectMany(x => ((DockPanel)x.Content).Children.OfType<Panel>().SelectMany(Alle<TextBlock>).Where(t => t.IsVisible && t.Text != "").Where(t => { var r = Ort(f, t); var z = Ort(f, x); return r.Right > z.Right || r.Left <= z.Left || r.Top < z.Top || r.Bottom > z.Bottom || r.Width <= 0; }).Select(t => t.Text)).ToList(); Ist(zeilen.Count == 9 && schief.Count == 0, "Zeilen im kleinsten Fenster vollständig: " + zeilen.Count + ", " + string.Join("|", schief));
                Klick(f, audacity); f.Width = b; f.Height = h;

                // Beim nächsten Start gilt die Wahl weiter, in der portablen Version aus der Datei neben dem Programm.
                Ist(new Fenster { merkeGruppen = false }.neuesteZuerst, "Wahl gilt beim nächsten Start"); Klick(f, name); Ist(!new Fenster { merkeGruppen = false }.neuesteZuerst, "Name gilt beim nächsten Start");
                Fenster.Einstellungen = Merker.Vor + datei; Ist(!new Fenster { merkeGruppen = false }.neuesteZuerst, "portabel: Vorgabe Name"); Klick(f, neueste); Ist(File.ReadAllText(datei + ".json").Contains("neueste") && new Fenster { merkeGruppen = false }.neuesteZuerst, "portabel: Wahl in der Datei"); Fenster.Einstellungen = ort; Ist(Merker.Lies(ort, "Reihenfolge") == "name", "portabel: Registry unverändert");
                Klick(f, name); Merker.Schreib(ort, "Reihenfolge", "Unsinn"); Ist(!new Fenster { merkeGruppen = false }.neuesteZuerst, "unbekannte Wahl: Name"); Merker.Loesche(ort, "Reihenfolge");
            }
            finally { Fenster.Einstellungen = ort; Directory.Delete(Path.GetDirectoryName(datei), true); f.aufDemPc = pc; f.installiert = inst; f.vorhandeneApps = da; f.appDaten = ad; f.Oeffne("Übersicht"); Pumpe(100); }
        }
    }
}
