@echo off & goto :wut
:: «Installation package from Win Utility Tools (WUT), https://wut.nilszh.de|Installationspaket von Win Utility Tools (WUT), https://wut.nilszh.de»
::
:: «Double-click to start. The package shows what it does, asks once, and then asks Windows for administrator rights.|Mit einem Doppelklick starten. Das Paket zeigt, was es tut, fragt einmal nach und holt sich dann von Windows Adminrechte.»
:: «With /S it runs without any questions of its own.|Mit /S läuft es ohne eigene Rückfragen.»
:: «Exit code: 0 = everything worked, 1 = something failed, 2 = canceled, 3 = not Windows 11|Rückgabewert: 0 = alles geklappt, 1 = etwas ging schief, 2 = abgebrochen, 3 = kein Windows 11»
:: «Log and previous values|Log und bisherige Werte»: %ProgramFiles%\WUT Package
::
##KOPF##
:wut
setlocal DisableDelayedExpansion
set "WUT_DATEI=%~f0"
set "WUT_ART="
if /i "%~1"=="/S" set "WUT_ART=S"
if /i "%~1"=="/ISO" set "WUT_ART=ISO"
set "WUT_PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if defined PROCESSOR_ARCHITEW6432 set "WUT_PS=%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe"
"%WUT_PS%" -NoLogo -NoProfile -ExecutionPolicy Bypass -Command "$t=[IO.File]::ReadAllText($env:WUT_DATEI,[Text.Encoding]::UTF8); & ([scriptblock]::Create($t.Substring($t.IndexOf('#::'+': WUT'))))"
exit /b %errorlevel%

#::: WUT
# «From here on, this is PowerShell. The lines above only start it.|Ab hier ist es PowerShell. Die Zeilen darüber starten es nur.»

# ---------- «Contents|Inhalt» ----------
$Version = ##VERSION##
$AusIso = ##ISO##
$Fertig = ##FERTIG##   # «WinGet: installed or already up to date|WinGet: installiert oder schon aktuell»
$NeustartFehlt = ##NEUSTART##   # «WinGet: installed, restart missing|WinGet: installiert, Neustart fehlt»
$NurOhneRechte = ##OHNERECHTE##   # «WinGet: the installer refuses administrator rights|WinGet: Der Installer verweigert Adminrechte»
$WingetEinrichten = ##WINGET##
$Schritte = @(
##INHALT##
)

# ---------- «Settings|Einstellungen» ----------
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$Ordner = Join-Path $env:ProgramFiles 'WUT Package'   # «Only administrators can write here.|Hier können nur Administratoren schreiben.»
$WingetExe = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe'
if (-not $WutDatei) { $WutDatei = $env:WUT_DATEI; $WutArt = $env:WUT_ART }
$Pause = 5
$WarteNetz = $(if ($WutArt -eq 'ISO') { 600 } else { 30 })
$WarteWinget = $(if ($WutArt -eq 'ISO') { 600 } else { 120 })
$WarteOberflaeche = $(if ($WutArt -eq 'ISO') { 120 } else { 10 })
$Stand = @{ Code = 0; Log = $null; Sicherung = $null; Gesichert = @{}; Ergebnis = New-Object Collections.ArrayList; Neustart = $false; Explorer = $false }

