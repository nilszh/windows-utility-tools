// Unten rechts schwebt das Popup mit den vorgemerkten Änderungen, unten links steht die Version mit ihrem Menü.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WindowsUtilityTools
{
    public partial class Fenster
    {
        const double Spalte = 232, PopupBreite = 310;
        readonly Border popup = new Border { BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 12, 10) };
        // Der Schatten liegt auf einer eigenen Fläche dahinter, sonst würde die Schrift unscharf. Rechts bleibt die Bildlaufleiste frei.
        readonly Grid schwebe = new Grid { Width = PopupBreite, Margin = new Thickness(0, 0, 26, 20), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Visibility = Visibility.Collapsed };
        readonly ScrollViewer popupRolle = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        readonly StackPanel popupListe = new StackPanel { Margin = new Thickness(0, 0, 4, 0) }, popupMehr = new StackPanel { Visibility = Visibility.Collapsed };
        readonly Grid menue = new Grid { Background = Brushes.Transparent, Visibility = Visibility.Collapsed };
        TextBlock popupZahl, versionName, versionStand; ToggleButton popupKopf; Button popupAn, version, navHier;
        IInputElement vorher; // Hatte den Fokus, bevor Menü oder Dialog aufging.

        void BaueUnten()
        {
            var schatten = new Border { Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 22, ShadowDepth = 4, Direction = 270, Opacity = .45 } };
            Farbe(schatten, Border.BackgroundProperty, "Fl"); schatten.SetResourceReference(Border.CornerRadiusProperty, "R"); schwebe.Children.Add(schatten); schwebe.Children.Add(popup);
            Farbe(popup, Border.BackgroundProperty, "Fl"); Farbe(popup, Border.BorderBrushProperty, "Ak"); popup.SetResourceReference(Border.CornerRadiusProperty, "R");
            popupZahl = Text("", "Text", true); AutomationProperties.SetLiveSetting(popupZahl, AutomationLiveSetting.Polite);
            popupKopf = new ToggleButton { Style = (Style)FindResource("Gruppe"), Content = popupZahl };
            popupKopf.Click += (o, e) => ZeichneUnten();
            popupRolle.Content = popupListe; popupMehr.Children.Add(popupRolle);
            var leeren = Knopf("Alle verwerfen", () => { auftrag.Clear(); Zeichne(); FokusAuf(navHier); }, "Link"); leeren.HorizontalAlignment = HorizontalAlignment.Left; leeren.Margin = new Thickness(-6, 4, 0, 8);
            popupMehr.Children.Add(leeren);
            popupAn = Knopf("Anwenden", () => { var x = Anwenden(); }, "Haupt"); DockPanel.SetDock(popupAn, Dock.Right);
            // Die Liste klappt nach oben auf, Anzahl und „Anwenden“ bleiben an ihrem Platz.
            var zeile = new DockPanel(); zeile.Children.Add(popupAn); zeile.Children.Add(popupKopf);
            var s = new StackPanel(); s.Children.Add(popupMehr); s.Children.Add(zeile); popup.Child = s;

            versionStand = Text("", "Leise", false, "FsKlein");
            var t = new StackPanel(); t.Children.Add(versionName = Text("", "Text", true)); t.Children.Add(versionStand);
            var pfeil = Bild("M6 15 L12 9 L18 15", 12); Farbe(pfeil, Shape.StrokeProperty, "Leise"); DockPanel.SetDock(pfeil, Dock.Right);
            var d = new DockPanel(); d.Children.Add(pfeil); d.Children.Add(t);
            version = new Button { Content = d, Style = (Style)FindResource("Nav"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(8, 0, 8, 8) };
            version.Click += (o, e) => MenueAuf();
            menue.MouseLeftButtonDown += (o, e) => MenueZu();
            KeyboardNavigation.SetTabNavigation(menue, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetDirectionalNavigation(menue, KeyboardNavigationMode.Cycle);
        }

        string VersionStand { get { return sucht ? "Wird gesucht …" : neueVersion != null ? "Update verfügbar" : geprueft ? "Aktuell" : "Nicht geprüft"; } }

        internal void ZeichneUnten()
        {
            versionName.Text = "WUT " + laufend; versionStand.Text = VersionStand; Farbe(versionStand, TextBlock.ForegroundProperty, neueVersion != null && !sucht ? "Ak" : "Leise");
            versionStand.FontWeight = neueVersion != null && !sucht ? FontWeights.SemiBold : FontWeights.Normal;
            version.ToolTip = updateStand; version.IsEnabled = !beschaeftigt; AutomationProperties.SetName(version, "WUT " + laufend + ", " + VersionStand + ", Menü öffnen");

            if (auftrag.Count == 0) popupKopf.IsChecked = false;
            var auf = popupKopf.IsChecked == true;
            schwebe.Visibility = auftrag.Count > 0 ? Visibility.Visible : Visibility.Collapsed; popup.IsEnabled = !beschaeftigt;
            popupMehr.Visibility = auf ? Visibility.Visible : Visibility.Collapsed;
            popupZahl.Text = Zahl(auftrag.Count); AutomationProperties.SetName(popupKopf, Zahl(auftrag.Count) + " vorgemerkt"); popupKopf.ToolTip = auf ? "Zuklappen" : "Alle Änderungen zeigen";
            // Kurze Meldungen erscheinen neben dem Popup, nicht darauf.
            meldung.Margin = new Thickness(Spalte + 16, 0, auftrag.Count > 0 ? PopupBreite + 42 : 16, 24);
            popupListe.Children.Clear(); if (!auf) return;
            foreach (var p in auftrag)
            {
                var k = p.K; var kreuz = Bild("M6 6 L18 18 M18 6 L6 18", 11); Farbe(kreuz, Shape.StrokeProperty, "Text");
                var x = Knopf("", () => Verwirf(k), "Link"); x.Content = kreuz; x.Padding = new Thickness(7); x.Margin = new Thickness(4, 0, 0, 0); x.ToolTip = "Entfernen"; x.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(x, Dock.Right);
                AutomationProperties.SetName(x, p.Name + " entfernen");
                var t = new StackPanel(); t.Children.Add(Text(p.Name, "Text", true, "FsKlein")); var a = Text(p.Art, "Leise"); a.FontSize = 12; t.Children.Add(a);
                var d = new DockPanel { Margin = new Thickness(0, 6, 0, 2) }; d.Children.Add(x); d.Children.Add(t); popupListe.Children.Add(d);
            }
        }

        // Entfernt einen Eintrag. Der Fokus geht auf den nächsten, damit es mit der Tastatur weitergeht.
        void Verwirf(string k)
        {
            var i = auftrag.FindIndex(p => p.K == k); auftrag.RemoveAll(p => p.K == k); Zeichne();
            FokusAuf(auftrag.Count == 0 ? navHier : (UIElement)((DockPanel)popupListe.Children[Math.Min(i, auftrag.Count - 1)]).Children[0]);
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
            if (neueVersion != null) dazu("Update auf " + Aktualisierung.LiesVersion(neueVersion.tag_name) + " installieren", () => { var x = Wechsle(neueVersion); }, !sucht, true);
            dazu("Nach Updates suchen", () => { var x = SucheUpdate(true); }, !sucht, false);
            dazu("Ältere Version …", () => { var x = AeltereVersion(); }, true, false);
            var r = new Border { Child = s, BorderThickness = new Thickness(1), Padding = new Thickness(4), MinWidth = Spalte - 16, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(8, 8, 8, version.ActualHeight + 12) };
            Farbe(r, Border.BackgroundProperty, "Fl"); Farbe(r, Border.BorderBrushProperty, "Leise"); r.SetResourceReference(Border.CornerRadiusProperty, "R");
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
                if (e == null || !e.IsVisible || !e.IsEnabled) e = navHier;
                e.Focus();
            }), DispatcherPriority.Input);
        }
    }
}
