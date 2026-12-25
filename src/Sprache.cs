// Sprache: Englisch ist Standard, Deutsch lässt sich in den Einstellungen wählen. Beide Texte stehen immer zusammen.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace WinUtilityTools
{
    public static class Sprache
    {
        static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US"), De = CultureInfo.GetCultureInfo("de-DE");
        static readonly Dictionary<string, string[]> Namen = Json.Lade<Dictionary<string, string[]>>("gruppen.json");
        static volatile bool deutsch;

        // Gilt für das ganze Programm, egal in welcher Sprache Windows läuft.
        public static bool Deutsch
        {
            get { return deutsch; }
            set
            {
                deutsch = value;
                CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Kultur;
                Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = Kultur;
            }
        }
        public static CultureInfo Kultur { get { return deutsch ? De : En; } }

        // Jeder sichtbare Text läuft hier durch. Was nach dem Umschalten stehen bleibt, wird als Func<string> gemerkt.
        public static string T(string en, string de) { return deutsch ? de : en; }
        public static string T(string[] paar) { return paar[deutsch ? 1 : 0]; }
        public static string Anzahl(int n, string en1, string en, string de1, string de) { return n + " " + (n == 1 ? T(en1, de1) : T(en, de)); }
        // Anzeigename einer Gruppe, Kategorie oder eines Profils. Der Schlüssel aus den Listen bleibt in beiden Sprachen gleich.
        public static string Name(string schluessel) { return T(Namen[schluessel]); }
        // Für Befehle und Adressen in den Listen: «englisch|deutsch» mitten im Text.
        public static string Setze(string s) { return s == null ? null : Regex.Replace(s, "«([^|«»]*)\\|([^|«»]*)»", m => m.Groups[deutsch ? 2 : 1].Value); }

        // Ohne gespeicherte Wahl gilt Englisch, auch nach einem Update von einer älteren Version. Liest nur.
        public static void Lies() { Deutsch = Registrierung.Lies(Fenster.Einstellungen, "Sprache") as string == "de"; }
        public static void Merke() { Registrierung.Schreib(Fenster.Einstellungen, "Sprache", deutsch ? "de" : "en", RegistryValueKind.String); }
    }

    // Fehler mit Text in beiden Sprachen. Die Meldung folgt der Sprache auch dann, wenn erst später umgeschaltet wird.
    public class Meldung : InvalidOperationException
    {
        readonly string en, de;
        public Meldung(string en, string de) { this.en = en; this.de = de; }
        public override string Message { get { return Sprache.T(en, de); } }
    }
}
