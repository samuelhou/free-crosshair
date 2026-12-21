param(
    [switch]$SelfTest
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
$assets = Join-Path $root 'assets'
$dist = Join-Path $root 'dist'
[System.IO.Directory]::CreateDirectory($dist) | Out-Null

$cscCandidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw '找不到 .NET Framework 4.x 的 csc.exe。Windows 10/11 通常自带它；请在“启用或关闭 Windows 功能”中启用 .NET Framework 4.8。'
}

$sources = Get-ChildItem (Join-Path $src '*.cs') | Sort-Object Name | ForEach-Object { $_.FullName }
$outExe = Join-Path $dist 'FreeCrosshair.exe'
$icon = Join-Path $assets 'FreeCrosshair.ico'
$manifest = Join-Path $src 'app.manifest'
$wpfDir = Join-Path (Split-Path $csc) 'WPF'

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/debug-',
    '/codepage:65001',
    '/utf8output',
    '/warn:4',
    "/out:$outExe",
    "/win32manifest:$manifest",
    "/win32icon:$icon",
    "/resource:$icon,FreeCrosshair.ico",
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Xml.dll',
    "/r:$(Join-Path $wpfDir 'UIAutomationClient.dll')",
    "/r:$(Join-Path $wpfDir 'UIAutomationTypes.dll')",
    "/r:$(Join-Path $wpfDir 'WindowsBase.dll')"
) + $sources

Write-Host "Compiling with $csc ..."
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，csc 退出码 $LASTEXITCODE"
}

Copy-Item (Join-Path $src 'FreeCrosshair.exe.config') (Join-Path $dist 'FreeCrosshair.exe.config') -Force
Write-Host "Built $outExe ($((Get-Item $outExe).Length) bytes)"

if ($SelfTest) {
    $report = Join-Path $dist 'self-test.txt'
    Remove-Item -LiteralPath $report -ErrorAction SilentlyContinue
    # A winexe returns to PowerShell immediately, so run the built-in headless check
    # and wait for its result file rather than relying on the process exit code.
    & $outExe '--self-test' $report
    $deadline = (Get-Date).AddSeconds(15)
    while (-not (Test-Path -LiteralPath $report) -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 150
    }
    if (-not (Test-Path -LiteralPath $report)) {
        throw '自检没有在 15 秒内生成报告。'
    }
    $reportText = Get-Content -LiteralPath $report -Raw -Encoding utf8
    Write-Host $reportText
    if ($reportText -notmatch 'RESULT: PASS') {
        throw '自检存在失败项。'
    }
}
