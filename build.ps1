# Baut WUT, das Setup und die portable ZIP mit dem C#-Compiler, der in Windows enthalten ist. Mit -Test nur die Tests.
param([string]$Version = '0.0.0', [switch]$Test)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version must look like 1.2.3: $Version" }
Set-Location $PSScriptRoot
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$aus = Join-Path $PSScriptRoot 'ausgabe'
New-Item -ItemType Directory -Force $aus | Out-Null
function New-VersionFile([string]$Titel, [string]$Datei) {
    @"
using System.Reflection;
[assembly: AssemblyTitle("$Titel")]
[assembly: AssemblyProduct("Win Utility Tools")]
[assembly: AssemblyCompany("nilszh")]
[assembly: AssemblyCopyright("All rights reserved")]
[assembly: AssemblyVersion("$Version.0")]
[assembly: AssemblyFileVersion("$Version.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
"@ | Set-Content "ausgabe\$Datei" -Encoding UTF8
}
New-VersionFile 'Win Utility Tools' 'Version.cs'
New-VersionFile 'Win Utility Tools Setup' 'SetupVersion.cs'
$opt = @('/nologo', '/optimize+', '/warn:4', '/warnaserror+', '/utf8output', '/codepage:65001', "/lib:$fw,$fw\WPF")
$opt += 'System.Xaml', 'WindowsBase', 'PresentationCore', 'PresentationFramework', 'UIAutomationProvider', 'UIAutomationTypes', 'System.Web.Extensions', 'System.Management', 'System.Drawing', 'System.ServiceProcess' | ForEach-Object { "/r:$_.dll" }
$opt += '/res:src\Stil.xaml,Stil.xaml', '/res:src\Paket.ps1,Paket.ps1', '/res:src\OhneRechte.cs,OhneRechte.cs'
$listen = Get-ChildItem daten\*.json | ForEach-Object { "/res:$($_.FullName),$($_.Name)" }
$quellen = @(Get-ChildItem src\*.cs | ForEach-Object FullName)
$setup = @(Get-ChildItem setup\*.cs | ForEach-Object FullName)
$tests = @(Get-ChildItem tests\*.cs | ForEach-Object FullName)
$fenster = '/target:winexe', '/win32manifest:src\app.manifest', '/win32icon:src\app.ico'
function Invoke-Csc { $alle = $args | ForEach-Object { $_ }; & "$fw\csc.exe" $alle; if ($LASTEXITCODE) { throw 'Compilation failed.' } }
if ($Test) {
    Invoke-Csc $opt $listen /r:System.Windows.Forms.dll /target:exe /main:WinUtilityTools.Tests '/out:ausgabe\Tests.exe' $quellen $setup ausgabe\Version.cs $tests
    return
}
Invoke-Csc $opt $listen $fenster /main:WinUtilityTools.Programm '/out:ausgabe\WinUtilityTools.exe' $quellen ausgabe\Version.cs
# Das Setup braucht von den Listen nur die Namen der Gruppen.
Invoke-Csc $opt /r:System.Windows.Forms.dll '/res:daten\gruppen.json,gruppen.json' '/res:ausgabe\WinUtilityTools.exe,WinUtilityTools.exe' $fenster /main:WinUtilityTools.Einrichtung '/out:ausgabe\WinUtilityTools-Setup.exe' $quellen $setup ausgabe\SetupVersion.cs

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = Join-Path $aus 'WinUtilityTools-Portable.zip'
if (Test-Path $zip) { Remove-Item $zip }
$z = [IO.Compression.ZipFile]::Open($zip, 'Create')
try { foreach ($d in @(Get-Item ausgabe\WinUtilityTools.exe) + @(Get-ChildItem portabel -File)) { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $d.FullName, $d.Name, 'Optimal') } } finally { $z.Dispose() }

# Je Zeile Prüfsumme, zwei Leerzeichen, Dateiname, Zeilenende LF. So liest es auch „sha256sum -c“.
$zeilen = 'WinUtilityTools.exe', 'WinUtilityTools-Setup.exe', 'WinUtilityTools-Portable.zip' | ForEach-Object { (Get-FileHash "ausgabe\$_" -Algorithm SHA256).Hash.ToLower() + "  $_`n" }
[IO.File]::WriteAllText((Join-Path $aus 'SHA256.txt'), -join $zeilen, [Text.Encoding]::ASCII)
