// Windows-ISO: Original lesen, Antwortdatei schreiben, neue ISO erzeugen. Das Original wird nur gelesen und nie eingebunden, das Windows-Abbild darin bleibt unverändert.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32.SafeHandles;

namespace WinUtilityTools
{
    // Eine Datei in der ISO. Teile: Anfang und Länge der Stücke, in denen sie dort liegt.
    public class IsoDatei { public string Pfad; public long Groesse; public List<long[]> Teile = new List<long[]>(); public FileStream Aus; } // Aus: eine andere Datei als die ISO selbst
    public class IsoStart { public int Plattform; public long Ort; } // 0 = BIOS, 239 = UEFI

    // Woraus eine neue ISO entsteht: eine vorhandene ISO (IsoLeser) oder das Setup-Medium aus einer ESD (WimMedium in IsoLaden.cs).
    public abstract class Medium : IDisposable
    {
        protected FileStream f;
        public readonly Dictionary<string, IsoDatei> Dateien = new Dictionary<string, IsoDatei>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Ordner = new List<string>(); // jeder steht hinter dem, in dem er liegt
        public string Name = "";
        public virtual void Dispose() { f.Dispose(); }

        protected static uint U32(byte[] b, int i) { return BitConverter.ToUInt32(b, i); }
        protected static int U16(byte[] b, int i) { return BitConverter.ToUInt16(b, i); }
        protected static void Fordere(bool w) { if (!w) throw new InvalidDataException(); }
        public byte[] Lies(long ort, int laenge)
        {
            var b = new byte[laenge]; int n = 0; Fordere(ort >= 0); f.Position = ort;
            while (n < laenge) { var k = f.Read(b, n, laenge - n); if (k == 0) throw new EndOfStreamException(); n += k; }
            return b;
        }
        public byte[] Lies(IsoDatei d) { Fordere(d.Groesse <= 1 << 26); using (var s = new IsoStrom(this, d)) { var b = new byte[d.Groesse]; int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) n += k; Fordere(n == b.Length); return b; } }
        internal int Teilweise(IsoDatei d, long stelle, byte[] b, int i, int n)
        {
            var aus = d.Aus ?? f; foreach (var t in d.Teile) { if (stelle < t[1]) { aus.Position = t[0] + stelle; return aus.Read(b, i, (int)Math.Min(n, t[1] - stelle)); } stelle -= t[1]; }
            return 0;
        }
    }

    // Liest das Dateisystem UDF (ECMA-167) direkt aus der Datei, so wie Microsoft und IMAPI es schreiben.
    public sealed class IsoLeser : Medium
    {
        const int Block = 2048;
        long anfang; // Beginn der Partition

        public IsoLeser(string pfad)
        {
            f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            try { LiesAufbau(); }
            catch (Exception x)
            {
                f.Dispose(); if (!(x is InvalidDataException || x is EndOfStreamException || x is ArgumentException || x is OverflowException || x is IndexOutOfRangeException)) throw;
                Protokoll.Schreib("ISO: " + x); throw new Meldung("This file is not a readable Windows ISO, or it is damaged.", "Diese Datei ist keine lesbare Windows-ISO oder sie ist beschädigt.");
            }
        }
        byte[] Eintrag(long nummer, params int[] arten) { var b = Lies(anfang + nummer * Block, Block); Fordere(arten.Contains(U16(b, 0))); return b; }

        void LiesAufbau()
        {
            var a = Lies(256L * Block, Block); Fordere(U16(a, 0) == 2);
            long von = U32(a, 20), teile = U32(a, 16) / Block; byte[] band = null; Fordere(teile <= 1024);
            for (long i = 0; i < teile; i++)
            {
                var b = Lies((von + i) * Block, Block); var art = U16(b, 0);
                if (art == 5) anfang = (long)U32(b, 188) * Block; else if (art == 6) band = b; else if (art == 8) break;
            }
            // Nur eine einfache Partition. Die Zusätze ab UDF 1.50 kommen in Windows-ISOs nicht vor.
            Fordere(anfang > 0 && band != null && U32(band, 212) == Block && U32(band, 268) == 1 && band[440] == 1);
            Name = Text(band, 84, Math.Min((int)band[84 + 127], 127));
            LiesOrdner(U32(Eintrag(U32(band, 252), 256), 404), "", new HashSet<long>());
        }

        static string Text(byte[] b, int i, int n) { if (n < 2) return ""; Fordere(b[i] == 8 || b[i] == 16); return b[i] == 8 ? Encoding.GetEncoding(28591).GetString(b, i + 1, n - 1) : Encoding.BigEndianUnicode.GetString(b, i + 1, n - 1); }

        void LiesOrdner(long nummer, string pfad, HashSet<long> gesehen)
        {
            Fordere(gesehen.Add(nummer) && gesehen.Count < 50000 && pfad.Length < 1000);
            bool ordner; var b = Lies(LiesDatei(nummer, pfad, out ordner)); Fordere(ordner);
            for (int i = 0; i + 38 <= b.Length;)
            {
                Fordere(U16(b, i) == 257); int art = b[i + 18], n = b[i + 19], zusatz = U16(b, i + 36);
                if ((art & 12) == 0) // weder gelöscht noch der Verweis nach oben
                {
                    var name = Text(b, i + 38 + zusatz, n); Fordere(name != "" && name != "." && name != ".." && name.IndexOfAny(new[] { '\\', '/', '\0' }) < 0); var voll = pfad == "" ? name : pfad + "\\" + name;
                    if ((art & 2) != 0) { Ordner.Add(voll); LiesOrdner(U32(b, i + 24), voll, gesehen); }
                    else { var d = LiesDatei(U32(b, i + 24), voll, out ordner); Fordere(!ordner && Dateien.Count < 200000 && !Dateien.ContainsKey(voll)); Dateien.Add(voll, d); }
                }
                i += (38 + zusatz + n + 3) & ~3;
            }
        }

        IsoDatei LiesDatei(long nummer, string pfad, out bool ordner)
        {
            var b = Eintrag(nummer, 261, 266); int kopf = U16(b, 0) == 261 ? 176 : 216, art = b[34] & 7; ordner = b[27] == 4;
            var d = new IsoDatei { Pfad = pfad, Groesse = checked((long)BitConverter.ToUInt64(b, 56)) };
            long i = kopf + (long)U32(b, kopf - 8), ende = i + U32(b, kopf - 4), rest = d.Groesse; Fordere(i <= Block && ende <= Block && (art == 0 || art == 1 || art == 3));
            if (art == 3) { Fordere(ende - i >= rest); d.Teile.Add(new[] { anfang + nummer * Block + i, rest }); return d; }
            for (int runden = 0, schritt = art == 0 ? 8 : 16; i + schritt <= ende && rest > 0; i += schritt)
            {
                var n = U32(b, (int)i); long laenge = n & 0x3FFFFFFF, ort = anfang + (long)U32(b, (int)i + 4) * Block; if (laenge == 0) break;
                if (n >> 30 == 3) { Fordere(++runden < 10000); b = Lies(ort, Block); Fordere(U16(b, 0) == 258); i = 24 - schritt; ende = 24 + (long)U32(b, 20); Fordere(ende <= Block); continue; } // Liste geht in einem weiteren Block weiter
                Fordere(n >> 30 == 0); laenge = Math.Min(laenge, rest); Fordere(ort + laenge <= f.Length); d.Teile.Add(new[] { ort, laenge }); rest -= laenge;
            }
            Fordere(rest == 0); return d;
        }

        // Starteinträge nach „El Torito“, nur die ohne nachgeahmte Diskette. Windows braucht sie so.
        public List<IsoStart> Starts()
        {
            var l = new List<IsoStart>(); var b = Lies(17L * Block, Block); if (b[0] != 0 || Encoding.ASCII.GetString(b, 1, 29) != "CD001\u0001EL TORITO SPECIFICATION") return l;
            b = Lies((long)U32(b, 71) * Block, Block); if (b[0] != 1 || U16(b, 30) != 0xAA55) return l;
            Action<int, int> dazu = (i, p) => { if (b[i] == 0x88 && (b[i + 1] & 15) == 0) l.Add(new IsoStart { Plattform = p, Ort = (long)U32(b, i + 8) * Block }); };
            dazu(32, b[1]);
            for (int i = 64; i + 32 <= Block && (b[i] == 0x90 || b[i] == 0x91);) { int p = b[i + 1], n = U16(b, i + 2), letzter = b[i]; for (i += 32; n > 0 && i + 32 <= Block; n--, i += 32) dazu(i, p); if (letzter == 0x91) break; }
            return l;
        }
    }

    // Eine Datei in der ISO als Datenstrom, zum Lesen und für die Windows-Schnittstelle IMAPI.
    sealed class IsoStrom : Stream, IStream
    {
        readonly Medium l; readonly IsoDatei d; long stelle;
        public IsoStrom(Medium l, IsoDatei d) { this.l = l; this.d = d; }
        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return d.Groesse; } }
        public override long Position { get { return stelle; } set { if (value < 0) throw new IOException(); stelle = value; } }
        public override int Read(byte[] b, int i, int n) { lock (l) { var k = n == 0 ? 0 : l.Teilweise(d, stelle, b, i, n); stelle += k; return k; } }
        public override long Seek(long w, SeekOrigin von) { return Position = von == SeekOrigin.Begin ? w : von == SeekOrigin.Current ? stelle + w : d.Groesse + w; }
        public override void Flush() { }
        public override void SetLength(long w) { throw new NotSupportedException(); }
        public override void Write(byte[] b, int i, int n) { throw new NotSupportedException(); }

        void IStream.Read(byte[] b, int n, IntPtr gelesen) { int s = 0, k; while (s < n && (k = Read(b, s, n - s)) > 0) s += k; if (gelesen != IntPtr.Zero) Marshal.WriteInt32(gelesen, s); }
        void IStream.Seek(long w, int von, IntPtr neu) { var p = Seek(w, (SeekOrigin)von); if (neu != IntPtr.Zero) Marshal.WriteInt64(neu, p); }
        void IStream.Stat(out System.Runtime.InteropServices.ComTypes.STATSTG s, int art) { s = new System.Runtime.InteropServices.ComTypes.STATSTG { type = 2, cbSize = d.Groesse }; }
        void IStream.Clone(out IStream s) { s = new IsoStrom(l, d) { stelle = stelle }; }
        void IStream.Commit(int art) { }
        void IStream.CopyTo(IStream s, long n, IntPtr a, IntPtr b) { throw new NotSupportedException(); }
        void IStream.LockRegion(long a, long n, int art) { throw new NotSupportedException(); }
        void IStream.UnlockRegion(long a, long n, int art) { throw new NotSupportedException(); }
        void IStream.Revert() { throw new NotSupportedException(); }
        void IStream.SetSize(long n) { throw new NotSupportedException(); }
        void IStream.Write(byte[] b, int n, IntPtr k) { throw new NotSupportedException(); }
    }

    public class IsoInfo { public string Pfad, Architektur; public long Groesse; public string[] Editionen; }
    public class IsoWahl { public string[] Apps = new string[0]; public Tweak[] Tweaks = new Tweak[0]; public bool Treiber;
        // Windows-Einrichtung. „Konto“ ist der Name des lokalen Kontos oder null.
        public string Paket; // Skript mit den Programmen für die erste Anmeldung, siehe Paket.cs. null = keines
        public string Konto; public bool OhneInternet, Datenschutz, OhneVerschluesselung, OhnePruefung;
        public bool Einrichtung { get { return Konto != null || OhneInternet || Datenschutz || OhneVerschluesselung || OhnePruefung; } }
        public bool Antwort { get { return Apps.Length + Tweaks.Length > 0 || Einrichtung || Paket != null; } }
    }

    public static class WindowsIso
    {
        public const string Antwort = "Autounattend.xml", TreiberOrdner = "$WinPEDriver$";
        const string BiosStart = @"boot\etfsboot.com", UefiStart = @"efi\microsoft\boot\efisys.bin";
        const long Reserve = 64L << 20; // für die Verwaltung im Dateisystem
        public static string Seite { get { return Sprache.T("https://www.microsoft.com/en-us/software-download/windows11", "https://www.microsoft.com/de-de/software-download/windows11"); } }

        // ---------- Prüfen ----------
        public static IsoInfo Pruefe(string pfad) { using (var l = new IsoLeser(pfad)) return Pruefe(l, pfad); }
        static IsoDatei Hauptabbild(Medium l) { IsoDatei d; if (!l.Dateien.TryGetValue(@"sources\install.wim", out d)) l.Dateien.TryGetValue(@"sources\install.esd", out d); return d; }
        // Alles da, damit der PC davon starten und Windows Setup laufen kann?
        internal static bool Vollstaendig(Medium l, bool arm)
        {
            return Hauptabbild(l) != null && l.Dateien.ContainsKey(@"sources\boot.wim") && l.Dateien.ContainsKey("setup.exe") && l.Dateien.ContainsKey(UefiStart) && (arm ? l.Dateien.ContainsKey(@"efi\boot\bootaa64.efi") : l.Dateien.ContainsKey(@"efi\boot\bootx64.efi") && l.Dateien.ContainsKey(BiosStart));
        }
        static IsoInfo Pruefe(IsoLeser l, string pfad)
        {
            var abbild = Hauptabbild(l);
            var arm = l.Dateien.ContainsKey(@"efi\boot\bootaa64.efi");
            if (!Vollstaendig(l, arm))
                throw new Meldung("This is not a Windows 11 installation ISO. Files that belong to it are missing.", "Das ist keine Installations-ISO von Windows 11. Es fehlen Dateien, die dazugehören.");
            // Fremde Antwortdateien könnten zum Beispiel Datenträger löschen. Deshalb nur unveränderte ISOs.
            if (l.Dateien.Keys.Concat(l.Ordner).Any(p => Regex.IsMatch(p, @"^((sources\\)?(auto)?unattend\.xml|\$WinPEDriver\$|(sources\\)?\$OEM\$)$", RegexOptions.IgnoreCase)))
                throw new Meldung("This ISO has already been customized. Please choose the original ISO from Microsoft.", "Diese ISO ist schon angepasst. Bitte wähle die Original-ISO von Microsoft.");
            var bilder = Abbilder(l, abbild); Func<XElement, string, string> wert = (x, n) => { foreach (var t in n.Split('/')) x = x == null ? null : x.Element(t); return x == null ? "" : x.Value; };
            int build; if (bilder.Count == 0 || !bilder.All(b => wert(b, "WINDOWS/PRODUCTTYPE") == "WinNT" && wert(b, "WINDOWS/ARCH") == (arm ? "12" : "9") && int.TryParse(wert(b, "WINDOWS/VERSION/BUILD"), out build) && build >= 22000))
                throw new Meldung("This ISO contains Windows, but not Windows 11.", "Diese ISO enthält Windows, aber nicht Windows 11.");
            return new IsoInfo { Pfad = pfad, Groesse = new FileInfo(pfad).Length, Architektur = arm ? "arm64" : "amd64", Editionen = bilder.Select(b => new[] { "DISPLAYNAME", "NAME", "WINDOWS/EDITIONID" }.Select(n => wert(b, n)).FirstOrDefault(n => n != "") ?? "?").Distinct().ToArray() };
        }

        // Kopf eines Windows-Abbilds (WIM oder ESD). Darin steht, wo die Beschreibung der Editionen liegt.
        static List<XElement> Abbilder(IsoLeser l, IsoDatei d) { using (var s = new IsoStrom(l, d)) return Abbilder(s); }
        internal static List<XElement> Abbilder(Stream s)
        {
            var kaputt = new Meldung("The Windows image in this ISO can't be read.", "Das Windows-Abbild in dieser ISO ist nicht lesbar.");
            try
            {
                var k = new byte[208]; s.Position = 0; if (s.Read(k, 0, 208) != 208 || Encoding.ASCII.GetString(k, 0, 8) != "MSWIM\0\0\0") throw kaputt;
                long n = BitConverter.ToInt64(k, 72) & 0xFFFFFFFFFFFFFF, ort = BitConverter.ToInt64(k, 80); if (n < 2 || n > 1 << 24 || ort < 208 || ort + n > s.Length) throw kaputt;
                var b = new byte[n]; s.Position = ort; int i = 0, m; while (i < n && (m = s.Read(b, i, (int)n - i)) > 0) i += m;
                using (var r = XmlReader.Create(new StringReader(Encoding.Unicode.GetString(b).TrimStart('\uFEFF').TrimEnd('\0')))) return XDocument.Load(r).Root.Elements("IMAGE").ToList();
            }
            catch (XmlException) { throw kaputt; }
        }

        // ---------- Antwortdatei ----------
        // Datenträger, Edition, Schlüssel und Lizenz fragt Windows Setup wie immer selbst ab. Konto, Datenschutzfragen und Hardwareprüfung nur dann nicht, wenn es so gewählt ist.
        // Gesperrte Namen: eingebaute Konten und Gruppen auf Englisch, Deutsch und in einigen weiteren Sprachen, dazu Ordner, die es unter C:\Users schon gibt.
        static readonly HashSet<string> Vergeben = new HashSet<string>(("NONE|Administrator|Administrateur|Administrador|Amministratore|Guest|Gast|Invité|Invitado|Ospite|DefaultAccount|WDAGUtilityAccount|defaultuser0|SYSTEM|LOCAL SERVICE|LocalService|NETWORK SERVICE|NetworkService|Lokaler Dienst|Netzwerkdienst|" +
            "Administrators|Administratoren|Users|Benutzer|Guests|G\u00e4ste|Power Users|Hauptbenutzer|Backup Operators|Replicator|IIS_IUSRS|Everyone|Jeder|INTERACTIVE|NETWORK|SERVICE|BATCH|Public|Default|Default User|All Users").Split('|'), StringComparer.OrdinalIgnoreCase);
        // Regeln für den Kontonamen aus der Dokumentation von Microsoft (LocalAccount Name, NetUserAdd, Dateinamen). null = erlaubt.
        public static string KontoFehler(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return Sprache.T("Enter a name for the account.", "Gib einen Namen für das Konto ein.");
            if (s != s.Trim()) return Sprache.T("The name can't start or end with a space.", "Der Name darf nicht mit einem Leerzeichen beginnen oder enden.");
            if (s.Length > 20) return Sprache.T("The name is too long. Windows allows up to 20 characters.", "Der Name ist zu lang. Windows erlaubt höchstens 20 Zeichen.");
            if (s.IndexOfAny("\"/\\[]:;|=,+*?<>@%".ToCharArray()) >= 0) return Sprache.T("These characters aren't allowed: ", "Diese Zeichen sind nicht erlaubt: ") + "\" / \\ [ ] : ; | = , + * ? < > @ %";
            if (s.Any(c => char.IsSurrogate(c) || char.IsControl(c) || c != ' ' && char.IsWhiteSpace(c) || new[] { UnicodeCategory.Format, UnicodeCategory.PrivateUse, UnicodeCategory.OtherNotAssigned, UnicodeCategory.LineSeparator, UnicodeCategory.ParagraphSeparator }.Contains(char.GetUnicodeCategory(c)))) return Sprache.T("The name can't contain emoji or invisible characters.", "Der Name darf keine Emojis und keine unsichtbaren Zeichen enthalten.");
            if (s.EndsWith(".")) return Sprache.T("The name can't end with a period.", "Der Name darf nicht mit einem Punkt enden.");
            if (Vergeben.Contains(s) || Regex.IsMatch(s, @"^(CON|PRN|AUX|NUL|(COM|LPT)[0-9¹²³])\s*(\..*)?$", RegexOptions.IgnoreCase)) return Sprache.T("Windows uses this name itself. Please choose a different one.", "Diesen Namen verwendet Windows selbst. Bitte wähle einen anderen.");
            return null;
        }
        // Was das Setup vor der Installation prüft. Microsoft beschreibt diese Werte nicht.
        static readonly string[] Pruefungen = { "BypassTPMCheck", "BypassSecureBootCheck", "BypassCPUCheck", "BypassRAMCheck", "BypassStorageCheck" };
        // Persönliche Antworten auf die Datenschutzfragen, mit denselben Werten wie die Tweaks. Den Rest regelt ProtectYourPC.
        static readonly string[] Antworten = { "werbeid", "angepasst", "eingabedaten" };
        static readonly XNamespace N = "urn:schemas-microsoft-com:unattend", Wcm = "http://schemas.microsoft.com/WMIConfig/2002/State";
        const int MaxSystem = 259, MaxAnmeldung = 1024; // Grenzen aus der Dokumentation von Microsoft

        public static string Antwortdatei(IsoWahl w, string architektur)
        {
            var system = AppBefehle(w.Apps); var anmeldung = new List<string>(); var persoenlich = new List<string>();
            var vorher = w.OhnePruefung ? Pruefungen.Select(p => RegBefehl(Zahl(@"HKLM\SYSTEM\Setup\LabConfig", p))).ToList() : new List<string>();
            if (w.OhneInternet) system.Add(RegBefehl(Zahl(@"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OOBE", "BypassNRO")));
            if (w.OhneVerschluesselung) system.Add(RegBefehl(Zahl(@"HKLM\SYSTEM\CurrentControlSet\Control\BitLocker", "PreventDeviceEncryption")));
            if (w.Datenschutz)
            {
                system.Add(RegBefehl(Zahl(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\OOBE", "DisablePrivacyExperience")));
                persoenlich.AddRange(Json.Lade<Dictionary<string, Tweak[]>>("tweaks.json").Values.SelectMany(t => t).Where(t => Antworten.Contains(t.id)).SelectMany(t => t.reg).Select(x => RegBefehl(RegEintrag.Lies(x))));
            }
            if (w.Konto != null)
            {
                if (KontoFehler(w.Konto) != null) throw new ArgumentException(KontoFehler(w.Konto)); // ohne den Namen, denn Meldungen können im Protokoll landen
                // Zuerst, damit das Kennwort auch dann verlangt wird, wenn ein späterer Befehl hängt. An der laufenden Anmeldung ändert das nichts.
                // Ohne den ersten Befehl würde das neue Kennwort nach 42 Tagen ablaufen.
                anmeldung.Add("net.exe accounts /maxpwage:unlimited"); anmeldung.Add("net.exe user \"" + w.Konto + "\" /logonpasswordchg:yes");
            }
            foreach (var t in w.Tweaks)
            {
                foreach (var e in (t.reg ?? new string[0]).Select(RegEintrag.Lies)) (e.Pfad.StartsWith("HKCU\\") ? persoenlich : system).Add(RegBefehl(e));
                foreach (var d in (t.dienste ?? new string[0]).Select(x => x.Split('|'))) system.Add("sc.exe " + Dienste.Argumente(d[0], d[1]));
                if (t.befehl != null) anmeldung.Add("powershell.exe -NoProfile -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(Sprache.Setze(t.befehl))));
            }
            // Zusammengefasst, damit bei der ersten Anmeldung nicht für jeden Wert ein eigenes Fenster aufgeht.
            anmeldung.AddRange(Fasse(persoenlich.Distinct(), x => "cmd.exe /c \"" + string.Join(" & ", x) + "\"", MaxAnmeldung));
            system = system.Distinct().ToList(); // Eine Option und ein Tweak können dasselbe setzen.
            // Ganz am Ende: Die Einrichtung soll nicht auf Programme warten, und jedes Stück muss an seiner Stelle bleiben.
            if (w.Paket != null) { system.AddRange(Paket.Ablage(w.Paket)); anmeldung.Add(Paket.Start); }
            if (system.Count > 500) throw new InvalidOperationException("Autounattend.xml"); // mehr erlaubt Windows nicht
            if (vorher.Concat(system).Any(b => b.Length > MaxSystem) || anmeldung.Any(b => b.Length > MaxAnmeldung)) throw new InvalidOperationException("Autounattend.xml");

            Func<string, string, object, XElement> teil = (abschnitt, name, x) => new XElement(N + "settings", new XAttribute("pass", abschnitt), new XElement(N + "component", new XAttribute("name", name), new XAttribute("processorArchitecture", architektur),
                new XAttribute("publicKeyToken", "31bf3856ad364e35"), new XAttribute("language", "neutral"), new XAttribute("versionScope", "nonSxS"), x));
            Func<string, string, List<string>, IEnumerable<XElement>> liste = (art, feld, l) => l.Select((b, i) => new XElement(N + art, new XAttribute(Wcm + "action", "add"), new XElement(N + "Order", i + 1), new XElement(N + feld, b)));
            var alles = new XElement(N + "unattend", new XAttribute(XNamespace.Xmlns + "wcm", Wcm.NamespaceName),
                // Der Standardwert von Windows. Setup übernimmt eine Antwortdatei nur, wenn schon für den ersten Abschnitt etwas darin steht.
                teil("windowsPE", "Microsoft-Windows-Setup", new object[] { vorher.Count == 0 ? null : new XElement(N + "RunSynchronous", liste("RunSynchronousCommand", "Path", vorher)), new XElement(N + "UseConfigurationSet", "false") }));
            if (system.Count > 0) alles.Add(teil("specialize", "Microsoft-Windows-Deployment", new XElement(N + "RunSynchronous", liste("RunSynchronousCommand", "Path", system))));
            var oobe = new List<XElement>(); if (w.Konto != null) oobe.Add(new XElement(N + "HideOnlineAccountScreens", "true")); if (w.Datenschutz) oobe.Add(new XElement(N + "ProtectYourPC", 3));
            var shell = new List<XElement>(); if (oobe.Count > 0) shell.Add(new XElement(N + "OOBE", oobe));
            // Leeres Kennwort. Den englischen Gruppennamen übersetzt Windows selbst.
            if (w.Konto != null) shell.Add(new XElement(N + "UserAccounts", new XElement(N + "LocalAccounts", new XElement(N + "LocalAccount", new XAttribute(Wcm + "action", "add"),
                new XElement(N + "Password", new XElement(N + "Value", ""), new XElement(N + "PlainText", "true")), new XElement(N + "Group", "Administrators"), new XElement(N + "Name", w.Konto)))));
            if (anmeldung.Count > 0) shell.Add(new XElement(N + "FirstLogonCommands", liste("SynchronousCommand", "CommandLine", anmeldung)));
            if (shell.Count > 0) alles.Add(teil("oobeSystem", "Microsoft-Windows-Shell-Setup", shell));
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" + alles;
        }

        static RegEintrag Zahl(string pfad, string name) { return new RegEintrag { Pfad = pfad, Name = name, Wert = "1" }; }
        static List<string> AppBefehle(string[] apps)
        {
            foreach (var a in apps) if (!Winget.Gueltig(a)) throw new ArgumentException(Sprache.T("Invalid app name: ", "Ungültiger App-Name: ") + a);
            return Fasse(apps, x => "powershell.exe -NoProfile -EP Bypass -C \"Get-AppxProvisionedPackage -Online|?{$_.DisplayName -in " + string.Join(",", x.Select(a => "'" + a + "'")) + "}|Remove-AppxProvisionedPackage -Online;exit 0\"", MaxSystem);
        }
        // Verteilt die Teile auf so wenige Befehle, wie die Höchstlänge erlaubt.
        static List<string> Fasse(IEnumerable<string> teile, Func<List<string>, string> befehl, int max)
        {
            var l = new List<string>(); var x = new List<string>();
            foreach (var t in teile) { x.Add(t); if (x.Count > 1 && befehl(x).Length > max) { x.RemoveAt(x.Count - 1); l.Add(befehl(x)); x = new List<string> { t }; } }
            if (x.Count > 0) l.Add(befehl(x)); return l;
        }
        internal static string RegBefehl(RegEintrag e)
        {
            // Diese Zeichen hätten in einer Befehlszeile eine eigene Bedeutung. Die Listen enthalten sie nicht.
            if ((e.Pfad + e.Name + e.Wert).IndexOfAny("\"%&|<>^\r\n".ToCharArray()) >= 0 || e.Wert.EndsWith("\\")) throw new FormatException(e.Pfad);
            return "reg.exe add \"" + e.Pfad + "\" " + (e.Name == "" ? "/ve" : "/v \"" + e.Name + "\"") + " /t " + (e.Text ? "REG_SZ" : "REG_DWORD") + " /d \"" + e.Wert + "\" /f";
        }

        // ---------- Erstellen ----------
        // Tests setzen hier etwas anderes ein.
        internal static Func<string, long> Frei = ordner => { ulong frei, b, c; if (!GetDiskFreeSpaceEx(ordner, out frei, out b, out c)) throw new System.ComponentModel.Win32Exception(); return (long)Math.Min(frei, long.MaxValue); };
        internal static Action<string, Func<bool>> ExportiereTreiber = (ordner, halt) =>
        {
            var r = Ausfuehrer.Starte(Ausfuehrer.System32("pnputil.exe"), "/export-driver * \"" + ordner + "\"", null, halt);
            if (halt()) throw new OperationCanceledException();
            if (r.Code != 0) { Protokoll.Schreib(r.Text); throw new Meldung("The drivers could not be exported (code " + r.Code + ").", "Die Treiber ließen sich nicht exportieren (Code " + r.Code + ")."); }
        };
        internal static string DieserPc { get { return (Registrierung.Lies(@"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Environment", "PROCESSOR_ARCHITECTURE") as string ?? "").ToLowerInvariant(); } }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool GetDiskFreeSpaceEx(string ordner, out ulong frei, out ulong alles, out ulong freiAlle);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] internal static extern bool MoveFileEx(string von, string nach, int art);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetFileInformationByHandle(SafeFileHandle h, [Out] uint[] info);

        // Erkennt dieselbe Datei auch über einen anderen Weg, zum Beispiel über eine Verknüpfung im Dateisystem oder einen anderen Laufwerksbuchstaben.
        public static bool Gleich(string a, string b)
        {
            if (string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase)) return true;
            if (!File.Exists(a) || !File.Exists(b)) return false;
            Func<string, string> kennung = p => { using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var i = new uint[13]; if (!GetFileInformationByHandle(f.SafeFileHandle, i)) throw new System.ComponentModel.Win32Exception(); return i[7] + "|" + i[11] + "|" + i[12]; } };
            return kennung(a) == kennung(b);
        }
        internal static Meldung ZuGross() { return new Meldung("The file is too large for this drive (FAT32). Please choose a drive with NTFS or exFAT.", "Die Datei ist zu groß für dieses Laufwerk (FAT32). Bitte wähle ein Laufwerk mit NTFS oder exFAT."); }
        internal static Func<string, bool> IstFat = ordner => { try { return new DriveInfo(ordner).DriveFormat.StartsWith("FAT"); } catch (ArgumentException) { return false; } }; // Netzwerkordner haben keinen Laufwerksbuchstaben. Tests setzen hier etwas anderes ein.
        internal static void PruefePlatz(string ordner, long braucht, bool gross = false)
        {
            if ((gross || braucht >= 1L << 32) && IstFat(ordner)) throw ZuGross();
            var frei = Frei(ordner); if (frei >= braucht) return;
            throw new Meldung("There is not enough free space. Needed: " + Fenster.Groesse(braucht) + ", free: " + Fenster.Groesse(frei) + ".", "Der freie Speicherplatz reicht nicht. Nötig: " + Fenster.Groesse(braucht) + ", frei: " + Fenster.Groesse(frei) + ".");
        }

        // Schreibt erst in eine eigene Datei daneben. Erst wenn die geprüft ist, bekommt sie den richtigen Namen.
        public static void Erstelle(string quelle, string ziel, bool ersetzen, IsoWahl w, Action<string> zeile, Action<double> anteil, Func<bool> halt)
        {
            if (Gleich(quelle, ziel)) throw new Meldung("The new ISO can't replace the original. Please choose a different name.", "Die neue ISO darf das Original nicht ersetzen. Bitte wähle einen anderen Namen.");
            ziel = Path.GetFullPath(ziel); var daneben = Path.GetDirectoryName(ziel); Action weiter = () => { if (halt()) throw new OperationCanceledException(); };
            var kennung = Guid.NewGuid().ToString("N"); var teil = Path.Combine(daneben, "wut-" + kennung + ".tmp"); var arbeit = Path.Combine(Lage.Temp, "wut-iso-" + kennung); var imapi = arbeit + "-imapi"; var angelegt = false;
            try
            {
                using (var l = new IsoLeser(quelle))
                {
                    var info = Pruefe(l, quelle); var gross = l.Dateien.Values.Sum(d => d.Groesse) + Reserve; PruefePlatz(daneben, gross);
                    if (w.Treiber)
                    {
                        if (DieserPc != info.Architektur) throw new Meldung("The drivers of this PC don't fit this ISO, because it is for a different processor type.", "Die Treiber dieses PCs passen nicht zu dieser ISO, denn sie ist für eine andere Prozessorart.");
                        zeile(Sprache.T("Collecting the drivers of this PC …", "Die Treiber dieses PCs werden gesammelt …")); Directory.CreateDirectory(arbeit); ExportiereTreiber(arbeit, halt); weiter();
                        var dateien = new DirectoryInfo(arbeit).GetFiles("*", SearchOption.AllDirectories);
                        if (!dateien.Any(d => d.Extension.Equals(".inf", StringComparison.OrdinalIgnoreCase))) throw new Meldung("This PC has no additional drivers. Windows brings along all of them.", "Dieser PC hat keine zusätzlichen Treiber. Windows bringt alle selbst mit.");
                        PruefePlatz(daneben, gross + dateien.Sum(d => d.Length + 4096));
                    }
                    weiter(); zeile(Sprache.T("Writing the new ISO …", "Die neue ISO wird geschrieben …"));
                    var antwort = !w.Antwort ? null : new UTF8Encoding(false).GetBytes(Antwortdatei(w, info.Architektur));
                    using (var aus = new FileStream(teil, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16)) { angelegt = true; Schreibe(l, info, antwort, w.Treiber ? arbeit : null, imapi, aus, anteil, weiter); }
                    weiter(); zeile(Sprache.T("Checking the new ISO …", "Die neue ISO wird geprüft …")); Vergleiche(l, info, antwort, w.Treiber ? arbeit : null, teil);
                }
                weiter();
                if (!MoveFileEx(teil, ziel, ersetzen ? 1 : 0)) { var x = new System.ComponentModel.Win32Exception(); throw new Meldung("The new ISO could not be saved under this name: " + x.Message, "Die neue ISO ließ sich nicht unter diesem Namen speichern: " + x.Message); }
                angelegt = false;
            }
            catch (IOException x)
            {
                if ((x.HResult & 0xFFFF) == 112) throw new Meldung("The drive is full. The unfinished file has been deleted.", "Das Laufwerk ist voll. Die unfertige Datei ist gelöscht.");
                if ((x.HResult & 0xFFFF) == 223) throw ZuGross();
                throw;
            }
            finally
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); // IMAPI gibt die Treiberdateien erst dann frei.
                Raeume(() => { if (angelegt) File.Delete(teil); });
                Raeume(() => { if (Directory.Exists(imapi)) Directory.Delete(imapi, true); });
                Raeume(() => { if (!Directory.Exists(arbeit)) return; foreach (var d in new DirectoryInfo(arbeit).GetFiles("*", SearchOption.AllDirectories)) d.Attributes = FileAttributes.Normal; Directory.Delete(arbeit, true); });
            }
        }
        // IMAPI und Virenscanner geben Dateien manchmal erst einen Moment später frei.
        internal static void Raeume(Action a)
        {
            for (var n = 0; ; n++)
                try { a(); return; }
                catch (Exception x) { if (!(x is IOException || x is UnauthorizedAccessException)) throw; if (n == 5) { Protokoll.Schreib("ISO: " + x); return; } GC.Collect(); GC.WaitForPendingFinalizers(); System.Threading.Thread.Sleep(40 << n); }
        }

        // Ein eigener Ordner für jeden Vorgang: IMAPI vergibt immer dieselben Dateinamen, zwei gleichzeitige stören sich sonst.
        // Beim Anlegen nimmt es trotzdem kurz den Temp-Ordner. Ist dort gerade ein anderer (0xC0AAB138), hilft ein neuer Versuch.
        internal static object NeuesBild(string eigener)
        {
            Directory.CreateDirectory(eigener);
            for (var n = 0; ; n++)
                try { dynamic b = Activator.CreateInstance(Type.GetTypeFromProgID("IMAPI2FS.MsftFileSystemImage", true)); b.WorkingDirectory = eigener; return b; }
                catch (COMException x) { if (x.ErrorCode != unchecked((int)0xC0AAB138) || n >= 50) throw; System.Threading.Thread.Sleep(20 + n * 7 % 50); }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Schreibe(Medium l, IsoInfo info, byte[] antwort, string treiber, string eigener, Stream aus, Action<double> anteil, Action weiter)
        {
            Func<string, object> neu = n => Activator.CreateInstance(Type.GetTypeFromProgID("IMAPI2FS." + n, true));
            dynamic bild = NeuesBild(eigener);
            bild.FileSystemsToCreate = 4; bild.UDFRevision = 0x102; // Nur UDF: ISO 9660 kann keine Dateien ab 4 GB.
            bild.FreeMediaBlocks = 0; bild.StageFiles = false; // keine Obergrenze, keine Zwischenkopie
            if (l.Name != "") bild.VolumeName = l.Name.Length > 32 ? l.Name.Substring(0, 32) : l.Name;
            // Erst BIOS, dann UEFI, wie im Original. ISOs für ARM starten nur über UEFI.
            var starts = Startdateien(l, info).Select(d => { dynamic s = neu("BootOptions"); s.Manufacturer = "Microsoft"; s.PlatformId = d.Key; s.AssignBootImage(new IsoStrom(l, d.Value)); s.Emulation = 0; /* erst danach: bei 1,44 MB stellt IMAPI sonst auf Diskette um */ return (object)s; }).ToArray();
            bild.BootImageOptionsArray = starts;
            dynamic wurzel = bild.Root;
            foreach (var o in l.Ordner) wurzel.AddDirectory(o);
            foreach (var d in l.Dateien.Values) { weiter(); wurzel.AddFile(d.Pfad, new IsoStrom(l, d)); }
            if (antwort != null) { var s = SHCreateMemStream(antwort, antwort.Length); wurzel.AddFile(Antwort, s); }
            if (treiber != null) { wurzel.AddDirectory(TreiberOrdner); wurzel.Item[TreiberOrdner].AddTree(treiber, false); }
            weiter();
            dynamic fertig = bild.CreateResultImage(); var strom = (IStream)fertig.ImageStream; long alles = (long)fertig.TotalBlocks * fertig.BlockSize, da = 0;
            var b = new byte[1 << 20]; var z = Marshal.AllocCoTaskMem(4);
            try
            {
                while (true)
                {
                    weiter(); strom.Read(b, b.Length, z); var n = Marshal.ReadInt32(z); if (n == 0) break;
                    aus.Write(b, 0, n); da += n; anteil((double)da / alles);
                }
            }
            finally { Marshal.FreeCoTaskMem(z); }
            if (da != alles) throw new InvalidDataException("IMAPI: " + da + " / " + alles);
        }
        [DllImport("shlwapi.dll")] static extern IStream SHCreateMemStream(byte[] b, int n);
        static List<KeyValuePair<int, IsoDatei>> Startdateien(Medium l, IsoInfo i)
        {
            var s = new List<KeyValuePair<int, IsoDatei>>(); if (i.Architektur == "amd64") s.Add(new KeyValuePair<int, IsoDatei>(0, l.Dateien[BiosStart]));
            s.Add(new KeyValuePair<int, IsoDatei>(0xEF, l.Dateien[UefiStart])); return s;
        }

        // Liest die neue ISO wieder und vergleicht Namen, Größen, Antwortdatei und Startdateien.
        internal static void Vergleiche(Medium alt, IsoInfo info, byte[] antwort, string treiber, string datei)
        {
            var soll = alt.Dateien.Values.ToDictionary(d => d.Pfad, d => d.Groesse, StringComparer.OrdinalIgnoreCase); if (antwort != null) soll[Antwort] = antwort.Length;
            if (treiber != null) foreach (var d in new DirectoryInfo(treiber).GetFiles("*", SearchOption.AllDirectories)) soll[TreiberOrdner + d.FullName.Substring(treiber.TrimEnd('\\').Length)] = d.Length;
            using (var neu = new IsoLeser(datei))
            {
                IsoDatei x; var gut = neu.Dateien.Count == soll.Count && soll.All(s => neu.Dateien.TryGetValue(s.Key, out x) && x.Groesse == s.Value) && (antwort == null || neu.Lies(neu.Dateien[Antwort]).SequenceEqual(antwort));
                var starts = neu.Starts(); var erwartet = Startdateien(alt, info);
                gut = gut && starts.Count == erwartet.Count && erwartet.Select((e, i) => starts[i].Plattform == e.Key && neu.Lies(starts[i].Ort, (int)e.Value.Groesse).SequenceEqual(alt.Lies(e.Value))).All(g => g);
                if (!gut) throw new Meldung("The new ISO is incomplete and has been deleted.", "Die neue ISO ist unvollständig und wurde gelöscht.");
            }
        }
    }
}
