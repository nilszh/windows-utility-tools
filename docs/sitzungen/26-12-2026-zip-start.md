# Start aus der ZIP und Ordner für Zwischendateien

**Stand:** 26-12-2026 23:08:16

- **Thema:** Auf einem anderen PC zeigte die Seite „Programme“ „WinGet antwortet nicht … (Code 0x80070003)“. WUT war dort direkt aus der portablen ZIP gestartet worden. Noch nicht veröffentlicht, die Versionsnummer ist unverändert.
- **Ursache:**
  - **Belegt:** `winget export -o <Datei>` meldet genau das, wenn der Zielordner fehlt oder der Pfad über 260 Zeichen hat.
  - **Nicht belegt:** warum der Ordner auf dem anderen PC fehlte. Vermutung war, dass Windows ihn wegräumt. In einer Messung blieb er mit `WUT-Data` stehen, solange das Programm lief.
- **Was der Explorer macht** (gemessen unter Windows 11, `zipfldr.dll` 10.0.26100.9949, mit einer eigenen Probe-.exe):
  - Beim Öffnen der .exe in der ZIP fragt er „Alle extrahieren“, „Ausführen“ oder „Abbrechen“.
  - „Ausführen“ entpackt **nur die .exe**, nach `%TEMP%\<GUID>_<name>.zip.<drei Zeichen>\`, zum Beispiel `…_WinUtilityTools-Portable.zip.a45`. Die Datei `WinUtilityTools.portable` fehlt dort, WUT hielt sich also für „Einzelne Datei“.
  - War das Programm schon beendet, war der Ordner danach weg.
  - In `zipfldr.dll` stehen außerdem die Vorlage `Temp%1_%2\` und die Auswahl, alle Dateien der Ebene oder nur die gewählten zu entpacken. Wann Windows 11 diesen Weg nimmt, ist nicht gemessen.
  - 7-Zip: Präfix `7zO` steht im Quelltext (`PanelItemOpen.cpp`). WinRAR: `Rar$EXa3040.42090` steht in einem Bericht von ANY.RUN. Die Endung `.rartemp` ist eine Vermutung. Beide Programme sind nicht selbst ausprobiert.
- **Lösung:**
  - **Start aus der ZIP:** WUT erkennt den Ordner ganz am Anfang, zeigt einen Hinweis zum Entpacken und beendet sich. Es legt nichts an und ändert nichts.
    - Es zählt nur der Ordner, nicht die Marke. Der Name muss passen **und** er muss direkt in einem Temp-Ordner liegen: dem irgendeines Kontos, `Windows\Temp` oder einem verlegten Temp-Ordner eines angemeldeten Kontos.
    - Liegt aus einem früheren Start schon ein `WUT-Data` da, nennt der Hinweis bis zu drei dieser Ordner zum Mitnehmen. Gelöscht wird nichts.
  - **Zwischendateien:** Vor jeder Nutzung prüft WUT, ob der Ordner da und beschreibbar ist und der Pfad kurz genug bleibt. Fehlt er, entsteht er neu. Sonst nimmt WUT einen eigenen Ordner in `Windows\Temp`, auf den nur Administratoren und Windows Zugriff haben. Das gilt für WinGets Liste, Installer und Windows-ISO. Danach ist er wieder weg.
  - **Programmliste:** Jeder der vier Versuche bekommt eine neue Datei. Verschwindet `WUT-Data` mitten im Lauf, klappt der nächste Versuch.
  - **Meldung:** Scheitert nur die Prüfung, was installiert ist, steht das jetzt so da, mit dem Zusatz, dass man trotzdem installieren kann. Bisher stimmte das nicht, weil alle Haken gesperrt waren. Sie sind in diesem Fall jetzt frei, auch Profile lassen sich laden. Als Beleg, dass WinGet sonst arbeitet, zählt die gelungene Suche nach Updates. Fehlt WinGet oder scheitert auch diese, bleibt es bei „WinGet antwortet nicht“ und gesperrten Haken.
  - **Sicherungen:** Schon bisher speichert WUT erst die Sicherung und ändert dann. Das ist jetzt mit Tests belegt, auch für ein verschwundenes und ein nicht anlegbares `WUT-Data`. Frühere Sicherungen aus einem verschwundenen `WUT-Data` sind aber verloren.
- **Geänderte Dateien:** src/Archivstart.cs (neu), src/Programm.cs, src/Lage.cs, src/Kern.cs, src/System.cs, src/Iso.cs, src/Seiten.cs, tests/ZipstartTests.cs (neu), tests/Tests.cs, README.md, README.de.md
- **Tests:** Gebaut ohne Warnung. Voller Kerntest einmal mit dem endgültigen Code: 38890 bestanden, 0 fehlgeschlagen (150 Sekunden). Schneller Lauf `ausgabe\Tests.exe zip`: 7456 bestanden, 0 fehlgeschlagen.
  - Die gebaute `WinUtilityTools.exe` einmal aus der echten ZIP gestartet, ohne Adminrechte und auf einem unsichtbaren Desktop: Der Hinweis erschien, im Ordner entstand nichts, die Einstellungen in der Registry blieben gleich.
- **Nicht geprüft:**
  - Der Lauf mit Adminrechten, auch der Ersatzordner im echten `Windows\Temp`. Geprüft sind seine Rechte in einem Probe-Ordner.
  - 7-Zip, WinRAR und andere Packprogramme. Andere als diese beiden erkennt WUT nicht.
  - Ein anderes Windows-Konto und ein verlegter Temp-Ordner, nur nachgestellt.
  - Aussehen der neuen Meldung. Keine Bildtests, wie gewünscht.
- **Bekannte Grenze:** Wählt man bei gescheiterter Prüfung ein schon installiertes Programm, kann WinGet es aktualisieren.
- **Schritte für Nils:**
  1. Beim nächsten Release auf der Webseite nachziehen: `webseite/index.html` und `webseite/de/index.html`, je Zeile 41 (portable Version), „erst entpacken“ ergänzen.
  2. Auf dem anderen PC die neue ZIP einmal ohne Entpacken starten und danach entpackt.
- **Commits:** (lokal, nicht gepusht)
  - Portable: ask to extract the ZIP first, keep the temporary folder usable
  - Session log: start from the ZIP
