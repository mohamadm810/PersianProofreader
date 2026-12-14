[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$addinId = 'PersianProofreader.AddIn'
$registryPath = "HKCU:\Software\Microsoft\Office\Word\Addins\$addinId"
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'

if (Get-Process WINWORD -ErrorAction SilentlyContinue) {
    throw 'لطفاً Word را ببندید و سپس حذف را دوباره اجرا کنید.'
}

# Remove only the exact CI certificate shipped with this installation. A subject
# name is not a unique certificate identity; deleting by subject could remove a
# separately issued certificate that happens to use the same display name.
$installedCertificateThumbprint = $null
$installedCertificatePath = Join-Path $installDirectory 'PersianProofreader-CI.cer'
if (Test-Path -LiteralPath $installedCertificatePath -PathType Leaf) {
    try {
        $installedCertificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($installedCertificatePath)
        $installedCertificateThumbprint = $installedCertificate.Thumbprint
    }
    catch {
        Write-Warning 'گواهی نصب‌شده قابل‌خواندن نیست؛ برای جلوگیری از حذف گواهی اشتباه، گواهی‌های مخزن دست‌نخورده باقی می‌مانند.'
    }
}

if (Test-Path $registryPath) { Remove-Item -Path $registryPath -Recurse -Force }
if ($installedCertificateThumbprint) {
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $matchingCertificates = @($store.Certificates | Where-Object {
                $_.Thumbprint -eq $installedCertificateThumbprint
            })
            foreach ($certificate in $matchingCertificates) {
                $store.Remove($certificate)
            }
        }
        finally { $store.Close() }
    }
}
if (Test-Path $installDirectory) { Remove-Item -Path $installDirectory -Recurse -Force }
Write-Host 'افزونه ویراستار فارسی حذف شد. VSTO Runtime برای سایر افزونه‌ها باقی می‌ماند.'
