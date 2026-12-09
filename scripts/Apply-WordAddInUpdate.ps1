[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$packageRoot = Split-Path -Parent $PSScriptRoot
$appSource = Join-Path $packageRoot 'app'
$manifestPath = Join-Path $packageRoot 'manifest.json'
$installDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\PersianProofreader'
$userDataRoot = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'PersianProofreader'

if (Get-Process WINWORD -ErrorAction SilentlyContinue) {
    throw 'لطفاً تمام پنجره‌های Microsoft Word را ببندید و به‌روزرسانی را دوباره اجرا کنید.'
}
if (!(Test-Path $installDirectory)) {
    throw 'نصب قبلی ویراستار فارسی پیدا نشد؛ برای نصب نخستین‌بار از بسته کامل استفاده کنید.'
}
if (!(Test-Path $manifestPath) -or !(Test-Path $appSource)) {
    throw 'بسته به‌روزرسانی ناقص است؛ فایل manifest.json یا پوشه app وجود ندارد.'
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($manifest.schemaVersion -ne 1 -or !$manifest.files -or $manifest.files.Count -lt 1) {
    throw 'ساختار manifest بسته به‌روزرسانی معتبر نیست.'
}

# Verify every payload file before touching the installed application.
foreach ($entry in $manifest.files) {
    $relative = [string]$entry.path
    if ([string]::IsNullOrWhiteSpace($relative) -or [System.IO.Path]::IsPathRooted($relative) -or
        $relative -match '(^|[\\/])\.\.([\\/]|$)') {
        throw "مسیر ناامن در manifest: $relative"
    }

    $sourcePath = Join-Path $appSource ($relative.Replace('/', '\'))
    if (!(Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
        throw "فایل بسته وجود ندارد: $relative"
    }
    $actualHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    if ($actualHash -ne ([string]$entry.sha256).ToUpperInvariant()) {
        throw "صحت فایل بسته تأیید نشد: $relative"
    }
}

$certificatePath = Join-Path $appSource 'PersianProofreader-CI.cer'
if (!(Test-Path -LiteralPath $certificatePath)) {
    throw 'گواهی امضای نسخه جدید در بسته وجود ندارد.'
}

# Trust the new CI signing certificate before replacing the signed VSTO manifest.
Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null

$backupRoot = Join-Path $userDataRoot ('backups\word-update-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
Copy-Item -Path (Join-Path $installDirectory '*') -Destination $backupRoot -Recurse -Force

try {
    Copy-Item -Path (Join-Path $appSource '*') -Destination $installDirectory -Recurse -Force

    foreach ($entry in $manifest.files) {
        $relative = [string]$entry.path
        $installedPath = Join-Path $installDirectory ($relative.Replace('/', '\'))
        if (!(Test-Path -LiteralPath $installedPath -PathType Leaf)) {
            throw "فایل پس از نصب پیدا نشد: $relative"
        }
        $installedHash = (Get-FileHash -LiteralPath $installedPath -Algorithm SHA256).Hash
        if ($installedHash -ne ([string]$entry.sha256).ToUpperInvariant()) {
            throw "بررسی فایل نصب‌شده ناموفق بود: $relative"
        }
    }
}
catch {
    Write-Warning 'به‌روزرسانی کامل نشد؛ نسخه پشتیبان قبلی بازگردانده می‌شود.'
    Get-ChildItem -LiteralPath $installDirectory -Force | Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $backupRoot '*') -Destination $installDirectory -Recurse -Force
    throw
}

Write-Host ''
Write-Host ('به‌روزرسانی ویراستار فارسی به نسخه ' + $manifest.version + ' انجام شد.')
Write-Host ('نسخه پشتیبان قبلی: ' + $backupRoot)
Write-Host 'واژه‌نامه شخصی و تنظیمات کاربر در مسیر داده‌ها دست‌نخورده باقی مانده‌اند.'
Write-Host 'Word را دوباره باز کنید.'
