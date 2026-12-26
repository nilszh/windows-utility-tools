// Startet ein Programm ohne Administratorrechte, im Konto und mit den Rechten der laufenden Windows-Oberfläche.
// Das Installationspaket bringt genau diese Datei mit, nur ohne Kommentare. Deshalb braucht sie nichts aus dem Rest von WUT.
// Die Ausgabe kommt durch eine Pipe: Es gibt keine Datei und keine Aufgabe, die jemand austauschen oder die zurückbleiben könnte.
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace WinUtilityTools
{
    public static class OhneRechte
    {
        // Grund ist gesetzt, wenn gar nichts gestartet wurde: „shell“ = keine Oberfläche, „account“ = sie gehört einem anderen Konto, „elevated“ = auch sie hat Adminrechte.
        public class Ergebnis { public string Grund; public int Code; public string Text = ""; }

        [StructLayout(LayoutKind.Sequential)] struct Sicherheit { public int Laenge; public IntPtr Beschreibung; public int Erben; }
        [StructLayout(LayoutKind.Sequential)] struct Prozess { public IntPtr Griff, Faden; public int Id, FadenId; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Start { public int Laenge; public string R1, Desktop, Titel; public int X, Y, B, H, ZB, ZH, Farbe, Flags; public short Zeigen, R2; public IntPtr R3, Ein, Aus, Fehler; }

        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr fenster, out int id);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int rechte, bool erben, int id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CreatePipe(out IntPtr lesen, out IntPtr schreiben, ref Sicherheit s, int groesse);
        [DllImport("kernel32.dll")] static extern bool PeekNamedPipe(IntPtr h, IntPtr puffer, int groesse, IntPtr gelesen, out int da, IntPtr rest);
        [DllImport("kernel32.dll")] static extern bool ReadFile(IntPtr h, byte[] puffer, int laenge, out int gelesen, IntPtr o);
        [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h, int ms);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetExitCodeProcess(IntPtr h, out int code);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr prozess, int rechte, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool GetTokenInformation(IntPtr token, int klasse, out int wert, int laenge, out int gebraucht);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool DuplicateTokenEx(IntPtr token, int rechte, IntPtr s, int stufe, int art, out IntPtr neu);
        [DllImport("userenv.dll", SetLastError = true)] static extern bool CreateEnvironmentBlock(out IntPtr umgebung, IntPtr token, bool erben);
        [DllImport("userenv.dll")] static extern bool DestroyEnvironmentBlock(IntPtr umgebung);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CreateProcessWithTokenW(IntPtr token, int anmeldung, string programm, StringBuilder befehl, int flags, IntPtr umgebung, string ordner, ref Start start, out Prozess prozess);

        static void Pruefe(bool ok) { if (!ok) throw new Win32Exception(); }
        static void Zu(ref IntPtr h) { if (h != IntPtr.Zero) CloseHandle(h); h = IntPtr.Zero; }

        // Nach der ersten Anmeldung und nach einem Neustart des Explorers dauert es einen Moment, bis die Oberfläche da ist.
        static IntPtr Oberflaeche(int sekunden)
        {
            for (int i = 0; ; i++)
            {
                int id; var f = GetShellWindow(); if (f != IntPtr.Zero && GetWindowThreadProcessId(f, out id) != 0) { var h = OpenProcess(0x1000, false, id); if (h != IntPtr.Zero) return h; }
                if (i >= sekunden * 4) return IntPtr.Zero;
                System.Threading.Thread.Sleep(250);
            }
        }

        // „winget.exe“ ist nur ein Verweis auf eine App. Über die Eingabeaufforderung löst ihn ein gewöhnlicher Prozess des Benutzers auf, so wie immer.
        // „/d“ und „/v:off“ schalten ab, was in der Registry des Benutzers für cmd.exe eingestellt sein kann.
        static string Cmd { get { return Environment.SystemDirectory + "\\cmd.exe"; } }
        internal static string Befehl(string exe, string argumente) { return "/d /v:off /s /c \"\"" + exe + "\" " + argumente + "\""; }

        public static Ergebnis Starte(string exe, string argumente, Action<string> zeile, int warte)
        {
            IntPtr shell = IntPtr.Zero, alt = IntPtr.Zero, token = IntPtr.Zero, umgebung = IntPtr.Zero, lesen = IntPtr.Zero, aus = IntPtr.Zero, ein = IntPtr.Zero, leer = IntPtr.Zero; var p = new Prozess();
            try
            {
                shell = Oberflaeche(warte); if (shell == IntPtr.Zero) return new Ergebnis { Grund = "shell" };
                Pruefe(OpenProcessToken(shell, 0xA, out alt));
                using (var ich = WindowsIdentity.GetCurrent()) using (var dort = new WindowsIdentity(alt)) if (!ich.User.Equals(dort.User)) return new Ergebnis { Grund = "account" };
                int hoch, n; Pruefe(GetTokenInformation(alt, 20, out hoch, 4, out n)); if (hoch != 0) return new Ergebnis { Grund = "elevated" };
                Pruefe(DuplicateTokenEx(alt, 0x18B, IntPtr.Zero, 2, 1, out token)); Pruefe(CreateEnvironmentBlock(out umgebung, token, false));

                var s = new Sicherheit { Erben = 1 }; s.Laenge = Marshal.SizeOf(s);
                Pruefe(CreatePipe(out lesen, out aus, ref s, 0)); Pruefe(CreatePipe(out ein, out leer, ref s, 0)); Zu(ref leer);
                var start = new Start { Flags = 0x100, Ein = ein, Aus = aus, Fehler = aus }; start.Laenge = Marshal.SizeOf(start);
                Pruefe(CreateProcessWithTokenW(token, 0, Cmd, new StringBuilder("\"" + Cmd + "\" " + Befehl(exe, argumente)), 0x08000400, umgebung, Environment.SystemDirectory, ref start, out p));
                Zu(ref aus); Zu(ref ein);
                var text = Lies(lesen, p.Griff, zeile); int code; Pruefe(GetExitCodeProcess(p.Griff, out code));
                return new Ergebnis { Code = code, Text = text };
            }
            finally
            {
                if (umgebung != IntPtr.Zero) DestroyEnvironmentBlock(umgebung);
                Zu(ref p.Faden); Zu(ref p.Griff); Zu(ref lesen); Zu(ref aus); Zu(ref ein); Zu(ref leer); Zu(ref token); Zu(ref alt); Zu(ref shell);
            }
        }

        // Was hier ankommt, schreibt ein Prozess ohne Adminrechte. Es ist nur Text: ohne Steuerzeichen, je Zeile und insgesamt begrenzt.
        // Gewartet wird auf den Prozess, nicht auf das Ende der Pipe. Ein Programm, das der Installer offen lässt, hält deshalb nichts auf.
        const int Hoechstens = 1 << 20, JeZeile = 2000;
        internal static string Lies(IntPtr pipe, IntPtr prozess, Action<string> zeile)
        {
            var alles = new StringBuilder(); var z = new StringBuilder(); var lies = Encoding.UTF8.GetDecoder(); var puffer = new byte[8192]; var zeichen = new char[8193];
            Action fertig = () =>
            {
                var t = z.ToString().TrimEnd(); z.Length = 0; if (t.Length == 0 || alles.Length + t.Length > Hoechstens) return;
                alles.AppendLine(t); foreach (var c in t) if (char.IsLetter(c)) { if (zeile != null) zeile(t.Trim()); break; }
            };
            while (true)
            {
                var ende = WaitForSingleObject(prozess, 0) == 0; int da, n; if (!PeekNamedPipe(pipe, IntPtr.Zero, 0, IntPtr.Zero, out da, IntPtr.Zero)) da = 0;
                for (var rest = da; rest > 0 && ReadFile(pipe, puffer, Math.Min(rest, puffer.Length), out n, IntPtr.Zero) && n > 0; rest -= n)
                    for (int i = 0, m = lies.GetChars(puffer, 0, n, zeichen, 0); i < m; i++)
                        if (zeichen[i] == '\n' || zeichen[i] == '\r') fertig(); else if (!char.IsControl(zeichen[i]) && z.Length < JeZeile) z.Append(zeichen[i]);
                if (ende) { fertig(); return alles.ToString(); }
                if (da == 0) WaitForSingleObject(prozess, 50);
            }
        }
    }
}