# ---------- «Tools|Hilfen» ----------
function Hole-Zeit([string]$Form) { (Get-Date).ToString($Form, [Globalization.CultureInfo]::InvariantCulture) }
function Schreib-Log([string]$Text) {
    if (-not $Stand.Log) { return }
    try { [IO.File]::AppendAllText($Stand.Log, (Hole-Zeit 'dd-MM-yyyy HH:mm:ss') + '  ' + $Text + "`r`n", (New-Object Text.UTF8Encoding $true)) } catch { }
}
function Sag([string]$Text, [string]$Farbe = 'Gray') { Write-Host $Text -ForegroundColor $Farbe; if ($Text.Trim()) { Schreib-Log $Text.Trim() } }
function Test-Admin { ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator) }
function Hole-Sid { [Security.Principal.WindowsIdentity]::GetCurrent().User.Value }
function Test-Windows11 {
    $w = Get-CimInstance Win32_OperatingSystem
    $w.ProductType -eq 1 -and [int]$w.BuildNumber -ge 22000
}
function Test-Netz {
    # «The same page Windows uses to check for internet access.|Dieselbe Seite, mit der auch Windows die Verbindung prüft.»
    try { (Invoke-WebRequest 'http://www.msftconnecttest.com/connecttest.txt' -UseBasicParsing -TimeoutSec 10).Content -like '*Microsoft Connect Test*' } catch { $false }
}
function Warte-Auf([scriptblock]$Was, [int]$Sekunden, [string]$Text) {
    $ende = (Get-Date).AddSeconds($Sekunden)
    if (& $Was) { return $true }
    Sag $Text
    while ((Get-Date) -lt $ende) { Start-Sleep -Seconds $Pause; if (& $Was) { return $true } }
    $false
}
function Starte-Leise([string]$Exe, [string]$Argumente) {
    $i = New-Object Diagnostics.ProcessStartInfo $Exe, $Argumente
    $i.UseShellExecute = $false; $i.RedirectStandardOutput = $true
    $p = [Diagnostics.Process]::Start($i); $null = $p.StandardOutput.ReadToEnd(); $p.WaitForExit(); $p.ExitCode
}
function Rufe-Dienststeuerung([string]$Argumente) { Starte-Leise (Join-Path $env:SystemRoot 'System32\sc.exe') $Argumente }
function Halte-An([string]$Dienst) { Stop-Service -Name $Dienst -ErrorAction Stop -WarningAction SilentlyContinue }

# ---------- «Programs|Programme» ----------
function Rufe-Winget([string]$Argumente) {
    # «WinGet writes its progress straight to this window.|WinGet zeigt seinen Fortschritt direkt in diesem Fenster.»
    $p = Start-Process $WingetExe $Argumente -NoNewWindow -PassThru; $null = $p.Handle; $p.WaitForExit(); $p.ExitCode
}
# «C# code that starts a program without administrator rights, with the rights of the running desktop. Its output comes through a pipe as plain text, so nothing is left behind.|C#-Code, der ein Programm ohne Adminrechte startet, mit den Rechten der laufenden Oberfläche. Die Ausgabe kommt als reiner Text durch eine Pipe, deshalb bleibt nichts zurück.»
$OhneRechteCode = @'
##QUELLE##
'@
function Starte-OhneRechte([string]$Exe, [string]$Argumente) {
    if (-not ('WinUtilityTools.OhneRechte' -as [type])) {
        # «Windows PowerShell compiles through a temporary folder. This one can only be changed by administrators.|Windows PowerShell übersetzt den Code über einen Ordner für Zwischendateien. In diesem können nur Administratoren etwas ändern.»
        $tmp = $env:TMP; $temp = $env:TEMP
        try { $env:TMP = $Ordner; $env:TEMP = $Ordner; Add-Type -TypeDefinition $OhneRechteCode } finally { $env:TMP = $tmp; $env:TEMP = $temp }
    }
    [WinUtilityTools.OhneRechte]::Starte($Exe, $Argumente, [Action[string]] { param($z) if ($z -notmatch '[\u2580-\u259F]') { Sag "  $z" } }, $WarteOberflaeche)
}
# «The same command once more without administrator rights, in the account that is signed in.|Derselbe Befehl noch einmal ohne Adminrechte, im angemeldeten Konto.»
function Rufe-WingetOhneRechte([string]$Argumente) {
    Sag '  «This program does not allow administrator rights. WinGet starts again without them …|Dieses Programm erlaubt keine Adminrechte. WinGet startet noch einmal ohne …»'
    if ($WutSid -and $WutSid -ne (Hole-Sid)) { $e = @{ Grund = 'account' } }
    else { try { $e = Starte-OhneRechte $WingetExe $Argumente } catch { throw ('«WinGet could not be started without administrator rights|WinGet ließ sich ohne Adminrechte nicht starten»: ' + $_.Exception.GetBaseException().Message) } }
    if ($e.Grund -eq 'account') { throw '«This program does not allow administrator rights and would end up in the wrong account, because you confirmed with a different one. It was not installed. Sign in with an administrator account and start the package there.|Dieses Programm erlaubt keine Adminrechte und würde im falschen Konto landen, weil du mit einem anderen bestätigt hast. Es wurde nicht installiert. Melde dich mit einem Administratorkonto an und starte das Paket dort.»' }
    if ($e.Grund -eq 'elevated') { throw '«This program does not allow administrator rights, but Windows gives them to every program here. Either User Account Control (UAC) is turned off, or this is the built-in Administrator account. Turn UAC on and restart the PC, or use a different account.|Dieses Programm erlaubt keine Adminrechte, aber Windows gibt sie hier jedem Programm. Entweder ist die Benutzerkontensteuerung (UAC) ausgeschaltet, oder das ist das eingebaute Administratorkonto. Schalte UAC ein und starte den PC neu, oder nimm ein anderes Konto.»' }
    if ($e.Grund) { throw '«This program does not allow administrator rights. To start it without them, the package needs the Windows desktop, and that is not running. Sign in to Windows normally and try again.|Dieses Programm erlaubt keine Adminrechte. Um es ohne sie zu starten, braucht das Paket den Windows-Desktop, und der läuft nicht. Melde dich normal bei Windows an und versuch es noch einmal.»' }
    $e.Code
}
function Test-Winget { Test-Path -LiteralPath $WingetExe }
function Bereite-WingetVor {
    # «Checked only once, and only if there are programs to install.|Nur einmal geprüft, und nur wenn es Programme gibt.»
    if ($Stand.ContainsKey('Grund')) { return }
    $Stand.Grund = $null
    if (-not (Warte-Auf { Test-Netz } $WarteNetz '«Waiting for an internet connection …|Es wird auf eine Internetverbindung gewartet …»')) { $Stand.Grund = '«There is no internet connection.|Es gibt keine Internetverbindung.»'; return }
    $da = Warte-Auf { if (Test-Winget) { return $true }; try { & ([scriptblock]::Create($WingetEinrichten)) | Out-Null } catch { }; Test-Winget } $WarteWinget '«Waiting for WinGet, the package manager from Microsoft …|Es wird auf WinGet gewartet, die Paketverwaltung von Microsoft …»'
    if (-not $da) { $Stand.Grund = '«WinGet is missing. Install or update “App Installer” in the Microsoft Store, then start this again.|WinGet fehlt. Installiere oder aktualisiere im Microsoft Store den „App-Installer“ und starte dann noch einmal.»'; return }
    $null = Starte-Leise $WingetExe 'source update --disable-interactivity'
}
function Mach-Programm($s) {
    Bereite-WingetVor
    if ($Stand.Grund) { throw $Stand.Grund }
    if ((Starte-Leise $WingetExe $s.Suche) -eq 0) { return 'schon' }
    $code = Rufe-Winget $s.Befehl
    if ($code -eq $NurOhneRechte) { $code = Rufe-WingetOhneRechte $s.Befehl }
    if ($code -eq $NeustartFehlt) { $Stand.Neustart = $true }
    if ($Fertig -notcontains $code) { throw ('«WinGet reports an error|WinGet meldet einen Fehler» (0x{0:X8}).' -f $code) }
    'fertig'
}

