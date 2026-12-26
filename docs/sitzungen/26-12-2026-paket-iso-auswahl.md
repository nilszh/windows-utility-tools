# Programme und Tweaks direkt für Installationspaket und Windows-ISO auswählen

**Stand:** 26-12-2026 12:19:24

## Thema
Auf der Seite „Windows-ISO“ soll man Tweaks und Programme direkt auswählen, ohne sie vorher vorzumerken. Dazu ein eigener Menüpunkt „Installationspaket“ über „Windows-ISO“. Kommt in 0.8.0.

## Problem
- Paket und ISO nahmen nur, was unten rechts vorgemerkt war.
- Vormerken lässt sich aber nicht, was dieser PC schon hat: installierte Programme sind gesperrt, und ein Klick auf einen aktiven Tweak nimmt ihn zurück. Gerade das will man auf einem neuen PC meist wiederhaben.

## Lösung
- Neue Seite „Installationspaket“ in der Gruppe „Windows“ mit eigenem Zeichen: auswählen und als .bat speichern.
- Beide Seiten benutzen dieselbe Liste: Programme und Tweaks nach Gruppen, mit Suche, einklappbar, mit Anzahl der gewählten Einträge. Beim Paket kommen Windows-Apps zum Entfernen dazu, die ISO hat dafür weiter ihre eigene Option.
- Installiert oder aktiv spielt keine Rolle, eine laufende Prüfung oder ein stummes WinGet auch nicht. Gesperrt ist nur, was technisch nicht geht. Es steht am Ende der Gruppe mit dem Grund.
- Jede Seite hat ihre eigene Auswahl, getrennt vom Auftrag unten rechts. Sie ändert nichts am PC, bleibt beim Seitenwechsel und ist nach dem Schließen weg.
- „Vorgemerkte übernehmen“ kopiert den Auftrag in die Auswahl und nennt, was nicht hineinpasst. „Auswahl leeren“ setzt zurück.
- Der Link im Popup heißt jetzt „Ins Installationspaket übernehmen“ und führt auf die neue Seite. Es gibt nur noch einen Weg zum Speichern.
- Die beiden Schalter für Vorgemerktes auf der ISO-Seite sind weg, dort steht jetzt „3. Programme und Tweaks“.
- Ein Tweak kommt immer als „einschalten“ hinein, mit den Werten aus der Tweak-Liste und nie mit denen dieses PCs.

## Entscheidungen
- Die beiden Modi für Windows Update sind auf beiden Seiten wählbar, damit neu auch für die ISO. Es gilt immer nur einer.
- Die Gruppen sind anfangs zugeklappt.
- Die Reihenfolge im Ergebnis ist fest: Programme, Windows-Apps, Tweaks, Modus für Windows Update.

## Geänderte Dateien
- Neu: src/Zusammenstellung.cs, tests/AuswahlTests.cs
- src/IsoSeite.cs, src/Paket.cs, src/Seiten.cs, src/Unten.cs
- tests/PaketTests.cs, tests/Tests.cs, tests/ZugangTests.cs
- README.md, README.de.md, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- Bau ohne Warnung, Kernprüfungen: 37398 bestanden, 0 fehlgeschlagen.
- Neu: alles Mögliche wählbar bei laufender Prüfung, Ladefehler und wenn alles installiert ist, Gesperrtes mit Grund, Trennung vom Auftrag und zwischen den Seiten, Übernehmen und Leeren, ein aktiver Tweak landet als „einschalten“ mit den Werten aus der Liste, Inhalt von .bat und Antwortdatei, alles auf einmal innerhalb der Grenzen von Microsoft.
- Bildläufe `technik`, `technik-de`, `ablauf` und `zugang-technik` ohne Fehler. `ablauf` lief einmal, die anderen drei ein zweites Mal, weil der erste Anlauf zwei Fehler in den Tests zeigte: „Boxen“ benutzte noch einen Wert, den es seit dem Entfernen der Stile nicht mehr gibt, und „Dialoge“ wartete die kurze Meldung nach dem Übernehmen nicht ab.
- Bilder beider Seiten angesehen: Deutsch und Englisch, kleinstes Fenster, 200 % und hoher Kontrast. `pruefen.sh` läuft durch, offen sind nur die bekannten Platzhalter.

## Nicht geprüft
- Eine echte Installation aus der ISO und ein echter Lauf der .bat auf einem anderen PC oder in einer VM.
- Echte Maus und Tastatur in der fertigen .exe, echtes Vorleseprogramm, Windows-Skalierung über 100 %.
- Webseite im Browser.

## Schritte für Nils
- Auf beiden Seiten etwas auswählen, das hier schon installiert oder aktiv ist, und Paket und ISO in einer VM ausprobieren.
- Beim Release die App-Bilder der Webseite erneuern, der neue Menüpunkt fehlt darauf.

## Commits
- 255be47 Installation package and Windows ISO: choose programs and tweaks directly on the page
- 893dcb5 Website and README: direct selection for package and ISO
