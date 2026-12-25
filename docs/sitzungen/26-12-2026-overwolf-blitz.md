# Overwolf und Blitz

**Stand:** 26-12-2026 00:40:47

## Thema
Nils wünschte sich Overwolf und Blitz.gg in der Programmliste. Teil 3 für 0.7.0. Beide stehen jetzt unter „Launcher & Spiele“.

## Ursache
- Overwolf gibt es nicht bei WinGet, nur CurseForge vom selben Hersteller.
- Der Server von Overwolf schickt die Datei immer mit gzip gepackt. WUT entpackte bisher nicht und hätte die Datei wegen der Signatur abgelehnt.

## Lösung
- **Blitz:** WinGet-Paket `Blitz.Blitz`. Erkennung, Updates und Entfernen laufen über WinGet, das Paket nennt einen eindeutigen Produktcode.
- **Overwolf:** `direkt:overwolf` von `download.overwolf.com`, ohne feste Version. Es zählt die Signatur von „Overwolf Ltd“, wie bei Roblox.
- **Entpacken:** Nur wenn der Server gzip ankündigt. Signatur und Prüfsumme gelten für die entpackte Datei.
- **Fortschritt:** Er zählt, was aus dem Netz kommt, und bleibt so bei höchstens 100 %. Bei gepackten Dateien steht keine Größe dabei, weil der Server nur die gepackte nennt.
- **Größengrenze:** Neu, höchstens 1 GB entpackt. Bisher gab es für direkte Downloads keine. Sie gilt für alle vier Programme, der größte Installer (NVIDIA) hat etwa 185 MB.
- **Abgebrochene gepackte Datei:** .NET meldet ein fehlendes Ende nicht zuverlässig. WUT vergleicht deshalb die Größe, die am Ende der gepackten Daten steht, und meldet „unvollständig oder beschädigt“.
- **Erkennung von Overwolf:** Der Eintrag muss genau „Overwolf“ heißen, der Hersteller mit „Overwolf“ beginnen. CurseForge und einzelne Apps (Schlüssel `Overwolf_…`) zählen nicht.

### Eigene Entscheidungen
- Bei Overwolf steht „aktualisiert sich danach selbst“, weil es einen eigenen Update-Dienst mitbringt. Auf der Seite „Programm-Updates“ erscheint es deshalb nicht, wie NVIDIA App, AMD Software und Roblox.
- Das Icon von Overwolf kommt über `dev.overwolf.com`. Es ist derselbe Wolf, aber 64 statt 16 Pixel groß.
- Andere Packarten als gzip fasst WUT nicht an. Dann lehnt die Signaturprüfung die Datei ab.
- Die READMEs und Startseiten nennen Overwolf bei den Downloads direkt vom Hersteller. Eine Gesamtzahl der Programme steht nirgends.

## Geänderte Dateien
daten/direkt.json, daten/icons.json, daten/programme.json, src/Direkt.cs, tests/Tests.cs, README.md, README.de.md, webseite/index.html, webseite/changelog.html, webseite/de/index.html, webseite/de/neuerungen.html

## Tests
- 18297 schnelle Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe ohne Fehler, höchstens vier gleichzeitig.
- Neu, mit lokalem Ersatzserver: gepackt und ungepackt, Fortschritt, zu groß (gepackt und ungepackt), genau an der Grenze, abgebrochen an acht Stellen, beschädigt, falsch angekündigt, Weg und Signatur von Overwolf, Erkennung und Entfernen.
- Einmal echt mit dem Code von WUT geladen: 3078272 Bytes entpackt, Signatur von Overwolf Ltd gültig, nicht gestartet, danach gelöscht.
- Bilder des Abschnitts in „technik“ und „win“ (dunkel) angesehen, beide Icons sind da. Dafür lief eine Kopie der Tests außerhalb des Repos, die nur an eine andere Stelle rollt.
- Diese Kopie meldete in `win-de` einmal fünf Fehler, darunter „Zahnrad nicht hervorgehoben“. Die übrigen Meldungen wurden nicht aufgezeichnet. In der Wiederholung trat es nicht auf, der echte Lauf `win-de` bestand zweimal. Die Ursache ist offen.
- Normalbau 0.7.0 und `webseite/pruefen.sh` laufen durch, offen sind nur die bekannten Platzhalter.

## Nicht geprüft
- Kein Installer wurde gestartet. Offen ist, ob sich der von Overwolf beendet, bevor alles installiert ist. Dann stünde zu früh „erledigt“ da.
- Der Eintrag von Overwolf in Windows. Name, Hersteller und Schlüssel stammen aus Angaben im Internet, auf diesem PC ist nur CurseForge installiert.
- Installieren, Aktualisieren und Entfernen von Blitz, Entfernen von Overwolf.
- Webseite im Browser. Ihre App-Bilder sind absichtlich nicht erneuert.

## Schritte für Nils
- Auf einem Test-PC beide Programme über WUT installieren, auf „Installiert“ achten und sie wieder entfernen.
- Beim Release das Datum in beiden Neuerungen-Seiten eintragen und die App-Bilder erneuern.

## Commits
- d837308 Programs: add Overwolf and Blitz, unpack gzip downloads and limit their size
- b976470 Website and README: Overwolf and Blitz
