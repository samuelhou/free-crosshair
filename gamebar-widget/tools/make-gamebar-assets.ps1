param(
    [string]$Root = (Join-Path $PSScriptRoot '..')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$Root = [System.IO.Path]::GetFullPath($Root)
$assets = Join-Path $Root 'Assets'
$gameBarIcons = Join-Path $Root 'GameBar\Icons'
[System.IO.Directory]::CreateDirectory($assets) | Out-Null
[System.IO.Directory]::CreateDirectory($gameBarIcons) | Out-Null

$appIconPath = Join-Path $Root '..\assets\FreeCrosshair-256.png'
$appIcon = [System.Drawing.Image]::FromFile($appIconPath)
$bgColor = [System.Drawing.Color]::FromArgb(255, 10, 10, 12)
$accent = [System.Drawing.Color]::FromArgb(255, 244, 244, 245)

function New-DarkTile([int]$w, [int]$h, [string]$name, [double]$iconFraction = 0.72) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear($bgColor)
    $side = [Math]::Min($w, $h) * $iconFraction
    $x = ($w - $side) / 2
    $y = ($h - $side) / 2
    $g.DrawImage($appIcon, [single]$x, [single]$y, [single]$side, [single]$side)
    $g.Dispose()
    $bmp.Save((Join-Path $assets $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

New-DarkTile 44 44 'Square44x44Logo.png' 0.82
New-DarkTile 150 150 'Square150x150Logo.png' 0.72
New-DarkTile 71 71 'SmallTile.png' 0.80
New-DarkTile 310 310 'LargeTile.png' 0.68
New-DarkTile 310 150 'Wide310x150Logo.png' 0.62
New-DarkTile 50 50 'StoreLogo.png' 0.82
New-DarkTile 620 300 'SplashScreen.png' 0.82

function New-WidgetIcon([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $bmp.SetResolution(96, 96)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $margin = [single]([Math]::Max(1.0, $size * 0.095))
    $stroke = [single][Math]::Max(1.25, $size * 0.105)
    $pen = New-Object System.Drawing.Pen($accent, $stroke)
    $g.DrawEllipse($pen, $margin + $stroke / 2, $margin + $stroke / 2, $size - 2 * $margin - $stroke, $size - 2 * $margin - $stroke)
    $dotSize = [single]($size * 0.20)
    $dot = New-Object System.Drawing.SolidBrush($accent)
    $g.FillEllipse($dot, ($size - $dotSize) / 2, ($size - $dotSize) / 2, $dotSize, $dotSize)
    $pen.Dispose(); $dot.Dispose(); $g.Dispose()
    $bmp.Save((Join-Path $gameBarIcons ("icon.targetsize-{0}.png" -f $size)), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

foreach ($size in 16, 20, 24, 32, 44, 256) { New-WidgetIcon $size }

# A usable built-in reticle so the widget is never an empty box on first launch.
Copy-Item (Join-Path $Root '..\samples\cross-dot-24.png') (Join-Path $assets 'DefaultCrosshair.png') -Force
$appIcon.Dispose()
Write-Host "Game Bar assets written to $assets and $gameBarIcons"
