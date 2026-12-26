// Windows 11 laden: Katalog, Download, Fortsetzen und Bauen. Geantwortet wird immer von diesem PC, nie von Microsoft.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace WinUtilityTools
{
    public static partial class Tests
    {
        // Ein kleiner Webserver, der auch Teile einer Datei schicken, mittendrin abbrechen und weiterleiten kann.
        class LadeServer : IDisposable
        {
            public class Frage { public string Art, Pfad, Inhalt = ""; public Dictionary<string, string> Kopf = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); public string Von { get { string s; return Kopf.TryGetValue("Range", out s) ? s : ""; } } }
            readonly TcpListener l = new TcpListener(IPAddress.Loopback, 0); public volatile Action<Frage, Stream> Antworte; readonly List<Frage> gefragt = new List<Frage>();
            public string Adresse; public List<Frage> Gefragt { get { lock (gefragt) return gefragt.ToList(); } } public void Vergiss() { lock (gefragt) gefragt.Clear(); }
            public LadeServer() { l.Start(); Adresse = "http://127.0.0.1:" + ((IPEndPoint)l.LocalEndpoint).Port + "/"; new Thread(() => { try { while (true) { var c = l.AcceptTcpClient(); System.Threading.Tasks.Task.Run(() => Bediene(c)); } } catch (SocketException) { } }) { IsBackground = true }.Start(); }
            public void Dispose() { l.Stop(); }
            void Bediene(TcpClient c)
            {
                try
                {
                    using (c) using (var n = c.GetStream())
                    {
                        Func<string> zeile = () => { var s = new StringBuilder(); int b; while ((b = n.ReadByte()) >= 0 && b != '\n') if (b != '\r') s.Append((char)b); return s.ToString(); };
                        var e = zeile().Split(' '); if (e.Length < 2) return; var f = new Frage { Art = e[0], Pfad = e[1] }; string k; while ((k = zeile()) != "") f.Kopf[k.Substring(0, k.IndexOf(':'))] = k.Substring(k.IndexOf(':') + 1).Trim();
                        if (f.Kopf.ContainsKey("Expect")) Kopf(n, "100 Continue"); if (f.Kopf.ContainsKey("Content-Length")) { var b = new byte[int.Parse(f.Kopf["Content-Length"])]; int i = 0, m; while (i < b.Length && (m = n.Read(b, i, b.Length - i)) > 0) i += m; f.Inhalt = Encoding.UTF8.GetString(b); }
                        lock (gefragt) gefragt.Add(f); Antworte(f, n);
                    }
                }
                catch (IOException) { } // Der Aufrufer hat aufgegeben.
            }
            public static void Kopf(Stream n, string stand, params string[] mehr) { var b = Encoding.ASCII.GetBytes("HTTP/1.1 " + stand + "\r\n" + string.Concat(mehr.Select(m => m + "\r\n")) + "\r\n"); n.Write(b, 0, b.Length); }
            public static void Ganz(Stream n, string stand, byte[] b, params string[] mehr) { Kopf(n, stand, new[] { "Content-Length: " + b.Length, "Connection: close" }.Concat(mehr).ToArray()); n.Write(b, 0, b.Length); }
            // Wie der Server von Microsoft: Teilabruf mit If-Range. „hoechstens“ bricht nach so vielen Bytes ab.
            public static void Datei(Frage f, Stream n, byte[] b, string etag = "\"a\"", int hoechstens = int.MaxValue, bool teile = true)
            {
                var ab = 0; string wenn; if (teile && f.Von != "" && (!f.Kopf.TryGetValue("If-Range", out wenn) || wenn == etag)) ab = int.Parse(f.Von.Substring(6).TrimEnd('-'));
                var kopf = new List<string> { "Content-Type: application/octet-stream", "Content-Length: " + (b.Length - ab), "Connection: close", "ETag: " + etag }; if (ab > 0) kopf.Add("Content-Range: bytes " + ab + "-" + (b.Length - 1) + "/" + b.Length);
                Kopf(n, ab > 0 ? "206 Partial Content" : "200 OK", kopf.ToArray()); n.Write(b, ab, Math.Min(b.Length - ab, hoechstens)); n.Flush();
            }
        }

        // ---------- Erfundener Katalog ----------
        const string EsdHost = "http://dl.delivery.mp.microsoft.com/files/";
        static string EsdName(string kultur, bool arm, string build = "26300.10251", string ausgabe = "CLIENTCONSUMER_RET") { return build + ".261209-2346.26h2_ge_release_svc_refresh_" + ausgabe + "_" + (arm ? "A64" : "x64") + "FRE_" + kultur + ".esd"; }
        static string KatalogZeile(string datei, string kultur, bool arm, byte[] inhalt, string url = null, string edition = "Core") { return "<File id=\"\"><FileName>" + datei + "</FileName><LanguageCode>" + kultur + "</LanguageCode><Edition>" + edition + "</Edition><Architecture>" + (arm ? "ARM64" : "x64") + "</Architecture><Size>" + inhalt.Length + "</Size><Sha256>" + Summe(inhalt) + "</Sha256><FilePath>" + (url ?? EsdHost + datei) + "</FilePath></File>"; }
        static string KatalogXml(params string[] zeilen) { return "<MCT><Catalogs><Catalog version=\"2.1\"><PublishedMedia><Files>" + string.Concat(zeilen) + "</Files></PublishedMedia></Catalog></Catalogs></MCT>"; }
        static byte[] CabAus(string xml, string ordner)
        {
            var ein = Path.Combine(ordner, "products.xml"); var aus = Path.Combine(ordner, "products.cab"); File.WriteAllText(ein, xml, new UTF8Encoding(true));
            using (var p = Process.Start(new ProcessStartInfo(Ausfuehrer.System32("makecab.exe"), "/V0 /D CompressionType=LZX /D CompressionMemory=21 \"" + ein + "\" \"" + aus + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })) { p.StandardOutput.ReadToEnd(); p.WaitForExit(); }
            return File.ReadAllBytes(aus);
        }
        static string Dienstantwort(byte[] cab, string url = "http://tlu.dl.delivery.mp.microsoft.com/products.cab", string digest = null, int mehr = 0) { using (var s = SHA256.Create()) return "[{\"FileLocations\":[{\"FileName\":\"products.cab\",\"Size\":" + (cab.Length + mehr) + ",\"Digest\":\"" + (digest ?? Convert.ToBase64String(s.ComputeHash(cab))) + "\",\"Url\":\"" + url + "\"}]}]"; }

        // ---------- Erfundene ESD ----------
        [DllImport("wimgapi.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr WIMCreateFile(string pfad, uint zugriff, uint wie, uint schalter, uint kompression, out uint ergebnis);
        [DllImport("wimgapi.dll", CharSet = CharSet.Unicode)] static extern bool WIMSetTemporaryPath(IntPtr wim, string ordner);
        [DllImport("wimgapi.dll")] static extern IntPtr WIMLoadImage(IntPtr wim, uint nummer);
        [DllImport("wimgapi.dll")] static extern bool WIMExportImage(IntPtr bild, IntPtr wim, uint schalter);
        [DllImport("wimgapi.dll")] static extern bool WIMCloseHandle(IntPtr h);
        // Setup-Medium, Windows PE, Setup und Editionen, komprimiert wie bei Microsoft (LZMS, alles am Stück).
        static byte[] TestEsd(string ordner, bool arm, bool umgekehrt = false, Action<List<TestBild>> aendere = null)
        {
            Func<string, string, string, string, string> xml = (name, edition, flags, art) => "<WINDOWS><ARCH>" + (arm ? 12 : 9) + "</ARCH><PRODUCTNAME>Microsoft® Windows® Operating System</PRODUCTNAME><EDITIONID>" + edition + "</EDITIONID><INSTALLATIONTYPE>" + art + "</INSTALLATIONTYPE><PRODUCTTYPE>WinNT</PRODUCTTYPE><VERSION><MAJOR>10</MAJOR><MINOR>0</MINOR><BUILD>26300</BUILD></VERSION></WINDOWS><NAME>" + name + "</NAME><DISPLAYNAME>" + name + "</DISPLAYNAME><FLAGS>" + flags + "</FLAGS>";
            Func<int, Dictionary<string, byte[]>> dateien = n => { var b = new byte[60000]; new Random(n).NextBytes(b); return new Dictionary<string, byte[]> { { @"Windows\gemeinsam.bin", new byte[90000] }, { @"Windows\eigen" + n + ".bin", b } }; };
            var medium = TestInhalt().Where(x => x.Value != null && !x.Key.EndsWith(".wim")).ToDictionary(x => x.Key, x => x.Value); if (arm) { medium.Remove(@"boot\etfsboot.com"); medium.Remove(@"efi\boot\bootx64.efi"); medium[@"efi\boot\bootaa64.efi"] = new byte[9]; }
            var l = new List<TestBild> { new TestBild { Xml = "<NAME>Windows Setup Media</NAME>", Dateien = medium }, new TestBild { Xml = xml("Microsoft Windows PE", "WindowsPE", "9", "WindowsPE"), Dateien = dateien(1) }, new TestBild { Xml = xml("Microsoft Windows Setup", "WindowsPE", "2", "WindowsPE"), Dateien = dateien(2) }, new TestBild { Xml = xml("Windows 11 Home", "Core", "Core", "Client"), Dateien = dateien(3) }, new TestBild { Xml = xml("Windows 11 Pro", "Professional", "Professional", "Client"), Dateien = dateien(4) } };
            if (umgekehrt) l.Reverse(); if (aendere != null) aendere(l); var roh = Path.Combine(ordner, "roh.wim"); var esd = Path.Combine(ordner, "probe.esd"); TestWim.Schreib(roh, l); uint e;
            var q = WIMCreateFile(roh, 0x80000000, 3, 0, 0, out e); var z = WIMCreateFile(esd, 0xC0000000, 2, 0x20000000, 3, out e); Ist(q != IntPtr.Zero && z != IntPtr.Zero, "Test-ESD angelegt"); WIMSetTemporaryPath(q, ordner); WIMSetTemporaryPath(z, ordner);
            for (uint n = 1; n <= l.Count; n++) { var b = WIMLoadImage(q, n); Ist(WIMExportImage(b, z, 0), "Test-ESD, Abbild " + n); WIMCloseHandle(b); } WIMCloseHandle(z); WIMCloseHandle(q); File.Delete(roh); var d = File.ReadAllBytes(esd); File.Delete(esd); return d;
        }

        static void Downloads()
        {
            var o = NeuerOrdner(); Directory.CreateDirectory(o); Func<string, string> nach = d => Path.Combine(o, d); var um = IsoLaden.Umleitung; var pausen = IsoLaden.Pausen; var stueck = IsoLaden.Stueck; var kleinste = IsoLaden.Kleinste; var frei = WindowsIso.Frei; var fat = WindowsIso.IstFat; var wach = IsoLaden.Wachhalten; var sprache = IsoLaden.WindowsSprache;
            using (var s = new LadeServer()) try
            {
                IsoLaden.Umleitung = u => new Uri(s.Adresse + u.Host + u.PathAndQuery); IsoLaden.Pausen = new[] { 0, 0, 0 }; IsoLaden.Stueck = 100000; IsoLaden.Kleinste = 1; var ruf = new List<uint>(); IsoLaden.Wachhalten = x => { lock (ruf) ruf.Add(x); return 0; };
                Kataloge(s, o); Lader(s, nach, ruf); Bauten(s, nach);
            }
            finally { IsoLaden.Umleitung = um; IsoLaden.Pausen = pausen; IsoLaden.Stueck = stueck; IsoLaden.Kleinste = kleinste; WindowsIso.Frei = frei; WindowsIso.IstFat = fat; IsoLaden.Wachhalten = wach; IsoLaden.WindowsSprache = sprache; IsoStand.Vergiss(); GC.Collect(); GC.WaitForPendingFinalizers(); Directory.Delete(o, true); }
        }

        static void Kataloge(LadeServer s, string o)
        {
            var kein = CancellationToken.None; byte[] a = { 1, 2, 3 }, b = { 4, 5 }; const string dienst = "/fe3.delivery.mp.microsoft.com/UpdateMetadataService/updates/search/v1/bydeviceinfo/";
            foreach (var u in new[] { "https://fe3.delivery.mp.microsoft.com/x", "http://dl.delivery.mp.microsoft.com/x", "http://DL.Delivery.MP.Microsoft.com/x", "http://download.windowsupdate.com/x" }) Ist(IsoLaden.Erlaubt(new Uri(u)), "Host von Microsoft: " + u);
            foreach (var u in new[] { "http://microsoft.com.example/x", "http://evilmicrosoft.com/x", "http://example.com/microsoft.com", "http://dl.microsoft.com@example.com/", "http://a:b@dl.microsoft.com/", "http://dl.microsoft.com:8080/", "ftp://dl.microsoft.com/", "file:///C:/x", "http://127.0.0.1/" }) Ist(!IsoLaden.Erlaubt(new Uri(u)), "fremde Adresse: " + u);
            // Zwei Sprachen, zwei Prozessorarten, jede Datei für mehrere Editionen. Dazu, was WUT nicht anbietet: Firmen, China, ältere Fassung, Windows 10, Widersprüche und fremde Hosts.
            Func<string, bool, string[]> beide = (k, arm) => new[] { "Core", "Professional" }.Select(e => KatalogZeile(EsdName(k, arm), k, arm, a, null, e)).ToArray();
            var zeilen = beide("de-de", false).Concat(beide("de-de", true)).Concat(beide("en-us", false)).Concat(beide("en-us", true)).Concat(new[] { KatalogZeile(EsdName("de-de", false, "26300.999"), "de-de", false, b), KatalogZeile(EsdName("fr-fr", false, ausgabe: "CLIENTBUSINESS_VOL"), "fr-fr", false, a), KatalogZeile(EsdName("zh-cn", false, ausgabe: "CLIENTCHINA_RET"), "zh-cn", false, a), KatalogZeile(EsdName("it-it", false, "19045.1"), "it-it", false, a), KatalogZeile(EsdName("es-es", false), "es-es", false, a), KatalogZeile(EsdName("es-es", false), "es-es", false, b), KatalogZeile(EsdName("pl-pl", false), "pl-pl", false, a, "http://dl.example.com/x.esd"), KatalogZeile(EsdName("ja-jp", false), "ja-jp", true, a), KatalogZeile(@"..\" + EsdName("ko-kr", false), "ko-kr", false, a) }).ToArray();
            var cab = CabAus(KatalogXml(zeilen), o); string antwort = Dienstantwort(cab); byte[] datei = cab; s.Antworte = (f, n) => { if (f.Pfad == dienst) LadeServer.Ganz(n, "200 OK", Encoding.UTF8.GetBytes(antwort)); else LadeServer.Ganz(n, "200 OK", datei); };
            s.Vergiss(); var l = IsoLaden.Katalog(kein); Ist(string.Join("|", l.Select(f => f.Kultur + " " + f.Prozessor).OrderBy(x => x, StringComparer.Ordinal)) == "de-de ARM64|de-de x64|en-us ARM64|en-us x64", "Katalog gelesen: " + string.Join("|", l.Select(f => f.Datei)));
            var de = l.First(f => f.Kultur == "de-de" && f.Architektur == "amd64"); Ist(de.Build == "26300.10251" && de.Version == "26H2" && de.Groesse == 3 && de.Sha256 == Summe(a) && de.Name == "Windows 11 26H2, Build 26300.10251" && de.IsoName == "Win11_26H2_26300.10251_x64_de-de.iso" && de.Sprachname == "Deutsch (Deutschland)", "Angaben, höchster Build: " + de.Build + " " + de.Sprachname);
            var g = s.Gefragt; Ist(g.Count == 2 && g[0].Art == "POST" && g[0].Pfad == dienst && g[0].Inhalt == "{\"Products\":\"PN=Windows.Products.Cab.amd64&V=0.0.0.0\",\"DeviceAttributes\":\"DUScan=1;OSVersion=10.0.26100.1\"}" && g[0].Kopf["Content-Type"] == "application/json" && g[1].Art == "GET", "Anfrage ohne Angaben zum PC"); Ist(g.All(x => x.Kopf["User-Agent"] == "WinUtilityTools" && x.Kopf.Keys.All(k => new[] { "User-Agent", "Host", "Content-Type", "Accept", "Content-Length", "Expect", "Connection" }.Contains(k))), "keine weiteren Kopfzeilen: " + string.Join("|", g.SelectMany(x => x.Kopf.Keys)));
            Func<string> fehler = () => Fehltext(() => IsoLaden.Katalog(kein)); var anders = T("looks different than expected", "anders aufgebaut als erwartet"); var kaputt = T("list is damaged", "Liste von Microsoft ist beschädigt"); var weg = T("can't be reached", "nicht erreichbar"); var fremd = T("doesn't belong to Microsoft", "nicht zu Microsoft gehört");
            datei = (byte[])cab.Clone(); datei[cab.Length / 2] ^= 1; Ist(fehler().Contains(kaputt), "beschädigter Katalog"); antwort = Dienstantwort(datei); var f2 = fehler(); Ist(f2 != "", "beschädigte CAB mit passender Prüfsumme: " + f2); datei = cab;
            antwort = Dienstantwort(cab, digest: Convert.ToBase64String(new byte[32])); Ist(fehler().Contains(kaputt), "falscher Digest"); antwort = Dienstantwort(cab, mehr: 1); Ist(fehler().Contains(kaputt), "falsche Größe"); antwort = Dienstantwort(cab, "http://dl.example.com/products.cab"); s.Vergiss(); Ist(fehler().Contains(fremd) && s.Gefragt.Count == 1, "Katalog von fremdem Host gar nicht erst geladen");
            foreach (var x in new[] { "", "x", "[]", "{}", "null", "[null]", "[{}]", "[{\"FileLocations\":[]}]", "[{\"FileLocations\":[{\"FileName\":\"other.cab\"}]}]", "[{\"FileLocations\":[{\"FileName\":\"products.cab\"}]}]", "[{\"FileLocations\":[{\"FileName\":\"products.cab\",\"Digest\":\"x\",\"Url\":\"x\"}]}]", "<html></html>" }) { antwort = x; var t = fehler(); Ist(t.Contains(anders), "unbekannte Antwort „" + x + "“: " + t); }
            foreach (var x in new[] { "<x/>", "<MCT><Files/></MCT>", "kein XML", KatalogXml(zeilen.Skip(9).ToArray()), "<!DOCTYPE x [<!ENTITY a \"b\">]><MCT>&a;</MCT>" }) { datei = CabAus(x, o); antwort = Dienstantwort(datei); var t = fehler(); Ist(t.Contains(anders), "unbekannter Aufbau: " + t); }
            datei = Encoding.ASCII.GetBytes("keine CAB-Datei"); antwort = Dienstantwort(datei); Ist(fehler().Contains(T("can't be unpacked", "lässt sich nicht auspacken")), "keine CAB");
            s.Antworte = (f, n) => LadeServer.Ganz(n, "500 Fehler", new byte[0]); Ist(fehler().Contains(weg), "Dienst antwortet nicht"); s.Antworte = (f, n) => { }; Ist(fehler().Contains(weg), "Verbindung bricht ab"); s.Vergiss(); s.Antworte = (f, n) => LadeServer.Ganz(n, "302 Woanders", new byte[0], "Location: https://example.com/"); Ist(fehler().Contains(fremd) && s.Gefragt.Count == 1, "Weiterleitung des Dienstes zu fremdem Host");
            using (var halt = new CancellationTokenSource()) { s.Antworte = (f, n) => { halt.Cancel(); Thread.Sleep(300); }; var ab = false; try { IsoLaden.Katalog(halt.Token); } catch (OperationCanceledException) { ab = true; } Ist(ab, "Abfrage abgebrochen"); }
            // Vorgabe der Sprache
            var alle = new[] { "de-de", "en-gb", "en-us", "es-es", "es-mx", "fr-ca", "fr-fr", "pt-br", "pt-pt", "sr-latn-rs" };
            foreach (var x in new[] { "de-DE de-de", "de-AT de-de", "en-US en-us", "en-AU en-gb", "es-AR es-es", "es-MX es-mx", "fr-BE fr-fr", "pt-AO pt-pt", "sr-Latn-RS sr-latn-rs", "sw-KE en-us" }) { IsoLaden.WindowsSprache = () => x.Split(' ')[0]; Ist(IsoLaden.Vorgabe(alle) == x.Split(' ')[1], "Vorgabe " + x + ": " + IsoLaden.Vorgabe(alle)); }
            Ist(IsoLaden.Vorgabe(new[] { "fi-fi" }) == "fi-fi", "Vorgabe ohne Englisch");
        }

        static Fassung ProbeFassung(byte[] b, string kultur = "de-de", bool arm = false) { var n = EsdName(kultur, arm); return new Fassung { Datei = n, Kultur = kultur, Architektur = arm ? "arm64" : "amd64", Version = "26H2", Build = "26300.10251", Url = EsdHost + n, Sha256 = Summe(b), Groesse = b.Length }; }

        static void Lader(LadeServer s, Func<string, string> nach, List<uint> ruf)
        {
            var kein = CancellationToken.None; var b = new byte[1500000]; new Random(7).NextBytes(b); var f = ProbeFassung(b); var ziel = nach("Win11.iso"); Action<IsoMeldung> still = m => { };
            Func<IsoStand> neu = () => { foreach (var d in Directory.GetFiles(Path.GetDirectoryName(ziel))) File.Delete(d); s.Vergiss(); return IsoLaden.Beginne(f, ziel); }; Func<string> bereiche = () => string.Join("|", s.Gefragt.Select(x => x.Von)); Func<IsoStand, bool> ganz = x => File.ReadAllBytes(x.Datei).SequenceEqual(b) && x.Geladen;
            Func<IsoStand, string> lade = x => Fehltext(() => IsoLaden.Lade(x, still, kein)); Func<IsoStand, bool> bleibt = x => File.Exists(x.Datei) && IsoStand.Lies() != null && IsoStand.Lies().Sicher == new FileInfo(x.Datei).Length;

            var meldungen = new List<IsoMeldung>(); s.Antworte = (q, n) => LadeServer.Datei(q, n, b); var st = neu(); Ist(st.Datei == nach("Win11.esd.part") && IsoStand.Lies().Ziel == ziel, "Stand gemerkt"); IsoLaden.Lade(st, meldungen.Add, kein); Ist(ganz(st) && bereiche() == "" && IsoStand.Lies().Geladen && IsoStand.Lies().Was.Sprachname == f.Sprachname, "in einem Stück geladen"); using (var p = IsoLaden.Pruefe(st, still, kein)) { var gesperrt = false; try { File.WriteAllText(st.Datei, "x"); } catch (IOException) { gesperrt = true; } Ist(p.Length == b.Length && gesperrt, "geprüft und gegen Austauschen gesperrt"); }
            Ist(meldungen.Last().Anteil == 1 && meldungen.Last().Schritt() == T("Step 1 of 3: Downloading", "Schritt 1 von 3: Herunterladen") && meldungen.Last().Genau().StartsWith(T("100%", "100 %")), "Fortschritt: " + meldungen.Last().Genau());
            Ist(IsoLaden.Stand(3L << 30, 6L << 30, 10 << 20) == T("50%, 3.0 GB of 6.0 GB, 10.0 MB/s, about 6 minutes left", "50 %, 3,0 GB von 6,0 GB, 10,0 MB/s, noch etwa 6 Minuten"), "Tempo und Restzeit: " + IsoLaden.Stand(3L << 30, 6L << 30, 10 << 20)); Ist(IsoLaden.Dauer(30) == T("less than a minute left", "noch weniger als eine Minute") && IsoLaden.Dauer(60) == T("about 1 minute left", "noch etwa 1 Minute") && IsoLaden.Dauer(3600) == T("about 1 hour left", "noch etwa 1 Stunde") && IsoLaden.Dauer(9000).Contains("2") && IsoLaden.Dauer(1e9) == T("more than two days left", "noch über zwei Tage"), "Restzeit in Worten");

            // Aussetzer
            s.Antworte = (q, n) => LadeServer.Datei(q, n, b, hoechstens: 400000); st = neu(); Ist(lade(st) == "" && ganz(st) && bereiche() == "|bytes=400000-|bytes=800000-|bytes=1200000-", "nach Aussetzern weitergeladen: " + bereiche()); Ist(s.Gefragt.Skip(1).All(x => x.Kopf["If-Range"] == "\"a\""), "nur dieselbe Datei fortgesetzt");
            var mal = 0; s.Antworte = (q, n) => { if (++mal < 3) LadeServer.Ganz(n, "503 Pause", new byte[0]); else LadeServer.Datei(q, n, b); }; st = neu(); Ist(lade(st) == "" && ganz(st), "Server kurz überlastet");
            var weg = T("can't be reached", "nicht erreichbar"); s.Antworte = (q, n) => { if (q.Von == "") LadeServer.Datei(q, n, b, hoechstens: 400000); }; st = neu(); var r = lade(st); Ist(r.Contains(weg) && s.Gefragt.Count >= 4 && s.Gefragt.Count <= 8 && bleibt(st) && st.Sicher == 400000, "lange weg: Meldung, Teil bleibt: " + r + " " + s.Gefragt.Count);
            // Abbrechen, WUT neu starten, fortsetzen
            s.Antworte = (q, n) => { LadeServer.Datei(q, n, b, hoechstens: 700000); Thread.Sleep(3000); }; st = neu(); using (var halt = new CancellationTokenSource()) { var uhr = Stopwatch.StartNew(); var ab = false; try { halt.CancelAfter(500); IsoLaden.Lade(st, still, halt.Token); } catch (OperationCanceledException) { ab = true; } Ist(ab && uhr.ElapsedMilliseconds < 2500 && bleibt(st) && st.Sicher > 0, "abgebrochen, Teil bleibt: " + st.Sicher + ", " + uhr.ElapsedMilliseconds + " ms"); }
            using (var d = new FileStream(st.Datei, FileMode.Append)) d.Write(new byte[5000], 0, 5000); var wieder = IsoStand.Lies(); s.Antworte = (q, n) => LadeServer.Datei(q, n, b); s.Vergiss(); Ist(lade(wieder) == "" && ganz(wieder) && bereiche() == "bytes=" + st.Sicher + "-", "nach Neustart fortgesetzt, ungesicherter Rest verworfen: " + bereiche());
            using (var d = new FileStream(wieder.Datei, FileMode.Open)) d.SetLength(1000); s.Vergiss(); Ist(lade(wieder) == "" && ganz(wieder) && bereiche() == "bytes=1000-", "Teil kürzer als gemerkt: " + bereiche());
            // Server ohne Teilabruf
            mal = 0; s.Antworte = (q, n) => LadeServer.Datei(q, n, b, hoechstens: ++mal == 1 ? 400000 : int.MaxValue, teile: false); st = neu(); Ist(lade(st) == "" && ganz(st), "ohne Teilabruf von vorn"); s.Antworte = (q, n) => LadeServer.Datei(q, n, b, hoechstens: 400000, teile: false); st = neu(); Ist(lade(st).Contains(weg) && s.Gefragt.Count < 8, "ohne Teilabruf nicht endlos: " + s.Gefragt.Count);
            // Geänderte Datei
            var geaendert = T("has changed this file", "hat diese Datei inzwischen geändert"); var andere = new byte[900000]; mal = 0; s.Antworte = (q, n) => { if (++mal == 1) LadeServer.Datei(q, n, b, hoechstens: 400000); else LadeServer.Datei(q, n, andere, "\"b\""); }; st = neu(); r = Fehltext(() => IsoLaden.Fuehre(st, still, kein)); Ist(r.Contains(geaendert) && !File.Exists(st.Datei) && IsoStand.Lies() == null, "geänderte Datei: alles verworfen: " + r);
            mal = 0; s.Antworte = (q, n) => { if (++mal == 1) LadeServer.Datei(q, n, b, hoechstens: 400000); else LadeServer.Ganz(n, "206 Teil", new byte[10], "Content-Range: bytes 400000-400009/999"); }; st = neu(); Ist(lade(st).Contains(geaendert), "Teil einer anderen Datei"); mal = 0; s.Antworte = (q, n) => { if (++mal == 1) LadeServer.Datei(q, n, b, hoechstens: 400000); else LadeServer.Ganz(n, "206 Teil", new byte[10], "Content-Range: bytes 0-9/1500000"); }; st = neu(); Ist(lade(st).Contains("Content-Range") && bleibt(st) && st.Sicher == 400000, "falsche Stelle nicht angehängt");
            mal = 0; s.Antworte = (q, n) => { if (++mal == 1) LadeServer.Datei(q, n, b, hoechstens: 400000); else LadeServer.Ganz(n, "200 OK", new byte[50], "Content-Type: text/html"); }; st = neu(); Ist(lade(st).Contains(weg) && bleibt(st) && st.Sicher == 400000, "Anmeldeseite eines Netzwerks zerstört den Teil nicht"); s.Antworte = (q, n) => LadeServer.Ganz(n, "404 Weg", new byte[0]); st = neu(); r = lade(st); Ist(r.Contains(T("no longer offers this file", "bietet diese Datei nicht mehr an")) && s.Gefragt.Count == 1, "nicht mehr da: " + r);
            // Weiterleitungen
            s.Antworte = (q, n) => { if (q.Pfad.Contains("/files/")) LadeServer.Ganz(n, "302 Woanders", new byte[0], "Location: http://tlu.dl.delivery.mp.microsoft.com/b"); else LadeServer.Datei(q, n, b); }; st = neu(); Ist(lade(st) == "" && ganz(st) && s.Gefragt.Count == 2, "Weiterleitung innerhalb von Microsoft");
            foreach (var x in new[] { "http://dl.example.com/b", "https://microsoft.com.example/b", "file:///C:/b", "http://dl.microsoft.com:81/b" }) { s.Antworte = (q, n) => LadeServer.Ganz(n, "302 Woanders", new byte[0], "Location: " + x); st = neu(); r = lade(st); Ist(r.Contains(T("doesn't belong to Microsoft", "nicht zu Microsoft gehört")) && s.Gefragt.Count == 1, "Weiterleitung nach " + x + ": " + r); }
            s.Antworte = (q, n) => LadeServer.Ganz(n, "302 Woanders", new byte[0], "Location: http://dl.delivery.mp.microsoft.com/files/x"); st = neu(); Ist(lade(st).Contains("3xx") && s.Gefragt.Count == 6, "Weiterleitung im Kreis");
            // Prüfsumme
            var falsch = (byte[])b.Clone(); falsch[777] ^= 1; s.Antworte = (q, n) => LadeServer.Datei(q, n, falsch); st = neu(); lock (ruf) ruf.Clear(); r = Fehltext(() => IsoLaden.Fuehre(st, still, kein)); Ist(r.Contains(T("checksum doesn't match", "Prüfsumme stimmt nicht")) && Directory.GetFileSystemEntries(Path.GetDirectoryName(ziel)).Length == 0 && IsoStand.Lies() == null, "falsche Prüfsumme: nichts bleibt: " + r); lock (ruf) Ist(ruf.SequenceEqual(new[] { 0x80000001, 0x80000000 }), "PC bleibt nur so lange wach");
            // Platz und Laufwerk
            var frei = WindowsIso.Frei; var fat = WindowsIso.IstFat; s.Antworte = (q, n) => LadeServer.Datei(q, n, b); var voll = T("not enough free space", "freie Speicherplatz reicht nicht");
            try
            {
                WindowsIso.Frei = p => IsoLaden.Platz(f) - 1; Ist(Fehltext(() => neu()).Contains(voll) && Directory.GetFiles(Path.GetDirectoryName(ziel)).Length == 0 && IsoStand.Lies() == null, "zu wenig Platz: gar nicht erst angefangen"); WindowsIso.Frei = p => IsoLaden.Platz(f); st = neu(); WindowsIso.Frei = p => 1000; r = Fehltext(() => IsoLaden.Fuehre(st, still, kein)); Ist(r.Contains(voll) && s.Gefragt.Count == 0, "beim Fortsetzen wieder geprüft"); r = lade(st); Ist(r.Contains(T("drive is full", "Laufwerk ist voll")) && bleibt(st) && st.Sicher > 0, "unterwegs voll, Teil bleibt: " + r + " " + st.Sicher);
                WindowsIso.Frei = frei; Ist(lade(st) == "" && ganz(st), "nach dem Aufräumen fortgesetzt"); WindowsIso.IstFat = p => true; Ist(Fehltext(() => neu()).Contains("FAT32"), "FAT32 abgelehnt");
            }
            finally { WindowsIso.Frei = frei; WindowsIso.IstFat = fat; }
            var tief = Path.GetDirectoryName(ziel); while (tief.Length <= 190) tief = Path.Combine(tief, "ordner-mit-langem-namen"); Directory.CreateDirectory(tief); Ist(Fehltext(() => IsoLaden.Beginne(f, Path.Combine(tief, "x.iso"))).Contains(T("too long", "zu lang")) && Directory.GetFiles(tief).Length == 0, "zu langer Pfad gleich abgelehnt"); Directory.Delete(Path.Combine(Path.GetDirectoryName(ziel), "ordner-mit-langem-namen"), true);
            IsoStand.Vergiss(); File.WriteAllText(ziel, "x"); Ist(Fehltext(() => IsoLaden.Beginne(f, ziel)).Contains(T("already a file", "schon eine Datei")) && File.ReadAllText(ziel) == "x", "vorhandene Datei bleibt"); st = neu(); using (new FileStream(st.Datei, FileMode.Open, FileAccess.Read, FileShare.Read)) { var belegt = false; try { IsoLaden.Fuehre(st, still, kein); } catch (IOException) { belegt = true; } Ist(belegt && s.Gefragt.Count == 0, "zweites WUT arbeitet nicht an derselben Datei"); }
            // Ein veränderter Stand zählt nicht.
            foreach (var x in new Action<IsoStand>[] { y => y.Was.Url = "http://dl.example.com/x", y => y.Was.Sha256 = "x", y => y.Was.Datei = "x", y => y.Datei = nach("wichtig.txt"), y => y.Sicher = -1, y => y.Sicher = b.Length + 1, y => y.Was = null }) { st.Merke(); var y = IsoStand.Lies(); x(y); y.Merke(); Ist(IsoStand.Lies() == null, "unbrauchbarer Stand"); } st.Merke(); st.Verwirf(); Ist(!File.Exists(st.Datei) && IsoStand.Lies() == null, "verworfen");
        }

        static void Bauten(LadeServer s, Func<string, string> nach)
        {
            var kein = CancellationToken.None; var ziel = nach("Fertig.iso"); var probe = nach("probe"); Directory.CreateDirectory(probe); Action<IsoMeldung> still = m => { }; Func<string> reste = () => string.Join("|", Directory.GetFileSystemEntries(nach("")).Select(Path.GetFileName).Where(x => x != "probe").OrderBy(x => x, StringComparer.Ordinal));
            foreach (var arm in new[] { false, true })
            {
                var b = TestEsd(probe, arm, arm); var f = ProbeFassung(b, arm ? "en-us" : "de-de", arm); s.Antworte = (q, n) => LadeServer.Datei(q, n, b, hoechstens: b.Length / 2 + 1); var m = new List<IsoMeldung>(); File.Delete(ziel); var st = IsoLaden.Beginne(f, ziel); var vorrang = Process.GetCurrentProcess().PriorityClass; var i = IsoLaden.Fuehre(st, m.Add, kein); var wo = f.Prozessor + ": ";
                Ist(i.Pfad == ziel && i.Architektur == f.Architektur && string.Join("|", i.Editionen.OrderBy(x => x)) == "Windows 11 Home|Windows 11 Pro" && reste() == "Fertig.iso" && IsoStand.Lies() == null, wo + "ISO fertig, nur sie bleibt: " + reste()); Ist(Process.GetCurrentProcess().PriorityClass == vorrang, wo + "Vorrang zurückgestellt");
                Ist(m.Select(x => x.Schritt()).Distinct().Count() == 3 && m.All(x => x.Genau() != "" && x.Anteil <= 1) && m.SkipWhile(x => !x.Schritt().Contains("3 ")).Select(x => x.Anteil).Where(x => x >= 0).Last() >= .98, wo + "Fortschritt je Schritt");
                Ist(WindowsIso.Pruefe(ziel).Editionen.Length == 2, wo + "besteht die Prüfung"); using (var l = new IsoLeser(ziel))
                {
                    Ist(l.Name == "WIN11_" + (arm ? "ARM64_EN-US" : "X64_DE-DE"), wo + "Name: " + l.Name); Ist(l.Starts().Count == (arm ? 1 : 2), wo + "Starteinträge: " + l.Starts().Count); foreach (var x in TestInhalt().Where(x => x.Value != null && !x.Key.EndsWith(".wim") && l.Dateien.ContainsKey(x.Key))) Ist(l.Lies(l.Dateien[x.Key]).SequenceEqual(x.Value), wo + "unverändert: " + x.Key); Ist(l.Dateien.Count == (arm ? 7 : 8), wo + "alle Dateien da: " + string.Join("|", l.Dateien.Keys));
                    var boot = l.Lies(l.Dateien[@"sources\boot.wim"]); Ist(BitConverter.ToInt32(boot, 44) == 2 && BitConverter.ToInt32(boot, 120) == 2, wo + "zwei Startabbilder, Setup startet"); var bilder = WindowsIso.Abbilder(new MemoryStream(boot)); Ist((string)bilder[0].Element("FLAGS") == "9" && (string)bilder[1].Element("FLAGS") == "2", wo + "erst Windows PE, dann Setup");
                    var install = l.Lies(l.Dateien[@"sources\install.wim"]); Ist((BitConverter.ToInt32(install, 16) & 0x40002) == 0x40002, wo + "install.wim mit LZX"); Ist(WindowsIso.Abbilder(new MemoryStream(install)).All(x => (string)x.Element("WINDOWS").Element("INSTALLATIONTYPE") == "Client"), wo + "nur Editionen");
                }
            }
            // Abbrechen beim Bauen, dann fortsetzen. Inzwischen gibt es am Ziel eine Datei mit demselben Namen.
            var esd = TestEsd(probe, false); File.Delete(ziel); var fa = ProbeFassung(esd); s.Antworte = (q, n) => LadeServer.Datei(q, n, esd); var stand = IsoLaden.Beginne(fa, ziel);
            foreach (var teil in new[] { "medium.wim", "install.wim", "neu.iso" }) using (var halt = new CancellationTokenSource()) { var ab = false; try { IsoLaden.Fuehre(stand, m => { if (stand.Arbeit != null && File.Exists(Path.Combine(stand.Arbeit, teil))) halt.Cancel(); }, halt.Token); } catch (OperationCanceledException) { ab = true; } Ist(ab && reste() == "Fertig.esd.part" && IsoStand.Lies().Geladen, "Abbruch bei " + teil + ": " + reste()); }
            File.WriteAllText(ziel, "fremd"); s.Vergiss(); var alt = nach("wut-iso-alt"); Directory.CreateDirectory(alt); File.WriteAllText(Path.Combine(alt, "x"), "x"); stand.Arbeit = alt; var fertig = IsoLaden.Fuehre(stand, still, kein); Ist(fertig.Pfad == nach("Fertig (2).iso") && File.ReadAllText(ziel) == "fremd" && reste() == "Fertig (2).iso|Fertig.iso" && s.Gefragt.Count == 0, "fortgesetzt ohne neu zu laden, fremde Datei bleibt, Reste weg: " + reste()); File.Delete(fertig.Pfad); File.Delete(ziel);
            // Unerwarteter Inhalt: verständlich abbrechen, Download behalten.
            var anders = T("built differently than WUT expects", "anders aufgebaut, als WUT erwartet"); var faelle = new Dictionary<string, Func<byte[]>> { { "kein Windows PE", () => TestEsd(probe, false, false, l => l.RemoveAt(1)) }, { "kein Setup-Medium", () => TestEsd(probe, false, false, l => l.RemoveAt(0)) }, { "keine Edition", () => TestEsd(probe, false, false, l => l.RemoveRange(3, 2)) }, { "falsche Prozessorart", () => TestEsd(probe, true) }, { "Server", () => TestEsd(probe, false, false, l => l[3].Xml = l[3].Xml.Replace(">Client<", ">Server<")) }, { "Windows 10", () => TestEsd(probe, false, false, l => l[3].Xml = l[3].Xml.Replace("26300", "19045")) }, { "Setup-Medium unvollständig", () => TestEsd(probe, false, false, l => l[0].Dateien.Remove("setup.exe")) }, { "keine WIM", () => new byte[5000] } };
            foreach (var x in faelle) { var b = x.Value(); s.Antworte = (q, n) => LadeServer.Datei(q, n, b); var st = IsoLaden.Beginne(ProbeFassung(b), ziel); var r = Fehltext(() => IsoLaden.Fuehre(st, still, kein)); Ist(r.Contains(anders) && reste() == "Fertig.esd.part" && IsoStand.Lies().Geladen, x.Key + ": " + r + " " + reste()); st.Verwirf(); }
            // Platz geht erst beim Bauen aus.
            var frei = WindowsIso.Frei; try { s.Antworte = (q, n) => LadeServer.Datei(q, n, esd); var st = IsoLaden.Beginne(fa, ziel); WindowsIso.Frei = p => st.Arbeit != null && Directory.Exists(st.Arbeit) ? 1000 : long.MaxValue; var r = Fehltext(() => IsoLaden.Fuehre(st, still, kein)); Ist(r.Contains(T("not enough free space", "freie Speicherplatz reicht nicht")) && reste() == "Fertig.esd.part", "beim Bauen zu wenig Platz: " + r); st.Verwirf(); } finally { WindowsIso.Frei = frei; }
            // Mehrere ISOs zugleich stören sich nicht.
            var zugleich = System.Threading.Tasks.Task.WhenAll(Enumerable.Range(0, 4).Select(n => System.Threading.Tasks.Task.Run(() => { var q = Path.Combine(probe, "q" + n + ".iso"); TestIso(q, TestInhalt()); for (var i = 0; i < 4; i++) WindowsIso.Erstelle(q, Path.Combine(probe, "z" + n + ".iso"), true, new IsoWahl { Apps = new[] { "Clipchamp.Clipchamp" } }, z => { }, w => { }, () => false); })));
            try { zugleich.Wait(); } catch (AggregateException) { } Ist(zugleich.Exception == null, "vier ISOs gleichzeitig: " + (zugleich.Exception == null ? "" : string.Join(" | ", zugleich.Exception.Flatten().InnerExceptions.Select(x => x.GetType().Name + " " + x.HResult.ToString("x") + " " + x.Message + " " + (x.StackTrace ?? "").Split((char)10).FirstOrDefault(y => y.Contains("WinUtilityTools"))))));
            // Der eigene Leser für unkomprimierte Abbilder
            var wim = Path.Combine(probe, "klein.wim"); TestWim.Schreib(wim, new[] { new TestBild { Xml = "", Dateien = new Dictionary<string, byte[]> { { "a.txt", Encoding.ASCII.GetBytes("INHALT DER DATEI") }, { @"ordner\leer.txt", new byte[0] }, { @"ordner\b.txt", Encoding.ASCII.GetBytes("INHALT DER DATEI") } } } });
            using (var w = new WimMedium(wim, "x")) { w.PruefeInhalt(() => { }); Ist(string.Join("|", w.Dateien.Keys.OrderBy(x => x)) == @"a.txt|ordner\b.txt|ordner\leer.txt" && w.Ordner.Single() == "ordner" && Encoding.ASCII.GetString(w.Lies(w.Dateien[@"ordner\b.txt"])) == "INHALT DER DATEI" && w.Dateien[@"ordner\leer.txt"].Groesse == 0, "Dateien im Abbild gelesen"); }
            var roh = File.ReadAllBytes(wim); Func<byte[], string> liest = x => { File.WriteAllBytes(wim, x); try { using (var w = new WimMedium(wim, "x")) w.PruefeInhalt(() => { }); return "gut"; } catch (InvalidDataException) { return "kaputt"; } }; var text = Encoding.GetEncoding(28591).GetString(roh); var k1 = (byte[])roh.Clone(); k1[text.IndexOf("INHALT")] ^= 1; Ist(liest(k1) == "kaputt", "veränderter Inhalt erkannt");
            var zufall = new Random(3); var ergebnisse = new List<string>(); for (var i = 0; i < 300; i++) { var x = (byte[])roh.Clone(); for (var j = 0; j < 4; j++) x[zufall.Next(x.Length)] = (byte)zufall.Next(256); ergebnisse.Add(liest(x)); } Ist(ergebnisse.Contains("kaputt") && ergebnisse.All(x => x == "gut" || x == "kaputt"), "beschädigte Abbilder führen nie zu einem anderen Fehler"); var bis = BitConverter.ToInt64(roh, 56) + (BitConverter.ToInt64(roh, 48) & 0xFFFFFFFFFFFFFF); for (var i = 0; i < bis; i += 97) Ist(liest(roh.Take(i).ToArray()) == "kaputt", "abgeschnitten bei " + i);
        }

        // ---------- Auf der Seite ----------
        static List<Fassung> ProbeKatalog()
        {
            return new[] { "de-de", "en-us", "fr-fr", "ja-jp", "pt-br" }.SelectMany(k => new[] { false, true }.Where(a => !a || k != "ja-jp").Select(a => { var f = ProbeFassung(new byte[1], k, a); f.Groesse = 6558350982; return f; })).ToList();
        }
        static IsoStand ProbeStand(long sicher) { return new IsoStand { Was = ProbeKatalog()[0], Datei = @"C:\ISO\Win11_26H2_26300.10251_x64_de-de.esd.part", Ziel = @"C:\ISO\Win11_26H2_26300.10251_x64_de-de.iso", Sicher = sicher }; }
        static ComboBox Liste(Fenster f, string name) { return Alle<ComboBox>(f).Single(x => AutomationProperties.GetName(x) == name); }
        static void KlickIn(Fenster f, string name) { var b = Alle<Button>(Raum(f)).First(x => x.IsVisible && x.IsEnabled && x.Content as string == name); b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Pumpe(150); }

        static void LadeAblauf(Fenster f, string ordner)
        {
            var o = NeuerOrdner(); Directory.CreateDirectory(o); var katalog = f.holeKatalog; var lade = f.ladeIso; var frei = WindowsIso.Frei; var fat = WindowsIso.IstFat; var oeffne = f.oeffne; var wo = f.isoOrdner; var iso = f.iso; var sprache = IsoLaden.WindowsSprache; var ziele = new List<string>(); Func<string, string> bild = n => Path.Combine(ordner, "ablauf-iso-" + n + ".png");
            string laden = T("Download Windows 11", "Windows 11 herunterladen"), los = T("Download", "Herunterladen"), halt = T("Stop the Windows download", "Windows-Download anhalten"), weiter = T("Continue the Windows download", "Windows-Download fortsetzen"), weg = T("Discard the Windows download", "Windows-Download verwerfen"), pause = T("The download is paused.", "Der Download ist angehalten."), art = T("Processor", "Prozessor"), spr = T("Language", "Sprache");
            Action<string> warteAuf = t => { var ende = DateTime.Now.AddSeconds(20); while (!Steht(f, t) && DateTime.Now < ende) Pumpe(50); Ist(Steht(f, t), "erscheint: " + t); }; Func<Button> knopf = () => Alle<Button>(Raum(f)).First(x => x.Content as string == los);
            try
            {
                f.iso = null; f.oeffne = ziele.Add; f.isoOrdner = () => o; WindowsIso.Frei = p => 200L << 30; WindowsIso.IstFat = p => false; IsoLaden.WindowsSprache = () => "de-AT"; f.Oeffne("Windows-ISO"); Pumpe(100);
                f.holeKatalog = t => { throw new Meldung("Probe 51.", "Probe 51."); }; Klick(f, laden); warteAuf("Probe 51."); Klick(f, T("Close", "Schließen")); Ist(Da(f, laden) && Da(f, T("Microsoft website", "Webseite von Microsoft")), "ohne Katalog bleibt der Weg über die Webseite");
                f.holeKatalog = t => { t.WaitHandle.WaitOne(20000); t.ThrowIfCancellationRequested(); return null; }; Klick(f, laden); Pumpe(100); f.Taste(Key.Escape, false); Pumpe(200); Ist(Raum(f) == f.Content && Da(f, laden), "Abfrage abgebrochen");
                f.holeKatalog = t => ProbeKatalog(); Klick(f, laden); warteAuf(T("Save as", "Speichern unter")); var sp = Liste(f, spr); var ar = Liste(f, art); Ist((string)sp.SelectedItem == "Deutsch (Deutschland)" && sp.Items.Count == 5 && ar.Items.Count == 2 && ((string)ar.SelectedItem).StartsWith(WindowsIso.DieserPc == "arm64" ? "ARM64" : "x64"), "Vorgabe wie Windows: " + sp.SelectedItem + ", " + ar.SelectedItem);
                Ist(Steht(f, "Windows 11 26H2, Build 26300.10251, " + Fenster.Groesse(6558350982)) && Steht(f, Fenster.Groesse(4 * 6558350982)) && Steht(f, T("free: ", "frei: ") + Fenster.Groesse(200L << 30)) && Steht(f, "Win11_26H2_26300.10251_x64_de-de.iso") && Steht(f, T("valid license", "gültige Lizenz")), "Größe, Platz, Ziel und Lizenz genannt"); Knips(f, bild("laden")); Klick(f, T("Read the license terms", "Lizenzbedingungen lesen")); Ist(ziele.Last() == T("https://www.microsoft.com/en-us/useterms", "https://www.microsoft.com/de-de/useterms"), "Lizenz: " + ziele.Last());
                // Die Liste öffnen und mit Escape nur sie schließen
                ar.SelectedIndex = 1; Pumpe(50); Ist(Steht(f, "_ARM64_de-de.iso"), "ARM64 gewählt"); sp.SelectedItem = sp.Items.Cast<string>().First(x => x.StartsWith("日")); Pumpe(50); Ist(ar.Items.Count == 1 && Steht(f, "_x64_ja-jp.iso"), "Sprache nur für x64"); sp.Focus(); sp.IsDropDownOpen = true; Pumpe(200); Ist(f.Taste(Key.Escape, false) && !sp.IsDropDownOpen && Raum(f) != f.Content, "Escape schließt erst die Liste"); Pumpe(100); sp.SelectedIndex = sp.Items.IndexOf("Deutsch (Deutschland)"); Pumpe(50);
                // Was dagegen spricht, steht gleich da und sperrt den Knopf.
                Action<string, string> nein = (was, text) => { Ist(Steht(f, text) && !knopf().IsEnabled, was); }; WindowsIso.Frei = p => 5L << 30; ar.SelectedIndex = 1; Pumpe(50); nein("zu wenig Platz", T("not enough free space", "freie Speicherplatz reicht nicht")); Knips(f, bild("laden-platz")); WindowsIso.Frei = p => 200L << 30; WindowsIso.IstFat = p => true; ar.SelectedIndex = 0; Pumpe(50); nein("FAT32", "FAT32"); WindowsIso.IstFat = p => false;
                f.isoLadeziel = () => Path.Combine(o, "Meins"); Klick(f, T("Change the target", "Ziel ändern")); Ist(Steht(f, Path.Combine(o, "Meins.iso")) && knopf().IsEnabled, "eigener Name"); File.WriteAllText(Path.Combine(o, "da.iso"), "x"); f.isoLadeziel = () => Path.Combine(o, "da.iso"); Klick(f, T("Change the target", "Ziel ändern")); nein("Datei gibt es schon", T("already a file with this name", "schon eine Datei mit diesem Namen")); f.isoLadeziel = () => @"C:\gibt es nicht\x.iso"; Klick(f, T("Change the target", "Ziel ändern")); nein("Ordner fehlt", T("folder doesn't exist", "Ordner gibt es nicht")); f.isoLadeziel = () => null; Klick(f, T("Change the target", "Ziel ändern")); f.isoLadeziel = () => Path.Combine(o, "Win.iso"); Klick(f, T("Change the target", "Ziel ändern"));

                // Laden im Hintergrund: Die anderen Seiten bleiben bedienbar.
                Action<IsoMeldung> sag = null; var ende = new ManualResetEventSlim(); Func<IsoInfo> ergebnis = null; f.ladeIso = (s, m, t) => { sag = m; m(new IsoMeldung { Schritt = () => T("Step 1 of 3: Downloading", "Schritt 1 von 3: Herunterladen"), Genau = () => IsoLaden.Stand(2L << 30, s.Was.Groesse, 12 << 20), Anteil = .33 }); WaitHandle.WaitAny(new[] { ende.WaitHandle, t.WaitHandle }, 60000); if (t.IsCancellationRequested) { s.Sicher = 2L << 30; s.Merke(); throw new OperationCanceledException(); } return ergebnis(); };
                KlickIn(f, los); warteAuf(T("Step 1 of 3", "Schritt 1 von 3")); Ist(Raum(f) == f.Content && Da(f, halt) && !Da(f, laden) && Steht(f, "12") && IsoStand.Lies() != null && IsoStand.Lies().Ziel == Path.Combine(o, "Win.iso"), "läuft im Hintergrund, Stand gemerkt"); Ist(Math.Abs(Alle<ProgressBar>(f).Single(x => x.IsVisible).Value - .33) < .001, "Balken"); Knips(f, bild("laeuft")); f.Oeffne("Tweaks"); Pumpe(80); Ist(!Steht(f, T("Step 1 of 3", "Schritt 1 von 3")), "andere Seite"); sag(new IsoMeldung { Schritt = () => T("Step 3 of 3: Building the ISO", "Schritt 3 von 3: ISO bauen"), Genau = () => "Probe 52", Anteil = -1 }); Pumpe(80); f.Oeffne("Windows-ISO"); Pumpe(80); Ist(Steht(f, "Probe 52") && Alle<ProgressBar>(f).Single(x => x.IsVisible).IsIndeterminate, "zurück auf der Seite stimmt der Stand");
                // Kein Selbst-Update und kein Schließen ohne Nachfrage
                f.Close(); Pumpe(150); Ist(f.IsVisible && Steht(f, T("Close WUT?", "WUT schließen?")), "beim Schließen gefragt"); Knips(f, bild("schliessen")); KlickIn(f, T("Keep downloading", "Weiter laden")); Ist(f.IsVisible && f.isoHalt != null && !f.isoHalt.IsCancellationRequested, "lädt weiter");
                Klick(f, halt); warteAuf(pause); Ist(Da(f, weiter) && Da(f, weg) && Steht(f, Fenster.Groesse(2L << 30)), "angehalten"); Knips(f, bild("angehalten")); Klick(f, weiter); warteAuf(T("Step 1 of 3", "Schritt 1 von 3"));
                ergebnis = () => { throw new Meldung("Probe 53.", "Probe 53."); }; ende.Set(); warteAuf("Probe 53."); Ist(Da(f, weiter), "nach einem Fehler fortsetzbar"); ergebnis = () => { throw new Unbrauchbar("Probe 54.", "Probe 54."); }; Klick(f, weiter); warteAuf("Probe 54."); Ist(Da(f, laden) && !Da(f, weiter) && f.isoStand == null, "nach unbrauchbarer Datei neu laden");
                // Verwerfen
                f.isoStand = IsoStand.Lies(); f.Oeffne("Windows-ISO"); Klick(f, weg); warteAuf(T("Discard download?", "Download verwerfen?")); f.Taste(Key.Escape, false); Pumpe(150); Ist(f.isoStand != null && File.Exists(f.isoStand.Datei), "doch nicht verworfen"); var teil = f.isoStand.Datei; Klick(f, weg); KlickIn(f, T("Discard", "Verwerfen")); Pumpe(150); Ist(f.isoStand == null && !File.Exists(teil) && IsoStand.Lies() == null && Da(f, laden), "verworfen");
                // Fertig
                var fertig = Path.Combine(o, "Win.iso"); ergebnis = () => { TestIso(fertig, TestInhalt()); return WindowsIso.Pruefe(fertig); }; f.isoOrdner = () => o; f.isoLadeziel = null; Klick(f, laden); warteAuf(T("Save as", "Speichern unter")); KlickIn(f, los); warteAuf("Windows 11 Home, Pro"); Ist(f.iso != null && f.iso.Pfad == fertig && Steht(f, T("2. Customize", "2. Anpassen")) && Steht(f, T("is ready and chosen", "ist fertig und als Original-ISO gewählt")) && f.isoStand == null, "fertige ISO gleich gewählt"); Knips(f, bild("geladen")); foreach (var d in Directory.GetFiles(o, "*.part")) File.Delete(d);
            }
            finally { f.holeKatalog = katalog; f.ladeIso = lade; f.isoLadeziel = null; WindowsIso.Frei = frei; WindowsIso.IstFat = fat; f.oeffne = oeffne; f.isoOrdner = wo; f.iso = iso; f.isoStand = null; IsoLaden.WindowsSprache = sprache; IsoStand.Vergiss(); Directory.Delete(o, true); f.Oeffne("Windows-ISO"); Pumpe(80); }
        }
    }
}
