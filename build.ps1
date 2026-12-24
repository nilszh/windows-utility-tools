# Baut "Windows Utility Tools.exe" mit dem C#-Compiler, der in Windows enthalten ist.
param([string]$Version = '0.0.0', [switch]$Test)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version muss wie 1.2.3 aussehen: $Version" }
Set-Location $PSScriptRoot
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force ausgabe | Out-Null
@"
using System.Reflection;
[assembly: AssemblyTitle("Windows Utility Tools")]
[assembly: AssemblyProduct("Windows Utility Tools")]
[assembly: AssemblyCopyright("Alle Rechte vorbehalten")]
[assembly: AssemblyVersion("$Version.0")]
[assembly: AssemblyFileVersion("$Version.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
"@ | Set-Content ausgabe\Version.cs -Encoding UTF8
$opt = @('/nologo', '/optimize+', '/warn:4', '/warnaserror+', '/utf8output', '/codepage:65001', "/lib:$fw,$fw\WPF")
$opt += 'System.Xaml', 'WindowsBase', 'PresentationCore', 'PresentationFramework', 'System.Web.Extensions', 'System.Management', 'System.Drawing', 'System.ServiceProcess' | ForEach-Object { "/r:$_.dll" }
$opt += Get-ChildItem daten\*.json | ForEach-Object { "/res:$($_.FullName),$($_.Name)" }
$opt += '/res:src\Stil.xaml,Stil.xaml'
$quellen = @(Get-ChildItem src\*.cs | ForEach-Object FullName) + 'ausgabe\Version.cs'
if ($Test) {
    & "$fw\csc.exe" $opt /target:exe /main:WindowsUtilityTools.Tests '/out:ausgabe\Tests.exe' $quellen tests\Tests.cs
} else {
    & "$fw\csc.exe" $opt /target:winexe /main:WindowsUtilityTools.Programm /win32manifest:src\app.manifest /win32icon:src\app.ico '/out:ausgabe\WindowsUtilityTools.exe' $quellen
}
if ($LASTEXITCODE) { throw 'Kompilieren fehlgeschlagen.' }
