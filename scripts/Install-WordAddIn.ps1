[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'WordArchitecture.ps1')
$packageRoot = Split-Path -Parent $PSScriptRoot
$appSource = Join-Path $packageRoot 'app'

# Do not follow junctions or symbolic links supplied by an extracted installer.
# The installer copies this tree into the user's executable add-in directory.
if (!(Test-Path -LiteralPath $appSource -PathType Container)) {
    throw 'پوشه app در بسته نصب وجود ندارد.'
}
$installerPayloadItems = @((Get-Item -LiteralPath $appSource -Force)) + @(Get-ChildItem -LiteralPath $appSource -Force -Recurse)
$installerReparsePoints = @($installerPayloadItems | Where-Object {
    ($_.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0
})
if ($installerReparsePoints.Count -gt 0) {
    throw ("بسته نصب شامل مسیر پیوندی/ناامن است: " + $installerReparsePoints[0].FullName)
}
$runtimeInstaller = Join-Path $packageRoot 'prerequisites\vstor_redist.exe'
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'
$addinId = 'PersianProofreader.AddIn'
$registryPath = "HKCU:\Software\Microsoft\Office\Word\Addins\$addinId"

# A full installer can replace an older NEVISA deployment after explicit confirmation.
$previousInstallDetected = (Test-Path -LiteralPath $installDirectory) -or (Test-Path -LiteralPath $registryPath)

function Test-VstoRuntime {
    # Word is verified as x64 before this check. Read the native 64-bit registry
    # view explicitly; a 32-bit VSTO runtime under WOW6432Node cannot load into
    # 64-bit Word. Office may install the runtime under v4, while the standalone
    # redistributable uses v4R.
    $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
        [Microsoft.Win32.RegistryHive]::LocalMachine,
        [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $redistKey = $baseKey.OpenSubKey('SOFTWARE\Microsoft\VSTO Runtime Setup\v4R')
        $officeKey = $baseKey.OpenSubKey('SOFTWARE\Microsoft\VSTO Runtime Setup\v4')
        try {
            if ($redistKey) {
                $versionText = [string]$redistKey.GetValue('Version', '')
                $version = $null
                if ([version]::TryParse($versionText, [ref]$version) -and $version -ge [version]'10.0.30319') {
                    return $true
                }
            }
            if ($officeKey) {
                $versionText = [string]$officeKey.GetValue('Version', '')
                $version = $null
                if ([version]::TryParse($versionText, [ref]$version) -and $version -ge [version]'10.0.21022') {
                    return $true
                }
            }
            return $false
        }
        finally {
            if ($redistKey) { $redistKey.Dispose() }
            if ($officeKey) { $officeKey.Dispose() }
        }
    }
    finally { $baseKey.Dispose() }
}

if (Get-Process WINWORD -ErrorAction SilentlyContinue) {
    throw 'لطفاً تمام پنجره‌های Microsoft Word را ببندید و نصب را دوباره اجرا کنید.'
}

# Confirm the exact supported host before registering the add-in.
$officeConfig = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Office\ClickToRun\Configuration' -ErrorAction SilentlyContinue
if ($officeConfig.Platform -and $officeConfig.Platform -ne 'x64') {
    throw "این بسته برای Word شصت‌وچهاربیتی است؛ معماری Office فعلی: $($officeConfig.Platform)"
}

# Office 2021 Click-to-Run does not always populate the legacy InstallRoot key.
$wordCandidates = @()
$legacyWordPath = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Office\16.0\Word\InstallRoot' -Name Path -ErrorAction SilentlyContinue).Path
if ($legacyWordPath) { $wordCandidates += (Join-Path $legacyWordPath 'WINWORD.EXE') }
if ($officeConfig.InstallationPath) {
    $wordCandidates += (Join-Path $officeConfig.InstallationPath 'root\Office16\WINWORD.EXE')
    $wordCandidates += (Join-Path $officeConfig.InstallationPath 'Office16\WINWORD.EXE')
    $wordCandidates += (Join-Path $officeConfig.InstallationPath 'WINWORD.EXE')
}
$appPath = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Winword.exe' -ErrorAction SilentlyContinue).'(default)'
if ($appPath) { $wordCandidates += $appPath }
$wordExecutablePath = $null
foreach ($candidate in ($wordCandidates | Select-Object -Unique)) {
    if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        $wordExecutablePath = $candidate
        break
    }
}
if (!$wordExecutablePath) { throw 'Microsoft Word 2021/2019/2016 یا Microsoft 365 نسخه ۶۴بیتی در مسیرهای استاندارد پیدا نشد.' }

