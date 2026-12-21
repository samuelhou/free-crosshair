# Remove the FreeCrosshair Game Bar widget and (optionally) its development certificate.
# Run in an elevated PowerShell window. Use -KeepCertificate to leave the cert trusted.
param([switch]$KeepCertificate)
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

$pkg = Get-AppxPackage -Name 'FreeCrosshair.GameBar' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($pkg) {
    Remove-AppxPackage -Package $pkg.PackageFullName
    Write-Host "已移除小组件包：$($pkg.PackageFullName)"
} else {
    Write-Host '没有找到已安装的 FreeCrosshair.GameBar。'
}

if (-not $KeepCertificate) {
    if (-not $isAdmin) {
        Write-Host '移除本机受信任证书需要管理员权限；本次保留证书。需要清理时请以管理员身份再次运行本脚本。'
    } else {
        $cer = Join-Path $PSScriptRoot 'FreeCrosshair-Dev.cer'
        if (-not (Test-Path -LiteralPath $cer)) { $cer = Join-Path $PSScriptRoot '..\install\FreeCrosshair-Dev.cer' }
        if (Test-Path -LiteralPath $cer) {
            $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($cer)
            foreach ($scope in 'LocalMachine', 'CurrentUser') {
                foreach ($storeName in 'Root', 'TrustedPeople') {
                    try {
                        $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, $scope)
                        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
                        try {
                            $found = $store.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint, $cert.Thumbprint, $false)
                            foreach ($item in $found) { $store.Remove($item) }
                        } finally { $store.Close() }
                    } catch { }
                }
            }
            Write-Host "已从证书存储移除开发证书 $($cert.Thumbprint)。"
        }
    }
}
Write-Host '注意：Remove-AppxPackage 会同时删除小工具本地数据（LocalState / 设置）。如要保留自定义准星图片和设置，请先备份 %LOCALAPPDATA%\Packages\FreeCrosshair.GameBar_yqbrq8sp2smee。'
