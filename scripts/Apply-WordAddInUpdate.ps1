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

if (!$manifest.sourceArchive -or $manifest.sourceArchive.path -cne 'corresponding-source.zip' -or
    [string]$manifest.sourceArchive.sha256 -notmatch '^[A-Fa-f0-9]{64}$expectedFiles = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$appRoot = [System.IO.Path]::GetFullPath($appSource).TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
    [System.IO.Path]::DirectorySeparatorChar

# Validate every manifest path and hash before touching the installed application.
foreach ($entry in $manifest.files) {
    $relative = [string]$entry.path
    $normalizedRelative = $relative.Replace('\', '/')
    $segments = $normalizedRelative.Split('/')
    $invalidSegment = @($segments | Where-Object {
        $_ -eq '' -or $_ -eq '.' -or $_ -eq '..'
    }).Count -gt 0
    if ([string]::IsNullOrWhiteSpace($relative) -or
        [System.IO.Path]::IsPathRooted($relative) -or
        $normalizedRelative.Contains(':') -or $normalizedRelative -match '[*?]' -or $invalidSegment) {
        throw "مسیر ناامن در manifest: $relative"
    }
    if ([string]$entry.sha256 -notmatch '^[A-Fa-f0-9]{64}$') {
        throw "هش SHA-256 نامعتبر است: $relative"
    }
    if (!$expectedFiles.Add($normalizedRelative)) {
        throw "مسیر تکراری در manifest: $relative"
    }

    $sourcePath = [System.IO.Path]::GetFullPath((Join-Path $appSource ($relative.Replace('/', '\'))))
    if (!$sourcePath.StartsWith($appRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "مسیر فایل از پوشه بسته خارج می‌شود: $relative"
    }
    if (!(Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
        throw "فایل بسته وجود ندارد: $relative"
    }
    $actualHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    if ($actualHash -ne ([string]$entry.sha256).ToUpperInvariant()) {
        throw "صحت فایل بسته تأیید نشد: $relative"
    }
}

# The manifest must cover the complete payload; unlisted files are never copied.
$payloadFiles = @(Get-ChildItem -LiteralPath $appSource -File -Recurse -Force)
foreach ($payloadFile in $payloadFiles) {
    $relative = $payloadFile.FullName.Substring($appRoot.Length).Replace('\', '/')
    if (!$expectedFiles.Contains($relative)) {
        throw "فایل خارج از manifest در بسته وجود دارد: $relative"
    }
}
if ($payloadFiles.Count -ne $expectedFiles.Count) {
    throw 'تعداد فایل‌های بسته با manifest یکسان نیست.'
}
if (!$expectedFiles.Contains('PersianProofreader-CI.cer')) {
    throw 'گواهی نسخه جدید در manifest ثبت نشده است.'
}

$certificatePath = Join-Path $appSource 'PersianProofreader-CI.cer'
if (!(Test-Path -LiteralPath $certificatePath)) {
    throw 'گواهی امضای نسخه جدید در بسته وجود ندارد.'
}

# Keep the new certificate ready; do not modify trusted stores until payload verification passes.
$activeCertificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($certificatePath)
$ekuRaw = $activeCertificate.Extensions['2.5.29.37']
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
    throw 'گواهی موقت امضای نسخه جدید معتبر، منقضی‌نشده یا دارای کاربرد Code Signing نیست.'
}
Write-Host ''
Write-Host 'هشدار امنیتی: بسته به‌روزرسانی با گواهی موقت CI امضا شده است، نه گواهی عمومی ناشر.'
Write-Host ('ناشر: ' + $activeCertificate.Subject)
Write-Host ('اثر انگشت SHA-1 گواهی: ' + $activeCertificate.Thumbprint)
Write-Host ('هش SHA-256 فایل گواهی: ' + (Get-FileHash -LiteralPath $certificatePath -Algorithm SHA256).Hash)
Write-Host 'با تأیید، گواهی جدید در مخازن اعتماد کاربر فعلی Windows ثبت می‌شود.'
$trustConfirmation = Read-Host 'برای اعتماد به این بسته، عبارت TRUST را دقیقاً وارد کنید'
if ($trustConfirmation -cne 'TRUST') {
    throw 'کاربر اعتماد به گواهی موقت را تأیید نکرد؛ به‌روزرسانی متوقف شد.'
}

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

    # Remove obsolete files from older versions only after the new payload is verified.
    $installedFiles = @(Get-ChildItem -LiteralPath $installDirectory -File -Recurse -Force)
    foreach ($installedFile in $installedFiles) {
        $relative = $installedFile.FullName.Substring($installDirectory.Length + 1).Replace('\', '/')
        if (!$expectedFiles.Contains($relative)) {
            Remove-Item -LiteralPath $installedFile.FullName -Force
        }
    }
    Get-ChildItem -LiteralPath $installDirectory -Directory -Recurse -Force |
        Sort-Object { $_.FullName.Length } -Descending |
        Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Force).Count -eq 0 } |
        Remove-Item -Force

    # Trust the current build only after all installed files pass SHA-256 verification.
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null

    # Remove obsolete self-signed CI certificates from older builds.
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $staleCertificates = @($store.Certificates | Where-Object {
                $_.Subject -eq 'CN=PersianProofreader CI Build' -and
                $_.Thumbprint -ne $activeCertificate.Thumbprint
            })
            foreach ($staleCertificate in $staleCertificates) {
                $store.Remove($staleCertificate)
            }
        }
        finally { $store.Close() }
    }
}
catch {
    Write-Warning 'به‌روزرسانی کامل نشد؛ نسخه پشتیبان قبلی بازگردانده می‌شود.'
    # Remove a partially imported new certificate; the old one is still trusted until
    # the file replacement and verification phase has completed.
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $matches = @($store.Certificates | Where-Object { $_.Thumbprint -eq $activeCertificate.Thumbprint })
            foreach ($certificate in $matches) { $store.Remove($certificate) }
        }
        finally { $store.Close() }
    }
    Get-ChildItem -LiteralPath $installDirectory -Force | Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $backupRoot '*') -Destination $installDirectory -Recurse -Force
    $oldCertificatePath = Join-Path $installDirectory 'PersianProofreader-CI.cer'
    if (Test-Path -LiteralPath $oldCertificatePath) {
        Import-Certificate -FilePath $oldCertificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
        Import-Certificate -FilePath $oldCertificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null
    }
    throw
}

Write-Host ''
Write-Host ('به‌روزرسانی ویراستار فارسی به نسخه ' + $manifest.version + ' انجام شد.')
Write-Host ('نسخه پشتیبان قبلی: ' + $backupRoot)
Write-Host 'واژه‌نامه شخصی و تنظیمات کاربر در مسیر داده‌ها دست‌نخورده باقی مانده‌اند.'
Write-Host 'Word را دوباره باز کنید.'
) {
    throw 'آرشیو متناظر سورس یا هش SHA-256 آن در manifest معتبر نیست.'
}
$sourceArchivePath = Join-Path $packageRoot 'corresponding-source.zip'
if (!(Test-Path -LiteralPath $sourceArchivePath -PathType Leaf)) {
    throw 'آرشیو متناظر سورس در بسته به‌روزرسانی وجود ندارد.'
}
$sourceArchiveHash = (Get-FileHash -LiteralPath $sourceArchivePath -Algorithm SHA256).Hash
if ($sourceArchiveHash -ne ([string]$manifest.sourceArchive.sha256).ToUpperInvariant()) {
    throw 'صحت آرشیو متناظر سورس تأیید نشد؛ به‌روزرسانی متوقف شد.'
}

