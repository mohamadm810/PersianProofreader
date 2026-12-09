[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$appSource = Join-Path $packageRoot 'app'
$runtimeInstaller = Join-Path $packageRoot 'prerequisites\vstor_redist.exe'
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'
$addinId = 'PersianProofreader.AddIn'
$registryPath = "HKCU:\Software\Microsoft\Office\Word\Addins\$addinId"

function Test-VstoRuntime {
    $paths = @(
        'HKLM:\SOFTWARE\Microsoft\VSTO Runtime Setup\v4R',
        'HKLM:\SOFTWARE\WOW6432Node\Microsoft\VSTO Runtime Setup\v4R'
    )
    foreach ($path in $paths) {
        if (Test-Path $path) {
            $item = Get-ItemProperty -Path $path -ErrorAction SilentlyContinue
            if ($item.Version -or $item.Install -eq 1) { return $true }
        }
    }
    return $false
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
$wordFound = $false
foreach ($candidate in ($wordCandidates | Select-Object -Unique)) {
    if ($candidate -and (Test-Path $candidate)) {
        $wordFound = $true
        break
    }
}
if (!$wordFound) { throw 'Microsoft Word 2021/2019/2016 یا Microsoft 365 نسخه ۶۴بیتی در مسیرهای استاندارد پیدا نشد.' }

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

New-Item -ItemType Directory -Path $installDirectory -Force | Out-Null
Copy-Item -Path (Join-Path $appSource '*') -Destination $installDirectory -Recurse -Force

# The VSTO loader may shadow-load referenced assemblies from a cache directory.
# Install the Hunspell pair into the stable per-user data directory used by ApplicationPaths
# so spelling initialization never depends on Assembly.Location or the VSTO load context.
$dictionarySource = Join-Path $appSource 'data'
$dictionaryRoot = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'PersianProofreader'
$dictionaryFile = Join-Path $dictionarySource 'fa-IR.dic'
$affixFile = Join-Path $dictionarySource 'fa-IR.aff'
if (!(Test-Path $dictionaryFile) -or !(Test-Path $affixFile)) {
    throw 'واژه‌نامه فارسی یا فایل قواعد Hunspell در بسته نصب پیدا نشد.'
}
New-Item -ItemType Directory -Path $dictionaryRoot -Force | Out-Null
Copy-Item -Path $dictionaryFile -Destination (Join-Path $dictionaryRoot 'fa-IR.dic') -Force
Copy-Item -Path $affixFile -Destination (Join-Path $dictionaryRoot 'fa-IR.aff') -Force
if (!(Test-Path (Join-Path $dictionaryRoot 'fa-IR.dic')) -or
    !(Test-Path (Join-Path $dictionaryRoot 'fa-IR.aff'))) {
    throw 'کپی واژه‌نامه فارسی در پوشه داده‌های کاربر تأیید نشد.'
}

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

Write-Host ''
Write-Host 'نصب ویراستار فارسی انجام شد.'
Write-Host 'Word را باز کنید؛ تب «ویراستار فارسی» باید در نوار ابزار ظاهر شود.'
Write-Host 'این نسخه آزمایشی با گواهی موقت CI امضا شده است.'
