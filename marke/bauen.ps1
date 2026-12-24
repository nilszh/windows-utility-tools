# Zeichnet marke\wut.png und src\app.ico aus marke\wut.svg. Aufruf: powershell -ExecutionPolicy Bypass -File marke\bauen.ps1
param([string]$Einzeln) # optionaler Ordner für die einzelnen Icon-Größen
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase
$wurzel = Split-Path $PSScriptRoot
$pfade = @(([xml](Get-Content "$PSScriptRoot\wut.svg" -Raw -Encoding UTF8)).svg.path)
# 24 px geht nicht glatt im 16er-Raster auf und hat deshalb eigene Pfade auf ganzen Pixeln.
$pfade24 = @(([xml]'<svg><path fill="#15181d" d="M3 0H21L24 3V21L21 24H3L0 21V3Z"/><path fill="#2dd4bf" d="M8 5H16V8H14V17H10V8H8Z"/><path fill="none" stroke="#edf0f3" stroke-width="3" d="M5.5 5V15.5L7.5 17.5H10L12 15.5L14 17.5H16.5L18.5 15.5V5"/></svg>').svg.path)

function Get-Png([int]$g) {
    $farbe = { param($s) if ($s -and $s -ne 'none') { New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($s)) } }
    $v = New-Object Windows.Media.DrawingVisual
    $z = $v.RenderOpen()
    if ($g -eq 24) { $raster = 24; $liste = $pfade24 } else { $raster = 16; $liste = $pfade }
    $z.PushTransform((New-Object Windows.Media.ScaleTransform ($g / $raster), ($g / $raster)))
    foreach ($p in $liste) {
        $stift = $null
        if ($p.stroke) { $stift = New-Object Windows.Media.Pen (& $farbe $p.stroke), ([double]$p.'stroke-width') }
        $z.DrawGeometry((& $farbe $p.fill), $stift, [Windows.Media.Geometry]::Parse($p.d))
    }
    $z.Close()
    $b = New-Object Windows.Media.Imaging.RenderTargetBitmap $g, $g, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $b.Render($v)
    $e = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($b))
    $m = New-Object IO.MemoryStream
    $e.Save($m)
    , $m.ToArray()
}

[IO.File]::WriteAllBytes("$PSScriptRoot\wut.png", (Get-Png 512))

$groessen = 16, 24, 32, 48, 256
$bilder = @($groessen | ForEach-Object { , (Get-Png $_) })
$m = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $m
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$groessen.Count)
$ort = 6 + 16 * $groessen.Count
for ($i = 0; $i -lt $groessen.Count; $i++) {
    $s = [byte]($groessen[$i] % 256) # 0 steht für 256
    $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$bilder[$i].Length); $w.Write([uint32]$ort)
    $ort += $bilder[$i].Length
}
foreach ($b in $bilder) { $w.Write($b) }
[IO.File]::WriteAllBytes("$wurzel\src\app.ico", $m.ToArray())

if ($Einzeln) {
    New-Item -ItemType Directory -Force $Einzeln | Out-Null
    for ($i = 0; $i -lt $groessen.Count; $i++) { [IO.File]::WriteAllBytes((Join-Path $Einzeln "icon-$($groessen[$i]).png"), $bilder[$i]) }
}
