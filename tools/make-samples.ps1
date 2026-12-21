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
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    return @($bmp, $g)
}

function Save-Canvas($canvas, [string]$name) {
    $bmp = $canvas[0]
    $g = $canvas[1]
    $g.Dispose()
    $path = Join-Path $OutputDir $name
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "Wrote $path"
}

# 1. The classic green ring, 17 px native. If forced to 100x100 it becomes a huge blurry blob.
$c = New-Canvas 17 17
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 42, 255, 70), 2)
$c[1].DrawEllipse($pen, 1.5, 1.5, 14, 14)
$dot = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 42, 255, 70))
$c[1].FillEllipse($dot, 7, 7, 3, 3)
$pen.Dispose(); $dot.Dispose()
Save-Canvas $c 'ring-17.png'

# 2. A larger cyan ring with a dark keyline for use on bright scenes.
$c = New-Canvas 65 65
$shadow = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(150, 0, 0, 0), 8)
$c[1].DrawEllipse($shadow, 8, 8, 49, 49)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 255, 209, 102), 4)
$c[1].DrawEllipse($pen, 8, 8, 49, 49)
$dot = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 209, 102))
$c[1].FillEllipse($dot, 29.5, 29.5, 6, 6)
$shadow.Dispose(); $pen.Dispose(); $dot.Dispose()
Save-Canvas $c 'ring-65-gold.png'

# 3. A 33 px four-line cross with a gap in the middle.
$c = New-Canvas 33 33
$shadow = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 0, 0, 0), 5)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 89, 237, 255), 2)
foreach ($draw in @($shadow, $pen)) {
    $c[1].DrawLine($draw, 16.5, 2, 16.5, 12)
    $c[1].DrawLine($draw, 16.5, 21, 16.5, 31)
    $c[1].DrawLine($draw, 2, 16.5, 12, 16.5)
    $c[1].DrawLine($draw, 21, 16.5, 31, 16.5)
}
$shadow.Dispose(); $pen.Dispose()
Save-Canvas $c 'cross-33.png'

# 4. A deliberately pixel-sharp 5x5 red dot.
$c = New-Canvas 5 5
$red = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 64, 64))
foreach ($p in @(@(2,0), @(1,1), @(2,1), @(3,1), @(1,2), @(2,2), @(3,2), @(1,3), @(2,3), @(3,3), @(2,4))) {
    $c[1].FillRectangle($red, [int]$p[0], [int]$p[1], 1, 1)
}
$red.Dispose()
Save-Canvas $c 'pixel-dot-5.png'

# 5. A non-square 128x64 chevron: shows why independent width/height matters.
$c = New-Canvas 128 64
$shadow = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(150, 0, 0, 0), 6)
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 245, 250, 255), 2.5)
foreach ($draw in @($shadow, $pen)) {
    $c[1].DrawLines($draw, [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF(8, 51)),
        (New-Object System.Drawing.PointF(64, 10)),
        (New-Object System.Drawing.PointF(120, 51))
    ))
}
$shadow.Dispose(); $pen.Dispose()
Save-Canvas $c 'chevron-128x64.png'

# 6. A compact green T-shaped reticle with transparent canvas.
$c = New-Canvas 24 24
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 128, 255, 94), 2)
$c[1].DrawLine($pen, 3, 6, 21, 6)
$c[1].DrawLine($pen, 12, 6, 12, 21)
$dot = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 128, 255, 94))
$c[1].FillRectangle($dot, 11, 5, 2, 2)
$pen.Dispose(); $dot.Dispose()
Save-Canvas $c 'reticle-24.png'
