using System;
using System.Threading;
using System.Windows;

namespace WindowsUtilityTools
{
    public static class Programm
    {
        [STAThread]
        public static void Main()
        {
            bool erste;
            using (new Mutex(true, @"Local\WindowsUtilityTools", out erste))
            {
                if (!erste) { MessageBox.Show("Windows Utility Tools läuft schon.", "Windows Utility Tools"); return; }
                var app = new Application();
                app.DispatcherUnhandledException += (o, e) =>
                {
                    Protokoll.Schreib("Unerwarteter Fehler: " + e.Exception);
                    MessageBox.Show("Es ist ein unerwarteter Fehler aufgetreten:\n\n" + e.Exception.Message + "\n\nDetails stehen im Protokoll unter\n" + Protokoll.Ordner, "Windows Utility Tools", MessageBoxButton.OK, MessageBoxImage.Error);
                    e.Handled = true;
                };
                app.Run(new Fenster());
            }
        }
    }
}
