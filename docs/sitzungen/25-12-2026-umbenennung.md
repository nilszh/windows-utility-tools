# Umbenennung in „Win Utility Tools“

**Stand:** 25-12-2026 02:04:05

## Thema
Das Projekt hieß „Windows Utility Tools“. Der neue Name soll Probleme mit Microsoft vermeiden, das Kürzel WUT bleibt.

## Lösung
- **Namen:** Anzeige, `WinUtilityTools.exe`, Namespace, User-Agent, Links und Speicherorte. Der Anzeigename steht einmal in `Projekt` (src/Kern.cs), Projekt und .exe für das Update in `Aktualisierung.Id` (src/Wartung.cs).
- **Übernahme (src/Uebernahme.cs):** Beim Start kopiert WUT `HKCU\Software\Windows Utility Tools` und `HKLM\SOFTWARE\Windows Utility Tools` je einmal an den neuen Ort. Solange kopiert wird, liegt daneben ein Schlüssel als Marke (`Win Utility Tools.Umzug`). Ohne Marke gilt der neue Schlüssel und wird nie überschrieben. Mit Marke gilt er als halb und wird beim nächsten Start neu angefangen. Umbenannt wird nichts, siehe „Bluescreen“.
- **Wenn die Übernahme scheitert:** Dieser Lauf arbeitet am alten Ort weiter, der nächste Start versucht es neu.
- **Rechte:** Der neue Schlüssel liegt neben dem alten und erbt dieselben Rechte. Eigene Rechte hat WUT dort nie gesetzt.
- **Alte Schlüssel** bleiben liegen. Was eine ältere Version nach der Übernahme noch ändert, kommt nicht mehr nach.
- **Doppelter Start:** WUT hält die Sperre unter altem und neuem Namen.
- **Deinstallieren:** blendet das eigene Programm unter beiden Namen aus.
- **Auswahldateien und Wiederherstellungspunkte:** Dafür war keine Änderung nötig. Das Feld `programm` wird nicht geprüft, und die Seite zeigt alle Punkte. Beides ist jetzt durch Prüfungen abgesichert.
- **Ältere Versionen:** erst ab 0.4.0, mit Hinweis auf den alten Namen.
- **Marke:** Unterzeile „Win Utility Tools“ aus denselben Buchstaben, etwas größer und wieder so breit wie „WUT“. Zeichen und Icon sind unverändert.
- **Microsoft-Hinweis:** in README, im Fuß der Startseite und unter Einstellungen.

`RegCopyTree` von Windows meldete beim Test „Zugriff verweigert“ (Ursache nicht geklärt). Deshalb kopiert WUT selbst, mit Typnummer und rohen Bytes.

## Bluescreen durch die erste Fassung
- **Was passiert ist:** Die erste Fassung kopierte in einen Zwischenschlüssel und benannte ihn mit `RegRenameKey` um. Am 25-12-2026 um 01:53:33 stürzte der PC mit Code 0x3B ab, während der Test `Umzug` lief.
- **Beleg:** Im Absturz-Abbild steht `NtRenameKey` → `CmRenameKey` → `CmpReferenceSecurityNode` → `CmpKeySecurityIncrementReferenceCount`. Der Fehler liegt also im Windows-Kern beim Umbenennen eines Schlüssels. Ausgewertet hat das die übergeordnete Sitzung.
- **Neuer Weg:** nur noch lesen, schreiben, anlegen und löschen. Reihenfolge: Marke anlegen, Reste im neuen Schlüssel löschen, alles kopieren, Marke löschen.
- **Warum die Marke daneben liegt und nicht im neuen Schlüssel:** Sie entsteht vor ihm, es gibt also keinen Moment ohne Marke. Außerdem kann kein kopierter Wert mit ihr verwechselt werden.
- **Marke da, alter Schlüssel fehlt:** Das Halbe wird weder benutzt noch gelöscht. WUT arbeitet dann am alten Ort mit leerem Stand.

## Geänderte Dateien
src/ (neu: Uebernahme.cs), tests/Tests.cs, build.ps1, start.ps1, .github/workflows/build.yml, README.md, LICENSE, CLAUDE.md, docs/mockup/, marke/, webseite/

## Tests
- 1767 Prüfungen bestanden (viele davon zählen jeden verglichenen Wert einzeln), dazu die Läufe technik, win und kompakt ohne Fehler. Der normale Build läuft.
- Die Übernahme lief nur in Probe-Schlüsseln unter `HKCU\Software\WUT-Test`. Sie startet nur in `Programm.Main`. Die Fenster-Tests lesen aus leeren Probe-Schlüsseln und prüfen, dass an den echten Orten nichts entsteht.
- Die Übernahme wird vor jeder einzelnen Änderung einmal abgebrochen, auch zweimal hintereinander. Danach muss sie jedes Mal vollständig sein, mit gleichen Typen und Bytes.
- Nicht geprüft: ein echter Absturz oder Stromausfall während der Übernahme (nur durch Abbruch nachgestellt), die Übernahme unter HKLM mit Administratorrechten, der Start der echten .exe, das Selbst-Update und alles auf GitHub nach der Umbenennung.

## Schritte für Nils (in dieser Reihenfolge)
Zwischen Schritt 3 und dem fertigen Release aus Schritt 5 finden `start.ps1` und der Download-Link noch keine `WinUtilityTools.exe`. Diese Schritte deshalb direkt nacheinander machen, also erst, wenn 0.4.0 fertig ist.

1. Repository umbenennen: `gh repo rename win-utility-tools --repo nilszh/windows-utility-tools`
2. Remote anpassen: `git remote set-url origin https://github.com/nilszh/win-utility-tools.git`
3. Push: `git push origin main`, dann warten, bis der Build grün ist.
4. Tag: `git tag v0.4.0`, dann `git push origin v0.4.0`
5. Prüfen, ob das Release `WinUtilityTools.exe` und `SHA256.txt` enthält.
6. 0.4.0 einmal von Hand laden und starten, auch auf anderen PCs mit 0.1.0 bis 0.3.1. Danach Einstellungen, Verlauf und „Rückgängig“ ansehen.
7. Webseite auf dem Server aktualisieren, dort ebenfalls das Remote anpassen.

Kein neues Repository mit dem alten Namen anlegen, sonst funktionieren die Weiterleitungen von GitHub nicht mehr.

## Commits
- de12b96 Rename to Win Utility Tools and migrate existing settings
- 951faa9 Migrate settings without renaming registry keys
