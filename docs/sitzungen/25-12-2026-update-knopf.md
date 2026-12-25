# Update-Knopf unten links (0.6.0)

**Stand:** 25-12-2026 23:39:14

## Thema
Nach einer neuen Version von WUT ließ sich nur über das Versionsmenü oder die Einstellungen suchen. Wurde eine gefunden, erschien nur eine kurze Meldung. Nils wollte einen Knopf direkt neben der Version und bei einem Fund sofort die Frage, ob installiert werden soll.

## Lösung
- **Knopf:** rund, mit Kreispfeil, zwischen Version und Menüpfeil. Er liegt neben dem Versionsknopf im selben Feld, nicht in ihm. So öffnet ein Klick darauf nicht das Menü. Mit Tab kommt er nach der Version und vor den drei Verweisen.
- **Während der Suche:** Der Pfeil dreht sich (nicht, wenn Animationen in Windows aus sind), der Knopf ist gesperrt, darunter steht „Wird gesucht …“. Danach bekommt der Knopf den Tastaturfokus zurück.
- **Popup bei einem Fund:** nennt neue und laufende Version, dazu die Hinweise zu Prüfsumme und Neustart, einen vorgemerkten Auftrag, der verloren ginge, und den Text des Releases. Knöpfe „Jetzt installieren“ und „Später“, Esc zählt als „Später“.
- **Jetzt installieren:** derselbe Weg wie bisher in `Wechsle`, mit frischer Abfrage und Prüfsumme, nur ohne die zweite Rückfrage.
- **Ein Weg für alle:** Knopf, Menüpunkt und Einstellungen rufen dieselbe Methode `SucheUpdate(true)` auf. Die Suche beim Start zeigt weiterhin nur den Stand.
- **Nie zwei Popups:** Ist beim Ende der Suche schon ein Dialog offen, auch eine Dateiauswahl von Windows, kommt nur die kurze Meldung. Werden gerade Änderungen angewendet, ändert sich nur der Stand unten links.

### Eigene Entscheidungen
- Der Knopf hat eine eigene Fläche und einen feinen Rand, damit er ohne Überfahren als Knopf zu erkennen ist.
- Während der Suche bleibt der gesperrte Knopf voll sichtbar, sonst wäre der drehende Pfeil blass.
- „Update auf … installieren“ im Menü und „Jetzt aktualisieren“ fragen weiter mit dem bisherigen Dialog nach.
- Die READMEs erwähnen die Suche nicht und bleiben unverändert.

## Geänderte Dateien
src/Unten.cs, src/Seiten.cs, src/Fenster.cs, src/Stil.xaml, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html, webseite/bilder (6 Bilder `-060`, die zugeschnittenen zeigen die Fläche nicht und sind gleich geblieben)

## Tests
- 10531 Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe (technik, win, kompakt, ablauf, auch mit `-de`) ohne Fehler.
- `ablauf-de` meldete in einem von vier Durchgängen fünf Fehler. Der erste war „Punkt kommt vor der Änderung“, die anderen folgten daraus. Dieser ältere Test wartet fest 600 ms auf das Ergebnis, das reicht unter Last nicht immer. Zwei Wiederholungen, eine davon unter derselben Last, waren fehlerfrei. Der Test ist nicht geändert.
- Neu geprüft, in beiden Sprachen: gefunden, nichts gefunden, Fehler, „Später“, Esc, „Jetzt installieren“ (Attrappe, gescheitert und geglückt), Doppelklick, Menü und Einstellungen, Start ohne Popup, offener Dialog und laufendes Anwenden während der Suche.
- In jedem Stil, hell und dunkel, im kleinsten Fenster: Platz neben Text und Menüpfeil, getrennte Klickflächen, Name und Tastatur.
- Der runde Knopf heißt wie der Menüpunkt und der Knopf in den Einstellungen. Damit die vorhandenen Tests weiter genau diese beiden meinen, übergehen ihre Hilfsfunktionen den runden Knopf. Die Prüfung der Tab-Reihenfolge enthält ihn zusätzlich.
- GitHub war in allen Läufen durch den kleinen Webserver auf diesem PC ersetzt.
- `webseite/pruefen.sh` läuft durch, die neuen Bilder sind angesehen.

## Nicht geprüft
- Eine echte Suche bei GitHub und ein echtes Update.
- Bedienung mit echter Maus und Tastatur, Vorleseprogramm, Windows-Skalierung über 100 %.
- Die Dateiauswahl von Windows, die während der Suche offen ist.

## Schritte für Nils
Nach dem Release 0.6.0 einmal auf den Knopf klicken. Erwartet wird die Meldung „Du hast die neueste Version.“ Das Popup erscheint erst, wenn es eine neuere Version gibt.

## Commits
- 7df72e4 Version area: add a round button that checks for updates, and ask right away whether to install a new version
- d1c951d Website: update button in the 0.6.0 changelog
- fe6e8e1 Website: app screenshots with the update button
