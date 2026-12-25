# Popup der vorgemerkten Änderungen: größer und mit „Details“

**Stand:** 26-12-2026 00:13:58

## Thema
Das Popup unten rechts soll etwas größer sein und je Eintrag zeigen, was die Änderung macht. Teil 1 von 4 für 0.7.0.

## Ursache
Das Popup nannte nur Name und Art der Änderung. Eine Erklärung gab es erst in der Nachfrage, dort je nach Art unterschiedlich ausführlich und oft nur technisch.

## Lösung
- Popup breiter (430, in kompakt 384) mit größerer Schrift und mehr Abstand. Lange Listen scrollen. Im kleinsten Fenster bleibt es im Bild und wird schmaler.
- Knopf „Details“ je Eintrag: oben einfache Worte, darunter kleiner die technischen Angaben. Das gilt für Installieren, Deinstallieren, Updates, Windows-Apps, Tweaks, Windows Update, Autostart und Aufräumen.
- Popup und Nachfrage zeigen dieselbe Erklärung aus derselben Funktion (`Erklaerung` in `src/Fenster.cs`).
- Aufgeklappte Details bleiben beim Neuzeichnen offen, der Fokus bleibt erhalten.
- Der Knopf heißt für Screenreader zum Beispiel „Details zu Brave“ und meldet auf- oder zugeklappt. Leertaste und Eingabe funktionieren.
- Kurze Meldungen stehen neben dem Popup, bei wenig Platz darüber.
- Werkzeuge und „Autostart wiederherstellen“ starten direkt und stehen nie im Popup. Ihre Erklärung steht in der Nachfrage.
- Webseite: Abschnitt 0.7.0 in beiden Sprachen mit Platzhalter für das Datum, Download-Version 0.7.0.

## Geänderte Dateien
build.ps1 (zwei Verweise auf .NET-Bibliotheken für Screenreader), src/Direkt.cs, src/Fenster.cs, src/Seiten.cs, src/Stil.xaml, src/System.cs, src/Unten.cs, tests/Tests.cs, webseite/changelog.html, webseite/index.html, webseite/de/neuerungen.html, webseite/de/index.html

## Tests
- 17929 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Neu: Erklärungen aller Arten in beiden Sprachen.
- Alle acht Bildläufe ohne Fehler, `ablauf-de` erst im zweiten Anlauf. Neu: Auf- und Zuklappen, Neuzeichnen, viele Einträge, kleinstes Fenster.
- Im ersten Anlauf von `ablauf-de` schlug „frisch geholt, keine zweite Frage, Knopf gesperrt“ fehl. Dieser ältere Test muss einen Zustand von nur 400 ms erwischen. Vermutlich war der PC durch vier gleichzeitige Läufe zu langsam. Allein wiederholt lief alles durch, der Test ist unverändert.
- Bilder in allen drei Stilen angesehen, dazu Normalbau 0.7.0 und `pruefen.sh` ohne Fehler.
- Nicht geprüft: echte Maus und Tastatur in der fertigen .exe, echter Screenreader, Windows-Skalierung über 100 %, echtes Anwenden der Änderungen, Webseite im Browser.

## Schritte für Nils
- Popup in der fertigen .exe kurz ansehen.
- Beim Release das Datum in beiden Neuerungen-Seiten eintragen und die App-Bilder der Webseite erneuern.

## Commits
- b2fd2d1 Popup: larger list of queued changes with a Details button per entry
- 12183da Website: 0.7.0 changelog and download version
