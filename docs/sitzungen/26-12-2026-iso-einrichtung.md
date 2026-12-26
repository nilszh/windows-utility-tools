# Windows-Einrichtung in der ISO

**Stand:** 26-12-2026 04:02:26

## Thema
Die Seite „Windows-ISO“ soll wie WinUtil von Chris Titus ein lokales Konto und weitere Einrichtungsoptionen anbieten. Übernommen ist nur die Idee, der Code von WinUtil wurde nicht angesehen. Teil von 0.7.0.

## Lösung
Neue Gruppe „Windows-Einrichtung“ unter „2. Anpassen“. Alle fünf Optionen sind anfangs aus und einzeln wählbar. Ohne Option bleibt die Antwortdatei wie bisher.

| Option | Eintrag in der Antwortdatei | Abschnitt |
|---|---|---|
| Lokales Konto | `UserAccounts/LocalAccounts` mit leerem Kennwort, `HideOnlineAccountScreens`, zwei Befehle mit `net.exe` | oobeSystem |
| Ohne Internet | `BypassNRO` = 1 | specialize |
| Datenschutzfragen | `ProtectYourPC` = 3, Richtlinie `DisablePrivacyExperience`, dazu die Werte der Tweaks für Werbe-ID, angepasste Angebote und Eingaben | oobeSystem, specialize |
| Geräteverschlüsselung | `PreventDeviceEncryption` = 1 | specialize |
| Hardwareprüfung | fünf Werte unter `LabConfig` | windowsPE |

### Kennwort
- In der ISO steht keines und WUT fragt auch keines ab.
- Die ersten beiden Befehle bei der ersten Anmeldung sind `net accounts /maxpwage:unlimited` und `net user "Name" /logonpasswordchg:yes`. Danach laufen Tweaks und später Programme.
- **Abweichung vom Wunsch:** Verlangt wird das Kennwort erst bei der **zweiten** Anmeldung, also nach dem ersten Neustart. Das Konto entsteht erst kurz vor der ersten Anmeldung. Dazwischen gibt es laut Dokumentation keinen Abschnitt, in dem ein Befehl laufen kann. `SetupComplete.cmd` fällt aus, weil Windows es bei OEM-Schlüsseln überspringt. Seite und Nachfrage erklären das.
- Ein erzwungenes Abmelden am Ende ist bewusst nicht dabei. Microsoft beschreibt widersprüchlich, ob die Befehle aufeinander warten, es könnte also laufende Installationen abbrechen.
- `maxpwage` gehört dazu, weil das neue Kennwort sonst nach 42 Tagen abliefe.

### Kontoname
- Höchstens 20 Zeichen, keine der Zeichen `" / \ [ ] : ; | = , + * ? < > @ %`, kein Punkt am Ende, keine Emojis oder unsichtbaren Zeichen, keine Namen, die Windows selbst nutzt.
- Leerzeichen am Rand entfernt die Seite ohne Meldung. Die Prüfung läuft beim Erstellen noch einmal.
- Er steht nur an zwei Stellen: maskiert in der XML und in Anführungszeichen im Befehl, der ohne `cmd.exe` läuft.
- Er bleibt nur gemerkt, solange WUT läuft. In der ISO selbst ist er lesbar.

### Eigene Entscheidungen
- **Ohne Internet ohne lokales Konto** ist erlaubt. Windows fragt dann selbst nach einem Namen, der Text sagt das.
- Wer das Konto wählt, aber keinen gültigen Namen eingibt, kann keine ISO erstellen.
- Setzen eine Option und ein Tweak dasselbe, steht der Befehl nur einmal in der Datei.
- Standort und Diagnosedaten sind nicht per Richtlinie gesperrt, sonst ließen sie sich in Windows nicht mehr umstellen.
- Die README nannte Konto und Hardwareprüfung bisher als nicht änderbar und ist angepasst.

## Quellen
Alle Seiten am 26-12-2026 gelesen. Unter `learn.microsoft.com/en-us/windows-hardware/customize/desktop/unattend/`:
- `microsoft-windows-shell-setup-useraccounts-localaccounts-localaccount`, dazu `-name`, `-group`, `-password`, `-password-value`: verbotene Zeichen, „NONE“, englische Gruppennamen werden übersetzt
- `microsoft-windows-shell-setup-oobe`, dazu `-hideonlineaccountscreens`, `-protectyourpc`, `-hidewirelesssetupinoobe`
- `microsoft-windows-shell-setup-firstlogoncommands`, dazu `-synchronouscommand`, `-synchronouscommand-commandline` (höchstens 1024 Zeichen)
- `microsoft-windows-deployment-runsynchronous-runsynchronouscommand-path` (höchstens 259 Zeichen), `microsoft-windows-setup-runsynchronous`, `microsoft-windows-setup-useconfigurationset`
- `microsoft-windows-shell-setup-offlineuseraccounts`: geprüft, nicht benutzt
- `microsoft-windows-securestartup-filterdriver-preventdeviceencryption`: gilt laut Seite nur für Windows 8, deshalb der Registry-Wert

