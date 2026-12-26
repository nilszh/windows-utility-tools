<img src="marke/wut-schriftzug.svg" alt="WUT – Win Utility Tools" width="465">

# WUT – Win Utility Tools

[English](README.md) | **Deutsch**

[![CI](https://github.com/nilszh/win-utility-tools/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/nilszh/win-utility-tools/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/nilszh/win-utility-tools?label=release&color=0d9488)](https://github.com/nilszh/win-utility-tools/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/nilszh/win-utility-tools/total?label=downloads&color=8b5cf6)](https://github.com/nilszh/win-utility-tools/releases)
[![Lizenz: alle Rechte vorbehalten](https://img.shields.io/badge/license-all%20rights%20reserved-64748b)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078d4)](#starten)
[![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4)](src)

[**Download**](https://github.com/nilszh/win-utility-tools/releases/latest) · [**Webseite**](https://wut.nilszh.de/de) · [Neuerungen](https://wut.nilszh.de/de/neuerungen) · [Programm oder Funktion vorschlagen](https://github.com/nilszh/win-utility-tools/issues/new/choose) · [Ko-fi](https://ko-fi.com/nilszh)

Programme installieren, Windows anpassen, aufräumen und Treiber finden. Alles in einem Fenster, auf Englisch oder Deutsch, für Windows 11.

## Starten

Lade das Setup unter [Releases](https://github.com/nilszh/win-utility-tools/releases/latest) herunter:

- **`WinUtilityTools-Setup.exe`** installiert WUT für alle an diesem PC, mit Eintrag im Startmenü und unter „Installierte Apps“.
- `WinUtilityTools-Portable.zip` ist für den USB-Stick. Entpacke sie erst ganz und starte die .exe dann aus dem neuen Ordner, nicht aus der ZIP heraus. Alle Daten bleiben im Ordner `WUT-Data` daneben. Einstellungen gelten an jedem PC, Verlauf und Sicherungen sind je PC getrennt.
- `WinUtilityTools.exe` ist das Programm als einzelne Datei. Es teilt sich die Einstellungen mit einer installierten WUT.

Oder in PowerShell. Der Befehl lädt die einzelne Datei, vergleicht die Prüfsumme und startet sie:

```powershell
irm https://raw.githubusercontent.com/nilszh/win-utility-tools/main/start.ps1 | iex
```

Das Programm braucht Administratorrechte. Die Dateien sind nicht signiert, deshalb kann Windows SmartScreen beim ersten Start warnen. Die SHA256-Prüfsummen stehen bei jedem Release.

Setup und Deinstallation laufen mit `/S` auch still. `/D=C:\Ordner` legt den Ordner fest und muss am Ende stehen. Der Rückgabewert ist 0, wenn alles geklappt hat, 87 bei falschen Angaben, 1603 bei einem Fehler, 1605, wenn WUT nicht installiert ist, und 1618, wenn WUT noch offen ist.

WUT startet auf Englisch. Für Deutsch klickst du unten links auf das Zahnrad (**Settings**) und wählst ganz oben **Deutsch**.

## Funktionen

- **Übersicht und Hardware:** Mainboard, Grafikkarte, Prozessor, RAM und mehr, mit Knopf zur Treiberseite des Herstellers
- **Programme:** installieren und aktualisieren über WinGet oder den Microsoft Store, einige direkt von GitHub oder vom Hersteller. Auswahl als Datei speichern und laden. Was schon installiert ist, ist ausgegraut.
- **Deinstallieren:** alle Programme auf dem PC, auch solche, die nicht in der Liste stehen. Auf Wunsch sucht WUT danach nach Resten wie Ordnern, Registry-Schlüsseln, Verknüpfungen und Diensten. Vorausgewählt ist nur, was sicher zum Programm gehört. Gelöscht wird nur mit einem frischen Wiederherstellungspunkt. Ordner und Verknüpfungen kommen in den Papierkorb, andere Einträge holst du über den Verlauf zurück.
- **Tweaks:** Datenschutz, Werbung, Explorer, Taskleiste, Spiele und System
- **Autostart:** festlegen, was mit Windows startet. Defekte Einträge, deren Programm zum Beispiel fehlt, sind markiert und lassen sich zusammen aufräumen. Jeden Eintrag kannst du löschen und über den Verlauf zurückholen.
- **Windows-Apps, Windows Update, Werkzeuge und Aufräumen**
- **Installationspaket:** Programme, Tweaks und Windows-Apps auswählen und als einzelne .bat für einen anderen PC speichern. Mehr dazu [weiter unten](#installationspaket).
- **Windows-ISO:** Windows 11 bei Microsoft herunterladen und daraus oder aus einer vorhandenen ISO ein eigenes Installationsmedium erstellen: ohne vorinstallierte Apps, mit den Treibern dieses PCs oder mit Tweaks und Programmen deiner Wahl. Mehr dazu [weiter unten](#windows-iso).
- **Wiederherstellung:** Wiederherstellungspunkte erstellen, laden und löschen. Vor jeder Änderung am System legt das Programm einen Punkt an, wenn du den Haken in der Bestätigung nicht entfernst.
- **Updates:** Das Programm sucht beim Start auf GitHub nach einer neuen Version und installiert sie auf Wunsch. Die Suche lässt sich ausschalten. Ein Klick auf die Version unten links sucht von Hand, installiert das Update oder wechselt zu einer älteren Version (ab 0.4.0, bei der portablen Version ab 0.7.0). Darunter führen drei Symbole zum GitHub-Projekt, zur Webseite und zu Ko-Fi.
- **Verlauf:** vor jedem Tweak werden die bisherigen Werte gesichert und lassen sich zurückholen, ebenso gelöschte Autostart-Einträge und Reste, die nicht im Papierkorb liegen

Nichts wird sofort geändert. Alles sammelt sich unten rechts als Auftrag und wird vor dem Anwenden mit altem und neuem Wert angezeigt. Ausnahme sind die Werkzeuge, sie starten einzeln nach einer Rückfrage.

## Installationspaket

Auf der Seite „Installationspaket“ wählst du, was ein anderer PC bekommen soll. „Paket speichern“ macht daraus eine einzige lesbare .bat-Datei. Sie läuft auf jedem PC mit Windows 11, ganz ohne WUT. Starte sie mit einem Doppelklick, oder mit `/S`, dann fragt sie nicht nach.

- Sie holt sich selbst Adminrechte, installiert Programme über WinGet und überspringt, was schon da ist. Geht etwas schief, macht sie weiter. Den PC startet sie nie neu.
- Bevor sie Registry-Werte oder Dienste ändert, sichert sie die alten Werte in einer .reg-Datei. Befehle wie das Ausschalten des Ruhezustands lassen sich so nicht sichern, dafür nennt das Log den Befehl zum Rückgängigmachen. Log und .reg-Datei liegen unter `%ProgramFiles%\WUT Package`.
- Rückgabewerte: 0 = alles geklappt, 1 = etwas ging schief, 2 = abgebrochen, 3 = kein Windows 11.
- Nicht dabei: Programme direkt vom Hersteller oder von GitHub, Autostart, Updates, Deinstallieren, Aufräumen und das Rückgängigmachen von Tweaks. Programme, die nicht hineinpassen, sind in der Liste gesperrt, mit Grund.
- Was dieser PC schon hat, spielt keine Rolle: Auch hier installierte Programme und schon eingeschaltete Tweaks kannst du auswählen. Das Auswählen ändert nichts an diesem PC und hat mit den vorgemerkten Änderungen nichts zu tun. „Vorgemerkte übernehmen“ kopiert sie in deine Auswahl. Beim Schließen vergisst WUT die Auswahl.
- Die Datei ist nicht signiert. Lädst du sie herunter, warnt Windows eventuell.

## Windows-ISO

Lass WUT Windows 11 herunterladen oder wähle eine Original-ISO, die du schon hast. WUT liest das Original nur und speichert das Ergebnis als neue ISO-Datei.

- „Herunterladen“ fragt denselben Dienst von Microsoft wie das Media Creation Tool und schickt nichts über deinen PC mit. Wie bei jedem Download sieht Microsoft deine IP-Adresse. Du wählst die Sprache und x64 oder ARM64. Um Windows zu benutzen, brauchst du eine gültige Lizenz.
- Microsoft bietet diese Datei als ESD an, nicht als ISO. WUT vergleicht sie mit Größe und SHA-256-Prüfsumme aus der Liste von Microsoft und baut daraus eine vollständige ISO mit allen Editionen aus der Datei. Das dauert eine Weile und braucht etwa 25 GB freien Speicher auf einem Laufwerk mit NTFS oder exFAT. Übrig bleibt nur die ISO.
- Den Download kannst du anhalten und später fortsetzen. Ist der Dienst von Microsoft nicht erreichbar, gibt es die fertige ISO weiterhin auf der Webseite von Microsoft.
- Die neue ISO enthält dieselben Dateien wie das Original, dazu eine Antwortdatei für das Windows Setup (`Autounattend.xml`) und auf Wunsch deine Treiber in `$WinPEDriver$`.
- Laufwerk und Edition wählst du weiterhin selbst im Windows Setup. Kennwörter und Produktschlüssel trägt WUT nie ein.
- Unter „Windows-Einrichtung“ kannst du mehr festlegen, alles ist anfangs aus: ein lokales Konto anlegen, ohne Internet einrichten, die Datenschutzfragen überspringen, die automatische Geräteverschlüsselung verhindern und die Hardwareprüfung umgehen. Letzteres unterstützt Microsoft nicht, Updates können ausbleiben.
- Das lokale Konto beginnt ohne Kennwort. Starte den PC nach der ersten Anmeldung neu, dann verlangt Windows ein neues. Der Kontoname steht in der Antwortdatei, wer die ISO hat, kann ihn lesen.
- Einstellungen, die zu einem Konto gehören, gelten für das Konto, das sich zuerst anmeldet. Programme und Tweaks wählst du direkt auf dieser Seite in einer eigenen Auswahl, auch wenn dieser PC sie schon hat.
- Die gewählten Programme stecken nicht selbst in der ISO. In der Antwortdatei steht nur das Installationspaket. Es öffnet sich nach der ersten Anmeldung in einem eigenen Fenster und braucht Internet. Solange etwas fehlt, bleibt die Verknüpfung „WUT Einrichtung fortsetzen“ auf dem Desktop.
- Einen USB-Stick beschreibt WUT nicht. Bring die ISO mit einem Werkzeug deiner Wahl darauf. Dabei wird der Stick gelöscht.
- Probier die ISO in einer virtuellen Maschine aus, bevor du sie brauchst. Hat das Windows Setup Probleme mit einem Treiber, erstelle die ISO noch einmal ohne Treiber.

## Umstieg von „Windows Utility Tools“

So hieß WUT bis Version 0.3.1. Diese Versionen finden 0.4.0 und neuer nicht selbst, lade die neueste Version einmal von Hand. Einstellungen, gesicherte Werte und Verlauf übernimmt WUT beim ersten Start, die alten bleiben liegen. Versionen vor 0.4.0 gibt es nur noch von Hand über [Releases](https://github.com/nilszh/win-utility-tools/releases).

## Programme direkt vom Hersteller

NVIDIA App, AMD Software, Roblox, Overwolf und OP.GG lädt WUT direkt beim jeweiligen Hersteller, weil WinGet sie nicht brauchbar anbietet. Eine Verbindung dorthin gibt es nur, wenn du eines dieser Programme installierst. Wie bei jedem Download sieht der Hersteller dabei deine IP-Adresse.

Bevor der Installer startet, prüft WUT, ob jede Adresse zum Hersteller gehört und ob die Datei eine gültige digitale Signatur dieser Firma hat. NVIDIA App und AMD Software müssen außerdem zu einer festen Prüfsumme passen. Stimmt etwas nicht, startet WUT nichts und löscht die Datei.

## Icons

Icons installierter Programme liest das Programm vom PC. Die übrigen lädt es beim ersten Start von Google, DuckDuckGo, GitHub oder Microsoft und speichert sie unter `%LOCALAPPDATA%\Win Utility Tools\Icons`, bei der portablen Version in `WUT-Data\Icons`. Im Repository liegen keine fremden Logos.

## Listen ergänzen

Die Listen liegen als JSON unter `daten/`. Jeder Text steht zweimal da, erst Englisch, dann Deutsch.

- **Programm** (`programme.json`): `["WinGet-Kennung", "Name", "Beschreibung englisch", "Beschreibung deutsch"]`. Dazu gehört ein Eintrag in `icons.json` mit der Website des Programms oder der Adresse eines Bildes.
- **Programm direkt vom Hersteller** (`direkt.json`): Die Kennung `direkt:name` in `programme.json` verweist auf einen Eintrag mit Adresse, erlaubten Servern (`hosts`) und unterzeichnender Firma (`firma`). `version` und `sha256` gehören zusammen. Lass beide weg, wenn die Adresse immer die neueste Version liefert.
- **Windows-App** (`windows-apps.json`): `["Paket", "Name englisch", "Name deutsch", "Beschreibung englisch", "Beschreibung deutsch"]`
- **Tweak oder Werkzeug** (`tweaks.json`, `werkzeuge.json`): `"name": ["Englisch", "Deutsch"]`, ebenso `text` und `knopf`. Ein Registry-Eintrag hat die Form `Pfad|Name|neuer Wert|Windows-Standard|Typ`. Ein leerer Standard heißt, dass es den Wert normalerweise nicht gibt, Typ `s` steht für Text.
- **Gruppe** (`gruppen.json`): der angezeigte Name jeder Gruppe. Der deutsche Name in den Listen ist nur der Schlüssel.
- **Befehle und Webadressen:** `«englisch|deutsch»` für die Teile, die sich unterscheiden.

Die Reihenfolge ist egal, das Programm sortiert in der gewählten Sprache von A bis Z. Die Tests melden jeden Text, der in einer Sprache fehlt.

## Bauen

Windows 11 bringt alles mit, es muss nichts installiert werden:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Version 1.0.0
powershell -ExecutionPolicy Bypass -File build.ps1 -Test; .\ausgabe\Tests.exe
```

Ein Tag wie `v1.0.0` baut Setup, portable Version und einzelne .exe auf GitHub und legt sie als Release ab.

## Rechte

WUT ist ein privates Projekt und gehört nicht zu Microsoft. Windows ist eine Marke von Microsoft.

Alle Rechte vorbehalten, siehe [LICENSE](LICENSE) (auf Englisch). Namen und Marken der aufgeführten Programme gehören ihren Herstellern.
