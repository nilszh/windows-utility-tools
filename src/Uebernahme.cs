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
        internal const string Halb = ".neu"; // Endung des Schlüssels, solange noch kopiert wird
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegQueryValueExW(SafeRegistryHandle k, string name, IntPtr frei, out int art, byte[] daten, ref int laenge);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegSetValueExW(SafeRegistryHandle k, string name, int frei, int art, byte[] daten, int laenge);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RegRenameKey(SafeRegistryHandle eltern, string alt, string neu);

        // Liefert den Schlüssel, mit dem dieser Lauf arbeitet. Gibt es den neuen noch nicht, wird der alte einmal hineinkopiert und bleibt selbst liegen.
        // Klappt das nicht, gilt für diesen Lauf weiter der alte. So geht nichts verloren, und der nächste Start versucht es wieder.
        public static string Ort(string neu, string alt)
        {
            try
            {
                if (!Registrierung.Gibt(neu) && Registrierung.Gibt(alt)) { Kopiere(alt, neu + Halb); Benenne(neu + Halb, neu); Protokoll.Schreib("Übernommen: " + alt + " nach " + neu); }
                return neu;
            }
            catch (Exception x) { Protokoll.Schreib("Übernahme von " + alt + " gescheitert, der alte Ort gilt weiter: " + x); return alt; }
        }

        // Reste eines abgebrochenen Versuchs fallen vorher weg.
        internal static void Kopiere(string alt, string ziel)
        {
            string a, z;
            using (var wa = Registrierung.Wurzel(alt, out a)) using (var wz = Registrierung.Wurzel(ziel, out z))
            {
                wz.DeleteSubKeyTree(z, false);
                using (var von = wa.OpenSubKey(a)) using (var nach = wz.CreateSubKey(z)) Kopiere(von, nach);
            }
        }
        // Typnummer und rohe Bytes statt der .NET-Werte, damit auch seltene Typen genau erhalten bleiben.
        static void Kopiere(RegistryKey von, RegistryKey nach)
        {
            foreach (var n in von.GetValueNames())
            {
                int art, l = 0; Pruefe(RegQueryValueExW(von.Handle, n, IntPtr.Zero, out art, null, ref l));
                var d = new byte[l]; Pruefe(RegQueryValueExW(von.Handle, n, IntPtr.Zero, out art, d, ref l)); Pruefe(RegSetValueExW(nach.Handle, n, 0, art, d, l));
            }
            foreach (var n in von.GetSubKeyNames()) using (var v = von.OpenSubKey(n)) using (var z = nach.CreateSubKey(n)) Kopiere(v, z);
        }

        // Ein einziger Schritt: Der neue Schlüssel ist entweder vollständig da oder gar nicht. Einen vorhandenen überschreibt Windows nicht.
        internal static void Benenne(string halb, string neu)
        {
            string h; int i = halb.LastIndexOf('\\');
            using (var w = Registrierung.Wurzel(halb.Substring(0, i), out h)) using (var eltern = w.OpenSubKey(h, true))
                Pruefe(RegRenameKey(eltern.Handle, halb.Substring(i + 1), neu.Substring(neu.LastIndexOf('\\') + 1)));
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
