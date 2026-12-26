// Setup und Deinstallation. Dieselbe .exe macht beides: Als „Uninstall.exe“ im Programmordner deinstalliert sie.
// Gebaut wird sie aus src und diesem Ordner, WUT steckt als Ressource darin.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    // Rückgabewerte, soweit es geht dieselben wie beim Windows Installer.
    public static class Code { public const int Gut = 0, Angaben = 87, Abgebrochen = 1602, Fehler = 1603, NichtDa = 1605, Laeuft = 1618; }

    public class Fehlschlag : Meldung { public readonly int Wert; public Fehlschlag(int wert, string en, string de) : base(en, de) { Wert = wert; } }

    // Was auf der Befehlszeile steht: /S, /D=<Ordner>, /uninstall. Der Ordner darf auch ohne Anführungszeichen Leerzeichen enthalten, dann steht /D zuletzt.
    public class Angaben
    {
        public bool Still, Weg; public string Ordner;
        public static Angaben Lies(string[] a, string eigene)
        {
            var r = new Angaben { Weg = string.Equals(Path.GetFileName(eigene), Installation.WegName, StringComparison.OrdinalIgnoreCase), Still = a.Any(x => x.Equals("/S", StringComparison.OrdinalIgnoreCase)) };
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Equals("/S", StringComparison.OrdinalIgnoreCase)) continue;
                if (a[i].Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) { r.Weg = true; continue; }
                if (!a[i].StartsWith("/D=", StringComparison.OrdinalIgnoreCase) || r.Ordner != null) throw Falsch(a[i], r.Still);
                r.Ordner = a[i].Substring(3); while (i + 1 < a.Length && !a[i + 1].StartsWith("/")) r.Ordner += " " + a[++i];
                r.Ordner = r.Ordner.Trim('"', ' '); if (r.Ordner == "") throw Falsch("/D=", r.Still);
            }
            return r;
        }
        static Fehlschlag Falsch(string s, bool still) { return new Fehlschlag(Code.Angaben, "Unknown option: " + s + "\n\nPossible options are /S (no window), /D=<folder>, and /uninstall.", "Unbekannte Angabe: " + s + "\n\nMöglich sind /S (ohne Fenster), /D=<Ordner> und /uninstall."); }
    }

    // WUT läuft mit Adminrechten. Könnte jemand ohne diese Rechte die Dateien austauschen, bekäme er sie beim nächsten Start.
    public static class Rechte
    {
        static readonly SecurityIdentifier Windows = new SecurityIdentifier("S-1-5-18"), Admins = new SecurityIdentifier("S-1-5-32-544"), Benutzer = new SecurityIdentifier("S-1-5-32-545");
        // System, Administratoren, TrustedInstaller. „Ersteller“ und „Besitzer“ sind dabei, weil der Besitzer selbst geprüft wird.
        static readonly HashSet<string> Vertraut = new HashSet<string> { Windows.Value, Admins.Value, "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464", "S-1-3-0", "S-1-3-4" };
        const int Loeschen = 0x10000, InhaltLoeschen = 0x40, RechteAendern = 0x40000, Uebernehmen = 0x80000, Alles = 0x10000000, Schreiben = 0x40000000 | 2 | 4 | 0x10 | 0x100;
        public const int Darueber = Loeschen | InhaltLoeschen | RechteAendern | Uebernehmen | Alles, Selbst = Darueber | Schreiben; // Über dem Ordner zählt nur, ob ihn jemand austauschen kann.

        // Hat jemand ohne Adminrechte eines dieser Rechte? Verbote zählen nicht mit, lieber einmal zu streng.
        public static bool Offen(FileSystemSecurity s, int gefahr)
        {
            var b = s.GetOwner(typeof(SecurityIdentifier)); if (b == null || !Vertraut.Contains(b.Value)) return true;
            return s.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().Any(r => r.AccessControlType == AccessControlType.Allow
                && (r.PropagationFlags & PropagationFlags.InheritOnly) == 0 && ((int)r.FileSystemRights & gefahr) != 0 && !Vertraut.Contains(r.IdentityReference.Value));
        }

        // Der erste Ordner auf dem Weg, an dem jemand ohne Adminrechte etwas austauschen könnte, sonst null. Was es noch nicht gibt, legt das Setup sicher an.
        public static string Schwachstelle(string ordner)
        {
            for (var d = new DirectoryInfo(ordner); d != null; d = d.Parent)
                if (d.Exists && ((d.Parent != null && (d.Attributes & FileAttributes.ReparsePoint) != 0) || Offen(d.GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner), d.FullName.Length == new DirectoryInfo(ordner).FullName.Length ? Selbst : d.Parent == null ? Darueber & ~Loeschen : Darueber))) return d.FullName;
            return null;
        }

        public static DirectorySecurity Streng(SecurityIdentifier besitzer)
        {
            var s = new DirectorySecurity(); s.SetAccessRuleProtection(true, false); s.SetOwner(besitzer);
            Action<SecurityIdentifier, FileSystemRights> darf = (w, r) => s.AddAccessRule(new FileSystemAccessRule(w, r, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            darf(Windows, FileSystemRights.FullControl); darf(Admins, FileSystemRights.FullControl); darf(Benutzer, FileSystemRights.ReadAndExecute); return s;
        }
        // Mit den Rechten zusammen angelegt, damit es keinen Moment gibt, in dem der Ordner offen ist.
        public static void Lege(string ordner)
        {
            Directory.CreateDirectory(ordner, Streng(Admins));
            if (Offen(Directory.GetAccessControl(ordner, AccessControlSections.Access | AccessControlSections.Owner), Selbst)) throw new Fehlschlag(Code.Fehler, "The folder could not be protected against changes: " + ordner, "Der Ordner ließ sich nicht vor Änderungen schützen: " + ordner);
        }
    }

    // Verknüpfungen (.lnk) über die Windows-Shell.
    public static class Verknuepfung
    {
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder datei, int laenge, IntPtr daten, uint art);
            void GetIDList(out IntPtr l); void SetIDList(IntPtr l);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int laenge); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int laenge); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int laenge); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short t); void SetHotkey(short t); void GetShowCmd(out int a); void SetShowCmd(int a);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int laenge, out int nr); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int nr);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint frei); void Resolve(IntPtr fenster, uint art); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string datei);
        }
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }

        public static void Schreib(string datei, string ziel)
        {
            var l = new ShellLink(); try { var s = (IShellLinkW)l; s.SetPath(ziel); s.SetWorkingDirectory(Path.GetDirectoryName(ziel)); s.SetIconLocation(ziel, 0); ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(datei, true); } finally { Marshal.ReleaseComObject(l); }
        }
        // null, wenn die Datei keine lesbare Verknüpfung ist.
        public static string Ziel(string datei)
        {
            var l = new ShellLink();
            try { ((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Load(datei, 0); var b = new StringBuilder(1024); ((IShellLinkW)l).GetPath(b, b.Capacity, IntPtr.Zero, 4); return Environment.ExpandEnvironmentVariables(b.ToString()); }
            catch (COMException) { return null; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
            finally { Marshal.ReleaseComObject(l); }
        }
        public static bool Zeigt(string datei, string ziel) { if (!File.Exists(datei)) return false; var z = Ziel(datei); return !string.IsNullOrEmpty(z) && Installation.Gleich(z, ziel); }
    }

    public static class Einrichtung
    {
        // Alle Orte und Eingriffe, die Tests durch nachgestellte ersetzen.
        static string Pfad(Environment.SpecialFolder o) { return Environment.GetFolderPath(o, Environment.SpecialFolderOption.DoNotVerify); }
        internal static string Standard = Path.Combine(Pfad(Environment.SpecialFolder.ProgramFiles), Projekt.Name);
        internal static string Startmenue = Pfad(Environment.SpecialFolder.CommonPrograms), Desktop = Pfad(Environment.SpecialFolder.CommonDesktopDirectory);
        internal static string Lokal = Pfad(Environment.SpecialFolder.LocalApplicationData);
        internal static string[] Sperren = Sperre.Namen, Datenorte = { Fenster.Einstellungen, @"HKCU\Software\" + Projekt.FrueherName, Speicher.Basis, @"HKLM\SOFTWARE\" + Projekt.FrueherName };
        internal static Func<string, string> Schwachstelle = Rechte.Schwachstelle;
        internal static Action<string> LegeOrdner = Rechte.Lege;
        internal static Func<byte[]> Programm = () => { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Installation.ExeName)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } };
        internal static string Eigene = Assembly.GetExecutingAssembly().Location;
        internal static Version Version = Aktualisierung.Jetzige;
        internal static Action vorSchritt = () => { }; // Tests brechen hier ab, vor jeder einzelnen Änderung.

        const string Verweise = "WutShortcuts", Angelegt = "WutFolders"; // eigene Werte unter „Installierte Apps“: was das Setup angelegt hat
        static readonly string[] Werte = { "DisplayName", "Publisher", "DisplayIcon", "InstallLocation", "UninstallString", "QuietUninstallString", "URLInfoAbout", "InstallDate", "EstimatedSize", "NoModify", "NoRepair", "VersionMajor", "VersionMinor", Verweise, Angelegt, "DisplayVersion" };
        static string Schluessel { get { return Installation.Schluessel; } }
        public static string LinkStart { get { return Path.Combine(Startmenue, Projekt.Name + ".lnk"); } }
        public static string LinkDesktop { get { return Path.Combine(Desktop, Projekt.Name + ".lnk"); } }

        // Der Ordner einer vorhandenen Installation, sonst null.
        public static string Vorhanden { get { var o = Installation.Ordner; return o != null && (File.Exists(Path.Combine(o, Installation.WegName)) || File.Exists(Path.Combine(o, Installation.ExeName))) ? o : null; } }
        public static string VorhandeneVersion { get { return Registrierung.Lies(Schluessel, "DisplayVersion") as string; } }
        // Bei einem Update gilt, was da ist: Wer das Symbol gelöscht hat, bekommt es nicht ungefragt wieder.
        public static bool DesktopVorwahl { get { return Vorhanden == null || File.Exists(LinkDesktop); } }
        public static string Einzelne { get { var o = Path.Combine(Lokal, "Programs", Projekt.Name); return File.Exists(Path.Combine(o, Installation.ExeName)) ? o : null; } }

        // Liefert den Ordner in sauberer Schreibweise oder sagt, warum er nicht geht.
        public static string Pruefe(string ordner)
        {
            Func<string, string, Fehlschlag> nein = (en, de) => new Fehlschlag(Code.Angaben, en, de); string o;
            var ungueltig = nein("Please enter a full path such as " + Standard + ".", "Bitte gib einen vollständigen Pfad an, zum Beispiel " + Standard + ".");
            if (!Regex.IsMatch(ordner ?? "", @"^[A-Za-z]:[\\/]")) throw ungueltig;
            try { o = Path.GetFullPath(ordner).TrimEnd('\\'); } catch (ArgumentException) { throw ungueltig; } catch (NotSupportedException) { throw ungueltig; } catch (PathTooLongException) { throw ungueltig; }
            if (o.Length > 200 || o.IndexOf('|') >= 0) throw ungueltig;
            if (o.Length < 4) throw nein("WUT needs a folder of its own, for example " + o + "\\" + Projekt.Name + ".", "WUT braucht einen eigenen Ordner, zum Beispiel " + o + "\\" + Projekt.Name + ".");
            var da = Vorhanden; if (da != null && !Installation.Gleich(da, o)) throw nein("WUT is already installed in " + da + ". To use a different folder, uninstall it first. Your settings are kept.", "WUT ist schon in " + da + " installiert. Für einen anderen Ordner deinstalliere es zuerst. Deine Einstellungen bleiben dabei erhalten.");
            var win = Pfad(Environment.SpecialFolder.Windows); if ((o + "\\").StartsWith(win + "\\", StringComparison.OrdinalIgnoreCase)) throw nein("WUT can't be installed in the Windows folder.", "In den Windows-Ordner lässt sich WUT nicht installieren.");
            DriveInfo l = new DriveInfo(o.Substring(0, 2)); if (!l.IsReady || l.DriveType != DriveType.Fixed || (l.DriveFormat != "NTFS" && l.DriveFormat != "ReFS")) throw nein("WUT can only be installed on a built-in drive with NTFS, because the folder has to be protected against changes. For a USB drive, use the portable version.", "WUT lässt sich nur auf einem eingebauten Laufwerk mit NTFS installieren, weil der Ordner vor Änderungen geschützt sein muss. Für einen USB-Stick gibt es die portable Version.");
            if (File.Exists(o)) throw ungueltig;
            if (da == null && Directory.Exists(o) && !Eigener(o) && Directory.EnumerateFileSystemEntries(o).Any()) throw nein("This folder already contains other files. Please choose an empty or new folder.", "In diesem Ordner liegen schon andere Dateien. Bitte wähle einen leeren oder neuen Ordner.");
            // Ein leerer Ordner wird neu angelegt, bei ihm zählt nur der Weg dorthin.
            var stelle = Schwachstelle(Directory.Exists(o) && Directory.EnumerateFileSystemEntries(o).Any() ? o : Path.GetDirectoryName(o));
            if (stelle != null) throw nein("WUT runs with administrator rights, so only administrators may change its folder. In " + stelle + ", others can replace files too. Please use " + Standard + " or a new folder directly on a drive, such as " + o.Substring(0, 3) + Projekt.Name + ".",
                "WUT läuft mit Adminrechten, deshalb dürfen nur Administratoren den Ordner ändern. In " + stelle + " können auch andere Dateien austauschen. Nimm bitte " + Standard + " oder einen neuen Ordner direkt auf einem Laufwerk, zum Beispiel " + o.Substring(0, 3) + Projekt.Name + ".");
            return o;
        }
        static bool Eigener(string o) { return Installation.Ist(o) || File.Exists(Path.Combine(o, Installation.WegName)) && (File.Exists(Path.Combine(o, Installation.ExeName)) || File.Exists(Path.Combine(o, Installation.ExeName + ".alt"))); }

        // Solange gehalten, startet keine WUT und kein zweites Setup.
        static Sperre Nimm()
        {
            Sperre s = null; try { s = Sperre.Nimm(Sperren, 0); } catch (UnauthorizedAccessException) { }
            if (s == null) throw new Fehlschlag(Code.Laeuft, "WUT is still open, or another setup is running. Please close it, then try again.", "WUT ist noch offen, oder ein anderes Setup läuft. Bitte schließe es und versuche es dann noch einmal.");
            return s;
        }

        // Entweder klappt alles, oder es bleibt beim vorigen Stand.
        public static string Installiere(string ordner, bool desktop, Action<string> zeile)
        {
            using (Nimm())
            {
                var o = Pruefe(ordner); var exe = Path.Combine(o, Installation.ExeName); var weg = Path.Combine(o, Installation.WegName);
                var rueck = new Stack<Action>(); var angelegt = (Registrierung.Lies(Schluessel, Angelegt) as string ?? "").Split('|').Where(x => x != "" && Vorhanden != null).ToList();
                Protokoll.Schreib("Setup " + Version + ": " + o);
                try
                {
                    zeile(Sprache.T("Preparing the folder …", "Der Ordner wird vorbereitet …"));
                    if (Directory.Exists(o) && !Directory.EnumerateFileSystemEntries(o).Any()) { vorSchritt(); var recht = Directory.GetAccessControl(o, AccessControlSections.Access); Directory.Delete(o); rueck.Push(() => { if (!Directory.Exists(o)) { var alt = new DirectorySecurity(); alt.SetSecurityDescriptorSddlForm(recht.GetSecurityDescriptorSddlForm(AccessControlSections.Access), AccessControlSections.Access); Directory.CreateDirectory(o, alt); } }); }
                    var fehlend = new Stack<string>(); for (var d = o; !Directory.Exists(d); d = Path.GetDirectoryName(d)) fehlend.Push(d);
                    foreach (var d in fehlend) { vorSchritt(); var x = d; LegeOrdner(x); angelegt.Insert(0, x); rueck.Push(() => Directory.Delete(x)); }
                    if (!angelegt.Any(x => Installation.Gleich(x, o))) angelegt.Insert(0, o); // Hierher kommt nur ein Ordner, den ein Setup angelegt hat.

                    zeile(Sprache.T("Copying files …", "Dateien werden kopiert …"));
                    // Reste eines Absturzes: Fehlt die .exe, gilt die beiseitegelegte.
                    foreach (var d in new[] { exe, weg }) if (!File.Exists(d) && File.Exists(d + ".alt")) File.Move(d + ".alt", d);
                    foreach (var x in new[] { new { D = exe, B = Programm() }, new { D = weg, B = File.ReadAllBytes(Eigene) } })
                    {
                        var neu = x.D + ".neu"; vorSchritt(); rueck.Push(() => File.Delete(neu));
                        using (var f = new FileStream(neu, FileMode.Create, FileAccess.Write)) { f.Write(x.B, 0, x.B.Length); f.Flush(true); }
                        if (!File.ReadAllBytes(neu).SequenceEqual(x.B)) throw new IOException(Sprache.T("A file was not written correctly.", "Eine Datei wurde nicht richtig geschrieben."));
                    }
                    foreach (var d in new[] { exe, weg })
                    {
                        var x = d; var alt = x + ".alt";
                        if (File.Exists(x)) { vorSchritt(); File.Delete(alt); File.Move(x, alt); rueck.Push(() => File.Move(alt, x)); }
                        vorSchritt(); File.Move(x + ".neu", x); rueck.Push(() => File.Delete(x));
                    }

                    zeile(Sprache.T("Creating shortcuts …", "Verknüpfungen werden angelegt …")); var links = new List<string> { LinkStart }; if (desktop) links.Add(LinkDesktop);
                    foreach (var l in new[] { LinkStart, LinkDesktop })
                    {
                        var x = l; if (!links.Contains(x) && !Verknuepfung.Zeigt(x, exe)) continue;
                        var vorher = File.Exists(x) ? File.ReadAllBytes(x) : null; vorSchritt();
                        rueck.Push(() => { if (vorher == null) File.Delete(x); else File.WriteAllBytes(x, vorher); });
                        if (links.Contains(x)) { Directory.CreateDirectory(Path.GetDirectoryName(x)); Verknuepfung.Schreib(x, exe); } else File.Delete(x);
                    }

                    zeile(Sprache.T("Adding WUT to “Installed apps” …", "WUT wird unter „Installierte Apps“ eingetragen …"));
                    var gab = Registrierung.Gibt(Schluessel); var merke = Werte.Select(n => new { N = n, W = Registrierung.LiesRoh(Schluessel, n) }).ToList();
                    rueck.Push(() => { foreach (var m in merke) if (m.W == null) Registrierung.LoescheWert(Schluessel, m.N); else Registrierung.SchreibRoh(Schluessel, m.N, m.W); if (!gab) Registrierung.LoescheLeeren(Schluessel); });
                    var texte = new Dictionary<string, string>
                    {
                        { "DisplayName", Projekt.Name }, { "Publisher", "nilszh" }, { "DisplayIcon", exe }, { "InstallLocation", o }, { "UninstallString", "\"" + weg + "\"" }, { "QuietUninstallString", "\"" + weg + "\" /S" }, { "URLInfoAbout", Aktualisierung.Seite },
                        { "InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) }, /* Diese Form verlangt Windows. */ { Verweise, string.Join("|", links) }, { Angelegt, string.Join("|", angelegt) }, { "DisplayVersion", Version.ToString() }
                    };
                    var zahlen = new Dictionary<string, int> { { "EstimatedSize", Installation.GroesseKB(o) }, { "NoModify", 1 }, { "NoRepair", 1 }, { "VersionMajor", Version.Major }, { "VersionMinor", Version.Minor } };
                    foreach (var n in Werte) { vorSchritt(); if (zahlen.ContainsKey(n)) Registrierung.Schreib(Schluessel, n, zahlen[n], RegistryValueKind.DWord); else Registrierung.Schreib(Schluessel, n, texte[n], RegistryValueKind.String); }
                    vorSchritt();
                }
                catch (Exception x)
                {
                    Protokoll.Schreib("Setup: " + x); var offen = 0;
                    while (rueck.Count > 0) try { rueck.Pop()(); } catch (Exception y) { offen++; Protokoll.Schreib("Setup: " + y); }
                    if (offen > 0) throw new Fehlschlag(Code.Fehler, x.Message + "\n\nNot everything could be put back. Please run the setup again.", x.Message + "\n\nNicht alles ließ sich zurückstellen. Bitte führe das Setup noch einmal aus.");
                    throw;
                }
                foreach (var d in new[] { exe, weg }) try { File.Delete(d + ".alt"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                Protokoll.Schreib("Setup: OK"); return o;
            }
        }

        // ---------- Deinstallation ----------
        static readonly List<string> nachher = new List<string>(); // Ordner, die erst weg können, wenn dieses Programm beendet ist
        // Wo WUT installiert ist. Ohne Eintrag unter „Installierte Apps“ gilt der Ordner, in dem Uninstall.exe liegt.
        public static string Ziel(string angabe)
        {
            string o = null; try { o = angabe == null ? null : Path.GetFullPath(angabe).TrimEnd('\\'); } catch (ArgumentException) { } catch (NotSupportedException) { } catch (PathTooLongException) { }
            var da = Installation.Ordner; /* auch wenn die Dateien schon fehlen */ if (angabe == null) o = da ?? Path.GetDirectoryName(Eigene);
            if (o == null || !(Installation.Gleich(da, o) || Eigener(o))) throw new Fehlschlag(angabe == null ? Code.NichtDa : Code.Angaben, "WUT is not installed" + (angabe == null ? "." : " in this folder."), "WUT ist " + (angabe == null ? "nicht installiert." : "in diesem Ordner nicht installiert."));
            return o;
        }

        // Entfernt nur, was das Setup angelegt hat. Liefert true, wenn der Ordner wegen fremder Dateien bleibt.
        public static bool Entferne(string o, bool daten, Action<string> zeile)
        {
            using (Nimm())
            {
                Protokoll.Schreib("Uninstall: " + o); zeile(Sprache.T("Removing WUT …", "WUT wird entfernt …"));
                var exe = Path.Combine(o, Installation.ExeName); var weg = Path.Combine(o, Installation.WegName); var hier = Installation.Ist(o);
                var links = hier ? (Registrierung.Lies(Schluessel, Verweise) as string ?? "").Split('|').Where(x => x != "").ToList() : new List<string> { LinkStart, LinkDesktop };
                var ordner = hier ? (Registrierung.Lies(Schluessel, Angelegt) as string ?? "").Split('|').Where(x => x != "").ToList() : new List<string> { o };
                // Zuerst die .exe: Geht sie nicht weg, ist noch nichts verändert. Der Eintrag in Windows verschwindet spät, damit ein zweiter Versuch möglich bleibt.
                foreach (var d in new[] { exe, exe + ".alt", exe + ".neu", weg + ".alt", weg + ".neu" }) { vorSchritt(); if (File.Exists(d)) File.Delete(d); }
                foreach (var l in links) { vorSchritt(); if (Verknuepfung.Zeigt(l, exe)) File.Delete(l); }
                if (daten) { zeile(Sprache.T("Deleting settings and backups …", "Einstellungen und Sicherungen werden gelöscht …")); LoescheDaten(); }
                var selbst = Installation.Gleich(weg, Eigene); if (!selbst) { vorSchritt(); if (File.Exists(weg)) File.Delete(weg); }
                if (hier) { vorSchritt(); foreach (var n in Werte) Registrierung.LoescheWert(Schluessel, n); Registrierung.LoescheLeeren(Schluessel); }
                if (selbst) nachher.AddRange(new[] { weg }.Concat(ordner)); else foreach (var d in ordner) LeerWeg(d);
                return Directory.Exists(o) && Directory.EnumerateFileSystemEntries(o).Any(x => !(selbst && Installation.Gleich(x, weg)));
            }
        }
        static void LeerWeg(string d) { try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        // Alles, was WUT für dieses Konto gespeichert hat, auch unter dem früheren Namen. Sicherungen anderer Konten bleiben. Dateien nur, wenn ihr Name von WUT stammt.
        static void LoescheDaten()
        {
            Protokoll.Aus = true; var ich = WindowsIdentity.GetCurrent().User.Value; string rest;
            for (int i = 0; i < Datenorte.Length; i++)
            {
                vorSchritt(); var ort = Datenorte[i]; using (var w = Registrierung.Wurzel(ort + Uebernahme.Marke, out rest)) w.DeleteSubKeyTree(rest, false);
                if (i < 2) { using (var w = Registrierung.Wurzel(ort, out rest)) w.DeleteSubKeyTree(rest, false); continue; }
                using (var w = Registrierung.Wurzel(ort + @"\Sicherung\" + ich, out rest)) w.DeleteSubKeyTree(rest, false);
                if (Registrierung.LoescheLeeren(ort + @"\Sicherung")) Registrierung.LoescheLeeren(ort);
            }
            foreach (var name in new[] { Projekt.Name, Projekt.FrueherName })
            {
                var o = Path.Combine(Lokal, name);
                foreach (var m in new Dictionary<string, string> { { "Logs", @"^\d\d-\d\d-\d{4}_\d\d-\d\d-\d\d\.log$" }, { "Icons", @"^[0-9A-Fa-f]{32}\.img$" }, { "Startup", @"^start-[0-9A-Fa-f]{32}$" } })
                {
                    var u = new DirectoryInfo(Path.Combine(o, m.Key)); if (!u.Exists || (u.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    vorSchritt(); foreach (var f in u.GetFiles().Where(f => Regex.IsMatch(f.Name, m.Value))) try { f.Attributes = FileAttributes.Normal; f.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    LeerWeg(u.FullName);
                }
                LeerWeg(o);
            }
        }

        // Eine laufende .exe kann sich nicht selbst löschen. Das übernimmt PowerShell, sobald dieses Programm beendet ist: die eine Datei und leere Ordner, sonst nichts.
        public static void Abschluss()
        {
            if (nachher.Count == 0) return;
            var liste = Convert.ToBase64String(Encoding.UTF8.GetBytes(string.Join("|", nachher)));
            var s = "$l=[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + liste + "')).Split('|');$p=Get-Process -Id " + Process.GetCurrentProcess().Id + " -ErrorAction SilentlyContinue;if($p){[void]$p.WaitForExit(60000)}\n"
                + "for($i=0;$i -lt 40 -and [IO.File]::Exists($l[0]);$i++){try{[IO.File]::Delete($l[0])}catch{Start-Sleep -Milliseconds 250}}\nforeach($d in ($l|Select-Object -Skip 1)){try{[IO.Directory]::Delete($d)}catch{}}";
            using (Process.Start(new ProcessStartInfo(Ausfuehrer.System32(@"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(s))) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory })) { }
        }

        // ---------- Sprache ----------
        // Vorauswahl nach der Sprache von Windows. Beim Deinstallieren zählt zuerst, was in WUT eingestellt ist.
        public static bool Deutsch(bool weg, string windows) { var s = weg ? Merker.Lies(Datenorte[0], "Sprache") : null; return s != null ? s == "de" : windows == "de"; }
        // Gibt die gewählte Sprache an eine frische WUT weiter. Hat WUT schon Einstellungen, auch unter dem früheren Namen, bleibt alles, wie es ist.
        public static void MerkeSprache() { if (!Registrierung.Gibt(Datenorte[0]) && !Registrierung.Gibt(Datenorte[1])) Merker.Schreib(Datenorte[0], "Sprache", Sprache.Deutsch ? "de" : "en"); }

        // ---------- Start ----------
        [STAThread]
        public static int Main(string[] args) { try { return Lauf(args); } finally { Abschluss(); } }
        internal static int Lauf(string[] args)
        {
            Environment.CurrentDirectory = Environment.SystemDirectory; // sonst hielte der eigene Prozess den Ordner fest
            Sprache.Deutsch = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de"; var still = args.Any(x => x.Equals("/S", StringComparison.OrdinalIgnoreCase));
            try
            {
                var a = Angaben.Lies(args, Eigene); Sprache.Deutsch = Deutsch(a.Weg, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
                if (!a.Still) return SetupFenster.Zeige(a);
                if (a.Weg) Entferne(Ziel(a.Ordner), false, z => { }); else Installiere(a.Ordner ?? Vorhanden ?? Standard, DesktopVorwahl, z => { });
                return Code.Gut;
            }
            catch (Exception x)
            {
                Protokoll.Schreib("Setup: " + x);
                if (!still) System.Windows.MessageBox.Show(x.Message, Projekt.Name, System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return x is Fehlschlag ? ((Fehlschlag)x).Wert : Code.Fehler;
            }
        }
    }
}
