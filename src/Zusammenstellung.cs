// Was in ein Installationspaket oder eine Windows-ISO kommt. Beide Seiten zeigen dieselbe Liste, jede hat ihre eigene Auswahl.
// Mit dem Auftrag unten rechts hat sie nichts zu tun, und der Zustand dieses PCs spielt keine Rolle: Hier geht es um einen anderen.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace WinUtilityTools
{
    // Gilt nur, solange WUT läuft. „Apps“: Windows-Apps zum Entfernen gehören dazu.
    public class Zusammenstellung
    {
        public readonly bool Apps; public readonly HashSet<string> K = new HashSet<string>(), Offen = new HashSet<string>(); // gewählte Kennungen, aufgeklappte Gruppen
        public Zusammenstellung(bool apps) { Apps = apps; }
        // Von den Modi für Windows Update gilt immer nur einer.
        public void Nimm(string k) { if (k.StartsWith("u:")) K.RemoveWhere(x => x.StartsWith("u:")); K.Add(k); }
    }

    public partial class Fenster
    {
        internal readonly Zusammenstellung fuerPaket = new Zusammenstellung(true), fuerIso = new Zusammenstellung(false);

        class Wahlgruppe { public string Kenn, Schluessel; public Func<string> Name; public List<Wahlposten> Posten; }
        class Wahlposten { public Posten P; public string Text; }

        // Alles aus den Listen, in der Reihenfolge, in der es später läuft. „Ausfuhr“ ist immer wahr: Ein Tweak wird hier nur eingeschaltet, auch wenn er auf diesem PC schon aktiv ist.
        IEnumerable<Wahlgruppe> Wahlgruppen(Zusammenstellung z)
        {
            foreach (var g in programme) yield return new Wahlgruppe { Kenn = "p:", Schluessel = "p:" + g.Key, Name = () => Sprache.Name(g.Key), Posten = g.Value.Select(p => new Wahlposten { P = PostenProgramm(p), Text = Eintrag.Text(p) }).ToList() };
            if (z.Apps) yield return new Wahlgruppe { Kenn = "a:", Schluessel = "a:", Name = () => Sprache.T("Preinstalled apps", "Vorinstallierte Apps"), Posten = apps.Select(a => new Wahlposten { P = PostenApp(a), Text = Eintrag.AppText(a) }).ToList() };
            foreach (var g in tweaks.OrderBy(x => x.Key == "Windows Update"))
            {
                var art = g.Key == "Windows Update" ? "u:" : "t:";
                yield return new Wahlgruppe { Kenn = art, Schluessel = "t:" + g.Key, Name = () => Sprache.Name(g.Key), Posten = g.Value.Select(t => new Wahlposten { Text = t.Text, P = new Posten { K = art + t.id, Ausfuhr = true, Risiko = t.risiko, Name = () => t.Name, Art = () => art == "u:" ? Sprache.T("Change Windows Update", "Windows Update umstellen") : Sprache.T("Turn on tweak", "Tweak einschalten") } }).ToList() };
            }
        }
        internal List<Posten> Gewaehlt(Zusammenstellung z) { return Wahlgruppen(z).SelectMany(g => g.Posten).Select(w => w.P).Where(p => z.K.Contains(p.K)).ToList(); }
        // Warum etwas nicht hineinkommt. null = es geht.
        static string Wahlgrund(Zusammenstellung z, Posten p) { return p.K.StartsWith("a:") && !z.Apps ? Sprache.T("The ISO has its own option for this: “Leave out preinstalled apps”.", "Dafür hat die ISO eine eigene Option: „Vorinstallierte Apps weglassen“.") : Paket.Grund(p); }

        static string Wahlstand(Zusammenstellung z)
        {
            Func<string, int> n = k => z.K.Count(x => k.Contains(x.Substring(0, 1))); var l = new List<string>();
            if (n("p") > 0) l.Add(Sprache.Anzahl(n("p"), "program", "programs", "Programm", "Programme")); if (n("a") > 0) l.Add(Sprache.Anzahl(n("a"), "Windows app to remove", "Windows apps to remove", "Windows-App zum Entfernen", "Windows-Apps zum Entfernen")); if (n("tu") > 0) l.Add(Sprache.Anzahl(n("tu"), "tweak", "tweaks", "Tweak", "Tweaks"));
            return l.Count == 0 ? Sprache.T("Nothing selected yet", "Noch nichts ausgewählt") : Sprache.T("Selected: ", "Ausgewählt: ") + string.Join(", ", l);
        }
        // Zeigt den Stand in diesem Text. Die Rückgabe frischt ihn auf und sagt ihn auch dem Vorleseprogramm.
        static Action Zeigstand(TextBlock t, Zusammenstellung z) { AutomationProperties.SetLiveSetting(t, AutomationLiveSetting.Polite); t.Text = Wahlstand(z); return () => Zugang.Sag(t, Wahlstand(z)); }

        // ---------- Die Liste ----------
        // „danach“ läuft nach jeder Änderung der Auswahl.
        void Auswahlliste(Zusammenstellung z, Action danach)
        {
            inhalt.Children.Add(new Border { Height = 14 }); var alle = Wahlgruppen(z).ToList(); Button klappen = null;
            klappen = Knopf("", () => { if (alle.All(g => z.Offen.Contains(g.Schluessel))) z.Offen.Clear(); else z.Offen.UnionWith(alle.Select(g => g.Schluessel)); FuelleErgebnisse(); }); klappen.Tag = new List<string>();
            ergebnisseNeu = () => { klappen.Content = alle.All(g => z.Offen.Contains(g.Schluessel)) ? Sprache.T("Collapse all", "Alle einklappen") : Sprache.T("Expand all", "Alle ausklappen"); klappen.IsEnabled = suche == ""; };
            Suche(p =>
            {
                foreach (var art in alle.GroupBy(g => g.Kenn == "u:" ? "t:" : g.Kenn))
                {
                    StackPanel s = null;
                    foreach (var g in art)
                    {
                        var l = g.Posten.Where(w => Passt(w.P.Name(), w.Text)).ToList(); if (l.Count == 0) continue;
                        s = s ?? Abschnitt(p, art.Key == "p:" ? Sprache.T("Install programs", "Programme installieren") : art.Key == "a:" ? Sprache.T("Remove Windows apps", "Windows-Apps entfernen") : Sprache.T("Turn on tweaks", "Tweaks einschalten"));
                        s.Children.Add(Wahlkasten(z, g, l, danach));
                    }
                }
            }, klappen, Knopf(Sprache.T("Add queued entries", "Vorgemerkte übernehmen"), () => Uebernimm(z)), Knopf(Sprache.T("Clear selection", "Auswahl leeren"), () => { if (z.K.Count == 0) { Melde(Sprache.T("Nothing is selected.", "Es ist nichts ausgewählt.")); return; } z.K.Clear(); danach(); Erneuere(); }));
        }

        // Eine Gruppe zum Auf- und Zuklappen. Beim Suchen ist alles offen.
        UIElement Wahlkasten(Zusammenstellung z, Wahlgruppe g, List<Wahlposten> l, Action danach)
        {
            var auf = suche != "" || z.Offen.Contains(g.Schluessel); var i = new StackPanel { Margin = new Thickness(0, 4, 0, 8) }; var gewaehlt = Text("", "Ak", true, "FsKlein"); gewaehlt.Margin = new Thickness(12, 0, 0, 0);
            var anzahl = Text(l.Count.ToString(), "Leise", false, "FsKlein"); anzahl.Margin = new Thickness(8, 0, 0, 0); var kopf = new StackPanel { Orientation = Orientation.Horizontal }; kopf.Children.Add(Text(g.Name(), "Text", true)); kopf.Children.Add(anzahl); kopf.Children.Add(gewaehlt);
            var b = new Aufklapper { Style = (Style)FindResource("Gruppe"), Content = kopf, IsChecked = auf, IsEnabled = suche == "", Margin = new Thickness(6, 0, 0, 4) }; AutomationProperties.SetName(b, g.Name()); AutomationProperties.SetHeadingLevel(b, AutomationHeadingLevel.Level3);
            Action zaehle = () => { var n = g.Posten.Count(w => z.K.Contains(w.P.K)); gewaehlt.Text = n == 0 ? "" : n + Sprache.T(" selected", " ausgewählt"); AutomationProperties.SetItemStatus(b, gewaehlt.Text); AutomationProperties.SetHelpText(b, gewaehlt.Text); };
            Action fuelleSie = () =>
            {
                if (g.Kenn == "u:") { var t = Text(Sprache.T("Only one of these modes can apply.", "Von diesen Modi kann nur einer gelten."), "Leise", false, "FsKlein"); t.Margin = new Thickness(6, 0, 6, 8); i.Children.Add(t); }
                Func<Wahlposten, string, UIElement> haken = (w, grund) => Wahlhaken(z, w, grund, () => { zaehle(); danach(); });
                Action<IEnumerable<UIElement>> dazu = x => { if (g.Kenn == "p:" || g.Kenn == "a:") i.Children.Add(Gitter(x)); else foreach (var e in x) i.Children.Add(e); };
                // Gesperrtes steht mit seinem Grund am Ende der Gruppe.
                foreach (var teil in l.GroupBy(w => Wahlgrund(z, w.P) ?? "").OrderBy(x => x.Key != ""))
                {
                    if (teil.Key != "") { if (i.Children.Count > 0) i.Children.Add(Strich()); var t = Text(Sprache.T("Not possible here. ", "Hier nicht möglich. ") + teil.Key, "Leise", false, "FsKlein"); t.Margin = new Thickness(6, 0, 6, 8); i.Children.Add(t); }
                    dazu(teil.Select(w => haken(w, teil.Key == "" ? null : teil.Key)));
                }
            };
            Action zeig = () => { i.Children.Clear(); i.Visibility = b.IsChecked == true ? Visibility.Visible : Visibility.Collapsed; if (b.IsChecked == true) fuelleSie(); };
            zaehle(); zeig(); b.Click += (o, e) => { if (b.IsChecked == true) z.Offen.Add(g.Schluessel); else z.Offen.Remove(g.Schluessel); zeig(); if (ergebnisseNeu != null) ergebnisseNeu(); };
            var s = new StackPanel(); s.Children.Add(b); s.Children.Add(i); return s;
        }

        CheckBox Wahlhaken(Zusammenstellung z, Wahlposten w, string grund, Action danach)
        {
            var k = w.P.K; var weg = k.StartsWith("a:"); var name = w.P.Name(); var tweak = k[0] == 't' || k[0] == 'u';
            var zeile = Zeile(tweak ? null : Symbol(k, name), name, w.Text, w.P.Risiko); var c = new CheckBox { Content = zeile, IsChecked = z.K.Contains(k), IsEnabled = grund == null, Style = (Style)FindResource("ZeileHaken"), Tag = weg ? "weg" : null };
            // Manche Programme und Windows-Apps heißen gleich.
            AutomationProperties.SetName(c, weg ? Sprache.T("Remove " + name, name + " entfernen") : name); AutomationProperties.SetHelpText(c, grund ?? (w.P.Risiko > 0 ? RisikoText(w.P.Risiko) + ". " : "") + w.Text); if (grund != null) Graue(zeile);
            c.Click += (o, e) =>
            {
                var andere = z.K.Count; if (c.IsChecked == true) z.Nimm(k); else z.K.Remove(k); danach();
                if (c.IsChecked == true && z.K.Count == andere) Erneuere(); // Der andere Modus für Windows Update ist gerade weggefallen.
            };
            return c;
        }

        // ---------- Vorgemerkte übernehmen ----------
        // Der Auftrag bleibt dabei, wie er ist.
        internal void Uebernimm(Zusammenstellung z)
        {
            if (beschaeftigt || decke.Visibility == Visibility.Visible) return;
            if (auftrag.Count == 0) { Melde(Sprache.T("Nothing is queued.", "Es ist nichts vorgemerkt.")); return; }
            var rein = auftrag.Where(p => Wahlgrund(z, p) == null).ToList(); var raus = auftrag.Except(rein).ToList(); var neu = rein.Count(p => !z.K.Contains(p.K)); foreach (var p in rein) z.Nimm(p.K); Zeichne();
            var stand = Sprache.Anzahl(neu, "entry added to the selection.", "entries added to the selection.", "Eintrag in die Auswahl übernommen.", "Einträge in die Auswahl übernommen."); if (raus.Count == 0) { Melde(stand); return; }
            var s = new StackPanel(); var t = Text(stand); t.Margin = new Thickness(0, 0, 0, 12); s.Children.Add(t);
            // Gleiche Gründe stehen zusammen.
            foreach (var g in raus.GroupBy(p => Wahlgrund(z, p))) { var x = Text(g.Key, "Leise", false, "FsKlein"); x.Margin = new Thickness(0, 0, 0, 10); s.Children.Add(Text(string.Join(", ", g.Select(p => p.Name())), "Text", true)); s.Children.Add(x); }
            var y = Frage(Sprache.T("Not everything fits", "Nicht alles passt hinein"), s, null, Sprache.T("Close", "Schließen"));
        }
    }
}