$wordArchitecture = Get-PeArchitecture -Path $wordExecutablePath
if ($wordArchitecture -ne 'x64') {
    throw "این بسته فقط با فایل اجرایی Word شصت‌وچهاربیتی سازگار است؛ معماری WINWORD.EXE: $wordArchitecture"
}

$netRelease = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -Name Release -ErrorAction SilentlyContinue).Release
if ($netRelease -lt 528040) { throw '.NET Framework 4.8 یا بالاتر لازم است.' }

if (!(Test-VstoRuntime)) {
    if (!(Test-Path $runtimeInstaller)) { throw 'نصب‌کننده آفلاین VSTO Runtime در بسته پیدا نشد.' }
    Write-Host 'در حال نصب پیش‌نیاز Microsoft VSTO Runtime...'
    $runtimeProcess = Start-Process -FilePath $runtimeInstaller -ArgumentList '/quiet','/norestart' -Verb RunAs -Wait -PassThru
    if ($runtimeProcess.ExitCode -notin @(0, 3010)) {
        throw "نصب VSTO Runtime با کد $($runtimeProcess.ExitCode) متوقف شد."
    }
    if (!(Test-VstoRuntime)) { throw 'پس از اجرای نصب‌کننده، VSTO Runtime شناسایی نشد.' }
}

$certificatePath = Join-Path $appSource 'PersianProofreader-CI.cer'
$manifestSource = Join-Path $appSource 'PersianProofreader.AddIn.vsto'
if (!(Test-Path $certificatePath) -or !(Test-Path $manifestSource)) {
    throw 'فایل گواهی یا مانیفست افزونه در بسته ناقص است.'
}

$activeCertificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($certificatePath)
$ekuRaw = @($activeCertificate.Extensions | Where-Object { $_.Oid.Value -eq '2.5.29.37' }) | Select-Object -First 1
$hasCodeSigningEku = $false
if ($ekuRaw) {
    $codeSigningExtension = [System.Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new(
        $ekuRaw, $ekuRaw.Critical)
    $hasCodeSigningEku = @($codeSigningExtension.EnhancedKeyUsages |
        Where-Object { $_.Value -eq '1.3.6.1.5.5.7.3.3' }).Count -gt 0
}
if ($activeCertificate.Subject -ne 'CN=PersianProofreader CI Build' -or
    $activeCertificate.NotAfter -le (Get-Date) -or $activeCertificate.NotBefore -gt (Get-Date) -or
    !$hasCodeSigningEku) {
    throw 'گواهی موقت امضای افزونه معتبر، منقضی‌نشده یا دارای کاربرد Code Signing نیست.'
}
Add-Type -AssemblyName System.Windows.Forms
$publisherMessage = @"
گواهی این نسخه موقت و خودامضاست و گواهی عمومی ناشر نیست.

ناشر: $($activeCertificate.Subject)
اثر انگشت: $($activeCertificate.Thumbprint)

برای اجرای افزونه، این گواهی در مخزن اعتماد حساب فعلی Windows ثبت می‌شود.
فقط در صورتی ادامه دهید که بسته را از منبع رسمی نویسا دریافت کرده‌اید.

آیا اعتماد و نصب را تأیید می‌کنید؟
"@
$trustChoice = [System.Windows.Forms.MessageBox]::Show(
    $publisherMessage,
    'NEVISA - تأیید ناشر',
    [System.Windows.Forms.MessageBoxButtons]::YesNo,
    [System.Windows.Forms.MessageBoxIcon]::Warning
)
if ($trustChoice -ne [System.Windows.Forms.DialogResult]::Yes) {
    throw 'نصب به درخواست کاربر لغو شد.'
}

if ($previousInstallDetected) {
    $replaceChoice = [System.Windows.Forms.MessageBox]::Show(
        "نسخه قبلی نویسا پیدا شد." + [Environment]::NewLine + [Environment]::NewLine +
        "نسخه قبلی و ثبت آن از Word حذف و نسخه جدید جایگزین می‌شود." + [Environment]::NewLine +
        "واژه‌نامه شخصی و تنظیمات کاربر حفظ می‌شوند." + [Environment]::NewLine + [Environment]::NewLine +
        "ادامه می‌دهید؟",
        'NEVISA - جایگزینی نسخه قبلی',
        [System.Windows.Forms.MessageBoxButtons]::YesNo,
        [System.Windows.Forms.MessageBoxIcon]::Question
    )
    if ($replaceChoice -ne [System.Windows.Forms.DialogResult]::Yes) {
        throw 'جایگزینی نسخه قبلی لغو شد.'
    }
}

$trustedThumbprintsBefore = @{}
foreach ($storeName in @('Root','TrustedPublisher')) {
    $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
    $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadOnly)
    try {
        $trustedThumbprintsBefore[$storeName] = @($store.Certificates | ForEach-Object { $_.Thumbprint })
    }
    finally { $store.Close() }
}

