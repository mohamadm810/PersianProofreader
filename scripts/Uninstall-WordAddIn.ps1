[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$addinId = 'PersianProofreader.AddIn'
$registryPath = "HKCU:\Software\Microsoft\Office\Word\Addins\$addinId"
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'

if (Get-Process WINWORD -ErrorAction SilentlyContinue) {
    throw 'لطفاً Word را ببندید و سپس حذف را دوباره اجرا کنید.'
}

if (Test-Path $registryPath) { Remove-Item -Path $registryPath -Recurse -Force }
$certificatePath = Join-Path $installDirectory 'PersianProofreader-CI.cer'
if (Test-Path $certificatePath) {
    $certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($certificatePath)
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        $matches = $store.Certificates.Find([System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint,$certificate.Thumbprint,$false)
        foreach ($item in $matches) { $store.Remove($item) }
        $store.Close()
    }
}
if (Test-Path $installDirectory) { Remove-Item -Path $installDirectory -Recurse -Force }
Write-Host 'افزونه ویراستار فارسی حذف شد. VSTO Runtime برای سایر افزونه‌ها باقی می‌ماند.'
