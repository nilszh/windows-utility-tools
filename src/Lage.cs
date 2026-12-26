// Welche Art von WUT läuft (installiert, portabel, einzelne Datei) und wo ihre Daten liegen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public enum Laufart { Einzeln, Installiert, Portabel }

    public static class Lage
    {
        // Liegt diese Datei neben der .exe, ist WUT portabel und legt alles Eigene in den Ordner daneben.
        public const string Marke = "WinUtilityTools.portable", DatenName = "WUT-Data";
        internal static string Exe = Assembly.GetExecutingAssembly().Location; // Tests setzen hier und unten nachgestellte Orte ein.
        internal static Func<string> Pc = () => Registrierung.Lies(@"HKLM\SOFTWARE\Microsoft\Cryptography", "MachineGuid") as string + "|" + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        public static string Ordner { get { return Path.GetDirectoryName(Exe); } }

        public static Laufart Art { get; internal set; }
        // Daten: Protokolle und Symbole. JePc: was zum Rückgängigmachen dient und deshalb nur auf dem PC gilt, auf dem es entstand.
        public static string Daten { get; internal set; }
        public static string JePc { get; internal set; }
        public static string Temp { get; internal set; }
        static Lage() { Daten = JePc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Projekt.Name); Temp = Path.GetTempPath(); }

        // Einmal ganz am Anfang, vor dem ersten Lesen von Einstellungen.
        public static void Bestimme()
        {
            if (!File.Exists(Path.Combine(Ordner, Marke))) { Art = Installation.Ist(Ordner) ? Laufart.Installiert : Laufart.Einzeln; return; }
            Art = Laufart.Portabel; Daten = Path.Combine(Ordner, DatenName); JePc = Path.Combine(Daten, "PCs", Kennung(Pc())); Temp = Path.Combine(Daten, "Temp");
            Fenster.Einstellungen = Merker.Vor + Path.Combine(Daten, "Settings"); Speicher.Basis = Merker.Vor + Path.Combine(JePc, "Backups"); Autostart.Ablage = Path.Combine(JePc, "Startup");
        }

        // Aus Windows-Kennung und Konto wird eine Prüfsumme. Daraus lässt sich beides nicht zurückrechnen.
        public static string Kennung(string pc)
        {
            using (var s = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes("WUT|" + pc))).Replace("-", "").Substring(0, 32).ToLowerInvariant();
        }

        // Nur für die portable Art: null, wenn sich im eigenen Ordner schreiben lässt, sonst der Grund. Räumt auch Reste eines Absturzes weg.
        public static string Gesperrt()
        {
            try
            {
                foreach (var o in new[] { Daten, Temp }) { Directory.CreateDirectory(o); var p = Path.Combine(o, Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(p, "WUT"); File.Delete(p); }
                foreach (var d in Directory.GetFiles(Temp, "wut-*")) File.Delete(d);
                return null;
            }
            catch (IOException x) { return x.Message; }
            catch (UnauthorizedAccessException x) { return x.Message; }
        }
        public static string GesperrtText(string grund)
        {
            return Sprache.T("This portable version of WUT keeps its settings next to the program, but it can't write to this folder:\n\n" + Ordner + "\n\nIt may be on a write-protected drive or a disc. Copy the whole folder to a place where you can save files, then start WUT there.\n\nMessage from Windows: " + grund,
                "Diese portable Version von WUT speichert ihre Einstellungen neben dem Programm, kann in diesem Ordner aber nicht schreiben:\n\n" + Ordner + "\n\nVielleicht liegt er auf einem schreibgeschützten Datenträger. Kopiere den ganzen Ordner an einen Ort, an dem du speichern kannst, und starte WUT dort.\n\nMeldung von Windows: " + grund);
        }

        // ---------- Platz für Zwischendateien ----------
        internal static string ErsatzBasis = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"); // Tests setzen hier einen eigenen Ordner ein.

        // Lässt sich in Temp eine Datei anlegen, deren Name „platz“ Zeichen hat? Fehlt der Ordner, entsteht er neu. WinGet scheitert ab 260 Zeichen im ganzen Pfad.
        internal static bool TempTaugt(int platz)
        {
            if (Temp.TrimEnd('\\').Length + 1 + platz >= 260) return false;
            try
            {
                Directory.CreateDirectory(Temp);
                using (new FileStream(Path.Combine(Temp, "wut-" + Guid.NewGuid().ToString("N") + ".tmp"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
        // Ein neuer Ordner mit einmaligem Namen, in dem noch „platz“ Zeichen für alles darin bleiben. Der Aufrufer löscht ihn.
        internal static string NeuerOrdner(string name, int platz)
        {
            if (!TempTaugt(name.Length + 1 + platz)) return Ersatz(name);
            var o = Path.Combine(Temp, name); Directory.CreateDirectory(o); return o;
        }
        // In Windows\Temp darf jeder etwas anlegen. Deshalb entsteht dieser Ordner in einem Schritt mit eigenen Rechten: Nur Administratoren und Windows kommen hinein.
        internal static string Ersatz(string name)
        {
            var o = Path.Combine(ErsatzBasis, name); Protokoll.Schreib(Sprache.T("Temporary folder can't be used, using instead: ", "Zwischenordner nicht nutzbar, stattdessen: ") + o);
            Directory.CreateDirectory(o, Rechte(Fenster.Admin())); return o;
        }
        internal static DirectorySecurity Rechte(bool admin)
        {
            var r = new DirectorySecurity(); r.SetAccessRuleProtection(true, false); var verwalter = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var wer = new List<SecurityIdentifier> { verwalter, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null) };
            if (admin) r.SetOwner(verwalter); else wer.Add(WindowsIdentity.GetCurrent().User); // Ohne Adminrechte laufen nur die Tests.
            foreach (var w in wer) r.AddAccessRule(new FileSystemAccessRule(w, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            return r;
        }

        // Für die Einstellungen: welche Art läuft und wo die Daten liegen.
        public static string ArtName { get { return Art == Laufart.Portabel ? Sprache.T("Portable", "Portabel") : Art == Laufart.Installiert ? Sprache.T("Installed", "Installiert") : Sprache.T("Single file", "Einzelne Datei"); } }
        public static string ArtText
        {
            get
            {
                if (Art == Laufart.Portabel) return Sprache.T("Settings apply on every PC. History and backups are kept separately for each PC.", "Einstellungen gelten auf jedem PC. Verlauf und Sicherungen sind für jeden PC getrennt.");
                return Art == Laufart.Installiert ? Sprache.T("You can remove WUT in Windows under “Installed apps”.", "Entfernen kannst du WUT in Windows unter „Installierte Apps“.") : Sprache.T("WUT is not installed. You can delete the file at any time.", "WUT ist nicht installiert. Du kannst die Datei jederzeit löschen.");
            }
        }
        public static string DatenText
        {
            get { return Art == Laufart.Portabel ? Daten : Fenster.Einstellungen + "\n" + Speicher.Basis + "\n" + Daten; }
        }
    }

    // Kleine Texte unter einem Namen: in der Registry oder, bei der portablen Art, in einer JSON-Datei. Dann beginnt der Ort mit „datei:“.
    public static class Merker
    {
        public const string Vor = "datei:";
        static readonly object schloss = new object();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileExW(string von, string nach, int art);

        public static bool InDatei(string ort) { return ort.StartsWith(Vor, StringComparison.Ordinal); }
        internal static string Datei(string ort) { return ort.Substring(Vor.Length) + ".json"; }

        public static string Lies(string ort, string name)
        {
            if (!InDatei(ort)) return Registrierung.Lies(ort, name) as string;
            string w; lock (schloss) return Alle(Datei(ort), false).TryGetValue(name, out w) ? w : null;
        }
        public static void Schreib(string ort, string name, string wert)
        {
            if (!InDatei(ort)) { Registrierung.Schreib(ort, name, wert, RegistryValueKind.String); return; }
            lock (schloss) { var d = Alle(Datei(ort), true); d[name] = wert; Sichere(Datei(ort), d); }
        }
        public static void Loesche(string ort, string name)
        {
            if (!InDatei(ort)) { Registrierung.LoescheWert(ort, name); return; }
            lock (schloss) { var d = Alle(Datei(ort), true); if (d.Remove(name)) Sichere(Datei(ort), d); }
        }

        // Eine unlesbare Datei zählt als leer. Bevor sie überschrieben wird, bleibt eine Kopie davon liegen.
        static Dictionary<string, string> Alle(string datei, bool gleichNeu)
        {
            if (!File.Exists(datei)) return new Dictionary<string, string>();
            var text = File.ReadAllText(datei, Encoding.UTF8); Dictionary<string, string> d = null;
            try { d = Json.Lies<Dictionary<string, string>>(text); } catch (ArgumentException) { } catch (InvalidOperationException) { }
            if (d == null && gleichNeu) File.Copy(datei, datei + ".damaged", true);
            return d ?? new Dictionary<string, string>();
        }
        // Erst daneben schreiben, dann in einem Schritt ersetzen. So gibt es nie eine halbe Datei, auch wenn der Stick gezogen wird.
        static void Sichere(string datei, Dictionary<string, string> d)
        {
            var neu = datei + ".neu";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(datei));
                using (var f = new FileStream(neu, FileMode.Create, FileAccess.Write)) { var b = new UTF8Encoding(false).GetBytes(Json.Schreib(d)); f.Write(b, 0, b.Length); f.Flush(true); }
                if (File.Exists(datei)) File.SetAttributes(datei, FileAttributes.Normal);
                if (!MoveFileExW(neu, datei, 1 | 8)) throw new IOException(new System.ComponentModel.Win32Exception().Message);
            }
            catch (IOException x) { throw Fehler(datei, x); }
            catch (UnauthorizedAccessException x) { throw Fehler(datei, x); }
        }
        static Meldung Fehler(string datei, Exception x) { return new Meldung("WUT can't save to " + datei + ": " + x.Message, "WUT kann nicht in " + datei + " speichern: " + x.Message); }
    }

    // Was das Setup unter „Installierte Apps“ einträgt. WUT hält dort nach einem Selbst-Update die Version aktuell.
    public static class Installation
    {
        public const string ExeName = "WinUtilityTools.exe", WegName = "Uninstall.exe";
        internal static string Schluessel = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\WinUtilityTools";

        public static string Ordner { get { var o = Registrierung.Lies(Schluessel, "InstallLocation") as string; return string.IsNullOrWhiteSpace(o) ? null : o; } }
        public static bool Gleich(string a, string b) { return a != null && b != null && string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
        public static bool Ist(string ordner) { try { return Gleich(Ordner, ordner); } catch (ArgumentException) { return false; } catch (NotSupportedException) { return false; } }
        public static int GroesseKB(string ordner) { return (int)(new[] { ExeName, WegName }.Select(n => new FileInfo(Path.Combine(ordner, n))).Where(f => f.Exists).Sum(f => f.Length) / 1024); }

        // Nur bei der installierten Art. Klappt es nicht, stört das weder den Start noch das Update.
        public static void Vermerke(Version v)
        {
            try
            {
                if (!Ist(Lage.Ordner) || Registrierung.Lies(Schluessel, "DisplayVersion") as string == v.ToString()) return;
                Registrierung.Schreib(Schluessel, "VersionMajor", v.Major, RegistryValueKind.DWord); Registrierung.Schreib(Schluessel, "VersionMinor", v.Minor, RegistryValueKind.DWord);
                Registrierung.Schreib(Schluessel, "EstimatedSize", GroesseKB(Lage.Ordner), RegistryValueKind.DWord);
                Registrierung.Schreib(Schluessel, "DisplayVersion", v.ToString(), RegistryValueKind.String); // zuletzt: Fehlt sie, holt der nächste Start alles nach
            }
            catch (Exception x) { Protokoll.Schreib(Sprache.T("Installed apps: ", "Installierte Apps: ") + x.Message); }
        }
    }
}
