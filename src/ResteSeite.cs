// Reste nach dem Deinstallieren: suchen lassen, auswählen und das Ergebnis zeigen.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace WinUtilityTools
{
    public partial class Fenster
    {
        // Tests setzen hier etwas anderes ein, damit sie nie echte Orte durchsuchen, löschen oder einen Punkt anlegen.
        internal Func<List<Spur>, Action, List<Rest>> sucheReste = (l, pruefe) => { Reste.WarteAufRuhe(l, 1000, pruefe); var r = Reste.Suche(l, Restorte.Echt(), Installierte.Alle(), pruefe); foreach (var x in r.Where(x => x.Art == RestArt.Ordner)) x.Groesse = Reste.Messe(x.Pfad, pruefe); return r; };
        internal Func<List<Spur>, List<Rest>, Action<string>, RestErgebnis> loescheReste = (l, auswahl, zeile) => Reste.Loesche(l, auswahl, Restorte.Echt(), Wiederherstellung.Erstelle, zeile);
        bool mitResten, resteWeg; // der Haken in der Nachfrage, und ob sich danach etwas geändert haben kann

        // Liefert, was im Schlussdialog darüber steht.
        internal async Task<List<UIElement>> SucheReste(List<Spur> spuren)
        {
            var e = new List<UIElement>(); List<Rest> gefunden = null; var halt = false;
            var fertig = await Warte(Sprache.T("Looking for leftovers", "Suche nach Resten"), Sprache.T("WUT is looking for folders and entries that were left behind. Nothing is deleted yet.", "WUT sucht nach Ordnern und Einträgen, die übrig geblieben sind. Dabei wird noch nichts gelöscht."),
                (z, a) => gefunden = sucheReste(spuren, () => { if (Volatile.Read(ref halt)) throw new OperationCanceledException(); }), () => Volatile.Write(ref halt, true));
            if (!fertig) { e.Add(Hinweis(Sprache.T("The search for leftovers was not completed. Nothing was deleted.", "Die Suche nach Resten wurde nicht beendet. Es wurde nichts gelöscht."))); return e; }
            if (gefunden.Count == 0) { e.Add(Hinweis(Sprache.T("No leftovers found.", "Keine Reste gefunden."))); return e; }
            var wahl = await WaehleReste(gefunden); if (wahl.Count == 0) { e.Add(Hinweis(Sprache.T("The leftovers were kept.", "Die Reste wurden behalten."))); return e; }
            RestErgebnis r = null;
            if (!await Warte(Sprache.T("Deleting leftovers", "Reste werden gelöscht"), "", z => r = loescheReste(spuren, wahl, z))) { e.Add(Hinweis(Sprache.T("No leftovers were deleted.", "Es wurden keine Reste gelöscht."))); return e; }
            e.Add(Hinweis(Sprache.T("Deleted leftovers: ", "Gelöschte Reste: ") + r.Weg + Sprache.T(" of ", " von ") + wahl.Count + "." + (r.Korb ? Sprache.T(" Folders and shortcuts are in the Recycle Bin.", " Ordner und Verknüpfungen liegen im Papierkorb.") : "") + (r.Weg > 0 ? Sprache.T(" You can restore other entries from the history.", " Andere Einträge holst du über den Verlauf zurück.") : "")));
            resteWeg = r.Weg > 0 || r.Fehler.Count > 0; foreach (var x in r.Fehler) e.Add(Kasten(x));
            return e;
        }

        Task<List<Rest>> WaehleReste(List<Rest> l)
        {
            var t = new TaskCompletionSource<List<Rest>>(); var wahl = new HashSet<Rest>(l.Where(r => r.Sicher && r.NurZeigen == null)); Action<bool> fertig = ja => { Weg(); t.TrySetResult(ja ? l.Where(wahl.Contains).ToList() : new List<Rest>()); };
            var los = Knopf("", () => fertig(true), "Haupt"); Action stand = () => { los.IsEnabled = wahl.Count > 0; los.Content = Sprache.T("Delete selected (", "Ausgewählte löschen (") + wahl.Count + ")"; }; stand();
            var s = new StackPanel { Tag = 600.0 }; s.Children.Add(Text(Sprache.T("This was left behind. Nothing is deleted unless you choose it.", "Das ist übrig geblieben. Gelöscht wird nur, was du auswählst.")));
            Action<bool, string, string> gruppe = (sicher, titel, text) =>
            {
                var g = l.Where(r => r.Sicher == sicher).ToList(); if (g.Count == 0) return;
                var u = Text(titel, "Text", true); u.Margin = new Thickness(0, 16, 0, 2); AutomationProperties.SetHeadingLevel(u, AutomationHeadingLevel.Level2); s.Children.Add(u); var h = Text(text, "Leise", false, "FsKlein"); h.Margin = new Thickness(0, 0, 0, 8); s.Children.Add(h);
                foreach (var x in g)
                {
                    var r = x; var groesse = r.Art != RestArt.Ordner ? null : r.Groesse < 1048576 ? Sprache.T("under 1 MB", "unter 1 MB") : Groesse(r.Groesse);
                    var info = r.ArtName + (groesse == null ? "" : ", " + groesse) + ". " + r.Grund() + (r.NurZeigen == null ? "" : Sprache.T(" WUT only shows this: ", " WUT zeigt das nur an: ") + r.NurZeigen());
                    var c = new CheckBox { Content = Zeile(null, r.Pfad, info, 0), IsChecked = wahl.Contains(r), IsEnabled = r.NurZeigen == null, Style = (Style)FindResource("ZeileHaken"), Tag = "weg" };
                    AutomationProperties.SetName(c, r.Pfad); AutomationProperties.SetHelpText(c, info); c.Click += (o, e) => { if (c.IsChecked == true) wahl.Add(r); else wahl.Remove(r); stand(); }; s.Children.Add(c);
                }
            };
            gruppe(true, Sprache.T("Clearly belongs to it", "Gehört sicher dazu"), Sprache.T("The old installation folder and entries that point to it.", "Der alte Installationsordner und Einträge, die darauf zeigen."));
            gruppe(false, Sprache.T("Unsure", "Unsicher"), Sprache.T("Mostly found only by name. This may contain your settings or saved games, or belong to something else. Look at it before you choose it.", "Meist nur am Namen erkannt. Hier können deine Einstellungen oder Spielstände liegen, oder es gehört zu etwas anderem. Sieh es dir an, bevor du es auswählst."));
            var unten = Hinweis(Sprache.T("WUT creates a restore point first. Without it, nothing is deleted. Folders and shortcuts go to the Recycle Bin, other entries can be restored from the history.", "Vorher erstellt WUT einen Wiederherstellungspunkt. Ohne ihn wird nichts gelöscht. Ordner und Verknüpfungen kommen in den Papierkorb, andere Einträge holst du über den Verlauf zurück.")
                + (Wiederherstellung.SchutzAn ? "" : Sprache.T(" System protection is turned off. Turn it on under “Restore” in WUT first.", " Der Systemschutz ist ausgeschaltet. Schalte ihn in WUT zuerst unter „Wiederherstellung“ ein.")));
            Decke(Sprache.T("Leftovers found", "Reste gefunden"), s, (FrameworkElement)unten, new UIElement[] { Knopf(Sprache.T("Keep all", "Alle behalten"), () => fertig(false)), los });
            abbrechen = () => fertig(false); return t.Task;
        }

        internal static Posten PostenRestZurueck(string id, string name, RestSicherung s)
        {
            return new Posten { K = "r:" + id, Name = () => name, Neustart = Reste.BrauchtNeustart(s) ? "pc" : null, Art = () => Sprache.T("Restore leftover", "Rest wiederherstellen"), VerlaufArt = () => Sprache.T("Leftover restored", "Rest wiederhergestellt"),
                Was = () => Sprache.T("The deleted entry comes back as it was. Anything that exists again is not overwritten. The program itself is not installed again.", "Der gelöschte Eintrag kommt so zurück, wie er war. Was schon wieder da ist, wird nicht überschrieben. Das Programm selbst wird nicht wieder installiert."), Tun = z => Reste.Hole(id, Restorte.Echt()) };
        }
    }
}
