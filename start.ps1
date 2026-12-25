# Lädt die neueste Version von Win Utility Tools, prüft sie und startet sie.
& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    try {
        $r = Invoke-RestMethod 'https://api.github.com/repos/nilszh/win-utility-tools/releases/latest' -Headers @{ 'User-Agent' = 'WinUtilityTools' }
        $d = $r.assets | Where-Object name -eq 'WinUtilityTools.exe' | Select-Object -First 1
        if (-not $d) { throw 'The latest version contains no .exe.' }
        if ($d.digest -notmatch '^sha256:([0-9a-f]{64})$') { throw 'GitHub provides no checksum.' }
        $soll = $Matches[1]
        $ordner = Join-Path $env:LOCALAPPDATA 'Programs\Win Utility Tools'
        $exe = Join-Path $ordner 'WinUtilityTools.exe'
        New-Item -ItemType Directory -Force $ordner | Out-Null
        if (-not (Test-Path $exe) -or (Get-FileHash $exe -Algorithm SHA256).Hash -ne $soll) {
            Write-Host "Downloading Win Utility Tools $($r.tag_name) ..."
            Invoke-WebRequest $d.browser_download_url -OutFile "$exe.neu" -UseBasicParsing
            if ((Get-FileHash "$exe.neu" -Algorithm SHA256).Hash -ne $soll) { Remove-Item "$exe.neu"; throw 'The checksum doesn''t match. Nothing was started.' }
            Move-Item "$exe.neu" $exe -Force
        }
        Start-Process $exe -Verb RunAs
    } catch { Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red }
}
