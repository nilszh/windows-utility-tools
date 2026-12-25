# Programme ergänzt

**Stand:** 25-12-2026 16:12:29

## Thema
Ein Vergleich mit ähnlichen Werkzeugen zeigte Lücken in der Programmliste. Neu sind 54 Einträge, die Liste hat jetzt 173 statt 119. Beschreibungen sind selbst geschrieben, nichts ist übernommen.

## Ursache
Verbreitete Programme fehlten. Außerdem hätte WUT einige davon nicht immer als installiert erkannt: Store-Fassungen von iTunes und EarTrumpet ordnet WinGet nicht zu, und die .NET-Laufzeit aus dem SDK steht nicht unter den Programmen.

## Lösung
Jede Kennung wurde einzeln mit `winget show --id <Kennung> -e` bestätigt.

- **Browser:** Zen-Team.Zen-Browser, Waterfox.Waterfox, Ablaze.Floorp, eloston.ungoogled-chromium
- **Kommunikation:** 9NKSQGP7F2NH (WhatsApp, Store), SlackTechnologies.Slack, Microsoft.Teams, Proton.ProtonMail
- **Launcher & Spiele:** HeroicGamesLauncher.HeroicGamesLauncher, Nvidia.GeForceNow, ItchIo.Itch, MoonlightGameStreamingProject.Moonlight, LizardByte.Sunshine, Roblox (Website, unter „Spiele“)
- **Medien:** PeterPawlowski.foobar2000, clsid2.mpc-hc, Apple.iTunes, Jellyfin.Server, Plex.Plex, XBMCFoundation.Kodi, mpv (Website)
- **Werkzeuge:** AgileBits.1Password, Proton.ProtonPass, Dropbox.Dropbox, Google.GoogleDrive, qBittorrent.qBittorrent, WinDirStat.WinDirStat, AntibodySoftware.WizTree, Devolutions.UniGetUI, M2Team.NanaZip, Giorgiotani.Peazip, File-New-Project.EarTrumpet, geeksoftwareGmbH.PDF24Creator, Joplin.Joplin, DigitalScholar.Zotero, LocalSend.LocalSend, BillStewart.SyncthingWindowsSetup, OpenRGB.OpenRGB, CPUID.HWMonitor, 9PGZKJC81Q7J (Cinebench, Store), Proton.ProtonVPN, MullvadVPN.MullvadVPN, OpenVPNTechnologies.OpenVPN, Microsoft.Sysinternals.ProcessExplorer, Microsoft.Sysinternals.Autoruns, Microsoft.Sysinternals.ProcessMonitor
- **Entwicklung:** Postman.Postman, SublimeHQ.SublimeText.4, VSCodium.VSCodium, Neovim.Neovim, WiresharkFoundation.Wireshark
- **Runtimes & Treiber:** Microsoft.DotNet.DesktopRuntime.8, .9 und .10

### Entscheidungen
- **Roblox als Website:** Bei WinGet ist nur der Installer als „portable“ eingetragen. WinGet würde ihn ablegen, aber nicht ausführen.
- **mpv als Website:** Das einzige WinGet-Paket (shinchiro.mpv) ist ein Installer, den ein Dritter gebaut hat. mpv.io nennt ihn nicht.
- **Cinebench aus dem Store:** WinGet kennt sonst nur R23 von 2021. Im Store steht Cinebench 2026.
- **Jellyfin Server statt Client:** Der Client bei WinGet ist von März 2025, der Server aktuell. Abspielen geht im Browser.
- **Syncthing mit Installer:** Syncthing.Syncthing ist nur eine ZIP-Datei ohne Startmenü und Autostart.
- **UniGetUI:** Die frühere Kennung MartiCliment.UniGetUI gibt es nicht mehr.

### Erkennung
- Laut dem Index von WinGet sind alle WinGet-Einträge über Produktcode, Name mit Hersteller oder App-Paket zuzuordnen.
- WhatsApp und Cinebench werden am App-Paket erkannt. Teams, Slack, 1Password, Proton Pass, NanaZip, EarTrumpet, LocalSend und iTunes zusätzlich, dann stehen sie auch unter „Deinstallieren“.
- Die .NET Desktop Runtime zählt auch, wenn nur ihr Ordner da ist.

### Icons
Wie bisher über Website oder feste Adresse in `icons.json`, keine Logos im Repo. Feste Adressen: Projekt-Repos auf GitHub (Chromium, MPC-HC, Proton Mail, Proton Pass, Sunshine, PeaZip, EarTrumpet, UniGetUI, NanaZip), Store-Bilder von Microsoft (WhatsApp, iTunes, Cinebench), DuckDuckGo (HWMonitor, .NET).
Ohne eigenes Icon: Process Explorer, Autoruns und Process Monitor zeigen das Microsoft-Logo, HWMonitor das von CPUID (wie CPU-Z).

## Geänderte Dateien
daten/programme.json, daten/icons.json, src/Seiten.cs, src/System.cs, tests/Tests.cs, webseite/changelog.html, webseite/de/neuerungen.html

README und Startseiten nennen weder Anzahl noch Beispiele und bleiben gleich. Die Bilder der Webseite stimmen weiter.

## Tests
- 7423 Prüfungen bestanden, 0 fehlgeschlagen. Normalbuild läuft.
- Acht Bildläufe (technik, win, kompakt, ablauf, je Englisch und Deutsch) ohne Fehler, kein Programm ohne Icon
- Programmseite in allen drei Stilen angesehen, Englisch und Deutsch gemischt: Icons richtig, nichts abgeschnitten. Schon vorhandene Programme waren ausgegraut und standen hinten.
- `webseite/pruefen.sh` besteht. Die Neuerungen nennen 57 neue Programme seit 0.3.1 (54 von hier, dazu Opera, Tor Browser und TeamSpeak 6).
- Nicht geprüft: echte Installationen, auch nicht die beiden Store-Einträge. Die Erkennung der nicht installierten Programme beruht auf dem WinGet-Index.

## Bekannte Grenze
Ein anderes Chromium mit demselben Namen und Hersteller kann als Ungoogled Chromium gelten, weil WinGet beide nicht unterscheidet.

## Schritte für Nils
- In der VM ein paar neue Programme installieren, vor allem WhatsApp und Cinebench (Store), Syncthing und Slack.
- Push gibst du selbst frei.

## Commits
- e2a55af Programs: add 54 entries and detect app packages and SDK runtimes as installed
- 66c06e8 Website: list the new programs in the 0.4.0 changelog
