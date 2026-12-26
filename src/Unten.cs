// Unten rechts schwebt das Popup mit den vorgemerkten Änderungen, unten links steht die Version mit ihrem Menü.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WinUtilityTools
{
    // Ein Knopf, der etwas auf- und zuklappt. Vorleseprogramme erfahren den Zustand als „erweitert“ oder „reduziert“.
    public class Aufklapper : ToggleButton
    {
        public Aufklapper() { KeyboardNavigation.SetAcceptsReturn(this, true); } // Nicht nur die Leertaste, auch die Eingabetaste klappt auf.
        protected override AutomationPeer OnCreateAutomationPeer() { return new Vorleser(this); }
        void Sag(bool auf)
        {
            var v = UIElementAutomationPeer.FromElement(this); if (v != null) v.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, Stand(!auf), Stand(auf));
        }
        protected override void OnChecked(RoutedEventArgs e) { base.OnChecked(e); Sag(true); }
        protected override void OnUnchecked(RoutedEventArgs e) { base.OnUnchecked(e); Sag(false); }
        static ExpandCollapseState Stand(bool auf) { return auf ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed; }

        class Vorleser : ButtonBaseAutomationPeer, IExpandCollapseProvider
        {
            public Vorleser(Aufklapper a) : base(a) { }
            protected override string GetClassNameCore() { return "Button"; }
            protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.Button; }
            public override object GetPattern(PatternInterface p) { return p == PatternInterface.ExpandCollapse ? this : base.GetPattern(p); }
            public ExpandCollapseState ExpandCollapseState { get { return Stand(((Aufklapper)Owner).IsChecked == true); } }
            public void Expand() { Stelle(true); }
            public void Collapse() { Stelle(false); }
            // Wie ein Klick, damit derselbe Weg läuft.
            void Stelle(bool auf) { if (!IsEnabled()) throw new ElementNotEnabledException(); var a = (Aufklapper)Owner; if ((a.IsChecked == true) != auf) a.OnClick(); }
        }
    }

    // Ein Knopf, der eine Seite oder Reihenfolge wählt und zeigt, ob sie gerade gilt. Vorleseprogramme erfahren das als „ausgewählt“.
    public class Seitenknopf : Button
    {
        bool offen;
        public bool Offen
        {
            get { return offen; }
            set
            {
                if (offen == value) return;
                offen = value; Tag = value ? "hier" : null; // Tag „hier“: dieselbe Kennzeichnung wie im Menü
                var v = UIElementAutomationPeer.FromElement(this); if (v != null) v.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !value, value);
            }
        }
        protected override AutomationPeer OnCreateAutomationPeer() { return new Vorleser(this); }

        class Vorleser : ButtonAutomationPeer, ISelectionItemProvider
        {
            public Vorleser(Seitenknopf k) : base(k) { }
            protected override string GetClassNameCore() { return "Button"; }
            public override object GetPattern(PatternInterface p) { return p == PatternInterface.SelectionItem ? this : base.GetPattern(p); }
            public bool IsSelected { get { return ((Seitenknopf)Owner).Offen; } }
            public IRawElementProviderSimple SelectionContainer { get { return null; } }
            // Wie ein Klick, damit derselbe Weg läuft.
            public void Select() { if (!IsEnabled()) throw new ElementNotEnabledException(); if (!IsSelected) ((Seitenknopf)Owner).OnClick(); }
            public void AddToSelection() { Select(); }
            public void RemoveFromSelection() { if (IsSelected) throw new InvalidOperationException(); } // Eine Wahl gilt immer.
        }
    }

    public partial class Fenster
    {
        const double Spalte = 232;
        Border popup;
        // Rechts bleibt die Bildlaufleiste frei.
        readonly Bereich schwebe = new Bereich(AutomationControlType.Group) { Margin = new Thickness(0, 0, 26, 20), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed };
        readonly ScrollViewer popupRolle = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        readonly HashSet<string> popupOffen = new HashSet<string>(); // Einträge mit aufgeklappten Details
        double platzRechts; // Breite neben dem Menü
        readonly StackPanel popupListe = new StackPanel { Margin = new Thickness(0, 0, 8, 0) }, popupMehr = new StackPanel { Visibility = Visibility.Collapsed };
        readonly Grid menue = new Grid { Background = Brushes.Transparent, Visibility = Visibility.Collapsed };
        TextBlock popupZahl, versionName, versionStand; ToggleButton popupKopf; Button popupAn, popupLeeren, popupPaket, version, suchen, navHier; Path suchZeichen, zahnradZeichen; Seitenknopf zahnrad;
        readonly StackPanel fuss = new StackPanel(); // Version und Verweise, immer sichtbar unter dem Menü links
        readonly Grid symbole = new Grid { Margin = new Thickness(12, 2, 12, 8) }; // links die Verweise, ganz rechts das Zahnrad
        internal Action<string> oeffne = Ausfuehrer.Oeffne; // In den Tests ausgetauscht, damit kein Browser aufgeht.
        IInputElement vorher; // Hatte den Fokus, bevor Menü oder Dialog aufging.

        void BaueUnten()
        {
            KeyboardNavigation.SetTabNavigation(symbole, KeyboardNavigationMode.Local); popupZahl = Text("", "Text", true, "FsPopup"); AutomationProperties.SetLiveSetting(popupZahl, AutomationLiveSetting.Polite);
            popupKopf = new Aufklapper { Style = (Style)FindResource("Gruppe"), Content = popupZahl };
            popupKopf.Click += (o, e) => ZeichneUnten();
            // Lange Details lassen sich auch mit den Pfeiltasten rollen.
            popupRolle.FocusVisualStyle = (Style)FindResource("FokusInnen"); popupRolle.ScrollChanged += (o, e) => popupRolle.Focusable = popupRolle.ScrollableHeight > 0;
            popupRolle.Content = popupListe; popupMehr.Children.Add(popupRolle);
            popupLeeren = Knopf("", () => { auftrag.Clear(); Zeichne(); FokusAuf(navHier); }, "Link"); popupLeeren.HorizontalAlignment = HorizontalAlignment.Left; popupLeeren.Margin = new Thickness(-9, 6, 0, 10);
            popupMehr.Children.Add(popupLeeren);
            popupAn = Knopf("", () => { var x = Anwenden(); }, "Haupt"); popupAn.SetResourceReference(Control.FontSizeProperty, "FsPopup"); DockPanel.SetDock(popupAn, Dock.Right);
            // Die Liste klappt nach oben auf, Anzahl und „Anwenden“ bleiben an ihrem Platz.
            var zeile = new DockPanel(); zeile.Children.Add(popupAn); zeile.Children.Add(popupKopf);
            popupPaket = Knopf("", () => { var x = PaketSpeichern(); }, "Link"); popupPaket.HorizontalAlignment = HorizontalAlignment.Left; popupPaket.Margin = new Thickness(-9, 6, 0, -6);
            var s = new StackPanel(); s.Children.Add(popupMehr); s.Children.Add(zeile); s.Children.Add(popupPaket);
            // Mit Tab in der Reihenfolge, in der man es liest: Anzahl, Liste, „Alle verwerfen“, „Anwenden“, „Als Installationspaket speichern“.
            KeyboardNavigation.SetTabNavigation(s, KeyboardNavigationMode.Local); KeyboardNavigation.SetTabNavigation(popupRolle, KeyboardNavigationMode.Local); popupKopf.TabIndex = 0; popupRolle.TabIndex = 1; popupLeeren.TabIndex = 2; popupAn.TabIndex = 3; popupPaket.TabIndex = 4;
            popup = Schwebend(s, new Thickness(), "AkRand"); popup.SetResourceReference(Border.PaddingProperty, "Pp"); schwebe.Children.Add(Schatten()); schwebe.Children.Add(popup);

            versionStand = Text("", "Leise", false, "FsKlein"); AutomationProperties.SetLiveSetting(versionStand, AutomationLiveSetting.Polite);
            var t = new StackPanel(); t.Children.Add(versionName = Text("", "Text", true)); t.Children.Add(versionStand); t.Margin = new Thickness(0, 0, 38, 0); // Platz für den Knopf zum Suchen
            var pfeil = Bild("M6 15 L12 9 L18 15", 12); Farbe(pfeil, Shape.StrokeProperty, "Leise"); DockPanel.SetDock(pfeil, Dock.Right);
            var d = new DockPanel(); d.Children.Add(pfeil); d.Children.Add(t);
            version = new Button { Content = d, Style = (Style)FindResource("Nav"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(8, 0, 8, 0) };
            version.Click += (o, e) => MenueAuf();
            // Der Knopf zum Suchen liegt neben dem Menüpfeil über der Version, nicht in ihr. So öffnet ein Klick darauf nicht das Menü.
            suchen = new Button { Content = suchZeichen = Bild(Info["Programm-Updates"].Icon, 14), Style = (Style)FindResource("Rund"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 40, 0) };
            suchen.Click += (o, e) => { var x = SucheUpdate(true); };
            var oben = new Grid(); oben.Children.Add(version); oben.Children.Add(suchen);
            zahnradZeichen = Bild(Info["Einstellungen"].Icon, 18); zahnrad = new Seitenknopf { HorizontalAlignment = HorizontalAlignment.Right }; Symbolknopf(zahnrad, zahnradZeichen); zahnrad.Click += (o, e) => Gehe("Einstellungen");
            symbole.Children.Add(Verweise()); symbole.Children.Add(zahnrad);
            fuss.Children.Add(oben); fuss.Children.Add(symbole);
            menue.MouseLeftButtonDown += (o, e) => MenueZu();
            KeyboardNavigation.SetTabNavigation(menue, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetDirectionalNavigation(menue, KeyboardNavigationMode.Cycle);
        }

        // ---------- Verweise und Zahnrad unter der Version ----------
        void Symbolknopf(Button b, Path zeichen) { b.Content = zeichen; b.Style = (Style)FindResource("Nav"); b.Width = 34; b.Height = 30; b.Padding = new Thickness(0); }

        // Das Zeichen von GitHub, unverändert aus github.com/primer/octicons (mark-github-24). Weltkugel und Tasse sind selbst gezeichnet.
        const string GitHubZeichen = "F1 M10.226 17.284c-2.965-.36-5.054-2.493-5.054-5.256 0-1.123.404-2.336 1.078-3.144-.292-.741-.247-2.314.09-2.965.898-.112 2.111.36 2.83 1.01.853-.269 1.752-.404 2.853-.404 1.1 0 1.999.135 2.807.382.696-.629 1.932-1.1 2.83-.988.315.606.36 2.179.067 2.942.72.854 1.101 2 1.101 3.167 0 2.763-2.089 4.852-5.098 5.234.763.494 1.28 1.572 1.28 2.807v2.336c0 .674.561 1.056 1.235.786 4.066-1.55 7.255-5.615 7.255-10.646C23.5 6.188 18.334 1 11.978 1 5.62 1 .5 6.188.5 12.545c0 4.986 3.167 9.12 7.435 10.669.606.225 1.19-.18 1.19-.786V20.63a2.9 2.9 0 0 1-1.078.224c-1.483 0-2.359-.808-2.987-2.313-.247-.607-.517-.966-1.034-1.033-.27-.023-.359-.135-.359-.27 0-.27.45-.471.898-.471.652 0 1.213.404 1.797 1.235.45.651.921.943 1.483.943.561 0 .92-.202 1.437-.719.382-.381.674-.718.944-.943";
        const string Weltkugel = "M12 3 A9 9 0 1 0 12 21 A9 9 0 1 0 12 3 M3 12 H21 M12 3 C7.5 7.5 7.5 16.5 12 21 C16.5 16.5 16.5 7.5 12 3";
        const string TasseMitHerz = "M3 5 H17 V15 A4 4 0 0 1 13 19 H7 A4 4 0 0 1 3 15 Z M17 7.5 H18.5 A3 3 0 0 1 18.5 13.5 H17 M10 15 L6.9 11.7 A1.9 1.9 0 0 1 10 9.5 A1.9 1.9 0 0 1 13.1 11.7 Z";

        UIElement Verweise()
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
            Action<string, string, string, bool> dazu = (name, ziel, zeichen, gefuellt) =>
            {
                var i = Bild(zeichen, 18); if (gefuellt) i.StrokeThickness = 0; Farbe(i, gefuellt ? Shape.FillProperty : Shape.StrokeProperty, "Zeichen");
                var b = new Button { Margin = new Thickness(0, 0, 6, 0), ToolTip = name }; Symbolknopf(b, i);
                AutomationProperties.SetName(b, name); b.Click += (o, e) => oeffne(ziel); s.Children.Add(b);
            };
            dazu(Sprache.T("Open GitHub project", "GitHub-Projekt öffnen"), Aktualisierung.Seite, GitHubZeichen, true);
            dazu(Sprache.T("Open website", "Webseite öffnen"), "https://wut.nilszh.de", Weltkugel, false);
            dazu(Sprache.T("Donate on Ko-fi", "Auf Ko-Fi spenden"), "https://ko-fi.com/nilszh", TasseMitHerz, false);
            return s;
        }

        string VersionStand { get { return sucht ? Sprache.T("Checking …", "Wird gesucht …") : neueVersion != null ? Sprache.T("Update available", "Update verfügbar") : geprueft ? Sprache.T("Up to date", "Aktuell") : Sprache.T("Not checked", "Nicht geprüft"); } }

        internal void ZeichneUnten()
        {
            versionName.Text = "WUT " + laufend; Zugang.Sag(versionStand, VersionStand); Farbe(versionStand, TextBlock.ForegroundProperty, neueVersion != null && !sucht ? "Ak" : "Leise");
            versionStand.FontWeight = neueVersion != null && !sucht ? FontWeights.SemiBold : FontWeights.Normal;
            version.ToolTip = updateStand == null ? null : updateStand(); version.IsEnabled = !beschaeftigt; AutomationProperties.SetName(version, "WUT " + laufend + ", " + VersionStand + Sprache.T(", open menu", ", Menü öffnen"));
            var name = Sprache.T("Check for updates", "Nach Updates suchen"); suchen.ToolTip = name; AutomationProperties.SetName(suchen, name); suchen.IsEnabled = !beschaeftigt && !sucht;
            // Während der Suche ist der Knopf gesperrt, das drehende Zeichen bleibt aber gut sichtbar.
            if (sucht && !beschaeftigt) suchen.Opacity = 1; else suchen.ClearValue(OpacityProperty);
            Farbe(suchZeichen, Shape.StrokeProperty, sucht ? "Ak" : "Text"); Drehe(suchZeichen, sucht);

            zahnrad.Offen = seite == "Einstellungen"; if (zahnrad.Offen) navHier = zahnrad; zahnrad.ToolTip = Seite("Einstellungen"); AutomationProperties.SetName(zahnrad, Seite("Einstellungen"));
            // Wie im Menü: kräftiger, in „technik“ auch in der Akzentfarbe.
            zahnradZeichen.StrokeThickness = zahnrad.Offen ? 2 : 1.5; Farbe(zahnradZeichen, Shape.StrokeProperty, zahnrad.Offen && stil == "technik" ? "Ak" : "Zeichen");

            var nurWeg = auftrag.Count > 0 && auftrag.All(p => p.Weg); popupAn.Content = AnwendenText(auftrag); popupAn.Style = (Style)FindResource(nurWeg ? "HauptWeg" : "Haupt"); Farbe(popup, Border.BorderBrushProperty, nurWeg ? "RotRand" : "AkRand"); popupLeeren.Content = Sprache.T("Discard all", "Alle verwerfen"); popupPaket.Content = Sprache.T("Save as installation package", "Als Installationspaket speichern");
            if (auftrag.Count == 0) popupKopf.IsChecked = false;
            var auf = popupKopf.IsChecked == true;
            if (auftrag.Count > 0 && schwebe.Visibility != Visibility.Visible) Blende(schwebe);
            schwebe.Visibility = auftrag.Count > 0 ? Visibility.Visible : Visibility.Collapsed; popup.IsEnabled = !beschaeftigt;
            popupMehr.Visibility = auf ? Visibility.Visible : Visibility.Collapsed;
            Zugang.Sag(popupZahl, Zahl(auftrag.Count)); AutomationProperties.SetName(schwebe, Sprache.T("Queue", "Auftrag")); AutomationProperties.SetName(popupKopf, Zahl(auftrag.Count) + Sprache.T(" queued", " vorgemerkt")); popupKopf.ToolTip = auf ? Sprache.T("Collapse", "Zuklappen") : Sprache.T("Show all changes", "Alle Änderungen zeigen");
            Platziere(); popupOffen.IntersectWith(auftrag.Select(p => p.K)); AutomationProperties.SetName(popupRolle, Sprache.T("Queued changes", "Vorgemerkte Änderungen"));
            // Beim Neuzeichnen bleibt der Fokus auf demselben Knopf.
            var hier = FocusManager.GetFocusedElement(this) as Control; var fokus = hier != null && popupListe.IsAncestorOf(hier) ? hier.Tag as string : null;
            popupListe.Children.Clear(); if (!auf) return;
            foreach (var p in auftrag) popupListe.Children.Add(PopupZeile(p));
            var neu = fokus == null ? null : PopupKnopf(fokus); if (neu != null) neu.Focus(); else if (fokus != null) popupKopf.Focus();
        }

        // Etwas breiter als nötig ist gut lesbar. Im schmalen Fenster bleibt trotzdem ein Teil der Seite frei.
        void Platziere()
        {
            var b = Kompakt ? 384.0 : 430; schwebe.Width = platzRechts > 0 ? Math.Min(b, Math.Max(Math.Min(336, platzRechts - 40), platzRechts * .68)) : b;
            // Kurze Meldungen erscheinen neben dem Popup. Ist dort zu wenig Platz, darüber.
            var da = auftrag.Count > 0; var daneben = platzRechts - schwebe.Width > 330;
            meldung.Margin = !da ? new Thickness(Spalte + 16, 0, 16, 24) : daneben ? new Thickness(Spalte + 16, 0, schwebe.Width + 42, 24) : new Thickness(Spalte + 16, 0, 16, schwebe.ActualHeight + 32);
        }

        Control PopupKnopf(string tag) { return Steuerelemente(popupListe).FirstOrDefault(x => x.Tag as string == tag); }

        // Ein Eintrag im Popup: Name und Art, rechts „Details“ und das Kreuz, darunter die aufgeklappte Erklärung.
        UIElement PopupZeile(Posten p)
        {
            var luft = Kompakt ? 6 : 10;
            var k = p.K; var kreuz = Bild("M6 6 L18 18 M18 6 L6 18", 11); Farbe(kreuz, Shape.StrokeProperty, "Text");
            var x = Knopf("", () => Verwirf(k), "Link"); x.Tag = "x:" + k; x.Content = kreuz; x.Padding = new Thickness(7); x.Margin = new Thickness(4, 0, 0, 0); x.ToolTip = Sprache.T("Discard", "Verwerfen"); x.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(x, Dock.Right);
            AutomationProperties.SetName(x, Sprache.T("Discard: " + p.Name(), p.Name() + " verwerfen"));
            var t = new StackPanel(); t.Children.Add(Text(p.Name(), "Text", true)); t.Children.Add(Text(p.Art(), p.Weg ? "Rot" : "Leise", p.Weg, "FsKlein"));
            var platz = new StackPanel(); var z = new StackPanel(); var b = new Aufklapper { Content = "Details", Style = (Style)FindResource("Klapp"), Tag = "?:" + k, IsChecked = popupOffen.Contains(k), Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top };
            AutomationProperties.SetName(b, Sprache.T("Details about ", "Details zu ") + p.Name()); DockPanel.SetDock(b, Dock.Right);
            Action zeig = () =>
            {
                platz.Children.Clear(); if (b.IsChecked != true) return;
                var e = Erklaerung(p); e.Margin = new Thickness(0, Kompakt ? 4 : 8, 0, 0);
                if (p.Risiko > 0) { var m = Marke(RisikoText(p.Risiko), p.Risiko); m.HorizontalAlignment = HorizontalAlignment.Left; m.Margin = new Thickness(0, 0, 0, 4); e.Children.Insert(0, m); }
                platz.Children.Add(e);
            };
            b.Click += (o, e) =>
            {
                if (b.IsChecked == true) popupOffen.Add(k); else popupOffen.Remove(k); zeig(); if (b.IsChecked != true) return;
                // Was gerade aufging, rückt so weit wie möglich ins Bild, der Name bleibt dabei sichtbar.
                UpdateLayout(); var oben = z.TranslatePoint(new Point(), popupListe).Y; var unten = oben + z.ActualHeight;
                if (unten > popupRolle.VerticalOffset + popupRolle.ViewportHeight) popupRolle.ScrollToVerticalOffset(Math.Min(oben, unten - popupRolle.ViewportHeight));
            };
            var d = new DockPanel(); KeyboardNavigation.SetTabNavigation(d, KeyboardNavigationMode.Local); b.TabIndex = 0; x.TabIndex = 1; d.Children.Add(x); d.Children.Add(b); d.Children.Add(t); z.Children.Add(d); z.Children.Add(platz); zeig();
            var r = new Border { Child = z, Padding = new Thickness(0, luft, 0, luft), BorderThickness = new Thickness(0, 0, 0, 1) }; Farbe(r, Border.BorderBrushProperty, "Rand"); return r;
        }

        // Wird nur entfernt oder gelöscht, sagt das der Knopf selbst.
        internal static string AnwendenText(ICollection<Posten> l)
        {
            if (l.Count == 0 || !l.All(p => p.Weg)) return Sprache.T("Apply", "Anwenden");
            if (l.All(p => p.Loescht)) { var n = Sprache.Anzahl(l.Count, "entry", "entries", "Eintrag", "Einträge"); return Sprache.T("Delete " + n, n + " löschen"); }
            var was = l.All(p => p.K.StartsWith("a:")) ? Sprache.Anzahl(l.Count, "app", "apps", "App", "Apps") : l.All(p => p.K.StartsWith("d:")) ? Sprache.Anzahl(l.Count, "program", "programs", "Programm", "Programme") : Sprache.Anzahl(l.Count, "entry", "entries", "Eintrag", "Einträge");
            return Sprache.T("Remove " + was, was + " entfernen");
        }

        // Entfernt einen Eintrag. Der Fokus geht auf den nächsten, damit es mit der Tastatur weitergeht.
        void Verwirf(string k)
        {
            var i = auftrag.FindIndex(p => p.K == k); auftrag.RemoveAll(p => p.K == k); Zeichne();
            FokusAuf(auftrag.Count == 0 ? navHier : (UIElement)PopupKnopf("x:" + auftrag[Math.Min(i, auftrag.Count - 1)].K) ?? popupKopf);
        }

        // ---------- Versionsmenü ----------
        void MenueAuf()
        {
            if (beschaeftigt) return;
            MerkeFokus();
            var s = new StackPanel();
            Action<string, Action, bool, bool> dazu = (name, tu, an, wichtig) =>
            {
                var b = new Button { Content = Text(name, wichtig ? "Ak" : "Text", wichtig), Style = (Style)FindResource("Nav"), IsEnabled = an }; AutomationProperties.SetName(b, name);
                b.Click += (o, e) => { MenueZu(); tu(); }; s.Children.Add(b);
            };
            if (neueVersion != null) dazu(Sprache.T("Install update to " + Aktualisierung.LiesVersion(neueVersion.tag_name), "Update auf " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " installieren"), () => { var x = Wechsle(neueVersion); }, !sucht, true);
            dazu(Sprache.T("Check for updates", "Nach Updates suchen"), () => { var x = SucheUpdate(true); }, !sucht, false);
            dazu(Sprache.T("Older version …", "Ältere Version …"), () => { var x = AeltereVersion(); }, true, false);
            var r = new Bereich(AutomationControlType.Menu) { MinWidth = Spalte - 16, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(8, 8, 8, fuss.ActualHeight + 4) };
            r.Children.Add(Schatten()); r.Children.Add(Schwebend(s, new Thickness(5), "KnRand")); Blende(r);
            AutomationProperties.SetName(r, "WUT " + laufend);
            r.MouseLeftButtonDown += (o, e) => e.Handled = true;
            menue.Children.Clear(); menue.Children.Add(r); menue.Visibility = Visibility.Visible;
            KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.None); abbrechen = MenueZu;
            FokusAuf(s.Children.OfType<Button>().First(b => b.IsEnabled));
        }
        void MenueZu()
        {
            if (menue.Visibility != Visibility.Visible) return;
            menue.Visibility = Visibility.Collapsed; menue.Children.Clear(); abbrechen = null; KeyboardNavigation.SetTabNavigation(flaeche, KeyboardNavigationMode.Continue); FokusZurueck();
        }

        // ---------- Tastatur ----------
        // true: die Taste ist erledigt.
        internal bool Taste(Key k, bool gehalten)
        {
            // Eine gehaltene Eingabetaste darf den Dialog, den sie geöffnet hat, nicht gleich bestätigen.
            if (k == Key.Enter && gehalten) return true;
            if (k != Key.Escape) return false;
            if (abbrechen != null) { abbrechen(); return true; }
            if (beschaeftigt || popupKopf.IsChecked != true) return false;
            popupKopf.IsChecked = false; var f = popup.IsKeyboardFocusWithin; ZeichneUnten(); if (f) FokusAuf(popupKopf);
            return true;
        }
        void FokusAuf(UIElement e) { Dispatcher.BeginInvoke(new Action(() => e.Focus()), DispatcherPriority.Input); }
        void MerkeFokus() { if (vorher == null) vorher = FocusManager.GetFocusedElement(this) ?? navHier; }
        // Wartet kurz, denn oft folgt gleich der nächste Dialog.
        void FokusZurueck()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (vorher == null || decke.Visibility == Visibility.Visible || menue.Visibility == Visibility.Visible) return;
                var e = vorher as UIElement; vorher = null;
                if (e == null || !e.IsVisible || !e.IsEnabled) e = Finde(flaeche, e as Control) ?? navHier; // neu gezeichnet: derselbe Knopf
                e.Focus();
            }), DispatcherPriority.Input);
        }
    }
}