# ---------- Windows-Apps ----------
function Test-App([string]$Id) { [bool](Get-AppxPackage -AllUsers -Name $Id) -or [bool](Get-AppxProvisionedPackage -Online | Where-Object DisplayName -eq $Id) }
function Mach-App($s) {
    if (-not (Test-App $s.Id)) { return 'schon' }
    & ([scriptblock]::Create($s.Befehl)) | Out-Null
    'fertig'
}

# ---------- Tweaks ----------
function Oeffne-Zweig([string]$Pfad) {
    $h = @{ HKCU = 'CurrentUser'; HKLM = 'LocalMachine'; HKU = 'Users' }[$Pfad.Split('\')[0]]
    [Microsoft.Win32.RegistryKey]::OpenBaseKey($h, 'Registry64')
}
# «Current value as text and as a line for a .reg file. “Da” is false if there is none.|Jetziger Wert als Text und als Zeile für eine .reg-Datei. „Da“ ist falsch, wenn es keinen gibt.»
function Lies-Wert([string]$Pfad, [string]$Name) {
    $e = @{ Schluessel = $false; Da = $false; Text = $null; Zeile = '-' }
    $w = Oeffne-Zweig $Pfad; $k = $w.OpenSubKey($Pfad.Substring($Pfad.IndexOf('\') + 1))
    try {
        if (-not $k) { return $e }
        $e.Schluessel = $true
        $v = $k.GetValue($Name, $null, 'DoNotExpandEnvironmentNames')
        if ($null -eq $v) { return $e }
        $e.Da = $true; $art = [int]$k.GetValueKind($Name); $e.Text = "$v"; $b = $null
        switch ($art) {
            4 { $b = [BitConverter]::GetBytes([int]$v); $e.Text = [BitConverter]::ToUInt32($b, 0).ToString(); $e.Zeile = 'dword:{0:x8}' -f [int]$v; return $e }
            11 { $b = [BitConverter]::GetBytes([long]$v) }
            7 { $b = [Text.Encoding]::Unicode.GetBytes(($v -join "`0") + "`0`0") }
            { $_ -in 1, 2 } { $b = [Text.Encoding]::Unicode.GetBytes("$v`0") }
            default { $b = [byte[]]$v; if ($art -lt 0) { $art = 0 } }
        }
        $e.Zeile = 'hex({0:x}):{1}' -f $art, (($b | ForEach-Object { $_.ToString('x2') }) -join ',')
        $e
    } finally { if ($k) { $k.Close() }; $w.Close() }
}
# «Notes the old value in a .reg file before anything changes. If that fails, nothing is changed.|Schreibt den alten Wert in eine .reg-Datei, bevor sich etwas ändert. Klappt das nicht, bleibt alles, wie es ist.»
function Sichere-Wert([string]$Pfad, [string]$Name) {
    if ($Stand.Gesichert["$Pfad|$Name"]) { return }
    $alt = Lies-Wert $Pfad $Name; $teil = $Pfad.Split('\', 2)
    $lang = @{ HKCU = 'HKEY_CURRENT_USER'; HKLM = 'HKEY_LOCAL_MACHINE'; HKU = 'HKEY_USERS' }[$teil[0]] + '\' + $teil[1]
    $feld = $(if ($Name) { '"' + $Name.Replace('\', '\\').Replace('"', '\"') + '"' } else { '@' })
    # «For shell extensions the key alone already has an effect. If it is new, it goes away completely.|Bei Erweiterungen der Oberfläche wirkt schon der Schlüssel allein. Ist er neu, verschwindet er ganz.»
    $text = $(if (-not $alt.Schluessel -and $Pfad -like '*\CLSID\*') { "[-$lang]`r`n`r`n" } else { "[$lang]`r`n$feld=$($alt.Zeile)`r`n`r`n" })
    if (-not $Stand.Sicherung) {
        $datei = Join-Path $Ordner ('Backup_' + (Hole-Zeit 'dd-MM-yyyy_HH-mm-ss') + '.reg')
        [IO.File]::WriteAllText($datei, "Windows Registry Editor Version 5.00`r`n`r`n; «Previous values. Double-click to restore them, then restart the PC.|Bisherige Werte. Ein Doppelklick stellt sie wieder her, danach den PC neu starten.»`r`n`r`n", [Text.Encoding]::Unicode)
        $Stand.Sicherung = $datei
    }
    [IO.File]::AppendAllText($Stand.Sicherung, $text, [Text.Encoding]::Unicode)
    $Stand.Gesichert["$Pfad|$Name"] = $true
}
function Setze-Wert([string]$Pfad, [string]$Name, [string]$Wert, [string]$Art) {
    Sichere-Wert $Pfad $Name
    $w = Oeffne-Zweig $Pfad; $k = $null
    try {
        $k = $w.CreateSubKey($Pfad.Substring($Pfad.IndexOf('\') + 1))
        if ($Art -eq 'REG_SZ') { $k.SetValue($Name, $Wert, 'String') } else { $k.SetValue($Name, [BitConverter]::ToInt32([BitConverter]::GetBytes([uint32]$Wert), 0), 'DWord') }
    } finally { if ($k) { $k.Close() }; $w.Close() }
}
function Loesche-Wert([string]$Pfad, [string]$Name) {
    Sichere-Wert $Pfad $Name
    $w = Oeffne-Zweig $Pfad; $k = $w.OpenSubKey($Pfad.Substring($Pfad.IndexOf('\') + 1), $true)
    try { if ($k) { $k.DeleteValue($Name, $false) } } finally { if ($k) { $k.Close() }; $w.Close() }
}
function Mach-Tweak($s) {
    # «Entries: path, name, value, type. Services: name, start type as a number, arguments for sc.exe.|Werte: Pfad, Name, Wert, Typ. Dienste: Name, Startart als Zahl, Argumente für sc.exe.»
    $werte = @($s.Werte | Where-Object { $_ } | ForEach-Object { , $_.Split('|') })
    $vorher = @($s.Vorher | Where-Object { $_ } | ForEach-Object { , $_.Split('|') } | Where-Object { (Lies-Wert $_[0] $_[1]).Text -ceq $_[2] })
    $dienste = @($s.Dienste | Where-Object { $_ } | ForEach-Object { , $_.Split('|') } | Where-Object { (Lies-Wert "HKLM\SYSTEM\CurrentControlSet\Services\$($_[0])" 'Start').Da })
    $pruefen = @($s.Pruefen | Where-Object { $_ } | ForEach-Object { , $_.Split('|') })
    $offen = @(@($werte) + @($pruefen) | Where-Object { $_ -and (Lies-Wert $_[0] $_[1]).Text -cne $_[2] }).Count + $vorher.Count
    $offen += @($dienste | Where-Object { (Lies-Wert "HKLM\SYSTEM\CurrentControlSet\Services\$($_[0])" 'Start').Text -ne $_[1] }).Count
    if ($offen -eq 0) { return 'schon' }
    foreach ($x in $vorher) { Loesche-Wert $x[0] $x[1] }
    foreach ($x in $werte) { Setze-Wert $x[0] $x[1] $x[2] $x[3] }
    foreach ($x in $dienste) {
        $ort = "HKLM\SYSTEM\CurrentControlSet\Services\$($x[0])"; Sichere-Wert $ort 'Start'; Sichere-Wert $ort 'DelayedAutostart'
        $code = Rufe-Dienststeuerung $x[2]
        if ($code -ne 0) { throw "«The service could not be changed|Der Dienst ließ sich nicht umstellen»: $($x[0]) ($code)" }
        # «If it can't be stopped now, it no longer starts with the next restart.|Lässt er sich jetzt nicht anhalten, startet er ab dem nächsten Neustart nicht mehr.»
        if ($x[1] -eq '4') { try { Halte-An $x[0] } catch { Schreib-Log $_.Exception.Message } }
    }
    if ($s.Befehl) {
        # «A command can't be saved as a value. How to undo it goes into the log.|Ein Befehl lässt sich nicht als Wert sichern. Wie man ihn zurücknimmt, steht im Log.»
        if ($s.Rueck) { Schreib-Log ('«Undo with|Rückgängig mit»: ' + $s.Rueck) }
        & ([scriptblock]::Create($s.Befehl)) | Out-Null
    }
    if ($s.Neustart -eq 'pc') { $Stand.Neustart = $true } elseif ($s.Neustart) { $Stand.Explorer = $true }
    'fertig'
}

# ---------- «Procedure|Ablauf» ----------
function Zeig-Uebersicht {
    Write-Host ''
    Write-Host "  «Installation package from Win Utility Tools|Installationspaket von Win Utility Tools» $Version" -ForegroundColor White
    foreach ($g in @('Programm', '«Install programs|Programme installieren»'), @('App', '«Remove Windows apps for all users|Windows-Apps für alle Benutzer entfernen»'), @('Tweak', '«Turn on tweaks|Tweaks einschalten»')) {
        $namen = @($Schritte | Where-Object { $_.Art -eq $g[0] } | ForEach-Object { $_.Name })
        if ($namen.Count) { Write-Host ''; Write-Host "  $($g[1]) ($($namen.Count))" -ForegroundColor White; foreach ($n in $namen) { Write-Host "    - $n" } }
    }
    Write-Host ''
    if ($Schritte | Where-Object { $_.Art -eq 'Programm' }) { Write-Host '  «Programs need the internet. By installing, you accept their license terms.|Programme brauchen Internet. Beim Installieren stimmst du ihren Lizenzbedingungen zu.»' }
    if ($Schritte | Where-Object { $_.Art -eq 'Tweak' }) { Write-Host '  «The previous values are saved in a file first.|Die bisherigen Werte werden vorher in einer Datei gesichert.»' }
    Write-Host '  «The PC does not restart by itself.|Der PC startet nicht von selbst neu.»'
    Write-Host ''
}
function Frag-Nach {
    try { $a = Read-Host '  «Continue? Type Y and press Enter|Fortfahren? Tippe J und drücke die Eingabetaste»' } catch { return $false }
    "$a".Trim() -match '^(y|yes|j|ja)$'
}
function Warte-AufEnde { if ($WutArt -ne 'S') { try { $null = Read-Host '  «Press Enter to close|Zum Schließen die Eingabetaste drücken»' } catch { } } }

# «Starts itself with administrator rights. The copy is needed because network drives are missing there. Its checksum prevents tampering in between.|Startet sich selbst mit Adminrechten. Die Kopie ist nötig, weil Netzlaufwerke dort fehlen. Ihre Prüfsumme verhindert, dass sie dazwischen jemand austauscht.»
function Hole-Rechte {
    $kopie = Join-Path ([IO.Path]::GetTempPath()) ('wut-' + [Guid]::NewGuid().ToString('N') + '.txt')
    $code = 1   # «Kept in a variable, because Windows PowerShell can lose a “return” from “catch” here.|Steht in einer Variable, weil Windows PowerShell ein „return“ aus „catch“ hier verlieren kann.»
    try {
        $b = [IO.File]::ReadAllBytes($WutDatei); [IO.File]::WriteAllBytes($kopie, $b)
        $summe = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($b))
        $pfad = "'" + ($kopie -replace "(['\u2018\u2019\u201A\u201B])", '$1$1') + "'"
        $befehl = "`$WutDatei=$pfad;`$WutArt='$WutArt';`$WutJa=1;`$WutSid='$(Hole-Sid)';`$b=[IO.File]::ReadAllBytes(`$WutDatei);if([BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash(`$b)) -ne '$summe'){exit 1};`$t=[Text.Encoding]::UTF8.GetString(`$b);& ([scriptblock]::Create(`$t.Substring(`$t.IndexOf('#::'+': WUT'))))"
        Write-Host '  «Windows now asks for permission. The rest runs in a new window.|Windows fragt jetzt nach der Erlaubnis. Der Rest läuft in einem neuen Fenster.»'
        try { $p = Start-Process (Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe') "-NoLogo -NoProfile -ExecutionPolicy Bypass -Command `"$befehl`"" -Verb RunAs -PassThru; $null = $p.Handle; $p.WaitForExit(); $code = $p.ExitCode }
        catch { Write-Host '  «Without administrator rights this does not work. Nothing was changed.|Ohne Adminrechte geht es nicht. Es wurde nichts geändert.»' -ForegroundColor Yellow; Warte-AufEnde; $code = 2 }
    } finally { Remove-Item -LiteralPath $kopie -Force -ErrorAction SilentlyContinue }
    $code
}

# «Only for the package in an ISO: a shortcut for another try, as long as something is missing.|Nur beim Paket in einer ISO: eine Verknüpfung für einen weiteren Versuch, solange etwas fehlt.»
function Hole-Desktop { [Environment]::GetFolderPath('CommonDesktopDirectory') }
function Stelle-Verknuepfung([bool]$An) {
    if (-not $AusIso) { return }
    try {
        $ort = Join-Path (Hole-Desktop) '«WUT finish setup|WUT Einrichtung fortsetzen».lnk'
        if (-not $An) { if (Test-Path -LiteralPath $ort) { Remove-Item -LiteralPath $ort -Force }; return }
        $l = (New-Object -ComObject WScript.Shell).CreateShortcut($ort); $l.TargetPath = Join-Path $Ordner 'WUT-Package.bat'; $l.Save()
    } catch { Schreib-Log $_.Exception.Message }
}
function Halte-Wach([bool]$An) {
    # «Keeps the PC from going to sleep in the middle of an installation.|Verhindert, dass der PC mitten in einer Installation in den Energiesparmodus geht.»
    try {
        if ($An) { Add-Type -Namespace Wut -Name Wach -MemberDefinition '[System.Runtime.InteropServices.DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);' }
        $null = [Wut.Wach]::SetThreadExecutionState($(if ($An) { [uint32]2147483649 } else { [uint32]2147483648 }))
    } catch { }
}

function Mach-Alles {
    try { $null = New-Item -ItemType Directory -Force -Path $Ordner; $Stand.Log = Join-Path $Ordner ('Log_' + (Hole-Zeit 'dd-MM-yyyy_HH-mm-ss') + '.log') } catch { Write-Host "  $($_.Exception.Message)" -ForegroundColor Yellow }
    Schreib-Log "Win Utility Tools $Version"
    Stelle-Verknuepfung $true
    if ($WutSid -and $WutSid -ne (Hole-Sid)) { Sag '  «You confirmed with a different account. Personal settings and some programs now apply to that account.|Du hast mit einem anderen Konto bestätigt. Persönliche Einstellungen und manche Programme gelten jetzt für dieses Konto.»' 'Yellow' }
    Halte-Wach $true
    $n = 0
    foreach ($s in $Schritte) {
        $n++; $kopf = "[$n/$($Schritte.Count)] $($s.Name)"
        try { $Host.UI.RawUI.WindowTitle = $kopf } catch { }
        Write-Host ''; Sag $kopf 'White'
        $e = @{ Name = $s.Name; Stand = 'fehler'; Grund = '' }
        try { $e.Stand = [string](@(& "Mach-$($s.Art)" $s)[-1]) } catch { $e.Grund = $_.Exception.Message }
        if ($e.Stand -eq 'fertig') { Sag '  «Done.|Fertig.»' 'Green' }
        elseif ($e.Stand -eq 'schon') { Sag '  «Already in place, skipped.|Ist schon so, übersprungen.»' }
        else { $e.Stand = 'fehler'; Sag "  «Error|Fehler»: $($e.Grund)" 'Red' }
        $null = $Stand.Ergebnis.Add($e)
    }
    Halte-Wach $false
    $zahl = { param($x) @($Stand.Ergebnis | Where-Object { $_.Stand -eq $x }).Count }
    $fehler = @($Stand.Ergebnis | Where-Object { $_.Stand -eq 'fehler' })
    Write-Host ''; Write-Host '  ----------------------------------------'
    Sag "  «Done|Fertig»: $(& $zahl 'fertig'), «already in place|war schon so»: $(& $zahl 'schon'), «failed|nicht geklappt»: $($fehler.Count)" 'White'
    foreach ($e in $fehler) { Sag "    - $($e.Name): $($e.Grund)" 'Red' }
    if ($fehler.Count) { Sag $(if ($AusIso) { '  «You can try again with the shortcut “WUT finish setup” on the desktop. What is done is skipped.|Mit der Verknüpfung „WUT Einrichtung fortsetzen“ auf dem Desktop kannst du es noch einmal versuchen. Fertiges wird übersprungen.»' } else { '  «You can simply start the package again. What is done is skipped.|Du kannst das Paket einfach noch einmal starten. Fertiges wird übersprungen.»' }) }
    if ($Stand.Neustart) { Sag '  «Some of it only takes effect after you restart the PC.|Einiges gilt erst, wenn du den PC neu startest.»' }
    elseif ($Stand.Explorer) { Sag '  «Some of it only shows after you sign in again.|Einiges siehst du erst, wenn du dich neu anmeldest.»' }
    if ($Stand.Sicherung) { Sag "  «Previous values|Bisherige Werte»: $($Stand.Sicherung)" }
    if ($Stand.Log) { Write-Host "  Log: $($Stand.Log)" }
    Write-Host ''
    if ($fehler.Count) { $Stand.Code = 1 } else { Stelle-Verknuepfung $false }
}

##VORSPANN##
$alteSchrift = $null
try { $alteSchrift = [Console]::OutputEncoding; [Console]::OutputEncoding = New-Object Text.UTF8Encoding $false } catch { }
try {
    if (-not $WutJa) { Zeig-Uebersicht }
    if (-not (Test-Windows11)) { Write-Host '  «This package needs Windows 11. Nothing was changed.|Dieses Paket braucht Windows 11. Es wurde nichts geändert.»' -ForegroundColor Yellow; $Stand.Code = 3; Warte-AufEnde }
    elseif (-not $WutJa -and -not $WutArt -and -not (Frag-Nach)) { Write-Host '  «Canceled. Nothing was changed.|Abgebrochen. Es wurde nichts geändert.»'; $Stand.Code = 2 }
    elseif (Test-Admin) { Mach-Alles; Warte-AufEnde }
    elseif ($WutJa) { $Stand.Code = 2 }
    else { $c = @(Hole-Rechte)[-1]; $Stand.Code = $(if ($null -eq $c) { 1 } else { $c }) }
} catch { Write-Host "  «Error|Fehler»: $($_.Exception.Message)" -ForegroundColor Red; $Stand.Code = 1; Warte-AufEnde }
finally { try { if ($alteSchrift) { [Console]::OutputEncoding = $alteSchrift } } catch { } }
exit $Stand.Code