Weitere Seiten unter `learn.microsoft.com/en-us/`:
- `windows-hardware/customize/desktop/automate-oobe`
- `windows-hardware/manufacture/desktop/add-a-custom-script-to-windows-setup` (SetupComplete.cmd)
- `windows-hardware/design/device-experiences/oem-bitlocker` (Registry-Wert `PreventDeviceEncryption`)
- `windows/client-management/mdm/policy-csp-privacy` (`DisablePrivacyExperience`, genannt für Pro, Enterprise und Education, nicht für Home)
- `windows-server/administration/windows-commands/net-user` und `windows/win32/api/lmaccess/nf-lmaccess-netuseradd` (20 Zeichen, Punkt am Ende)
- `windows/win32/api/lmaccess/ns-lmaccess-user_info_3` (Kennwort bei der nächsten Anmeldung ändern)
- `troubleshoot/windows-server/networking/net-commands-on-operating-systems` (`/maxpwage`, nur über die Suche gelesen)
- `windows/win32/fileio/naming-a-file` (reservierte Namen)
- `windows/security/threat-protection/security-policy-settings/maximum-password-age` (42 Tage)

`/logonpasswordchg` steht in der eingebauten Hilfe von Windows (`net help user`). Zu den ausbleibenden Updates: support.microsoft.com, „Installing Windows 11 on devices that don't meet minimum system requirements“.

**Nicht von Microsoft beschrieben:** `BypassNRO` und die Werte unter `LabConfig`. Sie stammen aus Berichten und können mit einer neuen Windows-Version wegfallen.

## Geänderte Dateien
src/Iso.cs, src/IsoSeite.cs, tests/Tests.cs, tests/ZugangTests.cs, README.md, README.de.md, webseite/changelog.html, webseite/de/neuerungen.html

## Tests
- Alle Läufe nacheinander mit niedriger Priorität.
- **Schnelle Tests:** 38142 bestanden, 0 fehlgeschlagen (vorher 26678).
- **Bildläufe:** alle 16 ohne Fehler, je auf Englisch und Deutsch.
- **Antwortdatei:** alle 31 Kombinationen der fünf Optionen, mit und ohne Apps und Tweaks, für x64 und ARM64: Abschnitte, Reihenfolge, Höchstlängen, kein Kennwort, keine Laufwerksbefehle, nichts doppelt.
- **Kontoname:** gültige und ungültige Namen, dazu die Zerlegung der Befehlszeile durch Windows. Der Name bleibt genau ein Argument.
- **Test-ISO:** für x64 und ARM64 mit Optionen erstellt und wieder ausgelesen.
- **Seite:** jede Option einzeln und zusammen, sofortige Meldung, Nachfrage, Tab-Weg, Vorleseprogramm-Baum, 80 bis 200 %, hoher Kontrast. Bilder in allen drei Stilen angesehen.
- **Geänderter vorhandener Test:** Die Zahl der Boxen auf der ISO-Seite ist um die fünf neuen Zeilen höher.
- **Normalbau** 0.7.0 ohne Fehler. `pruefen.sh`: Version überall gleich, nur die bekannten Platzhalter offen.

## Nicht geprüft
- Eine echte Installation mit der neuen ISO, weder in einer VM noch auf einem PC, auch nicht auf ARM. Offen ist damit, ob das Setup jede Option annimmt und welche Seiten noch erscheinen.
- Ob Windows das Kennwort nach dem Neustart wirklich verlangt. Der Befehl selbst wurde nicht ausgeführt, sondern nur seine Zerlegung geprüft.
- `DisablePrivacyExperience` unter Home.
- Ein echtes Vorleseprogramm.

## Schritte für Nils in einer VM
1. In Hyper-V eine VM der Generation 2 mit TPM und Secure Boot anlegen. Eine ISO mit allen Optionen außer „Hardwareprüfung umgehen“ erstellen und Windows installieren.
2. Prüfen: Laufwerk und Edition werden gefragt, die Seite für das Microsoft-Konto und die Datenschutzfragen nicht. Die erste Anmeldung geht ohne Kennwort.
3. Neu starten. Windows muss ein neues Kennwort verlangen, das alte Feld bleibt leer.
4. `net user "Name"` zeigt die Gruppe der Administratoren und kein Ablaufdatum für das Kennwort. `manage-bde -status` zeigt keine Verschlüsselung.
5. Dasselbe ohne Netzwerkkarte: Auf der Netzwerkseite „Ich habe kein Internet“ anklicken.
6. Eine zweite VM ohne TPM und Secure Boot mit „Hardwareprüfung umgehen“ testen.
7. Mindestens einen Durchlauf mit Tweaks machen und mit Home und Pro prüfen.

## Commits
- 4e8d6df Windows ISO: optional local account, offline setup, privacy answers, device encryption, and hardware check
- ee53dcb Website: Windows setup options in the 0.7.0 changelog

Nur lokal auf `main`, nicht gepusht.
