<#
.SYNOPSIS
  Regenerates the app icon (src\ClockMeter\Assets\app.ico) and the installer wizard images (installer\*.bmp).
.EXAMPLE
  .\scripts\generate-icons.ps1
#>
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent

# Draws the clock face into a square of $size pixels.
function Draw-Clock([System.Drawing.Graphics]$g, [float]$x, [float]$y, [float]$size) {
    $g.SmoothingMode = 'AntiAlias'
    $m = $size * 0.04; $d = $size - 2 * $m
    $face = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.RectangleF]::new($x, $y, $size, $size)), ([System.Drawing.Color]::FromArgb(255, 43, 74, 111)), ([System.Drawing.Color]::FromArgb(255, 16, 24, 40)), 60
    $g.FillEllipse($face, $x + $m, $y + $m, $d, $d)
    $rimW = [Math]::Max(1.5, $size * 0.07)
    $rim = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 0, 229, 255)), $rimW
    $g.DrawEllipse($rim, $x + $m + $rimW / 2, $y + $m + $rimW / 2, $d - $rimW, $d - $rimW)
    $cx = $x + $size / 2; $cy = $y + $size / 2
    if ($size -ge 40) {
        $tick = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(200, 255, 152, 0)), ([Math]::Max(1, $size * 0.025))
        for ($i = 0; $i -lt 12; $i++) {
            $a = $i * [Math]::PI / 6; $r1 = $size * 0.36; $r2 = $size * ($(if ($i % 3 -eq 0) { 0.29 } else { 0.32 }))
            $g.DrawLine($tick, $cx + [Math]::Sin($a) * $r1, $cy - [Math]::Cos($a) * $r1, $cx + [Math]::Sin($a) * $r2, $cy - [Math]::Cos($a) * $r2)
        }
    }
    $hw = [Math]::Max(1.5, $size * 0.08)
    $hand = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $hw
    $hand.StartCap = 'Round'; $hand.EndCap = 'Round'
    $g.DrawLine($hand, $cx, $cy, $cx, $cy - $size * 0.27)                      # minute hand
    $g.DrawLine($hand, $cx, $cy, $cx + $size * 0.17, $cy + $size * 0.10)        # hour hand
}

function New-ClockBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear([System.Drawing.Color]::Transparent)
    Draw-Clock $g 0 0 $size; $g.Dispose(); return $bmp
}

# ---- app.ico: PNG-encoded entries at several sizes ----
$sizes = 16, 24, 32, 48, 64, 128, 256
# Sizes below 256 use classic bitmap (DIB) entries, which every Windows API reads; 256 uses PNG.
function Get-IconImage([int]$s) {
    $b = New-ClockBitmap $s
    if ($s -ge 256) { $ms = New-Object System.IO.MemoryStream; $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); return ,$ms.ToArray() }
    $ms = New-Object System.IO.MemoryStream; $bw = New-Object System.IO.BinaryWriter $ms
    $bw.Write([uint32]40); $bw.Write([int32]$s); $bw.Write([int32]($s * 2)); $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]0); $bw.Write([uint32]0); $bw.Write([int32]0); $bw.Write([int32]0); $bw.Write([uint32]0); $bw.Write([uint32]0)
    for ($y = $s - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $s; $x++) {
        $c = $b.GetPixel($x, $y); $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A) } }
    $maskRow = [int]([Math]::Ceiling($s / 32.0) * 4)
    $bw.Write([byte[]]::new($maskRow * $s))          # AND mask: all zero, alpha channel does the work
    $b.Dispose(); return ,$ms.ToArray()
}
$pngs = foreach ($s in $sizes) { ,(Get-IconImage $s) }
$out = New-Object System.IO.MemoryStream; $w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
New-Item -ItemType Directory -Force (Join-Path $root "src\ClockMeter\Assets") | Out-Null
[System.IO.File]::WriteAllBytes((Join-Path $root "src\ClockMeter\Assets\app.ico"), $out.ToArray())

# ---- Installer wizard images (BMP, several DPI scales) ----
function Save-Bmp($bmp, $path) { $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Bmp); $bmp.Dispose() }
$inst = Join-Path $root "installer"
foreach ($s in 55, 64, 80, 110) {          # top-right image of the inner pages
    $b = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($b); $g.Clear([System.Drawing.Color]::White)
    Draw-Clock $g 0 0 $s; $g.Dispose(); Save-Bmp $b (Join-Path $inst "wizard-small-$s.bmp")
}
foreach ($sc in @(@(164, 314), @(192, 386), @(246, 459), @(328, 628))) {   # welcome / finish page image
    $wd = $sc[0]; $ht = $sc[1]
    $b = New-Object System.Drawing.Bitmap $wd, $ht, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g = [System.Drawing.Graphics]::FromImage($b)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Rectangle]::new(0, 0, $wd, $ht)), ([System.Drawing.Color]::FromArgb(255, 43, 74, 111)), ([System.Drawing.Color]::FromArgb(255, 14, 22, 36)), 70
    $g.FillRectangle($bg, 0, 0, $wd, $ht)
    $cs = [int]($wd * 0.72); Draw-Clock $g (($wd - $cs) / 2) ($ht * 0.18) $cs
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $f = New-Object System.Drawing.Font 'Segoe UI Semibold', ($wd * 0.095), ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
    $sf = New-Object System.Drawing.StringFormat; $sf.Alignment = 'Center'
    $g.DrawString("ClockMeter", $f, [System.Drawing.Brushes]::White, [System.Drawing.RectangleF]::new(0, $ht * 0.18 + $cs + $ht * 0.05, $wd, $ht * 0.2), $sf)
    $g.Dispose(); Save-Bmp $b (Join-Path $inst "wizard-large-$wd.bmp")
}
Write-Host "Generated src\ClockMeter\Assets\app.ico and installer\wizard-*.bmp"
