[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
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
$wordRoots = @(
    'HKLM:\SOFTWARE\Microsoft\Office\16.0\Word\InstallRoot',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Office\16.0\Word\InstallRoot'
)
$wordFound = $false
foreach ($root in $wordRoots) {
    $path = (Get-ItemProperty -Path $root -Name Path -ErrorAction SilentlyContinue).Path
    if ($path -and (Test-Path (Join-Path $path 'WINWORD.EXE'))) {
        $wordFound = $true
        break
    }
}
if (!$wordFound) { throw 'Microsoft Word 2021/2019/2016 یا Microsoft 365 در مسیر استاندارد پیدا نشد.' }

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
