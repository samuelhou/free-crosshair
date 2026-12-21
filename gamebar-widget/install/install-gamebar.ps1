# Install or update the signed FreeCrosshair Game Bar widget for the current user.
# First-time install needs an elevated PowerShell and explicit -TrustCertificate:
#   powershell -ExecutionPolicy Bypass -File .\install-gamebar.ps1 -TrustCertificate
# Updating an already-trusted installation works without the switch.
param([switch]$TrustCertificate)
$ErrorActionPreference = 'Stop'

$here = $PSScriptRoot
$cer = Join-Path $here 'FreeCrosshair-Dev.cer'
$msix = Join-Path $here 'FreeCrosshairGameBar.msix'
if (-not (Test-Path -LiteralPath $cer)) { $cer = Join-Path $here '..\install\FreeCrosshair-Dev.cer' }
if (-not (Test-Path -LiteralPath $msix)) { $msix = Join-Path $here '..\install\FreeCrosshairGameBar.msix' }
if (-not (Test-Path -LiteralPath $msix)) { $msix = Join-Path $here '..\dist\FreeCrosshairGameBar.msix' }
if (-not (Test-Path -LiteralPath $cer)) { throw "找不到证书：$cer" }
if (-not (Test-Path -LiteralPath $msix)) { throw "找不到安装包：$msix" }

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cer)

function Test-TrustedInMachineStore([string]$storeName) {
    $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, 'LocalMachine')
    $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadOnly)
    try {
        $found = $store.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint, $cert.Thumbprint, $false)
        return $found.Count -gt 0
    } finally { $store.Close() }
}
$certTrusted = (Test-TrustedInMachineStore 'Root') -and (Test-TrustedInMachineStore 'TrustedPeople')

if (-not $certTrusted) {
    Write-Warning '本项目的 Game Bar 小组件由自签名开发证书“CN=FreeCrosshair Dev”签名，而不是公共可信 CA。'
    Write-Host '为了安装此小工具，需要把该证书加入本机的 Root 和 TrustedPeople 受信任存储；这意味着本机将信任该证书签名的任何应用。'
    Write-Host "证书指纹：$($cert.Thumbprint)；有效期至 $($cert.NotAfter)。"
    if (-not $TrustCertificate) {
        throw '尚未信任开发证书。若你了解并同意上述信任风险，请以管理员身份重新运行并显式添加 -TrustCertificate。'
    }
    if (-not $isAdmin) {
        throw '信任证书需要管理员权限。请右键 PowerShell 选择“以管理员身份运行”，再运行带 -TrustCertificate 的安装脚本。'
    }
    foreach ($storeName in 'Root', 'TrustedPeople') {
        $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, 'LocalMachine')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $found = $store.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint, $cert.Thumbprint, $false)
            if ($found.Count -eq 0) { $store.Add($cert) }
        } finally { $store.Close() }
    }
    Write-Host "已将 $($cert.Subject) 加入 LocalMachine 的 Root 与 TrustedPeople。"
} elseif ($TrustCertificate) {
    Write-Host '开发证书已受信任，无需重复添加。'
}

$existing = Get-AppxPackage -Name 'FreeCrosshair.GameBar' -ErrorAction SilentlyContinue | Select-Object -First 1
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($msix)
try {
    $entry = $zip.GetEntry('AppxManifest.xml')
    $reader = New-Object System.IO.StreamReader($entry.Open())
    try { [xml]$manifestXml = $reader.ReadToEnd() } finally { $reader.Dispose() }
} finally { $zip.Dispose() }
$msixVersion = [version]$manifestXml.Package.Identity.Version
if ($existing -and ([version]$existing.Version) -eq $msixVersion) {
    Write-Host "已安装相同版本 $($existing.Version)，无需重复安装。若需修复签名，请先运行 uninstall-gamebar.ps1（会删本地数据）再重新安装。"
    return
}
try {
    if ($existing) {
        Write-Host "检测到已安装版本 $($existing.Version)；将安装/更新为本次 MSIX 版本（用户本地数据由系统保留）。"
    }
    # ForceUpdateFromAnyVersion makes the script useful for upgrades instead of skipping
    # any existing installation (as the old script did).
    Add-AppxPackage -Path $msix -ForceApplicationShutdown -ForceUpdateFromAnyVersion
    Write-Host '安装/更新完成。'
} catch {
    throw "安装或更新失败。若当前不是管理员，请以管理员身份重试。$($_.Exception.Message)"
}
Write-Host '使用：按 Win+G → 小组件菜单 → “自由准星 FreeCrosshair”。'
Write-Host '固定：点小组件标题栏的图钉。固定后建议在 Game Bar 的小组件设置中打开“点击穿透”。'
Write-Host '卸载：以管理员身份运行同目录的 uninstall-gamebar.ps1（可加 -KeepCertificate 保留开发证书）。'
