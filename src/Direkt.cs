// Programme, die WUT direkt beim Hersteller lädt, und wie eine Datei vorher geprüft wird.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace WinUtilityTools
{
    // Kennung "direkt:name". Adresse, Version und Prüfsumme stehen in direkt.json, damit die Kennung bei einer neuen Version gleich bleibt.
    public static class Direkt
    {
        // Ohne „version“ liefert der Hersteller immer die neueste Datei. Dann gibt es keine feste Prüfsumme, und es zählt die Signatur.
        public class Quelle { public string hersteller, firma, version, url, sha256, referer, seite; public string[] hosts, danach; }
        internal static readonly Dictionary<string, Quelle> Quellen = Json.Lade<Dictionary<string, Quelle>>("direkt.json");
        public static bool Ist(string id) { return Quellen.ContainsKey(id); }
        public static string Seite(string id) { return Sprache.Setze(Quellen[id].seite); }

        // Diese Programme standen früher nur als Webadresse in der Liste.
        static readonly Dictionary<string, string> Frueher = new Dictionary<string, string>
        {
            { "https://teamspeak.com/«en|de»/downloads/", "XPDCJ80KGNRVSS" },
            { "https://mpv.io/installation/", "shinchiro.mpv" },
            { "https://www.roblox.com/download", "direkt:roblox" },
            { "https://www.nvidia.com/«en-us|de-de»/software/nvidia-app/", "direkt:nvidia-app" },
            { "https://www.amd.com/«en|de»/products/software/adrenalin.html", "direkt:amd-software" }
        };
        // Für Einträge aus älteren Exporten, zum Beispiel "p:https://…".
        public static string Heutige(string k) { string neu; return k != null && k.StartsWith("p:") && Frueher.TryGetValue(k.Substring(2), out neu) ? "p:" + neu : k; }

        public static string Stand(string id)
        {
            var v = Quellen[id].version; return v == null ? Sprache.T("Always the latest version", "Immer die neueste Version") : "Version " + v;
        }
        public static string Details(string id)
        {
            var q = Quellen[id];
            return Stand(id) + (q.danach == null ? "" : ", " + Sprache.T(q.danach)) + ".\n"
                + Sprache.T("Downloaded directly from " + q.hersteller + " (" + q.hosts.Last() + ").\n", "Wird direkt bei " + q.hersteller + " geladen (" + q.hosts.Last() + ").\n")
                + (q.sha256 == null ? Sprache.T("The digital signature is checked first.", "Vorher wird die digitale Signatur geprüft.") : Sprache.T("The checksum and digital signature are checked first.", "Vorher werden Prüfsumme und digitale Signatur geprüft."))
                + Sprache.T(" The installer opens its own window.", " Der Installer öffnet ein eigenes Fenster.");
        }

        // ---------- Laden ----------
        internal static Func<Uri, Uri> Umleitung = u => u; // Tests setzen einen lokalen Ersatz ein. Geprüft wird vorher die echte Adresse.

        static bool Erlaubt(Quelle q, Uri u) { return u.Scheme == "https" && u.IsDefaultPort && u.UserInfo == "" && q.hosts.Contains(u.Host, StringComparer.OrdinalIgnoreCase); }
        static Meldung KeineDatei(Quelle q, string grund)
        {
            Protokoll.Schreib(q.hersteller + ": " + grund);
            return new Meldung(q.hersteller + " no longer offers this file or refuses the download (" + grund + "). Nothing was started. You can get the program from the official website.",
                q.hersteller + " bietet diese Datei nicht mehr an oder verweigert den Download (" + grund + "). Es wurde nichts gestartet. Auf der offiziellen Webseite bekommst du das Programm.");
        }
        static Meldung NichtErreichbar(Quelle q, Exception x) { return new Meldung(q.hersteller + " can't be reached: " + x.Message, q.hersteller + " ist nicht erreichbar: " + x.Message); }

        // Folgt Weiterleitungen selbst, damit jede Adresse geprüft ist, bevor WUT sie aufruft.
        static HttpWebResponse Oeffne(Quelle q)
        {
            var u = new Uri(q.url);
            for (int i = 0; i < 6; i++)
            {
                if (!Erlaubt(q, u)) throw KeineDatei(q, u.Scheme + "://" + u.Authority);
                var a = GitHub.Anfrage(Umleitung(u).AbsoluteUri); a.AllowAutoRedirect = false; if (q.referer != null) a.Referer = q.referer;
                HttpWebResponse r;
                try { r = (HttpWebResponse)a.GetResponse(); }
                catch (WebException x)
                {
                    var f = x.Response as HttpWebResponse; if (f == null) throw NichtErreichbar(q, x);
                    using (f) throw KeineDatei(q, "HTTP " + (int)f.StatusCode);
                }
                var code = (int)r.StatusCode; var art = r.ContentType ?? "";
                if (code == 200 && !art.StartsWith("text/", StringComparison.OrdinalIgnoreCase)) return r;
                var ort = r.Headers["Location"]; r.Close();
                if (code < 300 || code > 399) throw KeineDatei(q, code == 200 ? art : "HTTP " + code);
                if (ort == null || !Uri.TryCreate(u, ort, out u)) throw KeineDatei(q, "HTTP " + code);
            }
            throw KeineDatei(q, "HTTP 3xx");
        }

        internal static long Grenze = 1L << 30; // 1 GB, gilt für die entpackten Daten. Tests setzen weniger ein.
        static Meldung ZuGross(Quelle q) { return new Meldung("The file from " + q.hersteller + " is larger than " + Fenster.Groesse(Grenze) + ". The download was canceled, and nothing was started.", "Die Datei von " + q.hersteller + " ist größer als " + Fenster.Groesse(Grenze) + ". Der Download wurde abgebrochen und nichts gestartet."); }
        static Meldung Unvollstaendig() { return new Meldung("The download is incomplete or damaged. Nothing was started. Please try again.", "Der Download ist unvollständig oder beschädigt. Es wurde nichts gestartet. Versuch es noch einmal."); }

        // Zählt, was wirklich aus dem Netz kommt, und merkt sich die letzten vier Bytes als Zahl.
        class Zaehler : Stream
        {
            readonly Stream s; public long Gelesen; public uint Ende;
            public Zaehler(Stream s) { this.s = s; }
            public override int Read(byte[] p, int ab, int anzahl)
            {
                var n = s.Read(p, ab, anzahl); Gelesen += n;
                for (int i = Math.Max(0, n - 4); i < n; i++) Ende = Ende >> 8 | (uint)p[ab + i] << 24;
                return n;
            }
            protected override void Dispose(bool alles) { if (alles) s.Dispose(); base.Dispose(alles); }
            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
            public override void Flush() { }
            public override long Seek(long o, SeekOrigin w) { throw new NotSupportedException(); }
            public override void SetLength(long l) { throw new NotSupportedException(); }
            public override void Write(byte[] p, int ab, int anzahl) { throw new NotSupportedException(); }
        }

        internal static void Lade(Quelle q, string datei, Action<string> zeile)
        {
            using (var r = Oeffne(q))
                try
                {
                    // Manche Server packen die Datei immer, auch ungefragt. Dann ist ContentLength die gepackte Größe.
                    var gepackt = Regex.IsMatch(r.ContentEncoding ?? "", @"^\s*(x-)?gzip\s*$", RegexOptions.IgnoreCase);
                    using (var netz = new Zaehler(r.GetResponseStream())) using (var ein = gepackt ? new GZipStream(netz, CompressionMode.Decompress) : (Stream)netz) using (var aus = File.Create(datei))
                    {
                        var p = new byte[81920]; int n; long da = 0, gezeigt = -1;
                        while ((n = ein.Read(p, 0, p.Length)) > 0)
                        {
                            da += n; if (da > Grenze) throw ZuGross(q);
                            aus.Write(p, 0, n); if (r.ContentLength <= 0 || netz.Gelesen * 100 / r.ContentLength == gezeigt) continue;
                            gezeigt = netz.Gelesen * 100 / r.ContentLength;
                            zeile(gepackt ? Sprache.T("Downloading, " + gezeigt + "%", "Wird geladen, " + gezeigt + " %") : Sprache.T("Downloading, " + gezeigt + "% of ", "Wird geladen, " + gezeigt + " % von ") + Fenster.Groesse(r.ContentLength));
                        }
                        if (gepackt)
                        {
                            // GZipStream meldet ein fehlendes Ende nicht. Die letzten vier Bytes nennen die entpackte Größe.
                            while (netz.Read(p, 0, p.Length) > 0) if (netz.Gelesen > Grenze) throw ZuGross(q);
                            if (netz.Gelesen < 18 || netz.Ende != (uint)da) throw Unvollstaendig();
                        }
                    }
                }
                catch (InvalidDataException) { throw Unvollstaendig(); }
                catch (WebException x) { throw NichtErreichbar(q, x); }
                catch (IOException x) { throw NichtErreichbar(q, x); }
        }

        // Der zurückgegebene Zugriff sperrt die Datei gegen Austauschen, bis der Installer fertig ist.
        internal static FileStream Pruefe(Quelle q, string datei)
        {
            var f = q.sha256 != null ? GitHub.Pruefe(new GitHub.Datei { digest = "sha256:" + q.sha256 }, datei, FileShare.Read) : new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                var firma = Signatur.Firma(datei);
                if (firma != q.firma) throw new Meldung("The file is signed by “" + firma + "” instead of “" + q.firma + "”. Nothing was started.", "Die Datei ist von „" + firma + "“ signiert statt von „" + q.firma + "“. Es wurde nichts gestartet.");
                return f;
            }
            catch (Exception) { f.Dispose(); throw; }
        }

        public static void Installiere(string id, Action<string> zeile)
        {
            var q = Quellen[id];
            GitHub.ImOrdner(datei =>
            {
                zeile(Sprache.T("Downloading from " + q.hersteller + " …", "Wird bei " + q.hersteller + " geladen …"));
                Lade(q, datei, zeile);
                zeile(Sprache.T("Checking the file …", "Die Datei wird geprüft …"));
                using (Pruefe(q, datei))
                {
                    Protokoll.Schreib(id + " " + q.version + " " + q.sha256);
                    GitHub.Starte(datei, zeile);
                }
            });
        }
    }

    // Programme, die unter „Deinstallieren“ anders heißen als in der Liste, oder die WinGet verwechselt.
    public static class Erkennung
    {
        static Func<ArpEintrag, bool> Regel(string name, string hersteller)
        {
            return e => Regex.IsMatch(e.Name, name, RegexOptions.IgnoreCase) && (e.Hersteller ?? "").StartsWith(hersteller, StringComparison.OrdinalIgnoreCase);
        }
        static bool UeberOverwolf(ArpEintrag e) { return Regex.IsMatch(e.Arp ?? "", @"\\Overwolf_[^\\]*$", RegexOptions.IgnoreCase); }
        internal static readonly Dictionary<string, Func<ArpEintrag, bool>> Regeln = new Dictionary<string, Func<ArpEintrag, bool>>
        {
            { "TeamSpeakSystems.TeamSpeakClient", Regel(@"^TeamSpeak 3\b", "TeamSpeak") },
            { "XPDCJ80KGNRVSS", e => Regel(@"^TeamSpeak( 6\b.*)?$", "TeamSpeak")(e) && (e.Version ?? "").StartsWith("6.") },
            { "direkt:nvidia-app", Regel(@"^NVIDIA App( \d[\d.]*)?$", "NVIDIA") }, // nicht „NVIDIA App driver settings“
            { "direkt:amd-software", Regel(@"^AMD Software$", "Advanced Micro Devices") },
            { "direkt:roblox", Regel(@"^Roblox( Player\b.*)?$", "Roblox") }, // nicht „Roblox Studio“
            // Einzelne Overwolf-Apps haben den Schlüssel „Overwolf_…“. CurseForge ist ein eigenes Programm desselben Herstellers.
            { "direkt:overwolf", e => Regel(@"^Overwolf$", "Overwolf")(e) && !UeberOverwolf(e) },
            { "direkt:opgg", e => Regel(@"^OP\.GG( \d[\d.]*)?$", "OP.GG")(e) && !UeberOverwolf(e) }
        };
        // Für diese Programme zählt nur der Eintrag in Windows, egal was WinGet meint.
        public static void Korrigiere(ISet<string> installiert, IEnumerable<ArpEintrag> alle)
        {
            var l = alle.ToList();
            foreach (var r in Regeln) if (l.Any(r.Value)) installiert.Add(r.Key); else installiert.Remove(r.Key);
        }
    }

    // Prüft die Authenticode-Signatur einer Datei mit Windows selbst.
    public static class Signatur
    {
        internal static bool Widerruf = true; // Tests schalten die Abfrage im Internet ab.

        // Name der Organisation, die signiert hat. Ohne gültige Signatur gibt es eine Meldung.
        public static string Firma(string datei)
        {
            var i = new DateiInfo { Groesse = (uint)Marshal.SizeOf(typeof(DateiInfo)), Pfad = datei }; var zeiger = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(DateiInfo)));
            Marshal.StructureToPtr(i, zeiger, false);
            // Ohne Fenster (2), eine Datei (1), Ergebnis behalten (1). Mit Widerruf: ganze Kette ohne Stammzertifikat (0x80), sonst nur, was schon auf dem PC liegt (0x1000).
            var d = new Daten { Groesse = (uint)Marshal.SizeOf(typeof(Daten)), Oberflaeche = 2, Widerruf = Widerruf ? 1u : 0u, Art = 1, Datei = zeiger, Schritt = 1, Schalter = Widerruf ? 0x80u : 0x1000u };
            var aktion = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); var niemand = new IntPtr(-1);
            try
            {
                var code = WinVerifyTrust(niemand, ref aktion, ref d);
                if (code != 0) throw new Meldung("The digital signature is missing or not valid (code 0x" + code.ToString("X8") + "). Nothing was started.", "Die digitale Signatur fehlt oder ist nicht gültig (Code 0x" + code.ToString("X8") + "). Es wurde nichts gestartet.");
                // Der Name kommt aus genau dem Zertifikat, das Windows eben geprüft hat.
                var unterzeichner = WTHelperGetProvSignerFromChain(WTHelperProvDataFromStateData(d.Zustand), 0, false, 0);
                var z = unterzeichner == IntPtr.Zero ? IntPtr.Zero : WTHelperGetProvCertFromChain(unterzeichner, 0);
                var name = new StringBuilder(512);
                if (z != IntPtr.Zero) CertGetNameStringW(Marshal.ReadIntPtr(z, IntPtr.Size), 3, 0, "2.5.4.10", name, name.Capacity); // Feld „O“
                return name.ToString();
            }
            finally
            {
                d.Schritt = 2; WinVerifyTrust(niemand, ref aktion, ref d);
                Marshal.DestroyStructure(zeiger, typeof(DateiInfo)); Marshal.FreeHGlobal(zeiger);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DateiInfo { public uint Groesse; [MarshalAs(UnmanagedType.LPWStr)] public string Pfad; public IntPtr Zugriff, Thema; }
        [StructLayout(LayoutKind.Sequential)]
        struct Daten { public uint Groesse; public IntPtr Regel, Sip; public uint Oberflaeche, Widerruf, Art; public IntPtr Datei; public uint Schritt; public IntPtr Zustand, Url; public uint Schalter, Umfeld; public IntPtr Einstellungen; }
        [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr fenster, ref Guid aktion, ref Daten daten);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperProvDataFromStateData(IntPtr zustand);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr daten, uint nummer, [MarshalAs(UnmanagedType.Bool)] bool gegen, uint gegenNummer);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvCertFromChain(IntPtr unterzeichner, uint nummer);
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode)] static extern int CertGetNameStringW(IntPtr zertifikat, uint art, uint schalter, [MarshalAs(UnmanagedType.LPStr)] string feld, StringBuilder name, int laenge);
    }
}
