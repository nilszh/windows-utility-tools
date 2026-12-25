# Tweaks und Werkzeuge ergänzt

**Stand:** 25-12-2026 16:26:01

## Thema
Ein Vergleich mit ähnlichen Programmen zeigte Lücken bei Tweaks und Werkzeugen. Neu sind 8 Tweaks (68 statt 60) und 17 Werkzeuge (39 statt 22). Texte und Skripte sind selbst geschrieben.

## Ursache
Verbreitete Einstellungen fehlten, und es gab keinen Weg, OneDrive sicher zu entfernen.

## Lösung: Tweaks
„Systemdatei“ heißt: Der Name des Werts steht in dieser Datei auf dem Testsystem (26H2, Build 26300), nur gelesen.

- **`startseite`** (Explorer): `System.IsPinnedToNameSpaceTree = 0` unter `HKCU\Software\Classes\CLSID\{f874310e-…}`, wie bei `galerie`. Wirkt nicht, wenn „Alle Ordner anzeigen“ an ist. Im Oktober 2025 meldete ein Nutzer, dass es nach dem Upgrade auf 25H2 nicht mehr half, andere bestätigen dort die Wirkung (https://www.elevenforum.com/t/25h2-home-and-desktop-reappear-in-explorer-navigation-pane.40649/). Die Anleitung wurde im Juli 2026 aktualisiert.
  - https://www.elevenforum.com/t/add-or-remove-home-in-navigation-pane-of-file-explorer-in-windows-11.2449/
- **`ordnertyp`** (Explorer): `FolderType = NotSpecified` unter `…\Shell\Bags\AllFolders\Shell`. Kein Löschen gespeicherter Ansichten: Schon geöffnete Ordner behalten sie, das steht im Text. Systemdatei: `windows.storage.dll`.
  - https://www.thewindowsclub.com/disable-folder-type-discovery-in-file-explorer-in-windows-11
  - https://itstechbased.com/make-windows-11-25h2-file-explorer-faster/ (25H2)
- **`akkuprozent`** (Taskleiste): `IsBatteryPercentageEnabled = 1` unter `Explorer\Advanced`. Ab 24H2 Build 26100.7019 und 25H2 Build 26200.7019, wird schrittweise verteilt. Systemdatei: `SystemTray.dll` und die Einstellungen. Die Quellen sind uneins, ob der Explorer neu starten muss, deshalb wird es angeboten.
  - https://www.askvg.com/tip-how-to-show-battery-percentage-in-windows-11-taskbar-tray/
  - https://www.itechguides.com/how-to-show-battery-percentage-on-the-taskbar-in-windows-11/
- **`benachrichtigungen`** (Taskleiste, mit Nebenwirkung): Richtlinie `NoToastApplicationNotification = 1`. Laut Beschreibung ohne Neustart, Hinweise von Windows selbst bleiben. Der Wert `ToastEnabled` aus den Einstellungen wäre nicht dokumentiert. Systemdatei: `wpncore.dll`, dazu `WPN.admx`.
  - https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-admx-wpn
- **`numlock`** (Eingabe): `InitialKeyboardIndicators` = `2147483650` für die Anmeldung (`HKU\.DEFAULT`) und `2` für den Benutzer. Der Schnellstart kann das verhindern, das steht im Text. Windows speichert beim Abmelden den aktuellen Zustand, der Tweak kann also später wieder als aus erscheinen. Systemdatei: `win32kfull.sys`.
  - https://winaero.com/enable-numlock-logon-screen-windows-10/
  - https://learn.microsoft.com/en-us/answers/questions/3241245/
- **`spielmodus`** (Eingabe): `AutoGameModeEnabled = 0`. Nur das Ausschalten ist ein Tweak, weil der Spielmodus ab Werk an ist. Er hilft höchstens bei der Fehlersuche, deshalb steht er nicht im Profil „Spielen“.
  - https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11
  - https://support.xbox.com/en-US/help/games-apps/game-setup-and-play/use-game-mode-gaming-on-pc
- **`speicheroptimierung`** (System): Richtlinie `AllowStorageSenseGlobal = 0` und der Schalter `01 = 0` des Benutzers. Die Richtlinie verhindert auch das automatische Einschalten bei vollem Laufwerk. Microsoft nennt sie erst ab Pro, der Schalter ist für Home gedacht.
  - https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-storage
  - https://learn.microsoft.com/en-us/answers/questions/2761667/windows-10-storage-sense-registry-key
- **`wpbt`** (System, mit Nebenwirkung): `DisableWpbtExecution = 1` unter `Session Manager`. Von Microsoft nicht dokumentiert, aber `smss.exe` liest den Wert.
  - https://persistence-info.github.io/Data/wpbbin.html
  - https://noverse.dev/docs/win-config/security/wpbt/

## Lösung: Werkzeuge
- **OneDrive entfernen (riskant):** startet das eingetragene Deinstallationsprogramm von Microsoft mit `/uninstall`, bei Installation für alle Benutzer mit `/allusers`. Vorher prüft es die Signatur. Es bricht ohne Änderung ab, wenn ein Benutzerordner in OneDrive liegt oder bei einer Installation für alle Benutzer ein anderes Konto Dateien darin hat. Dateien löscht es nie. Nur online liegende Dateien zählt es nicht, davor warnt der Text.
  - https://support.microsoft.com/en-us/onedrive/turn-off-disable-or-uninstall-onedrive
  - https://learn.microsoft.com/en-us/troubleshoot/sharepoint/installation-and-setup/how-to-block-onedrive-from-being-advertised-after-install-office-2016
- **Ultimative Leistung und Ultimative Leistung entfernen:** nutzt den Plan von Windows, falls vorhanden, sonst eine Kopie mit fester Kennung, damit nie doppelte Pläne entstehen. Lässt Windows den Plan nicht zu (Modern Standby), ist danach alles wie vorher. Entfernen wechselt zu Ausbalanciert und löscht nur die eigene Kopie. Die Kennung `e9a42b02-…` nennt Microsoft in der Befehlsreferenz nicht, sie ist aber allgemein so belegt.
  - https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options
  - https://www.itechguides.com/how-to-enable-the-ultimate-performance-power-plan-in-windows-11-and-windows-10/
- **DirectPlay:** Windows-Funktion `DirectPlay`, auf dem Testsystem vorhanden.
- **DNS:** je zwei IPv4- und IPv6-Adressen von den Seiten der Anbieter
  - Google: https://developers.google.com/speed/public-dns/docs/using
  - AdGuard: https://adguard-dns.io/en/public-dns.html
  - Cloudflare mit Filter: https://developers.cloudflare.com/1.1.1.1/setup/
  - OpenDNS: https://securitydocs.cisco.com/docs/umbrella-dns/olh/146414.dita
- **Klassische Fenster:** Computerverwaltung, Maus, Energieoptionen, Drucker, Programme und Features, Region, Firewall, Datum und Uhrzeit. „Drucker“ ist ein Ordner von Windows (`shell:::{2227A280-…}`), dafür öffnet `Seiten.cs` jetzt auch `shell:`-Adressen.

### DNS-Anbieter ziehen sich aus Ländern zurück
Wegen Gerichtsurteilen antworten manche Anbieter dort nicht mehr, dann geht kein Internet. Das steht jetzt dabei, auch bei den schon vorhandenen Einträgen Cloudflare und Quad9:
- OpenDNS: nicht in Frankreich und Belgien. https://community.cisco.com/t5/umbrella-announcements/cisco-opendns-shutdown-in-belgium-will-not-impact-umbrella/ta-p/5591194
- Cloudflare: ab 09-01-2027 nicht mehr in Belgien. https://blog.cloudflare.com/1111-withdrawal-from-belgium/
- Quad9: seit 24-11-2026 nicht mehr in Frankreich. https://quad9.net/news/blog/quad9-service-deactivation-in-france/

## Weggelassen
- **Razer-/Logitech-Installer blockieren:** Kein sauberer Weg. `DisableCoInstallers` schaltet die Zusatzinstaller aller Geräte ab, nicht nur dieser Hersteller. Eine Sperre nach Gerätekennung verhindert auch den Treiber selbst. Neue Treiberpakete mit solchen Installern signiert Microsoft seit Januar 2023 ohnehin nicht mehr. Hersteller-Apps über Gerätemetadaten sperrt schon der Tweak `geraeteapps`.
  - https://learn.microsoft.com/en-us/windows-hardware/drivers/develop/removing-coinstallers
- **Spielmodus einschalten:** ist schon der Standard.

## Geänderte Dateien
daten/tweaks.json, daten/werkzeuge.json, src/Seiten.cs, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html

README und Startseiten stimmen weiter und bleiben gleich.

## Tests
- 7896 Prüfungen bestanden, 0 fehlgeschlagen. Normalbuild läuft.
- Neu geprüft: Jeder neue Tweak wird im Testschlüssel ein- und ausgeschaltet, auch mit eigenem Wert vorher. OneDrive und Energieplan laufen mit Attrappen: umgeleitete Ordner, anderes Konto, fehlende Signatur, Fehlschlag, Plan schon da, Plan nicht erlaubt.
- Acht Bildläufe (technik, win, kompakt, ablauf, je Englisch und Deutsch) ohne Fehler
- Seiten Tweaks und Werkzeuge in allen drei Stilen durchgesehen, Englisch und Deutsch gemischt: nichts abgeschnitten. Die Textprüfung lief über die ganzen Seiten in allen sechs Kombinationen.
- `webseite/pruefen.sh` besteht, offen sind nur die bekannten Platzhalter.
- Nicht geprüft: die echte Wirkung der Tweaks und Werkzeuge, das Öffnen der neuen Fenster und die Akku-Anzeige. Auf diesem PC wurde nichts angewendet.

## Schritte für Nils
1. In der VM die 8 Tweaks einschalten, neu starten, ansehen und wieder ausschalten.
2. In der VM OneDrive entfernen: einmal mit eingeschalteter Ordnersicherung (muss abbrechen), einmal ohne.
3. Akku-Prozent auf einem Laptop ansehen.
4. Die acht neuen Fenster unter Werkzeuge einmal öffnen.
5. Push gibst du selbst frei.

## Commits
- 2feb827 Tweaks and tools: add 8 tweaks and 17 tools, including OneDrive removal and more DNS servers
- f67b931 Website: list the new tweaks and tools in the 0.4.0 changelog
