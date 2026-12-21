param(
    [string]$DotNet = 'dotnet',
    [string]$MakeAppx = '',
    [string]$OsslSignCode = '',
    [string]$CertificatePfx = '',
    [string]$CertificatePassword = '',
    [string]$GbrtClient = '',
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

if (-not $GbrtClient) {
    # The SDK API DLL imports GbrtClient.dll. It is not in the Game Bar SDK NuGet
    # package, but Edge Game Assist (installed on this machine) ships that runtime
    # under the API DLL's file name. Its OriginalFilename is GbrtClient.dll.
    $ga = Get-AppxPackage -Name 'Microsoft.Edge.GameAssist' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($ga) {
        $candidate = Join-Path $ga.InstallLocation 'Microsoft.Gaming.XboxGameBar.dll'
        if (Test-Path -LiteralPath $candidate) {
            $vi = (Get-Item -LiteralPath $candidate).VersionInfo
            if ($vi.OriginalFilename -eq 'GbrtClient.dll') { $GbrtClient = $candidate }
        }
    }
}
if (-not $GbrtClient) {
    $local = Join-Path $root 'runtime\GbrtClient.dll'
    if (Test-Path -LiteralPath $local) { $GbrtClient = $local }
}
$GbrtClient = Resolve-CommandPath $GbrtClient 'GbrtClient.dll（可用 -GbrtClient 指定；本机 Edge Game Assist 中通常自带）'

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
if (Test-Path -LiteralPath $layout) { Remove-Item -LiteralPath $layout -Recurse -Force }
New-Item -ItemType Directory -Force -Path $layout | Out-Null
Copy-Item (Join-Path $bin '*') $layout -Recurse -Force
Copy-Item (Join-Path $root 'Package.appxmanifest') (Join-Path $layout 'AppxManifest.xml') -Force
Copy-Item -LiteralPath $GbrtClient (Join-Path $layout 'GbrtClient.dll') -Force
Get-ChildItem $layout -Recurse -Filter '*.pdb' | Remove-Item -Force

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$unsigned = Join-Path $dist 'FreeCrosshairGameBar.unsigned.msix'
$signed = Join-Path $dist 'FreeCrosshairGameBar.msix'
Remove-Item -LiteralPath $signed -ErrorAction SilentlyContinue
& $MakeAppx pack /d $layout /p $unsigned /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx 打包失败' }
& $OsslSignCode sign -pkcs12 $CertificatePfx -pass $CertificatePassword -in $unsigned -out $signed
if ($LASTEXITCODE -ne 0) { throw 'osslsigncode 签名失败' }
Remove-Item -LiteralPath $unsigned -ErrorAction SilentlyContinue
Write-Host "已生成 $signed"
Write-Host '接下来用 install\install-gamebar.ps1（管理员）信任证书并安装。'
