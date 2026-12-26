// Erkennt, ob WUT direkt aus einer ZIP gestartet wurde. Dann liegt die .exe in einem Ordner, der bald wieder verschwindet.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static class Archivstart
    {
        // So heißen die Ordner, die beim Öffnen einer Datei in einem Archiv im Temp-Ordner entstehen.
        // Explorer: „<GUID>_WUT.zip.a45“, früher „Temp1_WUT.zip“. 7-Zip: „7zO4A8B2C1D“. WinRAR: „Rar$EXa3040.42090“.
        // Der Explorer entpackt dorthin oft nur die .exe, ohne die Datei, die WUT portabel macht. Deshalb zählt allein der Ordner.
        static readonly Regex Muster = new Regex(@"^([0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}_.+\.[0-9a-z]+\.[0-9a-z]{3}|Temp\d+_.+\.zip|7zO[0-9a-f]+(\.tmp)?|Rar\$EX[a-z]*\d[\d.]*(\.rartemp)?)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // Der Temp-Ordner jedes Kontos, auf Servern mit einer Nummer je Sitzung darunter.
        static readonly Regex Ueblich = new Regex(@"\\AppData\\Local\\Temp(\\\d+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Verlegte Temp-Ordner aller angemeldeten Konten: WUT läuft vielleicht unter einem anderen als der Explorer.
        internal static Func<IEnumerable<string>> Verlegte = () =>
        {
            var l = new List<string> { Path.GetTempPath(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp") };
            foreach (var sid in Registry.Users.GetSubKeyNames())
                try
                {
                    using (var k = Registry.Users.OpenSubKey(sid + @"\Environment"))
                        if (k != null) l.AddRange(new[] { "TEMP", "TMP" }.Select(n => k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string).Where(s => s != null && s.IndexOf("%USERPROFILE%", StringComparison.OrdinalIgnoreCase) < 0));
                }
                catch (System.Security.SecurityException) { }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
            return l;
        };

        // Der vorübergehende Ordner, in dem „ordner“ liegt oder der er selbst ist. Sonst null.
        public static string Ordner(string ordner)
        {
            List<string> temp = null;
            for (var o = Reste.Normal(ordner); o != null; o = Path.GetDirectoryName(o))
            {
                var name = Path.GetFileName(o); if (name.Length == 0 || !Muster.IsMatch(name)) continue;
                var oben = Path.GetDirectoryName(o); if (Ueblich.IsMatch(oben)) return o;
                if (temp == null) temp = Verlegte().Select(Reste.Normal).Where(x => x != null).ToList();
                if (temp.Contains(oben, StringComparer.OrdinalIgnoreCase)) return o;
            }
            return null;
        }

        // Daten früherer Starts aus der ZIP, die neuesten zuerst. Jeder Start bekommt einen neuen Ordner, deshalb zählen auch die daneben. Liest nur.
        public static List<string> Daten(string archiv)
        {
            try
            {
                return new DirectoryInfo(Path.GetDirectoryName(archiv)).GetDirectories().Where(d => Muster.IsMatch(d.Name)).Select(d => new DirectoryInfo(Path.Combine(d.FullName, Lage.DatenName)))
                    .Where(d => d.Exists).OrderByDescending(d => d.LastWriteTimeUtc).Select(d => d.FullName).Take(3).ToList();
            }
            catch (IOException) { return new List<string>(); }
            catch (UnauthorizedAccessException) { return new List<string>(); }
        }

        public static string Text(List<string> daten)
        {
            return Sprache.T("You started WUT from inside the ZIP file. Please extract it first:\n\n1. Right-click the ZIP file and choose “Extract All”.\n2. Start WUT from the new folder.\n\nOtherwise your settings and backups would be lost. Nothing on this PC has been changed.",
                "Du hast WUT direkt aus der ZIP-Datei gestartet. Bitte entpacke sie zuerst:\n\n1. Klicke mit der rechten Maustaste auf die ZIP-Datei und wähle „Alle extrahieren“.\n2. Starte WUT aus dem neuen Ordner.\n\nSonst gehen deine Einstellungen und Sicherungen verloren. An diesem PC wurde nichts geändert.")
                + (daten.Count == 0 ? "" : Sprache.T("\n\nAn earlier start already saved data. Copy this WUT-Data folder next to WUT in the new folder:\n", "\n\nEin früherer Start hat schon Daten gespeichert. Kopiere diesen Ordner WUT-Data im neuen Ordner neben WUT:\n") + string.Join("\n", daten));
        }
    }
}
