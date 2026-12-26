// Windows 11 laden auf der Seite „Windows-ISO“: Auswahl, Fortschritt, Fortsetzen. Laden und Bauen selbst steht in IsoLaden.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public partial class Fenster
    {
        internal IsoStand isoStand; bool isoStandGelesen, isoSchliesst; internal CancellationTokenSource isoHalt; Task isoArbeit; IsoMeldung isoLage; string isoFehler;
        TextBlock isoSchritt, isoGenau; ProgressBar isoBalken;
        // Tests setzen hier etwas anderes ein.
        internal Func<CancellationToken, List<Fassung>> holeKatalog = IsoLaden.Katalog;
        internal Func<IsoStand, Action<IsoMeldung>, CancellationToken, IsoInfo> ladeIso = IsoLaden.Fuehre;
        internal Func<string> isoOrdner = Downloads, isoLadeziel = null;

        // Den Ordner „Downloads“ kann man in Windows verschieben.
        static string Downloads()
        {
            var o = Registrierung.Lies(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders", "{374DE290-123F-4565-9164-39C4925E467B}") as string;
            return o != null && Directory.Exists(o) ? o : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        }

        // ---------- Auf der Seite ----------
        void LiesIsoStand() { if (!isoStandGelesen) { isoStandGelesen = true; isoStand = IsoStand.Lies(); } }
        void ZeichneIsoLaden(Panel p)
        {
            isoSchritt = isoGenau = null; isoBalken = null; if (isoStand == null && isoFehler == null) return;
            var s = new StackPanel(); var laedt = isoHalt != null;
            if (isoStand != null) s.Children.Add(Text(isoStand.Was.Name + ", " + isoStand.Was.Sprachname + ", " + isoStand.Was.Prozessor, "Text", true));
            isoSchritt = Text("", "Text", false, "FsKlein"); AutomationProperties.SetLiveSetting(isoSchritt, AutomationLiveSetting.Polite); isoSchritt.Margin = new Thickness(0, 4, 0, 0); s.Children.Add(isoSchritt);
            if (isoStand != null)
            {
                isoBalken = new ProgressBar { Maximum = 1, Margin = new Thickness(0, 8, 0, 8) }; AutomationProperties.SetName(isoBalken, Sprache.T("Windows download", "Windows-Download")); s.Children.Add(isoBalken);
                isoGenau = Text("", "Leise", false, "FsKlein"); s.Children.Add(isoGenau);
            }
            if (isoFehler != null) { var f = Text(isoFehler, "Rot", true, "FsKlein"); f.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(f); }
            if (isoStand != null) s.Children.Add(Text(Sprache.T("Target: ", "Ziel: ") + isoStand.Ziel, "Leise", false, "FsKlein"));
            var k = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
            if (laedt)
            {
                Button halt = null; halt = Knopf(Sprache.T("Stop", "Anhalten"), () => { halt.IsEnabled = false; isoHalt.Cancel(); Zugang.Sag(isoSchritt, Sprache.T("Stopping …", "Wird angehalten …")); }); halt.IsEnabled = !isoHalt.IsCancellationRequested; k.Children.Add(halt);
                AutomationProperties.SetName(halt, Sprache.T("Stop the Windows download", "Windows-Download anhalten"));
            }
            else if (isoStand != null)
            {
                var weg = Knopf(Sprache.T("Discard", "Verwerfen"), () => { var y = IsoVerwerfen(); }); AutomationProperties.SetName(weg, Sprache.T("Discard the Windows download", "Windows-Download verwerfen")); k.Children.Add(weg);
                var weiter = Knopf(Sprache.T("Continue", "Fortsetzen"), () => { var y = IsoLade(isoStand); }, iso == null ? "Haupt" : null); AutomationProperties.SetName(weiter, Sprache.T("Continue the Windows download", "Windows-Download fortsetzen")); k.Children.Add(weiter);
            }
            if (k.Children.Count > 0) s.Children.Add(k);
            p.Children.Add(Karte(s)); ZeigIsoLage();
        }
        // Erneuert nur die Texte. Die ganze Seite neu zu zeichnen, würde jeden Klick stören.
        void ZeigIsoLage()
        {
            if (isoSchritt == null) return; var l = isoLage; var s = isoStand;
            if (isoHalt == null) Zugang.Sag(isoSchritt, s == null ? Sprache.T("The download has been deleted.", "Der Download wurde gelöscht.") : s.Geladen ? Sprache.T("Downloaded, but the ISO isn't built yet.", "Geladen, aber die ISO ist noch nicht gebaut.") : Sprache.T("The download is paused.", "Der Download ist angehalten."));
            else if (!isoHalt.IsCancellationRequested) Zugang.Sag(isoSchritt, l == null ? Sprache.T("Starting …", "Wird gestartet …") : l.Schritt());
            if (isoBalken == null) return; var anteil = isoHalt == null ? (double)s.Sicher / s.Was.Groesse : l == null ? -1 : l.Anteil; var endlos = anteil < 0;
            if (isoBalken.IsIndeterminate != endlos) Endlos(isoBalken, endlos); if (!endlos) isoBalken.Value = anteil;
            isoGenau.Text = isoHalt == null ? IsoLaden.Stand(s.Sicher, s.Was.Groesse, 0) : l == null ? " " : l.Genau();
        }
        void ZeichneIso() { if (!beschaeftigt && seite == "Windows-ISO") Zeichne(); } // sonst zeigt es die Seite beim nächsten Öffnen

        // ---------- Auswahl ----------
        async Task IsoHerunterladen()
        {
            if (beschaeftigt || isoHalt != null || isoStand != null) return;
            List<Fassung> l = null; var titel = Sprache.T("Download Windows 11", "Windows 11 herunterladen");
            using (var halt = new CancellationTokenSource()) if (!await Warte(titel, Sprache.T("Getting the current versions from Microsoft …", "Die aktuellen Fassungen werden bei Microsoft abgefragt …"), (z, a) => l = holeKatalog(halt.Token), halt.Cancel)) return;
            var s = await IsoAuswahl(titel, l); if (s != null && !beschaeftigt) await IsoLade(s);
        }

        Task<IsoStand> IsoAuswahl(string titel, List<Fassung> l)
        {
            var t = new TaskCompletionSource<IsoStand>(); Action<IsoStand> fertig = w => { Weg(); t.TrySetResult(w); };
            var s = new StackPanel { Tag = 560.0 }; Fassung f = null; string ordner = isoOrdner(), name = null; Button los = null, ort = null;
            Func<string, ComboBox> wahl = n => { var x = Text(n, "Text", true); x.Margin = new Thickness(0, 0, 0, 5); s.Children.Add(x); var c = new ComboBox { Margin = new Thickness(0, 0, 0, 12) }; AutomationProperties.SetName(c, n); s.Children.Add(c); return c; };
            var sprachen = wahl(Sprache.T("Language", "Sprache")); var arten = wahl(Sprache.T("Processor", "Prozessor"));
            var kulturen = l.GroupBy(x => x.Kultur).Select(g => g.First()).ToList(); foreach (var x in kulturen) sprachen.Items.Add(x.Sprachname);
            var was = Text("", "Text", true); s.Children.Add(was); var platz = Text("", "Leise", false, "FsKlein"); s.Children.Add(platz);
            var ziel = Text("", "Leise", false, "FsKlein"); ort = Knopf(Sprache.T("Change", "Ändern"), () => { }); AutomationProperties.SetName(ort, Sprache.T("Change the target", "Ziel ändern")); DockPanel.SetDock(ort, Dock.Right);
            var zeile = new DockPanel { Margin = new Thickness(0, 12, 0, 0) }; zeile.Children.Add(ort); var links2 = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; links2.Children.Add(Text(Sprache.T("Save as", "Speichern unter"), "Text", true)); links2.Children.Add(ziel); zeile.Children.Add(links2); s.Children.Add(zeile);
            var fehler = Text("", "Rot", true, "FsKlein"); fehler.Margin = new Thickness(0, 8, 0, 0); AutomationProperties.SetLiveSetting(fehler, AutomationLiveSetting.Polite); s.Children.Add(fehler);
            s.Children.Add(Hinweis(Sprache.T("The file comes directly from Microsoft, the same one the Media Creation Tool uses. WUT checks it and builds the ISO from it, which takes from a few minutes up to an hour depending on the PC. You can keep using WUT and your PC, and stop and continue the download at any time.", "Die Datei kommt direkt von Microsoft, es ist dieselbe wie beim Media Creation Tool. WUT prüft sie und baut daraus die ISO, das dauert je nach PC wenige Minuten bis zu einer Stunde. WUT und deinen PC kannst du dabei weiter benutzen, den Download jederzeit anhalten und fortsetzen.")));
            s.Children.Add(Hinweis(Sprache.T("To use Windows, you need a valid license. By downloading, you accept Microsoft's license terms.", "Um Windows zu benutzen, brauchst du eine gültige Lizenz. Mit dem Herunterladen stimmst du den Lizenzbedingungen von Microsoft zu.")));
            var lizenz = Knopf(Sprache.T("Read the license terms", "Lizenzbedingungen lesen"), () => oeffne(IsoLaden.Lizenz), "Link"); lizenz.HorizontalAlignment = HorizontalAlignment.Left; lizenz.Margin = new Thickness(0, 4, 0, 0); s.Children.Add(lizenz);
            Func<string> pfad = () => Path.Combine(ordner, name ?? f.IsoName);
            Action zeig = () =>
            {
                was.Text = f.Name + ", " + Groesse(f.Groesse); ziel.Text = pfad(); string grund = null; long frei = -1;
                try
                {
                    if (!Directory.Exists(ordner)) grund = Sprache.T("This folder doesn't exist.", "Diesen Ordner gibt es nicht.");
                    else { frei = WindowsIso.Frei(ordner); IsoLaden.PruefePlatz(ordner, IsoLaden.Platz(f)); if (File.Exists(pfad())) grund = Sprache.T("There is already a file with this name. Please choose a different one.", "Es gibt schon eine Datei mit diesem Namen. Bitte wähle einen anderen."); }
                }
                catch (Exception x) { grund = x.Message; }
                platz.Text = Sprache.T("Download: " + Groesse(f.Groesse) + ". Needed while building: " + Groesse(IsoLaden.Platz(f)) + " in total", "Download: " + Groesse(f.Groesse) + ". Beim Bauen nötig: insgesamt " + Groesse(IsoLaden.Platz(f))) + (frei < 0 ? "." : Sprache.T(", free: ", ", frei: ") + Groesse(frei) + ".") + Sprache.T(" Only the ISO remains.", " Übrig bleibt nur die ISO.");
                fehler.Visibility = grund == null ? Visibility.Collapsed : Visibility.Visible; Zugang.Sag(fehler, grund ?? ""); if (los != null) los.IsEnabled = grund == null;
            };
            // Nicht jede Sprache muss es für beide Prozessorarten geben.
            var art = WindowsIso.DieserPc; var stumm = false; List<Fassung> hier = null;
            Action nimm = () => { if (stumm || arten.SelectedIndex < 0) return; f = hier[arten.SelectedIndex]; art = f.Architektur; zeig(); };
            Action sprache = () => { hier = l.Where(x => x.Kultur == kulturen[sprachen.SelectedIndex].Kultur).OrderByDescending(x => x.Architektur == "amd64").ToList(); stumm = true; arten.Items.Clear(); foreach (var x in hier) arten.Items.Add(x.Architektur == "arm64" ? "ARM64" : Sprache.T("x64 (Intel and AMD)", "x64 (Intel und AMD)")); arten.SelectedIndex = Math.Max(0, hier.FindIndex(x => x.Architektur == art)); stumm = false; nimm(); };
            var vorgabe = IsoLaden.Vorgabe(kulturen.Select(x => x.Kultur)); sprachen.SelectedIndex = kulturen.FindIndex(x => x.Kultur == vorgabe); sprache(); sprachen.SelectionChanged += (o, e) => sprache(); arten.SelectionChanged += (o, e) => nimm();
            ort.Click += (o, e) =>
            {
                var p = isoLadeziel != null ? isoLadeziel() : IsoDialog(new SaveFileDialog { FileName = Path.GetFileName(pfad()), InitialDirectory = ordner, OverwritePrompt = false }, Sprache.T("Save the Windows ISO", "Windows-ISO speichern")); if (p == null) return;
                if (!p.EndsWith(".iso", StringComparison.OrdinalIgnoreCase)) p += ".iso"; ordner = Path.GetDirectoryName(p); name = Path.GetFileName(p) == f.IsoName ? null : Path.GetFileName(p); zeig();
            };
            los = Knopf(Sprache.T("Download", "Herunterladen"), () => { IsoStand neu; try { neu = IsoLaden.Beginne(f, pfad()); } catch (Exception x) { Protokoll.Schreib("ISO: " + x); fehler.Visibility = Visibility.Visible; Zugang.Sag(fehler, x.Message); return; } fertig(neu); }, "Haupt");
            Decke(titel, s, Knopf(Sprache.T("Cancel", "Abbrechen"), () => fertig(null)), los); abbrechen = () => { var c = new[] { sprachen, arten }.FirstOrDefault(x => x.IsDropDownOpen); if (c != null) c.IsDropDownOpen = false; else fertig(null); }; zeig();
            return t.Task;
        }

        // ---------- Ablauf ----------
        // Läuft im Hintergrund. WUT bleibt dabei bedienbar.
        async Task IsoLade(IsoStand s)
        {
            if (isoHalt != null) return; isoStand = s; isoFehler = null; isoLage = null; var halt = isoHalt = new CancellationTokenSource(); IsoInfo neu = null; var fertig = new TaskCompletionSource<bool>(); isoArbeit = fertig.Task; ZeichneIso();
            try
            {
                Protokoll.Schreib("ISO: " + s.Was.Datei + ", " + s.Ziel);
                neu = await Task.Run(() => ladeIso(s, m => Dispatcher.BeginInvoke(new Action(() => { if (isoHalt == halt) { isoLage = m; ZeigIsoLage(); } })), halt.Token));
            }
            catch (OperationCanceledException) { }
            catch (Exception x) { Protokoll.Schreib("ISO: " + x); isoFehler = x.Message; if (x is Unbrauchbar) isoStand = null; }
            isoHalt = null; halt.Dispose(); if (neu != null) { iso = neu; isoStand = null; Protokoll.Schreib("ISO: " + neu.Pfad); }
            if (!isoSchliesst)
            {
                ZeichneIso();
                if (neu != null) Melde(Sprache.T("The Windows ISO is ready and chosen as the original ISO.", "Die Windows-ISO ist fertig und als Original-ISO gewählt.")); else if (isoFehler != null) Melde(Sprache.T("The Windows download didn't work. The reason is on the “Windows ISO” page.", "Der Windows-Download hat nicht geklappt. Der Grund steht auf der Seite „Windows-ISO“."));
            }
            fertig.SetResult(true);
        }

        async Task IsoVerwerfen()
        {
            var s = isoStand; if (beschaeftigt || isoHalt != null || s == null) return;
            if (!await Frage(Sprache.T("Discard download?", "Download verwerfen?"), Text(Sprache.T("What has been downloaded so far (" + Groesse(s.Sicher) + ") will be deleted.", "Was bisher geladen ist (" + Groesse(s.Sicher) + "), wird gelöscht.")), Sprache.T("Discard", "Verwerfen")) || isoHalt != null || isoStand != s) return;
            try { s.Verwirf(); isoStand = null; isoFehler = null; } catch (Exception x) { Protokoll.Schreib("ISO: " + x); isoFehler = x.Message; }
            ZeichneIso();
        }

        // Beim Schließen des Fensters: erst fragen, dann ordentlich anhalten.
        async Task IsoSchliessen()
        {
            if (isoSchliesst) return; isoSchliesst = true;
            try
            {
                if (abbrechen != null) abbrechen();
                if (!await Frage(Sprache.T("Close WUT?", "WUT schließen?"), Text(Sprache.T("The Windows download is still running. It stops now, and you can continue it the next time.", "Der Windows-Download läuft noch. Er wird jetzt angehalten, und du kannst ihn beim nächsten Mal fortsetzen.")), Sprache.T("Stop and close", "Anhalten und schließen"), Sprache.T("Keep downloading", "Weiter laden"))) return;
                if (isoHalt != null) { isoHalt.Cancel(); Decke(Sprache.T("Close WUT?", "WUT schließen?"), Text(Sprache.T("Stopping the download …", "Der Download wird angehalten …"))); await isoArbeit; Weg(); }
                var zu = Dispatcher.BeginInvoke(new Action(Close));
            }
            finally { isoSchliesst = false; }
            ZeichneIso();
        }
    }
}
