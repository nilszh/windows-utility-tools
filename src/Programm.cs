using System;
using System.Windows;

namespace WinUtilityTools
{
    public static class Programm
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var nachUpdate = Array.IndexOf(args, Aktualisierung.Schalter) >= 0;
            Lage.Bestimme();
            // Vor allem anderen, auch vor Gesperrt(): Dort entstünde schon WUT-Data. Sprache.Lies liest nur.
            var archiv = Archivstart.Ordner(Lage.Ordner);
            if (archiv != null) { Sprache.Lies(); MessageBox.Show(Archivstart.Text(Archivstart.Daten(archiv)), Projekt.Name, MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (Lage.Art == Laufart.Portabel) { var grund = Lage.Gesperrt(); if (grund != null) { Sprache.Lies(); MessageBox.Show(Lage.GesperrtText(grund), Projekt.Name, MessageBoxButton.OK, MessageBoxImage.Warning); return; } }
            Sprache.Lies(); // Schon für die Meldung gleich. Hier nur lesen, sonst entfällt die Übernahme.
            // Nach einem Update kurz warten, bis die alte Version beendet ist.
            using (var sperre = Sperre.Nimm(Sperre.Namen, nachUpdate ? 20000 : 0))
            {
                if (nachUpdate) System.Threading.Tasks.Task.Run(new Action(Aktualisierung.RaeumeAuf));
                if (sperre == null) { MessageBox.Show(Projekt.Name + Sprache.T(" is already running.", " läuft schon."), Projekt.Name); return; }
                // Nur hier, nicht im Fenster: Tests öffnen das Fenster und dürfen nichts übernehmen.
                // Die portable Art übernimmt nichts vom PC.
                if (Lage.Art != Laufart.Portabel)
                {
                    Fenster.Einstellungen = Uebernahme.Ort(Fenster.Einstellungen, @"HKCU\Software\" + Projekt.FrueherName);
                    Speicher.Basis = Uebernahme.Ort(Speicher.Basis, @"HKLM\SOFTWARE\" + Projekt.FrueherName);
                }
                Installation.Vermerke(Aktualisierung.Jetzige);
                Sprache.Lies();
                var app = new Application();
                app.DispatcherUnhandledException += (o, e) =>
                {
                    Protokoll.Schreib(Sprache.T("Unexpected error: ", "Unerwarteter Fehler: ") + e.Exception);
                    MessageBox.Show(Sprache.T("An unexpected error occurred:\n\n", "Es ist ein unerwarteter Fehler aufgetreten:\n\n") + e.Exception.Message + Sprache.T("\n\nSee the log for details:\n", "\n\nDetails stehen im Protokoll unter\n") + Protokoll.Ordner, Projekt.Name, MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };
                app.Run(new Fenster());
            }
        }
    }
}
