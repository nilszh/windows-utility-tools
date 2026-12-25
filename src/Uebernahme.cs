// Umzug vom früheren Namen „Windows Utility Tools“: gespeicherte Werte übernehmen und nie zwei Versionen zugleich laufen lassen.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace WinUtilityTools
{
    public static class Uebernahme
    {
        // Dieser Schlüssel liegt neben dem neuen, solange kopiert wird. Er entsteht vor ihm und verschwindet als Allerletztes.
        // Nicht umbenennen statt kopieren: Das Umbenennen von Registry-Schlüsseln hat einen Bluescreen in Windows ausgelöst (Fehler im Kern, 25-12-2026).
        internal const string Marke = ".Umzug";
        internal static Action vorSchritt = () => { }; // Tests brechen hier ab, vor jeder einzelnen Änderung.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegQueryValueExW(SafeRegistryHandle k, string name, IntPtr frei, out int art, byte[] daten, ref int laenge);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegSetValueExW(SafeRegistryHandle k, string name, int frei, int art, byte[] daten, int laenge);

        // Liefert den Schlüssel, mit dem dieser Lauf arbeitet. Der alte wird einmal in den neuen kopiert und bleibt selbst liegen.
        // Der neue gilt nur ohne Marke, dann wird er nie mehr überschrieben. Mit Marke ist er halb und wird neu angefangen.
        // Klappt das nicht, gilt für diesen Lauf weiter der alte. So geht nichts verloren, und der nächste Start versucht es wieder.
        public static string Ort(string neu, string alt)
        {
            try
            {
                var marke = neu + Marke;
                if (!Registrierung.Gibt(marke) && (Registrierung.Gibt(neu) || !Registrierung.Gibt(alt))) return neu;
                // Halb, aber der alte Schlüssel fehlt: Das Halbe bleibt liegen und wird nicht benutzt.
                if (!Registrierung.Gibt(alt)) return alt;
                string a, n, m;
                using (var wa = Registrierung.Wurzel(alt, out a)) using (var wn = Registrierung.Wurzel(neu, out n))
                {
                    m = n + Marke;
                    vorSchritt(); using (wn.CreateSubKey(m)) { }
                    vorSchritt(); wn.DeleteSubKeyTree(n, false);
                    vorSchritt(); using (var von = wa.OpenSubKey(a)) using (var nach = wn.CreateSubKey(n)) Kopiere(von, nach);
                    vorSchritt(); wn.DeleteSubKey(m);
                }
                Protokoll.Schreib(Sprache.T("Migrated: " + alt + " to " + neu, "Übernommen: " + alt + " nach " + neu));
                return neu;
            }
            catch (Exception x) { Protokoll.Schreib(Sprache.T("Migrating " + alt + " failed, the old location stays in use: ", "Übernahme von " + alt + " gescheitert, der alte Ort gilt weiter: ") + x); return alt; }
        }

        // Typnummer und rohe Bytes statt der .NET-Werte, damit auch seltene Typen genau erhalten bleiben.
        static void Kopiere(RegistryKey von, RegistryKey nach)
        {
            foreach (var n in von.GetValueNames())
            {
                vorSchritt(); int art, l = 0; Pruefe(RegQueryValueExW(von.Handle, n, IntPtr.Zero, out art, null, ref l));
                var d = new byte[l]; Pruefe(RegQueryValueExW(von.Handle, n, IntPtr.Zero, out art, d, ref l)); Pruefe(RegSetValueExW(nach.Handle, n, 0, art, d, l));
            }
            foreach (var n in von.GetSubKeyNames()) { vorSchritt(); using (var v = von.OpenSubKey(n)) using (var z = nach.CreateSubKey(n)) Kopiere(v, z); }
        }

        static void Pruefe(int code) { if (code != 0) throw new Win32Exception(code); }
    }

    // Hält alle Namen zugleich, auch den von Versionen vor 0.4.0. Die prüfen nur ihren eigenen.
    public sealed class Sperre : IDisposable
    {
        public static readonly string[] Namen = { @"Local\WindowsUtilityTools", @"Local\WinUtilityTools" };
        readonly List<Mutex> alle = new List<Mutex>();

        // null, wenn schon eine Version läuft und sich nicht rechtzeitig beendet.
        public static Sperre Nimm(string[] namen, int warten)
        {
            var s = new Sperre();
            foreach (var n in namen)
            {
                bool frei; var m = new Mutex(true, n, out frei); s.alle.Add(m);
                if (!frei && warten > 0) try { frei = m.WaitOne(warten); } catch (AbandonedMutexException) { frei = true; }
                if (!frei) { s.Dispose(); return null; }
            }
            return s;
        }
        public void Dispose() { foreach (var m in alle) m.Dispose(); alle.Clear(); }
    }
}
