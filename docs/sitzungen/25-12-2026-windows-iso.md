# Seite „Windows-ISO“ (0.6.0)

**Stand:** 25-12-2026 21:50:58

## Thema
Der letzte offene Punkt aus dem Mockup: aus einer Original-ISO ein eigenes Installationsmedium für Windows 11 erstellen.

## Lösung
- **Original wählen:** WUT lädt keine ISO, der Knopf öffnet die Seite von Microsoft. Ein eigener Leser für UDF liest die Datei nur lesend, ohne sie einzubinden. Er zeigt Name, Größe und Editionen. Windows 10, Windows Server, beschädigte und schon angepasste ISOs lehnt WUT mit Begründung ab.
- **Anpassen:** Apps weglassen, Treiber dieses PCs, vorgemerkte Tweaks, wie im Mockup.
- **Erstellen:** Windows' eigene Schnittstelle IMAPI2FS baut die neue ISO. Die Dateien fließen direkt von der alten in die neue, nichts wird ausgepackt. install.wim bleibt unverändert. Die neue ISO startet über UEFI und BIOS, bei ARM nur über UEFI.
- **Antwortdatei** (`Autounattend.xml`): Apps und Einstellungen für den ganzen PC laufen während der Installation, persönliche Einstellungen bei der ersten Anmeldung. Sie wählt keinen Datenträger, enthält kein Kennwort und keinen Produktschlüssel, umgeht keine Anforderungen und schaltet nur dann etwas ab, wenn genau dieser Tweak vorgemerkt ist.
- **Treiber:** `pnputil /export-driver` in den Ordner `$WinPEDriver$`. Den liest das Windows Setup von selbst.
- **Sicherheit:** Geschrieben wird in eine Arbeitsdatei neben dem Ziel. Erst nach der Prüfung bekommt sie den richtigen Namen. Bei Abbruch oder Fehler wird nur gelöscht, was WUT selbst angelegt hat. Quelle und Ziel dürfen nicht dieselbe Datei sein, auch nicht über einen Hardlink. Vorhandene Ziele werden nur nach Nachfrage ersetzt.

### Fehler, den die Tests gefunden haben
IMAPI stellt bei einem Startabbild von genau 1,44 MB auf Diskette um. So groß ist auch `efisys.bin` von Microsoft. WUT schaltet das danach wieder aus.

### Abweichungen vom Mockup
- **Kein USB-Stick:** WUT soll keine Datenträger löschen. Die Seite erklärt stattdessen, wie es weitergeht.
- **Speicherplatz:** Benötigt wird etwa die Größe der ISO statt 20 GB, weil nichts ausgepackt wird.

## Geänderte Dateien
src/Iso.cs (neu), src/IsoSeite.cs (neu), src/Fenster.cs, src/Kern.cs, src/Seiten.cs, tests/Tests.cs, README.md, README.de.md, webseite/ (index.html, changelog.html, de/index.html, de/neuerungen.html)

## Tests
- 9102 Prüfungen bestanden, 0 fehlgeschlagen. Alle acht Bildläufe (technik, win, kompakt, ablauf, auch mit `-de`) ohne Fehler.
- Kleine, selbst erzeugte Test-ISO: neue ISO gebaut, von Windows lesend eingebunden, alle Prüfsummen gleich, wieder ausgehängt. Beide Starteinträge geprüft.
- Einmalig mit einer 5 GB großen Datei: Inhalt gleich.
- Klicklauf auf der Seite: falsche ISO, Auswahl, Nachfrage, Erstellen, Ersetzen, Abbrechen, Platzmangel, Quelle als Ziel.
- Normaler Build mit 0.6.0 und `webseite/pruefen.sh` laufen durch.

## Nicht geprüft
- Eine echte ISO von Microsoft. Der Leser kennt bisher nur ISOs, die Windows selbst erzeugt hat.
- Starten und Installieren von der neuen ISO, auch auf ARM. Damit auch nicht, ob Apps, Tweaks und Treiber im Windows Setup wirklich ankommen.
- Der echte Treiberexport, in den Tests ist er nachgestellt. Einzelne Treiber können das Setup ab 24H2 laut Berichten stören (Fehler 0x80070103).
- Windows kann manche Apps später selbst wieder installieren.

## Schritte für Nils
1. Vor dem Release mit einer echten Windows-11-ISO eine neue erstellen und in einer virtuellen Maschine installieren, erst ohne, dann mit Tweaks.
2. Pushen und Version 0.6.0 freigeben. Vorher das Datum in `webseite/changelog.html` und `webseite/de/neuerungen.html` eintragen.

## Commits
- e4717d8 Add the Windows ISO page
- 4e4abd8 Website: 0.6.0 changelog, download version, and Windows ISO feature
