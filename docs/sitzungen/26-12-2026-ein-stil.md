# Nur noch ein Stil

**Stand:** 26-12-2026 07:35:19

## Problem
WUT hatte drei Stile, zwei davon hell und dunkel. Jede Änderung musste in allen geprüft werden, das machte die Bildläufe lang. Nils möchte nur „Dunkel und technisch“ (`technik`) behalten.

## Lösung
- Die Stile `win` und `kompakt` sind mit Farben, Texten, Abfragen und Parametern gelöscht, ebenso die Stilauswahl in den Einstellungen.
- Auch der Abschnitt „Helligkeit“ ist weg. Bei `technik` stand dort nur „Dieser Stil ist immer dunkel“. Damit entfallen die hellen Paletten und die hellen Akzentfarben. Helle Kontrastdesigns von Windows gelten weiter, ihre Farben kommen direkt von Windows.
- Gespeicherte Werte „Stil“ und „Helligkeit“ liest WUT nicht mehr. Sie bleiben unberührt liegen, auch in der portablen Fassung.
- `daten/tweaks.json` ist unverändert: Der Treffer „kompakt“ gehört zum Tweak „Kompakte Listen“ für den Explorer.
- Webseite: Abschnitt „Drei Stile“ mit Galerie, Vergrößerung und acht Bildern entfernt. Menülinks dorthin gab es nicht. Das Bild der Tweaks-Seite steht weiter oben auf der Startseite.
- Neuerungen 0.8.0 angelegt, Datum als Platzhalter. Alte Einträge sind unverändert. In den READMEs standen keine Stile, dort war nichts zu ändern.

## Geänderte Dateien
src/Fenster.cs, src/IsoSeite.cs, src/Seiten.cs, src/Stil.xaml, src/Unten.cs, src/Zugang.cs, setup/SetupFenster.cs, tests/SetupTests.cs, tests/Tests.cs, tests/ZugangTests.cs, webseite/index.html, webseite/de/index.html, webseite/changelog.html, webseite/de/neuerungen.html, webseite/skript.js, webseite/stil.css, acht Bilder unter webseite/bilder gelöscht

## Tests
- `build.ps1 -Test` ohne Warnung. 37112 schnelle Prüfungen bestanden, 0 fehlgeschlagen.
- Neu: Ein gespeicherter alter Stil (`win`, `kompakt`, `technik`, unbekannt, leer, je hell und dunkel) ändert weder Farben noch Maße, die Akzentfarbe bleibt. Die Einstellungen bieten nur noch Sprache, Akzentfarbe und Größe zur Wahl an. Geprüft in der Registry und portabel.
- Einmalig verglichen: alle Farben, Maße und die Schrift aus `Faerbe`, vor und nach der Änderung, für jede Akzentfarbe, mit und ohne hohen Kontrast und deutlichen Fokus, dazu vier Kontrastdesigns von Windows. 6000 Werte, kein Unterschied.
- `pruefen.sh` läuft durch, offen sind nur Platzhalter.
- Fertige .exe als 0.8.0 gebaut und gestartet. Nils hat die Einstellungsseite angesehen und bestätigt.

### Weggefallen
- Bildläufe `win`, `kompakt`, `zugang-win` und `zugang-kompakt`, je auch `-de`. Es bleiben `technik`, `ablauf`, `setup` und `zugang-technik`, je auch `-de`: acht statt sechzehn.
- Kontrastmessungen der hellen Farben und der beiden Stile, auch in den schnellen Prüfungen.

### Verschoben
- Nichts. Jede Prüfung aus den entfernten Läufen steht auch in `technik` oder `zugang-technik`.
- Alle Läufe starten jetzt mit einem alten gespeicherten Stil (`win`, hell). Die Bilder heißen kürzer, z. B. `seite-Tweaks.png`.

## Nicht geprüft
- Bildläufe: Nils wollte in dieser Sitzung keine Bildtests. Keiner der acht Läufe lief, es wurden keine Bilder angesehen. Der geänderte Code der Bildläufe ist nur gebaut.
- Damit ist auch nicht per Bild belegt, dass `technik` aussieht wie vorher. Abstände, die direkt in den Seiten stehen, erfasst der Vergleich oben nicht.
- Die übrigen Seiten in der fertigen .exe und die Webseite im Browser.

## Schritte für Nils
- Bei Gelegenheit auch auf zwei, drei andere Seiten schauen, z. B. Tweaks und Programme.
- Webseite erst mit dem Release 0.8.0 übernehmen, vorher das Datum in beiden Neuerungen eintragen.

## Commits
- 24989ce Settings: keep only the dark technical look, remove the other styles and brightness
- bf67088 Website: drop the styles section and start the 0.8.0 changelog
