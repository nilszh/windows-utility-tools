# Deinstallieren, Installiertes ausgegraut, Sortierung A bis Z

**Stand:** 25-12-2026 01:07:03

- **Thema:** Neue Seite „Deinstallieren“ für alle Programme des PCs. Die Seite „Programme“ installiert nur noch, Installiertes ist dort ausgegraut. Listen sind von A bis Z sortiert.
- **Problem:** Entfernen ging nur über einen Haken in der Programmliste und nur für Programme, die dort stehen.
- **Ursache:** Entfernt wurde über die WinGet-Kennung. Viele Programme haben keine, und zwei Versionen eines Programms können sich eine teilen.
- **Lösung:**
  - Die Liste kommt aus den drei Uninstall-Schlüsseln. Nur gleicher Name, gleiche Version und gleicher Hersteller zählen als ein Programm.
  - Entfernt wird immer mit `winget uninstall --id "ARP\…" --exact`, ohne Quelle. Diese Kennung meint genau einen Eintrag, auch wenn das Programm eine WinGet-Kennung hat.
  - WinGet rät die Paket-Kennung teils nur nach dem Namen: Zu BatteryHub von krisgfx9 meldet es `DORON177.BatteryHub`, ein fremdes Programm. Die Paket-Kennung wird deshalb beim Entfernen nie benutzt. Auch App-Pakete werden nicht mehr nach dem Anzeigenamen zugeordnet.
  - Erlaubt ist nur eine feste Auswahl an Zeichen. Alles andere erscheint als „Nicht entfernbar“, ebenso Einträge mit `NoRemove` oder ohne Uninstall-Befehl.
  - Als erledigt gilt ein Programm erst, wenn sein Eintrag weg ist. Darauf wartet WUT bis zu 60 Sekunden, weil manche Programme ein eigenes Fenster öffnen.
  - Programme aus der eigenen Liste, die als Appx-Paket installiert sind (Xbox, Claude, Windows Terminal), stehen ebenfalls auf der Seite.
  - Was WinGet nicht zuordnet, gilt als installiert, wenn der Name genau übereinstimmt.
  - Sortiert wird mit der Windows-Funktion `CompareStringEx` für Deutsch, Zahlen zählen als Zahl.
- **Geänderte Dateien:** src/Kern.cs, src/System.cs, src/Seiten.cs, src/Stil.xaml, tests/Tests.cs, README.md
- **Tests:** 572 Prüfungen bestanden, dazu die Bilderläufe für alle drei Stile ohne Fehler. Lesend geprüft: `winget list` findet jeden Eintrag des Test-PCs über seine ARP-Kennung genau einmal.
- **Nicht geprüft:** Ein echtes Deinstallieren, auch nicht das von Appx-Paketen. Windows auf ARM.
- **Schritte für Nils:** Ein unwichtiges Programm über „Deinstallieren“ entfernen. Danach Version festlegen und veröffentlichen.
- **Commit:** 2461a90 Eigene Seite Deinstallieren, Installiertes ausgegraut, alles von A bis Z
- **Commit:** df5c3e9 Deinstallieren: nie nur nach dem Namen zuordnen
