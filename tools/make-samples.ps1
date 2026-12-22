param(
    [string]$OutputDir = (Join-Path $PSScriptRoot '..\samples')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$OutputDir = [System.IO.Path]::GetFullPath($OutputDir)
[System.IO.Directory]::CreateDirectory($OutputDir) | Out-Null

function New-Canvas([int]$w, [int]$h) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    $g.Clear([System.Drawing.Color]::Transparent)
    return @($bmp, $g)
}

function Add-Outline([System.Drawing.Bitmap]$src, [int]$outlineAlpha = 215) {
    $w = $src.Width
    $h = $src.Height
    $out = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $out.SetResolution(96, 96)
    for ($y = 0; $y -lt $h; $y++) {
        for ($x = 0; $x -lt $w; $x++) {
            $maxN = 0.0
            for ($dy = -1; $dy -le 1; $dy++) {
                for ($dx = -1; $dx -le 1; $dx++) {
                    if ($dx -eq 0 -and $dy -eq 0) { continue }
                    $nx = $x + $dx
                    $ny = $y + $dy
                    if ($nx -lt 0 -or $ny -lt 0 -or $nx -ge $w -or $ny -ge $h) { continue }
                    $weight = if ($dx -eq 0 -or $dy -eq 0) { 1.0 } else { 0.72 }
                    $na = $src.GetPixel($nx, $ny).A * $weight
                    if ($na -gt $maxN) { $maxN = $na }
                }
            }
            if ($maxN -gt 10) {
                $a = [Math]::Min(255, [int][Math]::Round(($maxN / 255.0) * $outlineAlpha))
                $out.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($a, 10, 10, 12))
            }
        }
    }
    $g = [System.Drawing.Graphics]::FromImage($out)
    $g.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceOver
    $g.DrawImageUnscaled($src, 0, 0)
    $g.Dispose()
    return $out
}

function Save-Outlined($canvas, [string]$name, [int]$outlineAlpha = 215) {
    $bmp = $canvas[0]
    $g = $canvas[1]
    $g.Dispose()
    $final = Add-Outline $bmp $outlineAlpha
    $bmp.Dispose()
    $path = Join-Path $OutputDir $name
    $final.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $final.Dispose()
    Write-Host "Wrote $path"
}

$ivory = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 248, 248, 250))
$emerald = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 110, 255, 198))
$amberColor = [System.Drawing.Color]::FromArgb(255, 247, 198, 92)
$ivoryColor = [System.Drawing.Color]::FromArgb(255, 248, 248, 250)

# 1. cross-dot-24.png — Competition dot + gap cross (even 24x24, perfectly centered on standard displays)
$c = New-Canvas 24 24
$c[1].FillRectangle($ivory, 11, 11, 2, 2)
$c[1].FillRectangle($ivory, 2, 11, 5, 2)
$c[1].FillRectangle($ivory, 17, 11, 5, 2)
$c[1].FillRectangle($ivory, 11, 2, 2, 5)
$c[1].FillRectangle($ivory, 11, 17, 2, 5)
Save-Outlined $c 'cross-dot-24.png' 210

# 2. cross-16.png — Minimal emerald hollow gap cross (even 16x16)
$c = New-Canvas 16 16
$c[1].FillRectangle($emerald, 1, 7, 4, 2)
$c[1].FillRectangle($emerald, 11, 7, 4, 2)
$c[1].FillRectangle($emerald, 7, 1, 2, 4)
$c[1].FillRectangle($emerald, 7, 11, 2, 4)
Save-Outlined $c 'cross-16.png' 220

# 3. dot-8.png — Precision micro dot (even 8x8)
$c = New-Canvas 8 8
$c[1].FillRectangle($ivory, 3, 3, 2, 2)
Save-Outlined $c 'dot-8.png' 225

# 4. t-sight-20.png — Open-top tactical T-sight (even 20x20)
$c = New-Canvas 20 20
$c[1].FillRectangle($ivory, 9, 9, 2, 2)
$c[1].FillRectangle($ivory, 2, 9, 4, 2)
$c[1].FillRectangle($ivory, 14, 9, 4, 2)
$c[1].FillRectangle($ivory, 9, 14, 2, 4)
Save-Outlined $c 't-sight-20.png' 215

# 5. chevron-24.png — Sharp symmetric amber chevron (even 24x24)
$c = New-Canvas 24 24
$c[1].SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$pen = New-Object System.Drawing.Pen($amberColor, 1.85)
$pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$c[1].DrawLines($pen, [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(4.8, 15.7)),
    (New-Object System.Drawing.PointF(12.0, 9.5)),
    (New-Object System.Drawing.PointF(19.2, 15.7))
))
$pen.Dispose()
Save-Outlined $c 'chevron-24.png' 220

# 6. circle-28.png — Minimal holo ring with cardinal breaks + center dot (even 28x28)
$c = New-Canvas 28 28
$c[1].SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$ringPen = New-Object System.Drawing.Pen($ivoryColor, 1.5)
foreach ($start in 10, 100, 190, 280) {
    $c[1].DrawArc($ringPen, 4.8, 4.8, 18.4, 18.4, $start, 70)
}
$ringPen.Dispose()
$c[1].SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::None
$c[1].FillRectangle($ivory, 13, 13, 2, 2)
Save-Outlined $c 'circle-28.png' 165

$ivory.Dispose()
$emerald.Dispose()
