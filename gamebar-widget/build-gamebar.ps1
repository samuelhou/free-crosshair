param(
    [string]$DotNet = 'dotnet',
    [string]$MakeAppx = '',
    [string]$OsslSignCode = '',
    [string]$CertificatePfx = '',
    [string]$CertificatePassword = '',
    [string]$TimestampServer = 'http://timestamp.digicert.com',
    [switch]$SkipRestore
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

function Resolve-CommandPath([string]$value, [string]$friendlyName) {
    if ($value -and (Test-Path -LiteralPath $value)) { return (Resolve-Path -LiteralPath $value).Path }
    $cmd = Get-Command $value -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd) { return $cmd.Source }
    throw "找不到 $friendlyName：$value"
}

$DotNet = Resolve-CommandPath $DotNet '.NET 9 SDK 的 dotnet.exe（需先安装 .NET 9 SDK）'
if (-not $MakeAppx) {
    $candidates = Get-ChildItem (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin') -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\x64\\' } | Sort-Object FullName -Descending
    $MakeAppx = $candidates | Select-Object -First 1 -ExpandProperty FullName
}
$MakeAppx = Resolve-CommandPath $MakeAppx 'MakeAppx.exe（Windows SDK / Microsoft.Windows.SDK.BuildTools）'
if (-not $OsslSignCode) {
    $OsslSignCode = (Get-Command osslsigncode.exe -ErrorAction SilentlyContinue | Select-Object -First 1).Source
}
$OsslSignCode = Resolve-CommandPath $OsslSignCode 'osslsigncode.exe（https://github.com/mtrojnar/osslsigncode/releases）'
$CertificatePfx = Resolve-CommandPath $CertificatePfx '签名用 PFX 证书（-CertificatePfx）'

Push-Location $root
try {
    if (-not $SkipRestore) {
        & $DotNet restore -p:Platform=x64
        if ($LASTEXITCODE -ne 0) { throw 'dotnet restore 失败' }
    }
    & $DotNet build -c Release -p:Platform=x64 --no-restore -v:minimal
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build 失败' }
} finally {
    Pop-Location
}

$bin = Join-Path $root 'bin\x64\Release\net9.0-windows10.0.26100.0\win-x64'
$layout = Join-Path $root 'build\layout'
$thirdParty = Join-Path $root '..\third_party'
if (-not (Test-Path -LiteralPath $thirdParty)) { throw '找不到 third_party 许可目录（应与 gamebar-widget 同级的仓库根目录中找到）' }
if (Test-Path -LiteralPath $layout) { Remove-Item -LiteralPath $layout -Recurse -Force }
New-Item -ItemType Directory -Force -Path $layout | Out-Null
Copy-Item (Join-Path $bin '*') $layout -Recurse -Force
Copy-Item (Join-Path $root 'Package.appxmanifest') (Join-Path $layout 'AppxManifest.xml') -Force
Copy-Item -LiteralPath $thirdParty -Destination (Join-Path $layout 'THIRD-PARTY-NOTICES') -Recurse -Force
# GbrtClient.dll is NOT required: the Game Bar SDK native DLL only uses
# "GbrtClient.dll" as its export-module name. The earlier 0x8007007E activation
# error was caused by the missing VCLibs framework dependencies (see the
# PackageDependency entries in Package.appxmanifest). Keep those VCLibs deps.
Get-ChildItem $layout -Recurse -Filter '*.pdb' | Remove-Item -Force

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$unsigned = Join-Path $dist 'FreeCrosshairGameBar.unsigned.msix'
$signed = Join-Path $dist 'FreeCrosshairGameBar.msix'
Remove-Item -LiteralPath $signed -ErrorAction SilentlyContinue
& $MakeAppx pack /d $layout /p $unsigned /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx 打包失败' }
$signArgs = @('sign', '-pkcs12', $CertificatePfx, '-pass', $CertificatePassword, '-in', $unsigned, '-out', $signed)
if ($TimestampServer) { $signArgs += @('-ts', $TimestampServer) }
& $OsslSignCode @signArgs
if ($LASTEXITCODE -ne 0) { throw 'osslsigncode 签名失败' }
Remove-Item -LiteralPath $unsigned -ErrorAction SilentlyContinue
Write-Host "已生成 $signed"
Write-Host '接下来首次安装用 install\install-gamebar.ps1 -TrustCertificate（管理员）；证书已受信任时可直接运行更新。'
