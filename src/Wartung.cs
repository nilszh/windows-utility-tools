// Selbst-Update über GitHub und Wiederherstellungspunkte.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace WinUtilityTools
{
    public static class Aktualisierung
    {
        // Einzige Stelle für das eigene GitHub-Projekt und den Namen der .exe in den Releases.
        const string Id = @"github:nilszh/win-utility-tools#^WinUtilityTools\.exe$";
        public static string Seite { get { return "https://github.com/" + GitHub.Projekt(Id); } }
        public const string Schalter = "--nach-update";
        // Ab hier heißen Projekt und .exe wie jetzt. Frühere Versionen fänden den Weg zurück nicht.
        public static readonly Version Erste = new Version(0, 4, 0);
        // Ab hier kennt WUT die portable Art. Frühere würden die Einstellungen des PCs benutzen und dort schreiben.
        public static readonly Version ErstePortable = new Version(0, 7, 0);
        static Version Kleinste { get { return Lage.Art == Laufart.Portabel ? ErstePortable : Erste; } }
        static string Exe { get { return Lage.Exe; } }
        internal static Action<string> Neustart = exe => { using (Process.Start(new ProcessStartInfo(exe, Schalter) { UseShellExecute = false })) { } }; // Tests starten nichts.
        public static Version Jetzige { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }

        public static Version LiesVersion(string tag)
        {
            var m = Regex.Match(tag ?? "", @"^v?(\d{1,6}\.\d{1,6}\.\d{1,6})$");
            return m.Success ? new Version(m.Groups[1].Value) : null;
        }

        // Neuere Version oder null. „frisch“: Der Nutzer hat die Suche selbst gestartet, dann zählt nichts Gemerktes.
        public static GitHub.Release Suche(bool frisch)
        {
            var r = frisch ? GitHub.Neueste(Id) : GitHub.NeuesteOderGemerkt(Id);
            var v = LiesVersion(r.tag_name);
            if (v == null) throw new Meldung("The version on GitHub is not readable: " + r.tag_name, "Die Version auf GitHub ist nicht lesbar: " + r.tag_name);
            return v > Jetzige ? r : null;
        }

        // Eine neuere Version aus einer früheren Suche oder null. Für den Fall, dass GitHub gerade nicht antwortet.
        public static GitHub.Release Gemerkt()
        {
            var r = GitHub.Gemerkt(Id); return r != null && LiesVersion(r.tag_name) > Jetzige ? r : null;
        }

        public static List<GitHub.Release> Alle() { return GitHub.Alle(Id, 10000); }

        // Genau diese Version, frisch von GitHub. Prüfsumme und Adresse für den Download kommen nur von hier.
        public static GitHub.Release Hole(string tag)
        {
            var v = LiesVersion(tag); var r = v == null ? null : GitHub.Mit(Id, tag);
            if (r == null || LiesVersion(r.tag_name) != v) throw new Meldung("GitHub returned a different version.", "GitHub hat eine andere Version geliefert.");
            GitHub.Waehle(r, Id); return r;
        }

        // Was älter ist als „jetzt“ und sich genauso prüfen und austauschen lässt wie ein Update. Neueste zuerst.
        public static List<GitHub.Release> Aeltere(IEnumerable<GitHub.Release> alle, Version jetzt)
        {
            return alle.Where(r => !r.draft && !r.prerelease).Select(r => new { R = r, V = LiesVersion(r.tag_name) })
                .Where(x => x.V != null && x.V < jetzt && x.V >= Kleinste && Ladbar(x.R)).OrderByDescending(x => x.V).Select(x => x.R).ToList();
        }
        // Gibt es Veröffentlichungen unter dem alten Namen?
        public static bool GibtFruehere(IEnumerable<GitHub.Release> alle) { return alle.Any(r => !r.draft && LiesVersion(r.tag_name) != null && LiesVersion(r.tag_name) < Erste); }
        static bool Ladbar(GitHub.Release r)
        {
            try { return r.assets != null && GitHub.Waehle(r, Id) != null; } catch (InvalidOperationException) { return false; }
        }
        public static string Datum(GitHub.Release r)
        {
            DateTime d; return DateTime.TryParse(r.published_at, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) ? Zeit.Datum(d) : "";
        }

        // Lädt, prüft, tauscht die .exe aus und startet sie. Danach muss sich das Programm beenden.
        public static void Installiere(GitHub.Release r, Action<string> zeile)
        {
            var v = LiesVersion(r.tag_name); if (v == null || v < Kleinste) throw new Meldung("This version doesn't fit the way WUT is set up here.", "Diese Version passt nicht dazu, wie WUT hier eingerichtet ist.");
            var d = GitHub.Waehle(r, Id); var neu = Exe + ".neu";
            try
            {
                zeile(Sprache.T("Downloading version " + LiesVersion(r.tag_name) + " …", "Version " + LiesVersion(r.tag_name) + " wird geladen …"));
                using (GitHub.LadeGeprueft(d, neu, FileShare.Read | FileShare.Delete))
                {
                    Tausche(Exe, neu);
                    Protokoll.Schreib(Sprache.T("Switching to ", "Wechsel auf ") + r.tag_name + ", " + d.digest);
                    zeile(Sprache.T("Starting version " + LiesVersion(r.tag_name) + " …", "Version " + LiesVersion(r.tag_name) + " wird gestartet …"));
                    Installation.Vermerke(v); // schon jetzt, denn eine ältere Version trägt sich nicht selbst ein
                    try { Neustart(Exe); }
                    catch (Exception) { File.Move(Exe, neu); File.Move(Exe + ".alt", Exe); Installation.Vermerke(Jetzige); throw; }
                }
            }
            finally { try { File.Delete(neu); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        // Windows erlaubt, eine laufende .exe umzubenennen, aber nicht, sie zu überschreiben.
        public static void Tausche(string exe, string neu)
        {
            var alt = exe + ".alt";
            File.Delete(alt);
            File.Move(exe, alt);
            try { File.Move(neu, exe); }
            catch (Exception) { File.Move(alt, exe); throw; }
        }

        public static void RaeumeAuf()
        {
            for (int i = 0; i < 10 && File.Exists(Exe + ".alt"); i++)
                try { File.Delete(Exe + ".alt"); } catch (IOException) { Thread.Sleep(500); } catch (UnauthorizedAccessException) { Thread.Sleep(500); }
        }
    }

    public class Punkt { public uint Nummer; public string Name; public DateTime Zeitpunkt; }

    public static class Wiederherstellung
    {
        const string Pfad = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
        [DllImport("srclient.dll")]
        static extern int SRRemoveRestorePoint(int nummer);

        static string Laufwerk { get { return Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)); } }
        public static bool SchutzAn { get { var v = Registrierung.Lies(Pfad, "RPSessionInterval"); return v is int && (int)v == 1; } }

        public static List<Punkt> Liste()
        {
            try
            {
                using (var s = new ManagementObjectSearcher(@"root\default", "SELECT SequenceNumber,Description,CreationTime FROM SystemRestore"))
                using (var c = s.Get())
                    return c.Cast<ManagementBaseObject>().Select(o => new Punkt { Nummer = (uint)o["SequenceNumber"], Name = Convert.ToString(o["Description"]), Zeitpunkt = LiesZeit(Convert.ToString(o["CreationTime"])) }).OrderByDescending(p => p.Nummer).ToList();
            }
            catch (ManagementException x)
            {
                if (x.ErrorCode == ManagementStatus.AccessDenied) throw new Meldung("This needs administrator rights.", "Dafür sind Administratorrechte nötig.");
                throw;
            }
        }
        // Windows liefert die Zeit in UTC.
        public static DateTime LiesZeit(string s) { return DateTime.SpecifyKind(DateTime.ParseExact(s.Substring(0, 14), "yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc).ToLocalTime(); }

        static uint Rufe(string methode, params object[] werte)
        {
            using (var k = new ManagementClass(@"root\default", "SystemRestore", null)) return Convert.ToUInt32(k.InvokeMethod(methode, werte));
        }

        public static void Erstelle(string name)
        {
            if (!SchutzAn) throw new Meldung("System protection is turned off. You can turn it on under “Restore”.", "Der Systemschutz ist ausgeschaltet. Unter „Wiederherstellung“ kannst du ihn einschalten.");
            // Sonst überspringt Windows den Punkt still, wenn es in den letzten 24 Stunden schon einen gab.
            var sperre = RegEintrag.Lies(Pfad + "|SystemRestorePointCreationFrequency|0|"); var alt = Registrierung.Merke(sperre);
            var vorher = Hoechste(); uint r;
            Registrierung.Setze(sperre, "0");
            try { r = Rufe("CreateRestorePoint", name.Length > 200 ? name.Substring(0, 200) : name, 12u, 100u); }
            finally { Registrierung.Stelle(sperre, alt); }
            if (r != 0) throw new Meldung("Windows reported error " + r + ".", "Windows meldet Fehler " + r + ".");
            for (int i = 0; i < 20; i++) { if (Hoechste() > vorher) return; Thread.Sleep(500); }
            throw new Meldung("Windows did not create a new restore point.", "Windows hat keinen neuen Punkt angelegt.");
        }
        static uint Hoechste() { return Liste().Select(p => p.Nummer).DefaultIfEmpty(0u).Max(); }

        public static void Loesche(Punkt p)
        {
            var r = SRRemoveRestorePoint((int)p.Nummer);
            if (r != 0) throw new Meldung("The restore point could not be deleted (code " + r + ").", "Der Punkt ließ sich nicht löschen (Code " + r + ").");
        }

        // Merkt die Wiederherstellung vor und startet den PC neu. Windows stellt beim Hochfahren wieder her.
        public static void Lade(Punkt p)
        {
            var r = Rufe("Restore", p.Nummer);
            if (r != 0) throw new Meldung("Windows can't restore this point (error " + r + ").", "Windows kann diesen Punkt nicht laden (Fehler " + r + ").");
            var n = Ausfuehrer.Starte(Ausfuehrer.System32("shutdown.exe"), "/r /t 15 /c \"" + Sprache.T("Restoring your PC to the restore point.", "Der Wiederherstellungspunkt wird geladen.") + "\"", null);
            if (n.Code != 0) throw new Meldung("The restore point is ready, but the restart failed. Please restart your PC yourself.", "Der Punkt ist vorbereitet, aber der Neustart klappte nicht. Starte den PC bitte selbst neu.");
        }

        public static void SchutzEinschalten() { Ausfuehrer.PowerShell("Enable-ComputerRestore -Drive '" + Laufwerk + "'", null); if (!SchutzAn) throw new Meldung("Windows did not turn on system protection.", "Windows hat den Systemschutz nicht eingeschaltet."); }
    }
}
