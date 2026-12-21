# Install the signed FreeCrosshair Game Bar widget for the current user.
# Run in an elevated PowerShell window (the certificate trust stores are machine-wide).
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw '请右键“以管理员身份运行”本脚本；它需要把开发证书加入本机受信任存储，然后安装小组件。'
}

$here = $PSScriptRoot
$cer = Join-Path $here 'FreeCrosshair-Dev.cer'
$msix = Join-Path $here 'FreeCrosshairGameBar.msix'
if (-not (Test-Path -LiteralPath $cer)) { $cer = Join-Path $here '..\install\FreeCrosshair-Dev.cer' }
if (-not (Test-Path -LiteralPath $msix)) { $msix = Join-Path $here '..\install\FreeCrosshairGameBar.msix' }
if (-not (Test-Path -LiteralPath $msix)) { $msix = Join-Path $here '..\dist\FreeCrosshairGameBar.msix' }
if (-not (Test-Path -LiteralPath $cer)) { throw "找不到证书：$cer" }
if (-not (Test-Path -LiteralPath $msix)) { throw "找不到安装包：$msix" }

$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cer)
foreach ($storeName in 'Root', 'TrustedPeople') {
    $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, 'LocalMachine')
    $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
    try {
        $found = $store.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint, $cert.Thumbprint, $false)
        if ($found.Count -eq 0) { $store.Add($cert) }
    } finally { $store.Close() }
}

$existing = Get-AppxPackage -Name 'FreeCrosshair.GameBar' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($existing) {
    Write-Host "已安装 FreeCrosshair.GameBar $($existing.Version)；跳过重复安装。"
} else {
    Add-AppxPackage -Path $msix -ForceApplicationShutdown
    Write-Host '安装完成。'
}
Write-Host '使用：按 Win+G → 小组件菜单 → “自由准星 FreeCrosshair”。'
Write-Host '固定：点小组件标题栏的图钉。固定后建议在 Game Bar 的小组件设置中打开“点击穿透”。'
Write-Host '卸载：以管理员身份运行同目录的 uninstall-gamebar.ps1。'