$previousRegistryValues = $null
if (Test-Path -LiteralPath $registryPath) {
    $previousRegistryValues = Get-ItemProperty -LiteralPath $registryPath
}
$backupInstallDirectory = $installDirectory + '.rollback-' + [guid]::NewGuid().ToString('N')
$previousInstallMoved = $false
$installDirectoryCreated = $false
try {
    # Keep a reversible copy of the previous executable deployment until the new
    # add-in is registered and verified. User data is stored elsewhere and untouched.
    if ($previousInstallDetected) {
        if (Test-Path -LiteralPath $registryPath) {
            Remove-Item -LiteralPath $registryPath -Recurse -Force
        }
        if (Test-Path -LiteralPath $installDirectory) {
            Move-Item -LiteralPath $installDirectory -Destination $backupInstallDirectory -ErrorAction Stop
            $previousInstallMoved = $true
        }
    }

    New-Item -ItemType Directory -Path $installDirectory -Force | Out-Null
    $installDirectoryCreated = $true
    Copy-Item -Path (Join-Path $appSource '*') -Destination $installDirectory -Recurse -Force
    
    $certificatePath = Join-Path $installDirectory 'PersianProofreader-CI.cer'
    $manifestPath = Join-Path $installDirectory 'PersianProofreader.AddIn.vsto'
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null
    $manifestUri = ([System.Uri]$manifestPath).AbsoluteUri + '|vstolocal'
    New-Item -Path $registryPath -Force | Out-Null
    New-ItemProperty -Path $registryPath -Name 'Description' -Value 'ویراستار فارسی آفلاین برای Microsoft Word' -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $registryPath -Name 'FriendlyName' -Value 'ویراستار فارسی' -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $registryPath -Name 'LoadBehavior' -Value 3 -PropertyType DWord -Force | Out-Null
    New-ItemProperty -Path $registryPath -Name 'Manifest' -Value $manifestUri -PropertyType String -Force | Out-Null
    New-ItemProperty -Path $registryPath -Name 'CommandLineSafe' -Value 0 -PropertyType DWord -Force | Out-Null
    
    $registered = Get-ItemProperty -Path $registryPath -ErrorAction Stop
    if ($registered.LoadBehavior -ne 3 -or $registered.Manifest -ne $manifestUri) {
        throw 'ثبت افزونه در رجیستری Word تأیید نشد.'
    }

    # Retire stale CI certificates only after the new add-in is fully registered.
    # This cleanup is best-effort and must not turn a successful installation into a partial rollback.
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $storeOpened = $false
        try {
            $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
            $storeOpened = $true
            $staleCertificates = @($store.Certificates | Where-Object {
                $_.Subject -eq 'CN=PersianProofreader CI Build' -and
                $_.Thumbprint -ne $activeCertificate.Thumbprint
            })
            foreach ($staleCertificate in $staleCertificates) { $store.Remove($staleCertificate) }
        }
        catch { Write-Warning ("پاک‌سازی گواهی قدیمی در مخزن " + $storeName + " ناموفق بود: " + $_.Exception.Message) }
        finally { if ($storeOpened) { $store.Close() } }
    }

    
    # The new deployment is now registered. Only now discard the rollback copy.
    if ($previousInstallMoved -and (Test-Path -LiteralPath $backupInstallDirectory)) {
        try { Remove-Item -LiteralPath $backupInstallDirectory -Recurse -Force -ErrorAction Stop }
        catch { Write-Warning ("حذف نسخه پشتیبان موقت ناموفق بود؛ مسیر آن: " + $backupInstallDirectory) }
    }

    Write-Host ''
    Write-Host 'نصب ویراستار فارسی انجام شد.'
    Write-Host 'Word را باز کنید؛ تب «ویراستار فارسی» باید در نوار ابزار ظاهر شود.'
    Write-Host 'گواهی موقت نویسا با تأیید شما در حساب فعلی Windows ثبت شد.'
}
catch {
    $primaryError = $_
    try {
        if (Test-Path -LiteralPath $registryPath) {
            Remove-Item -LiteralPath $registryPath -Recurse -Force -ErrorAction Stop
        }
    }
    catch { Write-Warning ("پاک‌سازی ثبت رجیستری ناموفق بود: " + $_.Exception.Message) }

    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $storeOpened = $false
        try {
            $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
            $storeOpened = $true
            $newCertificates = @($store.Certificates | Where-Object {
                $_.Thumbprint -eq $activeCertificate.Thumbprint -and
                $_.Thumbprint -notin $trustedThumbprintsBefore[$storeName]
            })
            foreach ($certificate in $newCertificates) { $store.Remove($certificate) }
        }
        catch { Write-Warning ("پاک‌سازی گواهی افزوده‌شده در مخزن " + $storeName + " ناموفق بود: " + $_.Exception.Message) }
        finally { if ($storeOpened) { $store.Close() } }
    }

    if ($installDirectoryCreated -and (Test-Path -LiteralPath $installDirectory)) {
        try { Remove-Item -LiteralPath $installDirectory -Recurse -Force -ErrorAction Stop }
        catch { Write-Warning ("پاک‌سازی پوشه نصب ناموفق بود: " + $_.Exception.Message) }
    }

    # Restore the previous executable directory and COM registration on failure.
    if ($previousInstallMoved -and (Test-Path -LiteralPath $backupInstallDirectory)) {
        try {
            if (Test-Path -LiteralPath $installDirectory) {
                Remove-Item -LiteralPath $installDirectory -Recurse -Force -ErrorAction Stop
            }
            Move-Item -LiteralPath $backupInstallDirectory -Destination $installDirectory -ErrorAction Stop
        }
        catch { Write-Warning ("بازگردانی پوشه نسخه قبلی ناموفق بود: " + $_.Exception.Message) }
    }
    if ($null -ne $previousRegistryValues) {
        try {
            New-Item -Path $registryPath -Force | Out-Null
            foreach ($propertyName in @('Description','FriendlyName','LoadBehavior','Manifest','CommandLineSafe')) {
                $propertyValue = $previousRegistryValues.$propertyName
                if ($null -ne $propertyValue) {
                    $propertyType = if ($propertyName -in @('LoadBehavior','CommandLineSafe')) { 'DWord' } else { 'String' }
                    New-ItemProperty -Path $registryPath -Name $propertyName -Value $propertyValue -PropertyType $propertyType -Force | Out-Null
                }
            }
        }
        catch { Write-Warning ("بازگردانی ثبت قبلی Word ناموفق بود: " + $_.Exception.Message) }
    }
    throw $primaryError
}
finally {
    if ($activeCertificate) { $activeCertificate.Dispose() }
}
