// Windows 11 direkt bei Microsoft laden: Katalog lesen, Datei laden und prüfen, daraus eine ISO bauen. Die Oberfläche dazu steht in IsoLadenSeite.cs.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace WinUtilityTools
{
    // Ein Windows 11 aus dem Katalog: eine Sprache für eine Prozessorart, mit allen Editionen für zu Hause und Pro.
    public class Fassung
    {
        public string Datei, Kultur, Architektur, Version, Build, Url, Sha256; public long Groesse; // Architektur wie in Windows: amd64 oder arm64
        [System.Web.Script.Serialization.ScriptIgnore] public string Sprachname { get { try { return CultureInfo.GetCultureInfo(Kultur).NativeName; } catch (CultureNotFoundException) { return Kultur; } } } // jede Sprache in ihrer eigenen
        [System.Web.Script.Serialization.ScriptIgnore] public string Prozessor { get { return Architektur == "arm64" ? "ARM64" : "x64"; } }
        [System.Web.Script.Serialization.ScriptIgnore] public string Name { get { return ("Windows 11 " + Version).Trim() + ", Build " + Build; } }
        [System.Web.Script.Serialization.ScriptIgnore] public string IsoName { get { return "Win11_" + (Version == "" ? "" : Version + "_") + Build + "_" + Prozessor + "_" + Kultur + ".iso"; } }
    }

    // Ein begonnener Download. Er steht dort, wo auch die Sicherungen liegen: Bei der installierten Art können den Ort nur Administratoren ändern.
    // Deshalb darf hier auch die Prüfsumme stehen, und das Fortsetzen klappt, wenn Microsoft inzwischen eine neuere Fassung anbietet.
    public class IsoStand
    {
        const string Ort = "IsoDownload";
        public Fassung Was; public string Datei, Ziel, Arbeit, Etag; public long Sicher; // so viele Bytes sind sicher auf dem Datenträger
        [System.Web.Script.Serialization.ScriptIgnore] public bool Geladen { get { return Sicher == Was.Groesse; } }

        public static IsoStand Lies()
        {
            try
            {
                var s = Speicher.Hole<IsoStand>(Ort); if (s == null) return null;
                if (s.Was != null && s.Datei != null && s.Ziel != null && IsoLaden.Gueltig(s.Was) && s.Datei.EndsWith(IsoLaden.Endung) && s.Sicher >= 0 && s.Sicher <= s.Was.Groesse) return s;
            }
            catch (ArgumentException) { } catch (InvalidOperationException) { }
            return null;
        }
        public void Merke() { Speicher.Lege(Ort, this); }
        public static void Vergiss() { Speicher.Loesche(Ort); }
        // Löscht nur, was WUT für diesen Download selbst angelegt hat.
        public void Verwirf() { IsoLaden.RaeumeArbeit(this); if (File.Exists(Datei)) File.Delete(Datei); Vergiss(); }
    }

    // Was gerade passiert. Anteil von 0 bis 1, kleiner als 0 heißt unbekannt. Die Texte folgen der Sprache.
    public class IsoMeldung { public Func<string> Schritt, Genau; public double Anteil = -1; }

    // Die geladene Datei ist nicht zu gebrauchen, Fortsetzen hilft nicht.
    public class Unbrauchbar : Meldung { public Unbrauchbar(string en, string de) : base(en, de) { } }

    public static class IsoLaden
    {
        // Denselben Dienst fragt das Media Creation Tool von Microsoft. Die Angaben sind für alle gleich, vom PC geht nichts hinaus.
        internal const string Dienst = "https://fe3.delivery.mp.microsoft.com/UpdateMetadataService/updates/search/v1/bydeviceinfo/";
        internal const string Frage = "{\"Products\":\"PN=Windows.Products.Cab.amd64&V=0.0.0.0\",\"DeviceAttributes\":\"DUScan=1;OSVersion=10.0.26100.1\"}";
        public const string Endung = ".esd.part";
        public static string Lizenz { get { return Sprache.T("https://www.microsoft.com/en-us/useterms", "https://www.microsoft.com/de-de/useterms"); } }

        // Tests setzen hier etwas anderes ein.
        internal static Func<Uri, Uri> Umleitung = u => u; // Geprüft wird vorher die echte Adresse.
        internal static int[] Pausen = { 1, 2, 5, 10, 20, 30, 30, 30, 30, 30 }; // Sekunden bis zum nächsten Versuch, solange nichts mehr ankommt
        internal static int Stueck = 64 << 20; // So oft wird der Stand gesichert.
        internal static long Kleinste = 1L << 30, Groesste = 30L << 30;
        internal static Func<uint, uint> Wachhalten = SetThreadExecutionState;

        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint art);
        [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();

        // ---------- Netz ----------
        internal static bool Erlaubt(Uri u)
        {
            return (u.Scheme == "http" || u.Scheme == "https") && u.IsDefaultPort && u.UserInfo == "" && new[] { ".microsoft.com", ".windowsupdate.com" }.Any(h => u.Host.EndsWith(h, StringComparison.OrdinalIgnoreCase));
        }
        static Meldung NichtErreichbar(string grund) { return new Meldung("Microsoft's server can't be reached: " + grund, "Der Server von Microsoft ist nicht erreichbar: " + grund); }
        static Meldung Fremd(Uri u) { return new Meldung("The download leads to an address that doesn't belong to Microsoft (" + u.Host + "). WUT stopped it.", "Der Download führt zu einer Adresse, die nicht zu Microsoft gehört (" + u.Host + "). WUT hat ihn angehalten."); }
        static Meldung Anders() { return new Meldung("Microsoft's list looks different than expected. Please get the ISO from Microsoft's website.", "Die Liste von Microsoft ist anders aufgebaut als erwartet. Bitte lade die ISO über die Webseite von Microsoft."); }

        class Verbindung : IDisposable { public HttpWebResponse Antwort; public CancellationTokenRegistration Abbruch; public void Dispose() { Abbruch.Dispose(); if (Antwort != null) Antwort.Dispose(); } }
        // Folgt Weiterleitungen selbst, damit jede Adresse geprüft ist, bevor WUT sie aufruft.
        static Verbindung Oeffne(Uri u, byte[] frage, Action<HttpWebRequest> dazu, CancellationToken halt)
        {
            for (int i = 0; i < 6; i++)
            {
                halt.ThrowIfCancellationRequested(); if (!Erlaubt(u)) throw Fremd(u);
                var a = GitHub.Anfrage(Umleitung(u).AbsoluteUri); a.AllowAutoRedirect = false; a.ReadWriteTimeout = 30000; if (dazu != null) dazu(a);
                var v = new Verbindung { Abbruch = halt.Register(a.Abort) }; var gut = false;
                try
                {
                    if (frage != null) { a.Method = "POST"; a.ContentType = "application/json"; a.Accept = "application/json"; a.ContentLength = frage.Length; using (var s = a.GetRequestStream()) s.Write(frage, 0, frage.Length); }
                    v.Antwort = (HttpWebResponse)a.GetResponse(); var code = (int)v.Antwort.StatusCode; if (code < 300) { gut = true; return v; }
                    var ort = v.Antwort.Headers["Location"]; Uri neu; if (code > 399 || ort == null || !Uri.TryCreate(u, ort, out neu)) throw NichtErreichbar("HTTP " + code); u = neu; frage = null;
                }
                finally { if (!gut) v.Dispose(); }
            }
            throw NichtErreichbar("HTTP 3xx");
        }
        static byte[] Hole(Uri u, byte[] frage, int hoechstens, CancellationToken halt)
        {
            try
            {
                using (var v = Oeffne(u, frage, null, halt)) using (var s = v.Antwort.GetResponseStream()) using (var m = new MemoryStream())
                {
                    var p = new byte[81920]; int n; while ((n = s.Read(p, 0, p.Length)) > 0) { m.Write(p, 0, n); if (m.Length > hoechstens) throw Anders(); }
                    return m.ToArray();
                }
            }
            catch (WebException x) { halt.ThrowIfCancellationRequested(); throw NichtErreichbar(x.Message); }
            catch (IOException x) { halt.ThrowIfCancellationRequested(); throw NichtErreichbar(x.Message); }
        }

        // ---------- Katalog ----------
        public class Antwort { public Ort[] FileLocations; }
        public class Ort { public string FileName, Digest, Url; public long Size; }

        // Alle Fassungen, die Microsoft gerade für das Media Creation Tool anbietet.
        public static List<Fassung> Katalog(CancellationToken halt)
        {
            Ort o; Uri u; var text = Encoding.UTF8.GetString(Hole(new Uri(Dienst), Encoding.UTF8.GetBytes(Frage), 1 << 20, halt));
            try { o = Json.Lies<Antwort[]>(text).SelectMany(a => a.FileLocations).Single(f => string.Equals(f.FileName, "products.cab", StringComparison.OrdinalIgnoreCase)); }
            catch (Exception x) { Protokoll.Schreib("ISO: " + x.Message); throw Anders(); }
            if (o.Digest == null || !Uri.TryCreate(o.Url, UriKind.Absolute, out u)) throw Anders();
            var cab = Hole(u, null, 16 << 20, halt); string summe; using (var s = SHA256.Create()) summe = Convert.ToBase64String(s.ComputeHash(cab));
            if (cab.Length != o.Size || summe != o.Digest) throw new Meldung("Microsoft's list is damaged (the checksum doesn't match). Please try again.", "Die Liste von Microsoft ist beschädigt (die Prüfsumme stimmt nicht). Versuch es noch einmal.");
            return LiesKatalog(Cab.Packe(cab));
        }

        // Zum Beispiel 26300.10251.261209-2346.26h2_ge_release_svc_refresh_CLIENTCONSUMER_RET_x64FRE_de-de.esd. Andere Ausgaben, etwa für Firmen, bietet WUT nicht an.
        static readonly Regex Dateiname = new Regex(@"^(\d{5})\.(\d{1,6})\.[\w.-]*?_CLIENTCONSUMER_RET_(x64|A64)FRE_([a-z]{2,3}(?:-[a-z]{2,8}){1,2})\.esd\z", RegexOptions.IgnoreCase);
        internal static bool Gueltig(Fassung f)
        {
            Uri u; return Dateiname.IsMatch(f.Datei ?? "") && f.Groesse >= Kleinste && f.Groesse <= Groesste && Regex.IsMatch(f.Sha256 ?? "", @"^[0-9a-f]{64}\z") && Uri.TryCreate(f.Url, UriKind.Absolute, out u) && Erlaubt(u);
        }
        internal static List<Fassung> LiesKatalog(byte[] xml)
        {
            var l = new List<Fassung>();
            try
            {
                XDocument d; using (var m = new MemoryStream(xml)) using (var r = XmlReader.Create(m)) d = XDocument.Load(r);
                // Dieselbe Datei steht für jede Edition noch einmal da.
                foreach (var g in d.Descendants("File").GroupBy(x => (string)x.Element("FileName") ?? ""))
                {
                    var n = Dateiname.Match(g.Key); if (!n.Success || int.Parse(n.Groups[1].Value) < 22000) continue; var x0 = g.First(); long groesse;
                    var arm = n.Groups[3].Value.Equals("A64", StringComparison.OrdinalIgnoreCase); var v = Regex.Match(g.Key, @"\.(\d\dh\d)_", RegexOptions.IgnoreCase);
                    var f = new Fassung { Datei = g.Key, Kultur = n.Groups[4].Value.ToLowerInvariant(), Architektur = arm ? "arm64" : "amd64", Version = v.Groups[1].Value.ToUpperInvariant(), Build = n.Groups[1].Value + "." + n.Groups[2].Value, Url = (string)x0.Element("FilePath"), Sha256 = ((string)x0.Element("Sha256") ?? "").ToLowerInvariant(), Groesse = long.TryParse((string)x0.Element("Size"), NumberStyles.None, CultureInfo.InvariantCulture, out groesse) ? groesse : 0 };
                    // Widersprechen sich die Einträge oder passt eine Angabe nicht, fehlt nur diese Fassung.
                    var gleich = g.All(x => (string)x.Element("Size") == (string)x0.Element("Size") && string.Equals((string)x.Element("Sha256"), f.Sha256, StringComparison.OrdinalIgnoreCase) && string.Equals((string)x.Element("LanguageCode"), f.Kultur, StringComparison.OrdinalIgnoreCase) && string.Equals((string)x.Element("Architecture"), f.Prozessor, StringComparison.OrdinalIgnoreCase));
                    if (gleich && Gueltig(f)) l.Add(f); else Protokoll.Schreib("ISO: " + g.Key + " ?");
                }
            }
            catch (XmlException x) { Protokoll.Schreib("ISO: " + x.Message); throw Anders(); }
            if (l.Count == 0) throw Anders();
            return l.GroupBy(f => f.Kultur + f.Architektur).Select(g => g.OrderBy(f => new Version(f.Build)).Last()).OrderBy(f => f.Sprachname, AbisZ.Regel).ToList();
        }

        // Die Sprache von Windows, sonst eine andere Fassung derselben Sprache, sonst Englisch.
        internal static Func<string> WindowsSprache = () => { try { return CultureInfo.GetCultureInfo(GetUserDefaultUILanguage()).Name; } catch (CultureNotFoundException) { return "en-US"; } };
        public static string Vorgabe(IEnumerable<string> sprachen)
        {
            var w = WindowsSprache().ToLowerInvariant(); var l = sprachen.ToList(); var kurz = w.Split('-')[0] + "-";
            return l.FirstOrDefault(s => s == w) ?? (kurz == "en-" ? l.FirstOrDefault(s => s == "en-gb") : null) ?? l.FirstOrDefault(s => s == kurz + kurz.TrimEnd('-')) ?? l.FirstOrDefault(s => s.StartsWith(kurz)) ?? l.FirstOrDefault(s => s == "en-us") ?? l.First();
        }

        // ---------- Platz ----------
        // Beim Bauen liegen drei Dinge gleichzeitig da: der Download, die umgepackten Teile und die neue ISO. Umgepackt wird es größer, denn der Download ist stärker komprimiert.
        internal static long Bauplatz(long esd) { return esd * 3; }
        public static long Platz(IsoStand s) { return s.Was.Groesse - s.Sicher + Bauplatz(s.Was.Groesse); }
        public static long Platz(Fassung f) { return f.Groesse + Bauplatz(f.Groesse); }
        public static void PruefePlatz(string ordner, long braucht)
        {
            // Beim Bauen kommen noch Ordner und Dateinamen dazu, und Windows erlaubt nur 260 Zeichen. Das soll sich nicht erst nach dem Download zeigen.
            if (ordner.Length > 190) throw new Meldung("The path of this folder is too long. Please choose a folder closer to the root of the drive.", "Der Pfad dieses Ordners ist zu lang. Bitte wähle einen Ordner weiter oben auf dem Laufwerk.");
            WindowsIso.PruefePlatz(ordner, braucht, true);
        }

        public static IsoStand Beginne(Fassung f, string ziel)
        {
            ziel = Path.GetFullPath(ziel); PruefePlatz(Path.GetDirectoryName(ziel), Platz(f)); if (File.Exists(ziel)) throw new Meldung("There is already a file with this name: " + ziel, "Es gibt schon eine Datei mit diesem Namen: " + ziel);
            var datei = Frei(Path.ChangeExtension(ziel, null) + Endung, Endung); using (new FileStream(datei, FileMode.CreateNew)) { }
            var s = new IsoStand { Was = f, Datei = datei, Ziel = ziel }; try { s.Merke(); } catch (Exception) { File.Delete(datei); throw; }
            return s;
        }
        // Hängt eine Zahl an, bis es den Namen noch nicht gibt.
        internal static string Frei(string pfad, string endung) { var k = pfad.Substring(0, pfad.Length - endung.Length); for (int i = 2; File.Exists(pfad); i++) pfad = k + " (" + i + ")" + endung; return pfad; }

        // ---------- Ablauf ----------
        // Lädt weiter, prüft und baut. Danach ist der Download gelöscht. Bricht etwas ab, geht es später an derselben Stelle weiter.
        public static IsoInfo Fuehre(IsoStand s, Action<IsoMeldung> melde, CancellationToken halt)
        {
            Wachhalten(0x80000001); // Der PC schläft nicht ein, solange dieser Thread arbeitet. Der Bildschirm darf ausgehen.
            try
            {
                IsoInfo info; var ordner = Path.GetDirectoryName(s.Ziel); if (!Directory.Exists(ordner)) throw new Meldung("The folder is not available: " + ordner, "Der Ordner ist nicht erreichbar: " + ordner);
                // Schlägt fehl, wenn ein zweites WUT gerade daran arbeitet. Dessen Zwischendateien bleiben so unberührt.
                using (var f = new FileStream(s.Datei, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)) s.Sicher = Math.Min(s.Sicher, f.Length);
                RaeumeArbeit(s); PruefePlatz(ordner, Platz(s));
                try
                {
                    Lade(s, melde, halt); using (var esd = Pruefe(s, melde, halt)) info = Baue(s, esd, melde, halt);
                }
                catch (Unbrauchbar) { WindowsIso.Raeume(s.Verwirf); throw; }
                WindowsIso.Raeume(s.Verwirf); return info;
            }
            finally { Wachhalten(0x80000000); }
        }
        internal static void RaeumeArbeit(IsoStand s)
        {
            if (s.Arbeit == null) return;
            WindowsIso.Raeume(() => { if (Directory.Exists(s.Arbeit)) Directory.Delete(s.Arbeit, true); });
        }

        // ---------- Laden ----------
        static string Zahl(double w, string form) { return w.ToString(form, Sprache.Kultur); }
        internal static string Dauer(double sekunden)
        {
            if (sekunden < 60) return Sprache.T("less than a minute left", "noch weniger als eine Minute"); var m = (int)Math.Ceiling(sekunden / 60);
            if (m < 60) return Sprache.T("about " + m + (m == 1 ? " minute left" : " minutes left"), "noch etwa " + m + (m == 1 ? " Minute" : " Minuten"));
            var h = (int)Math.Round(sekunden / 3600); return h > 48 ? Sprache.T("more than two days left", "noch über zwei Tage") : Sprache.T("about " + h + (h == 1 ? " hour left" : " hours left"), "noch etwa " + h + (h == 1 ? " Stunde" : " Stunden"));
        }
        internal static string Stand(long da, long alles, double tempo) // tempo in Bytes je Sekunde, 0 = noch unbekannt
        {
            var t = Fenster.Prozent((int)(da * 100 / alles)) + ", " + Fenster.Groesse(da) + Sprache.T(" of ", " von ") + Fenster.Groesse(alles); if (tempo <= 0) return t;
            return t + ", " + (tempo >= 1048576 ? Zahl(tempo / 1048576, "0.0") + " MB/s" : Zahl(tempo / 1024, "0") + " KB/s") + ", " + Dauer((alles - da) / tempo);
        }

        // Meldet höchstens viermal in der Sekunde. Das Tempo ist das der letzten zehn Sekunden.
        class Anzeige
        {
            readonly Action<IsoMeldung> melde; readonly Func<string> schritt; readonly long alles; readonly Stopwatch uhr = Stopwatch.StartNew(); readonly Queue<long[]> werte = new Queue<long[]>(); long zuletzt = -1000;
            public Anzeige(Action<IsoMeldung> melde, Func<string> schritt, long alles) { this.melde = melde; this.schritt = schritt; this.alles = alles; }
            public void Zeig(long da)
            {
                var t = uhr.ElapsedMilliseconds; if (t - zuletzt < 250 && da < alles) return; zuletzt = t; werte.Enqueue(new[] { t, da }); while (werte.Count > 2 && t - werte.Peek()[0] > 10000) werte.Dequeue();
                var ab = werte.Peek(); var tempo = t - ab[0] < 1000 ? 0 : (da - ab[1]) * 1000.0 / (t - ab[0]); melde(new IsoMeldung { Schritt = schritt, Genau = () => Stand(da, alles, tempo), Anteil = (double)da / alles });
            }
            public void Neu() { werte.Clear(); } // nach einer Pause
        }

        internal static void Lade(IsoStand s, Action<IsoMeldung> melde, CancellationToken halt)
        {
            var f = s.Was; var ordner = Path.GetDirectoryName(s.Datei); Func<string> schritt = () => Sprache.T("Step 1 of 3: Downloading", "Schritt 1 von 3: Herunterladen");
            using (var aus = new FileStream(s.Datei, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, 1 << 16))
            {
                // Nach einem Absturz kann hinter dem gesicherten Stand etwas Halbes liegen. Ist die Datei kürzer, zählt nur, was da ist.
                if (aus.Length != s.Sicher) { if (aus.Length > s.Sicher) aus.SetLength(s.Sicher); else s.Sicher = aus.Length; }
                aus.Position = s.Sicher; var zeig = new Anzeige(melde, schritt, f.Groesse); int ohne = 0, vonVorn = 0; zeig.Zeig(s.Sicher);
                Action sichere = () => { aus.Flush(true); s.Sicher = aus.Position; s.Merke(); };
                try
                {
                    while (aus.Position < f.Groesse)
                    {
                        halt.ThrowIfCancellationRequested(); long ab = aus.Position; string grund;
                        try { grund = LadeStueck(s, aus, zeig, sichere, halt); }
                        catch (WebException x)
                        {
                            halt.ThrowIfCancellationRequested(); var r = x.Response as HttpWebResponse; var code = r == null ? 0 : (int)r.StatusCode; if (r != null) r.Dispose(); grund = code == 0 ? x.Message : "HTTP " + code;
                            if (code == 404 || code == 410) throw new Meldung("Microsoft no longer offers this file. Discard the download and start it again.", "Microsoft bietet diese Datei nicht mehr an. Verwirf den Download und starte ihn neu.");
                            if (code >= 400 && code < 500 && code != 408 && code != 429) throw NichtErreichbar(grund);
                        }
                        if (aus.Position >= f.Groesse) break;
                        // Ein Server ohne Teilabruf fängt jedes Mal vorn an. Das soll nicht ewig so weitergehen.
                        if (aus.Position <= ab && ab > 0 && aus.Position > 0 && ++vonVorn > 3) throw NichtErreichbar(grund);
                        if (aus.Position > ab) ohne = 0; Protokoll.Schreib("ISO: " + aus.Position + ", " + grund); if (ohne >= Pausen.Length) throw NichtErreichbar(grund);
                        var da = aus.Position; melde(new IsoMeldung { Schritt = schritt, Genau = () => Stand(da, f.Groesse, 0) + Sprache.T(". Connection lost, trying again …", ". Verbindung unterbrochen, neuer Versuch …"), Anteil = (double)da / f.Groesse });
                        if (halt.WaitHandle.WaitOne(Pausen[ohne++] * 1000)) throw new OperationCanceledException(); zeig.Neu();
                    }
                }
                finally { WindowsIso.Raeume(sichere); }
            }
        }

        // Lädt ab dem jetzigen Ende weiter. Liefert den Grund, wenn die Verbindung vor dem Ende abbricht.
        static string LadeStueck(IsoStand s, FileStream aus, Anzeige zeig, Action sichere, CancellationToken halt)
        {
            var f = s.Was; long ab = aus.Position;
            // Mit If-Range schickt der Server die ganze Datei, wenn sie sich geändert hat. Das geht nur mit einer starken Kennung.
            using (var v = Oeffne(new Uri(f.Url), null, a => { if (ab > 0) { a.AddRange(ab); if (s.Etag != null && s.Etag.StartsWith("\"")) a.Headers["If-Range"] = s.Etag; } }, halt))
            {
                var r = v.Antwort; var teil = Regex.Match(r.Headers["Content-Range"] ?? "", @"^bytes (\d{1,18})-\d{1,18}/(\d{1,18})$"); var etag = r.Headers["ETag"];
                if (r.StatusCode == HttpStatusCode.PartialContent) { if (!teil.Success || long.Parse(teil.Groups[1].Value) != ab) throw NichtErreichbar("Content-Range"); if (long.Parse(teil.Groups[2].Value) != f.Groesse) throw Geaendert(); }
                else if (r.StatusCode != HttpStatusCode.OK) throw NichtErreichbar("HTTP " + (int)r.StatusCode);
                else
                {
                    if ((r.ContentType ?? "").StartsWith("text/")) throw NichtErreichbar("HTTP 200, " + r.ContentType); // die Anmeldeseite eines Netzwerks, nicht die Datei
                    if (r.ContentLength >= 0 && r.ContentLength != f.Groesse) throw Geaendert();
                    if (ab > 0) { Protokoll.Schreib("ISO: 200"); aus.Position = 0; aus.SetLength(0); sichere(); zeig.Neu(); }
                }
                if (etag != s.Etag) { s.Etag = etag; s.Merke(); }
                using (var ein = r.GetResponseStream())
                {
                    var p = new byte[1 << 18]; long gesichert = aus.Position;
                    while (true)
                    {
                        int n; try { n = ein.Read(p, 0, p.Length); } catch (IOException x) { halt.ThrowIfCancellationRequested(); return x.Message; }
                        halt.ThrowIfCancellationRequested(); if (n == 0) return aus.Position < f.Groesse ? "EOF" : null;
                        if (aus.Position + n > f.Groesse) throw Geaendert();
                        try { aus.Write(p, 0, n); if (aus.Position - gesichert >= Stueck) { sichere(); gesichert = aus.Position; } } catch (IOException x) { throw Schreibfehler(x); }
                        if (gesichert == aus.Position && WindowsIso.Frei(Path.GetDirectoryName(s.Datei)) < f.Groesse - aus.Position) throw Voll();
                        zeig.Zeig(aus.Position); if (aus.Position == f.Groesse) return null;
                    }
                }
            }
        }
        static Unbrauchbar Geaendert() { return new Unbrauchbar("Microsoft has changed this file in the meantime. Please start the download again.", "Microsoft hat diese Datei inzwischen geändert. Bitte starte den Download neu."); }
        static Meldung Voll() { return new Meldung("The drive is full. Free up space, then continue the download.", "Das Laufwerk ist voll. Schaffe Platz und setze den Download dann fort."); }
        static Exception Schreibfehler(IOException x) { var c = x.HResult & 0xFFFF; return c == 112 ? Voll() : c == 223 ? WindowsIso.ZuGross() : new Meldung("The file can't be saved: " + x.Message, "Die Datei lässt sich nicht speichern: " + x.Message); }

        // Vergleicht mit der Prüfsumme aus dem Katalog. Der zurückgegebene Zugriff sperrt die Datei gegen Austauschen, bis die ISO fertig ist.
        internal static FileStream Pruefe(IsoStand s, Action<IsoMeldung> melde, CancellationToken halt)
        {
            var f = new FileStream(s.Datei, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan); var gut = false;
            try
            {
                var zeig = new Anzeige(melde, () => Sprache.T("Step 2 of 3: Checking the download", "Schritt 2 von 3: Download prüfen"), s.Was.Groesse);
                using (var h = SHA256.Create())
                {
                    var p = new byte[1 << 20]; int n; while ((n = f.Read(p, 0, p.Length)) > 0) { halt.ThrowIfCancellationRequested(); h.TransformBlock(p, 0, n, null, 0); zeig.Zeig(f.Position); }
                    h.TransformFinalBlock(p, 0, 0);
                    if (f.Length != s.Was.Groesse || BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant() != s.Was.Sha256) throw new Unbrauchbar("The download is damaged (the checksum doesn't match) and has been deleted. Please start it again.", "Der Download ist beschädigt (die Prüfsumme stimmt nicht) und wurde gelöscht. Bitte starte ihn neu.");
                }
                gut = true; return f;
            }
            finally { if (!gut) f.Dispose(); }
        }

        // ---------- Bauen ----------
        internal class Plan { public uint Medium, Pe, Setup; public uint[] Editionen; }
        // Welches Abbild was ist, steht in ihrer Beschreibung: das Setup-Medium (nur Dateien, kein Windows), zweimal Windows PE und die Editionen.
        internal static Plan Plane(List<XElement> bilder, string architektur)
        {
            Func<XElement, string, string> w = (x, n) => { foreach (var t in n.Split('/')) x = x == null ? null : x.Element(t); return x == null ? "" : x.Value; }; Func<XElement, uint> nr = x => { uint n; return uint.TryParse((string)x.Attribute("INDEX"), out n) ? n : 0; };
            var arch = architektur == "arm64" ? "12" : "9"; int build; var medium = bilder.Where(x => x.Element("WINDOWS") == null).ToList(); var windows = bilder.Except(medium).ToList(); var pe = windows.Where(x => w(x, "WINDOWS/EDITIONID") == "WindowsPE").ToList(); var editionen = windows.Except(pe).ToList();
            var ohne = pe.Where(x => w(x, "FLAGS") == "9").ToList(); var setup = pe.Where(x => w(x, "FLAGS") == "2").ToList(); // So kennzeichnet Microsoft Windows PE ohne und mit Setup.
            var gut = medium.Count == 1 && pe.Count == 2 && ohne.Count == 1 && setup.Count == 1 && editionen.Count > 0 && windows.All(x => w(x, "WINDOWS/ARCH") == arch) && bilder.Select(nr).OrderBy(n => n).SequenceEqual(Enumerable.Range(1, bilder.Count).Select(n => (uint)n))
                && editionen.All(x => w(x, "WINDOWS/PRODUCTTYPE") == "WinNT" && w(x, "WINDOWS/INSTALLATIONTYPE") == "Client" && int.TryParse(w(x, "WINDOWS/VERSION/BUILD"), out build) && build >= 22000);
            if (!gut) throw AndererInhalt("INDEX"); return new Plan { Medium = nr(medium[0]), Pe = nr(ohne[0]), Setup = nr(setup[0]), Editionen = editionen.Select(nr).OrderBy(n => n).ToArray() };
        }
        internal static Meldung AndererInhalt(string wo) { Protokoll.Schreib("ISO: ESD, " + wo); return new Meldung("The file from Microsoft is built differently than WUT expects. Please get the ISO from Microsoft's website.", "Die Datei von Microsoft ist anders aufgebaut, als WUT erwartet. Bitte lade die ISO über die Webseite von Microsoft."); }

        internal static IsoInfo Baue(IsoStand s, FileStream esd, Action<IsoMeldung> melde, CancellationToken halt)
        {
            var ordner = Path.GetDirectoryName(s.Ziel); Action weiter = halt.ThrowIfCancellationRequested; double zuletzt = -1;
            Action<Func<string>, double, double, double> zeig = (was, von, bis, w) => { var a = von + (bis - von) * Math.Min(1, w); if (w > 0 && w < 1 && a - zuletzt < .002) return; zuletzt = a; melde(new IsoMeldung { Schritt = () => Sprache.T("Step 3 of 3: Building the ISO", "Schritt 3 von 3: ISO bauen"), Genau = () => Fenster.Prozent((int)(a * 100)) + ", " + was(), Anteil = a }); };
            Func<string> auspacken = () => Sprache.T("collecting the setup files", "Setup-Dateien werden gesammelt"), umpacken = () => Sprache.T("repacking the editions, this takes the longest", "Editionen werden umgepackt, das dauert am längsten"), schreiben = () => Sprache.T("writing the ISO", "ISO wird geschrieben"), pruefen = () => Sprache.T("checking the ISO", "ISO wird geprüft");
            s.Arbeit = Path.Combine(ordner, "wut-iso-" + Guid.NewGuid().ToString("N")); s.Merke(); Directory.CreateDirectory(s.Arbeit); Func<string, string> nach = n => Path.Combine(s.Arbeit, n);
            var eigene = Process.GetCurrentProcess(); var vorrang = eigene.PriorityClass;
            try
            {
                eigene.PriorityClass = ProcessPriorityClass.BelowNormal; // Umpacken nutzt alle Kerne. Andere Programme gehen vor.
                Plan plan; try { plan = Plane(WindowsIso.Abbilder(esd), s.Was.Architektur); } catch (Meldung) { throw AndererInhalt("XML"); }
                zeig(auspacken, 0, .02, 0); Wim.Exportiere(s.Datei, nach("medium.wim"), Wim.Roh, 0, s.Arbeit, w => zeig(auspacken, 0, .02, w), halt, plan.Medium);
                Wim.Exportiere(s.Datei, nach("boot.wim"), Wim.Lzx, 2, s.Arbeit, w => zeig(auspacken, .02, .1, w), halt, plan.Pe, plan.Setup); // Gestartet wird das zweite, wie bei Microsoft.
                Wim.Exportiere(s.Datei, nach("install.wim"), Wim.Lzx, 0, s.Arbeit, w => zeig(umpacken, .1, .75, w), halt, plan.Editionen);
                using (var m = new WimMedium(nach("medium.wim"), ("WIN11_" + s.Was.Prozessor + "_" + s.Was.Kultur).ToUpperInvariant()))
                {
                    m.Dazu(@"sources\boot.wim", nach("boot.wim")); m.Dazu(@"sources\install.wim", nach("install.wim")); m.PruefeInhalt(weiter);
                    var info = new IsoInfo { Architektur = s.Was.Architektur }; if (!WindowsIso.Vollstaendig(m, info.Architektur == "arm64")) throw AndererInhalt("setup");
                    PruefePlatz(ordner, m.Dateien.Values.Sum(d => d.Groesse) + (64L << 20)); var teil = nach("neu.iso");
                    using (var aus = new FileStream(teil, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16)) WindowsIso.Schreibe(m, info, null, null, nach("imapi"), aus, w => zeig(schreiben, .75, .98, w), weiter);
                    zeig(pruefen, .98, 1, 0); WindowsIso.Vergleiche(m, info, null, null, teil); info = WindowsIso.Pruefe(teil); weiter();
                    var ziel = Frei(s.Ziel, ".iso"); if (!WindowsIso.MoveFileEx(teil, ziel, 0)) { var x = new Win32Exception(); throw new Meldung("The new ISO could not be saved under this name: " + x.Message, "Die neue ISO ließ sich nicht unter diesem Namen speichern: " + x.Message); }
                    info.Pfad = ziel; return info;
                }
            }
            catch (InvalidDataException x) { throw AndererInhalt(x.Message); }
            catch (IOException x) { throw Schreibfehler(x); }
            finally { eigene.PriorityClass = vorrang; GC.Collect(); GC.WaitForPendingFinalizers(); /* IMAPI gibt die Dateien erst dann frei. */ RaeumeArbeit(s); }
        }
    }

    // Kopiert Abbilder mit wimgapi.dll von Windows in eine neue Datei. Eingebunden wird dabei nichts.
    // Beschrieben unter learn.microsoft.com, „Windows Imaging Interface Reference“: WIMCreateFile, WIMLoadImage, WIMExportImage, WIMSetBootImage, WIMRegisterMessageCallback.
    static class Wim
    {
        public const uint Roh = 0, Lzx = 2;
        delegate uint Rueckruf(uint art, IntPtr w, IntPtr l, IntPtr eigenes);
        [DllImport("wimgapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WIMCreateFile(string pfad, uint zugriff, uint wie, uint schalter, uint kompression, out uint ergebnis);
        [DllImport("wimgapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WIMSetTemporaryPath(IntPtr wim, string ordner);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern IntPtr WIMLoadImage(IntPtr wim, uint nummer);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern bool WIMExportImage(IntPtr bild, IntPtr wim, uint schalter);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern bool WIMSetBootImage(IntPtr wim, uint nummer);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern bool WIMCloseHandle(IntPtr h);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern uint WIMRegisterMessageCallback(IntPtr wim, Rueckruf r, IntPtr eigenes);
        [DllImport("wimgapi.dll", SetLastError = true)] static extern bool WIMUnregisterMessageCallback(IntPtr wim, Rueckruf r);

        static Exception Fehler(CancellationToken halt)
        {
            var code = Marshal.GetLastWin32Error(); if (halt.IsCancellationRequested) return new OperationCanceledException(); if (code == 112) return new IOException("", unchecked((int)0x80070070));
            return new Meldung("Windows could not repack the image (code " + code + "): " + new Win32Exception(code).Message, "Windows konnte das Abbild nicht umpacken (Code " + code + "): " + new Win32Exception(code).Message);
        }
        static IntPtr Oeffne(string pfad, bool neu, uint kompression, string temp, CancellationToken halt)
        {
            uint e; var h = WIMCreateFile(pfad, neu ? 0xC0000000 : 0x80000000, neu ? 1u : 3u, 0, kompression, out e); if (h == IntPtr.Zero) throw Fehler(halt);
            if (!WIMSetTemporaryPath(h, temp)) { var x = Fehler(halt); WIMCloseHandle(h); throw x; } return h;
        }

        // „start“: Nummer des startbaren Abbilds in der neuen Datei, 0 = keines.
        public static void Exportiere(string von, string nach, uint kompression, uint start, string temp, Action<double> anteil, CancellationToken halt, params uint[] nummern)
        {
            // Die Editionen teilen sich fast alle Dateien, deshalb macht die erste die meiste Arbeit.
            double fertig = 0, jetzt = 1; var alles = 1 + (nummern.Length - 1) * .15; const uint fortschritt = 0x8000 + 0x1476 + 2, abbruch = 0xFFFFFFFF;
            Rueckruf r = (art, w, l, x) => { if (halt.IsCancellationRequested) return abbruch; if (art == fortschritt) anteil((fertig + jetzt * Math.Min(100, w.ToInt64()) / 100) / alles); return 0; };
            IntPtr quelle = IntPtr.Zero, ziel = IntPtr.Zero;
            try
            {
                halt.ThrowIfCancellationRequested(); quelle = Oeffne(von, false, 0, temp, halt); ziel = Oeffne(nach, true, kompression, temp, halt);
                foreach (var h in new[] { quelle, ziel }) if (WIMRegisterMessageCallback(h, r, IntPtr.Zero) == 0xFFFFFFFF) throw Fehler(halt);
                foreach (var n in nummern)
                {
                    var b = WIMLoadImage(quelle, n); if (b == IntPtr.Zero) throw Fehler(halt);
                    try { if (!WIMExportImage(b, ziel, 0)) throw Fehler(halt); } finally { WIMCloseHandle(b); }
                    fertig += jetzt; jetzt = .15; anteil(Math.Min(1, fertig / alles));
                }
                if (start > 0 && !WIMSetBootImage(ziel, start)) throw Fehler(halt);
                WIMUnregisterMessageCallback(ziel, r); var z = ziel; ziel = IntPtr.Zero; if (!WIMCloseHandle(z)) throw Fehler(halt);
            }
            finally
            {
                if (ziel != IntPtr.Zero) { WIMUnregisterMessageCallback(ziel, r); WIMCloseHandle(ziel); }
                if (quelle != IntPtr.Zero) { WIMUnregisterMessageCallback(quelle, r); WIMCloseHandle(quelle); }
                GC.KeepAlive(r);
            }
        }
    }

    // Liest die Dateien eines einzelnen, unkomprimierten Abbilds direkt aus der WIM-Datei. So muss nichts ausgepackt werden, und Windows verlangt keine besonderen Rechte.
    // Aufbau nach „Windows Imaging File Format (WIM)“ von Microsoft.
    public sealed class WimMedium : Medium
    {
        class Inhalt { public long Ort, Groesse; }
        readonly Dictionary<string, Inhalt> inhalte = new Dictionary<string, Inhalt>(); readonly List<FileStream> weitere = new List<FileStream>(); // Schlüssel ist der SHA-1 des Inhalts
        static long Lang(byte[] b, long i) { var w = BitConverter.ToInt64(b, checked((int)i)); Fordere(w >= 0); return w; }

        public WimMedium(string pfad, string name)
        {
            f = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16); Name = name;
            try
            {
                var k = Lies(0, 208); Fordere(Encoding.ASCII.GetString(k, 0, 8) == "MSWIM\0\0\0" && (U32(k, 16) & 2) == 0 && U32(k, 44) == 1); // Bit 2: komprimiert
                var t = Teil(k, 48); Inhalt verzeichnis = null; Fordere(t.Groesse % 50 == 0 && t.Groesse < 1 << 26); var b = Lies(t.Ort, (int)t.Groesse);
                for (int i = 0; i < b.Length; i += 50) { var x = Teil(b, i); if ((b[i + 7] & 2) != 0) { Fordere(verzeichnis == null); verzeichnis = x; } else inhalte[BitConverter.ToString(b, i + 30, 20)] = x; }
                Fordere(verzeichnis != null && verzeichnis.Groesse < 1 << 26); b = Lies(verzeichnis.Ort, (int)verzeichnis.Groesse);
                var wurzel = (Math.Max(8, (long)U32(b, 0)) + 7) & ~7; Fordere(wurzel + 24 <= b.Length); LiesOrdner(b, Lang(b, wurzel + 16), "", new HashSet<long>()); // Davor stehen die Zugriffsrechte.
            }
            catch (Exception x) { f.Dispose(); if (x is ArgumentException || x is EndOfStreamException || x is OverflowException || x is IndexOutOfRangeException) throw new InvalidDataException(x.Message); throw; }
        }
        // Größe (7 Bytes), Art, Ort und ursprüngliche Größe.
        Inhalt Teil(byte[] b, int i) { var x = new Inhalt { Groesse = BitConverter.ToInt64(b, i) & 0xFFFFFFFFFFFFFF, Ort = Lang(b, i + 8) }; Fordere((b[i + 7] & 0x1C) == 0 && Lang(b, i + 16) == x.Groesse && x.Ort <= f.Length && x.Groesse <= f.Length - x.Ort); return x; }

        void LiesOrdner(byte[] b, long i, string pfad, HashSet<long> gesehen)
        {
            Fordere(gesehen.Add(i) && gesehen.Count < 50000 && pfad.Length < 1000);
            while (true)
            {
                var n = Lang(b, i); if (n == 0) return; Fordere(n >= 102 && i + n <= b.Length); var j = (int)i; var art = U32(b, j + 8); int stroeme = U16(b, j + 96), laenge = U16(b, j + 100); Fordere(102 + laenge <= n && laenge > 0 && (art & 0x400) == 0); // keine Verknüpfungen
                var name = Encoding.Unicode.GetString(b, j + 102, laenge); Fordere(name != "." && name != ".." && name.IndexOfAny(new[] { '\\', '/', '\0' }) < 0); var voll = pfad == "" ? name : pfad + "\\" + name; var hash = BitConverter.ToString(b, j + 64, 20);
                i += (n + 7) & ~7;
                // Zusätzliche Datenströme folgen gleich dahinter. Nur der ohne Namen ist der Inhalt der Datei.
                for (; stroeme > 0; stroeme--) { var m = Lang(b, i); Fordere(m >= 38 && i + m <= b.Length); if (U16(b, (int)i + 36) == 0) hash = BitConverter.ToString(b, (int)i + 16, 20); i += (m + 7) & ~7; }
                if ((art & 0x10) != 0) { Ordner.Add(voll); var kinder = Lang(b, j + 16); if (kinder != 0) LiesOrdner(b, kinder, voll, gesehen); continue; }
                var d = new IsoDatei { Pfad = voll }; Fordere(!Dateien.ContainsKey(voll));
                if (hash.Trim('0', '-') != "") { Inhalt x; Fordere(inhalte.TryGetValue(hash, out x)); d.Groesse = x.Groesse; d.Teile.Add(new[] { x.Ort, x.Groesse }); }
                Dateien.Add(voll, d);
            }
        }

        // Nimmt eine Datei von der Festplatte dazu. Die ESD bringt an dieser Stelle selbst keine mit.
        public void Dazu(string pfad, string datei)
        {
            Fordere(!Dateien.ContainsKey(pfad)); var s = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16); weitere.Add(s);
            var o = Path.GetDirectoryName(pfad); if (!Ordner.Contains(o, StringComparer.OrdinalIgnoreCase)) Ordner.Add(o);
            var d = new IsoDatei { Pfad = pfad, Groesse = s.Length, Aus = s }; d.Teile.Add(new[] { 0, s.Length }); Dateien.Add(pfad, d);
        }
        // Vergleicht jeden Inhalt mit seinem SHA-1 aus der WIM-Datei.
        public void PruefeInhalt(Action weiter)
        {
            using (var h = SHA1.Create()) foreach (var x in inhalte) { weiter(); var d = new IsoDatei { Groesse = x.Value.Groesse }; d.Teile.Add(new[] { x.Value.Ort, x.Value.Groesse }); using (var s = new IsoStrom(this, d)) Fordere(BitConverter.ToString(h.ComputeHash(s)) == x.Key); }
        }
        public override void Dispose() { foreach (var s in weitere) s.Dispose(); base.Dispose(); }
    }

    // Packt eine CAB-Datei im Arbeitsspeicher aus, mit cabinet.dll von Windows (learn.microsoft.com, „FDICopy“). Auf der Festplatte könnte sie jemand austauschen.
    static class Cab
    {
        const int Hoechstens = 64 << 20;
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Nimm(uint n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Gib(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Auf(IntPtr name, int wie, int rechte);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate uint Daten(IntPtr h, IntPtr p, uint n);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Zu(IntPtr h);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Spring(IntPtr h, int weit, int von);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Melde(int art, IntPtr was);
        [DllImport("cabinet.dll", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr FDICreate(Nimm a, Gib b, Auf c, Daten lies, Daten schreib, Zu d, Spring e, int prozessor, [Out] int[] fehler);
        [DllImport("cabinet.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)] static extern bool FDICopy(IntPtr h, string name, string ordner, int schalter, Melde m, IntPtr entschluesseln, IntPtr eigenes);
        [DllImport("cabinet.dll", CallingConvention = CallingConvention.Cdecl)] static extern bool FDIDestroy(IntPtr h);

        // Liefert die größte Datei darin. Der Katalog enthält nur eine.
        public static byte[] Packe(byte[] cab)
        {
            var offen = new Dictionary<long, MemoryStream>(); long nummer = 0; var fertig = new List<MemoryStream>(); long summe = 0;
            Func<MemoryStream, IntPtr> neu = s => { offen[++nummer] = s; return new IntPtr(nummer); };
            Nimm nimm = n => Marshal.AllocHGlobal(new IntPtr(n)); Gib gib = Marshal.FreeHGlobal; Auf auf = (n, w, r) => neu(new MemoryStream(cab, false));
            Daten lies = (h, p, n) => { var b = new byte[n]; var k = offen[h.ToInt64()].Read(b, 0, (int)n); Marshal.Copy(b, 0, p, k); return (uint)k; };
            Daten schreib = (h, p, n) => { summe += n; if (summe > Hoechstens) return uint.MaxValue; var b = new byte[n]; Marshal.Copy(p, b, 0, (int)n); offen[h.ToInt64()].Write(b, 0, (int)n); return n; };
            Zu zu = h => { offen.Remove(h.ToInt64()); return 0; }; Spring spring = (h, weit, von) => { try { return (int)offen[h.ToInt64()].Seek(weit, (SeekOrigin)von); } catch (IOException) { return -1; } };
            Melde melde = (art, was) =>
            {
                if (art == 2) { var s = new MemoryStream(); fertig.Add(s); return neu(s); } // fdintCOPY_FILE
                if (art == 3) { offen.Remove(Marshal.ReadIntPtr(was, IntPtr.Size == 8 ? 40 : 20).ToInt64()); return new IntPtr(1); } // fdintCLOSE_FILE_INFO, Feld hf
                return new IntPtr(art == 1 || art == 4 ? -1 : 0); // Teile aus mehreren CAB-Dateien gibt es hier nicht.
            };
            var fdi = FDICreate(nimm, gib, auf, lies, schreib, zu, spring, -1, new int[3]); if (fdi == IntPtr.Zero) throw new OutOfMemoryException(); bool gut;
            try { gut = FDICopy(fdi, "products.cab", "", 0, melde, IntPtr.Zero, IntPtr.Zero); } finally { FDIDestroy(fdi); foreach (var x in new Delegate[] { nimm, gib, auf, lies, schreib, zu, spring, melde }) GC.KeepAlive(x); }
            if (!gut || fertig.Count == 0) throw new Meldung("Microsoft's list can't be unpacked. Please get the ISO from Microsoft's website.", "Die Liste von Microsoft lässt sich nicht auspacken. Bitte lade die ISO über die Webseite von Microsoft.");
            return fertig.OrderBy(s => s.Length).Last().ToArray();
        }
    }
}