$expectedFiles = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
$appRoot = [System.IO.Path]::GetFullPath($appSource).TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
    [System.IO.Path]::DirectorySeparatorChar

# Validate every manifest path and hash before touching the installed application.
foreach ($entry in $manifest.files) {
    $relative = [string]$entry.path
    $normalizedRelative = $relative.Replace('\', '/')
    $segments = $normalizedRelative.Split('/')
    $invalidSegment = @($segments | Where-Object {
        $_ -eq '' -or $_ -eq '.' -or $_ -eq '..'
    }).Count -gt 0
    if ([string]::IsNullOrWhiteSpace($relative) -or
        [System.IO.Path]::IsPathRooted($relative) -or
        $normalizedRelative.Contains(':') -or $normalizedRelative -match '[*?]' -or $invalidSegment) {
        throw "مسیر ناامن در manifest: $relative"
    }
    if ([string]$entry.sha256 -notmatch '^[A-Fa-f0-9]{64}$') {
        throw "هش SHA-256 نامعتبر است: $relative"
    }
    if (!$expectedFiles.Add($normalizedRelative)) {
        throw "مسیر تکراری در manifest: $relative"
    }

    $sourcePath = [System.IO.Path]::GetFullPath((Join-Path $appSource ($relative.Replace('/', '\'))))
    if (!$sourcePath.StartsWith($appRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "مسیر فایل از پوشه بسته خارج می‌شود: $relative"
    }
    if (!(Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
        throw "فایل بسته وجود ندارد: $relative"
    }
    $actualHash = (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash
    if ($actualHash -ne ([string]$entry.sha256).ToUpperInvariant()) {
        throw "صحت فایل بسته تأیید نشد: $relative"
    }
}

# The manifest must cover the complete payload; unlisted files are never copied.
$payloadFiles = @(Get-ChildItem -LiteralPath $appSource -File -Recurse -Force)
foreach ($payloadFile in $payloadFiles) {
    $relative = $payloadFile.FullName.Substring($appRoot.Length).Replace('\', '/')
    if (!$expectedFiles.Contains($relative)) {
        throw "فایل خارج از manifest در بسته وجود دارد: $relative"
    }
}
if ($payloadFiles.Count -ne $expectedFiles.Count) {
    throw 'تعداد فایل‌های بسته با manifest یکسان نیست.'
}
if (!$expectedFiles.Contains('PersianProofreader-CI.cer')) {
    throw 'گواهی نسخه جدید در manifest ثبت نشده است.'
}

$certificatePath = Join-Path $appSource 'PersianProofreader-CI.cer'
if (!(Test-Path -LiteralPath $certificatePath)) {
    throw 'گواهی امضای نسخه جدید در بسته وجود ندارد.'
}

# Keep the new certificate ready; do not modify trusted stores until payload verification passes.
$activeCertificate = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($certificatePath)
$ekuRaw = $activeCertificate.Extensions['2.5.29.37']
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
    throw 'گواهی موقت امضای نسخه جدید معتبر، منقضی‌نشده یا دارای کاربرد Code Signing نیست.'
}
Write-Host ''
Write-Host 'هشدار امنیتی: بسته به‌روزرسانی با گواهی موقت CI امضا شده است، نه گواهی عمومی ناشر.'
Write-Host ('ناشر: ' + $activeCertificate.Subject)
Write-Host ('اثر انگشت SHA-1 گواهی: ' + $activeCertificate.Thumbprint)
Write-Host ('هش SHA-256 فایل گواهی: ' + (Get-FileHash -LiteralPath $certificatePath -Algorithm SHA256).Hash)
Write-Host 'با تأیید، گواهی جدید در مخازن اعتماد کاربر فعلی Windows ثبت می‌شود.'
$trustConfirmation = Read-Host 'برای اعتماد به این بسته، عبارت TRUST را دقیقاً وارد کنید'
if ($trustConfirmation -cne 'TRUST') {
    throw 'کاربر اعتماد به گواهی موقت را تأیید نکرد؛ به‌روزرسانی متوقف شد.'
}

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

    # Remove obsolete files from older versions only after the new payload is verified.
    $installedFiles = @(Get-ChildItem -LiteralPath $installDirectory -File -Recurse -Force)
    foreach ($installedFile in $installedFiles) {
        $relative = $installedFile.FullName.Substring($installDirectory.Length + 1).Replace('\', '/')
        if (!$expectedFiles.Contains($relative)) {
            Remove-Item -LiteralPath $installedFile.FullName -Force
        }
    }
    Get-ChildItem -LiteralPath $installDirectory -Directory -Recurse -Force |
        Sort-Object { $_.FullName.Length } -Descending |
        Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -Force).Count -eq 0 } |
        Remove-Item -Force

    # Trust the current build only after all installed files pass SHA-256 verification.
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
    Import-Certificate -FilePath $certificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null

    # Remove obsolete self-signed CI certificates from older builds.
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $staleCertificates = @($store.Certificates | Where-Object {
                $_.Subject -eq 'CN=PersianProofreader CI Build' -and
                $_.Thumbprint -ne $activeCertificate.Thumbprint
            })
            foreach ($staleCertificate in $staleCertificates) {
                $store.Remove($staleCertificate)
            }
        }
        finally { $store.Close() }
    }
}
catch {
    Write-Warning 'به‌روزرسانی کامل نشد؛ نسخه پشتیبان قبلی بازگردانده می‌شود.'
    # Remove a partially imported new certificate; the old one is still trusted until
    # the file replacement and verification phase has completed.
    foreach ($storeName in @('Root','TrustedPublisher')) {
        $store = [System.Security.Cryptography.X509Certificates.X509Store]::new($storeName,'CurrentUser')
        $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
        try {
            $matches = @($store.Certificates | Where-Object { $_.Thumbprint -eq $activeCertificate.Thumbprint })
            foreach ($certificate in $matches) { $store.Remove($certificate) }
        }
        finally { $store.Close() }
    }
    Get-ChildItem -LiteralPath $installDirectory -Force | Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $backupRoot '*') -Destination $installDirectory -Recurse -Force
    $oldCertificatePath = Join-Path $installDirectory 'PersianProofreader-CI.cer'
    if (Test-Path -LiteralPath $oldCertificatePath) {
        Import-Certificate -FilePath $oldCertificatePath -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
        Import-Certificate -FilePath $oldCertificatePath -CertStoreLocation 'Cert:\CurrentUser\TrustedPublisher' | Out-Null
    }
    throw
}

Write-Host ''
Write-Host ('به‌روزرسانی ویراستار فارسی به نسخه ' + $manifest.version + ' انجام شد.')
Write-Host ('نسخه پشتیبان قبلی: ' + $backupRoot)
Write-Host 'واژه‌نامه شخصی و تنظیمات کاربر در مسیر داده‌ها دست‌نخورده باقی مانده‌اند.'
Write-Host 'Word را دوباره باز کنید.'
