# Lädt die neueste Version von Windows Utility Tools, prüft sie und startet sie.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    try {
        $r = Invoke-RestMethod 'https://api.github.com/repos/nilszh/windows-utility-tools/releases/latest' -Headers @{ 'User-Agent' = 'WindowsUtilityTools' }
        $d = $r.assets | Where-Object name -eq 'WindowsUtilityTools.exe' | Select-Object -First 1
        if (-not $d) { throw 'Die neueste Version enthält keine .exe.' }
        if ($d.digest -notmatch '^sha256:([0-9a-f]{64})$') { throw 'GitHub nennt keine Prüfsumme.' }
        $soll = $Matches[1]
        $ordner = Join-Path $env:LOCALAPPDATA 'Programs\Windows Utility Tools'
        $exe = Join-Path $ordner 'WindowsUtilityTools.exe'
        New-Item -ItemType Directory -Force $ordner | Out-Null
        if (-not (Test-Path $exe) -or (Get-FileHash $exe -Algorithm SHA256).Hash -ne $soll) {
            Write-Host "Windows Utility Tools $($r.tag_name) wird geladen ..."
            Invoke-WebRequest $d.browser_download_url -OutFile "$exe.neu" -UseBasicParsing
            if ((Get-FileHash "$exe.neu" -Algorithm SHA256).Hash -ne $soll) { Remove-Item "$exe.neu"; throw 'Die Prüfsumme stimmt nicht. Es wurde nichts gestartet.' }
            Move-Item "$exe.neu" $exe -Force
        }
        Start-Process $exe -Verb RunAs
    } catch { Write-Host "Fehler: $($_.Exception.Message)" -ForegroundColor Red }
}
