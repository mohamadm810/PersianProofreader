[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false) } catch {}
$addinId = 'PersianProofreader.AddIn'
$registryPath = "HKCU:\Software\Microsoft\Office\Word\Addins\$addinId"
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'

if (Get-Process WINWORD -ErrorAction SilentlyContinue) {
    throw 'لطفاً Word را ببندید و سپس حذف را دوباره اجرا کنید.'
}

if (Test-Path $registryPath) { Remove-Item -Path $registryPath -Recurse -Force }
foreach ($storeName in @('Root','TrustedPublisher')) {
    $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
    $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
    try {
        $projectCertificates = @($store.Certificates | Where-Object {
            $_.Subject -eq 'CN=PersianProofreader CI Build'
        })
        foreach ($certificate in $projectCertificates) {
            $store.Remove($certificate)
        }
    }
    finally { $store.Close() }
}
if (Test-Path $installDirectory) { Remove-Item -Path $installDirectory -Recurse -Force }
Write-Host 'افزونه نویسا حذف شد. VSTO Runtime برای سایر افزونه‌ها باقی می‌ماند.'
