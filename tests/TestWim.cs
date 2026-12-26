// Schreibt kleine WIM-Dateien selbst, nach Microsofts Beschreibung des Formats. Windows kann das nur mit Adminrechten.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace WinUtilityTools
{
    // Ein Abbild: Beschreibung ohne die Zählwerte, dazu Pfad und Inhalt jeder Datei.
    public class TestBild { public string Xml; public Dictionary<string, byte[]> Dateien; }

    public static class TestWim
    {
        class Knoten { public string Name = ""; public byte[] Inhalt; public SortedDictionary<string, Knoten> Kinder = new SortedDictionary<string, Knoten>(StringComparer.OrdinalIgnoreCase); public long Stelle; }

        public static void Schreib(string pfad, IList<TestBild> bilder, int start = 0)
        {
            using (var sha = SHA1.Create())
            using (var f = new FileStream(pfad, FileMode.Create, FileAccess.ReadWrite))
            using (var w = new BinaryWriter(f))
            {
                w.Write(new byte[208]); var tabelle = new MemoryStream(); var t = new BinaryWriter(tabelle);
                Func<byte[], int, long[]> ablegen = (b, art) => { var ort = f.Position; w.Write(b); while (f.Position % 8 != 0) w.Write((byte)0); return new[] { b.LongLength | (long)art << 56, ort, b.LongLength }; };
                Action<long[], int, byte[]> zeile = (r, zahl, hash) => { foreach (var x in r) t.Write(x); t.Write((short)1); t.Write(zahl); t.Write(hash); };
                // Jeder Inhalt steht nur einmal in der Datei.
                foreach (var g in bilder.SelectMany(b => b.Dateien.Values).Where(b => b.Length > 0).GroupBy(b => Convert.ToBase64String(sha.ComputeHash(b)))) zeile(ablegen(g.First(), 0), g.Count(), Convert.FromBase64String(g.Key));
                var xml = new StringBuilder("<WIM>"); long[] startbild = { 0, 0, 0 };
                for (int i = 0; i < bilder.Count; i++)
                {
                    var m = Verzeichnis(bilder[i].Dateien, sha); var r = ablegen(m, 2); zeile(r, 1, sha.ComputeHash(m)); if (i + 1 == start) startbild = r;
                    xml.Append("<IMAGE INDEX=\"" + (i + 1) + "\"><DIRCOUNT>1</DIRCOUNT><FILECOUNT>" + bilder[i].Dateien.Count + "</FILECOUNT><TOTALBYTES>" + bilder[i].Dateien.Values.Sum(b => b.LongLength) + "</TOTALBYTES>" + bilder[i].Xml + "</IMAGE>");
                }
                var tab = ablegen(tabelle.ToArray(), 2); var x1 = ablegen(new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes(xml + "</WIM>")).ToArray(), 2);
                f.Position = 0; w.Write(Encoding.ASCII.GetBytes("MSWIM\0\0\0")); w.Write(208); w.Write(0x10D00); w.Write(0); w.Write(0); w.Write(Guid.NewGuid().ToByteArray()); w.Write((short)1); w.Write((short)1); w.Write(bilder.Count);
                foreach (var x in tab.Concat(x1).Concat(startbild)) w.Write(x); w.Write(start);
            }
        }

        static byte[] Verzeichnis(Dictionary<string, byte[]> dateien, SHA1 sha)
        {
            var wurzel = new Knoten();
            foreach (var d in dateien) { var k = wurzel; foreach (var n in d.Key.Split('\\')) { Knoten x; if (!k.Kinder.TryGetValue(n, out x)) k.Kinder[n] = x = new Knoten { Name = n }; k = x; } k.Inhalt = d.Value; }
            // Erst die Rechte (leer), dann die Wurzel, dann Ordner für Ordner. Jede Liste endet mit einer Null.
            Func<Knoten, int> laenge = k => (102 + (k.Name == "" ? 0 : k.Name.Length * 2 + 2) + 7) & ~7;
            long stelle = 8; stelle += laenge(wurzel) + 8; var ordner = new List<Knoten> { wurzel };
            for (int i = 0; i < ordner.Count; i++) { ordner[i].Stelle = stelle; foreach (var k in ordner[i].Kinder.Values) { stelle += laenge(k); if (k.Inhalt == null) ordner.Add(k); } stelle += 8; }
            var s = new MemoryStream(); var w = new BinaryWriter(s); w.Write(8); w.Write(0);
            Action<Knoten> eintrag = k =>
            {
                var ende = s.Position + laenge(k); w.Write((long)laenge(k)); w.Write(k.Inhalt == null ? 0x10 : 0x80); w.Write(-1); w.Write(k.Inhalt == null ? k.Stelle : 0L); w.Write(0L); w.Write(0L);
                for (int i = 0; i < 3; i++) w.Write(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc());
                w.Write(k.Inhalt == null || k.Inhalt.Length == 0 ? new byte[20] : sha.ComputeHash(k.Inhalt)); w.Write(0); w.Write(0L); w.Write((short)0); w.Write((short)0); w.Write((short)(k.Name.Length * 2));
                w.Write(Encoding.Unicode.GetBytes(k.Name)); while (s.Position < ende) w.Write((byte)0);
            };
            eintrag(wurzel); w.Write(0L); foreach (var o in ordner) { foreach (var k in o.Kinder.Values) eintrag(k); w.Write(0L); }
            return s.ToArray();
        }
    }
}
