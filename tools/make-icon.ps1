param(
    [string]$OutputDir = (Join-Path $PSScriptRoot '..\assets')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$OutputDir = [System.IO.Path]::GetFullPath($OutputDir)
[System.IO.Directory]::CreateDirectory($OutputDir) | Out-Null

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$bgPath = New-RoundedPath 14 14 228 228 50
$bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 12, 17, 24))
$g.FillPath($bgBrush, $bgPath)
$borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 39, 55, 64), 3)
$g.DrawPath($borderPen, $bgPath)

$green = [System.Drawing.Color]::FromArgb(255, 51, 214, 127)
$glow = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(32, 51, 214, 127))
$g.FillEllipse($glow, 38, 38, 180, 180)
$ringPen = New-Object System.Drawing.Pen($green, 20)
$ringPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
$g.DrawEllipse($ringPen, 69, 69, 118, 118)
$dotBrush = New-Object System.Drawing.SolidBrush($green)
$g.FillEllipse($dotBrush, 112, 112, 32, 32)
$coreBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 225, 255, 238))
$g.FillEllipse($coreBrush, 122, 122, 12, 12)

$g.Dispose()
$pngPath = Join-Path $OutputDir 'FreeCrosshair-256.png'
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)

$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $ms.ToArray()
$ms.Dispose()
$bmp.Dispose()

# Modern Windows ICO: 6-byte header, one 16-byte directory entry, PNG payload.
$icoPath = Join-Path $OutputDir 'FreeCrosshair.ico'
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]1)
$bw.Write([byte]0)       # 0 means 256 px
$bw.Write([byte]0)
$bw.Write([byte]0)
$bw.Write([byte]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]32)
$bw.Write([UInt32]$pngBytes.Length)
$bw.Write([UInt32]22)
$bw.Write($pngBytes)
$bw.Flush()
$bw.Dispose()
$fs.Dispose()

Write-Host "Wrote $pngPath and $icoPath"
