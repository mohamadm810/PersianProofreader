[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$PackagePath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$temporaryRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('PersianProofreader-UpdateCheck-' + [Guid]::NewGuid().ToString('N'))
$packageRoot = [System.IO.Path]::GetFullPath($temporaryRoot)
try {
    [System.IO.Compression.ZipFile]::ExtractToDirectory(
        [System.IO.Path]::GetFullPath($PackagePath), $packageRoot)

    $app = Join-Path $packageRoot 'app'
    $manifestPath = Join-Path $packageRoot 'manifest.json'
    if (!(Test-Path -LiteralPath $app -PathType Container) -or
        !(Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        throw 'بسته به‌روزرسانی پوشه app یا manifest.json ندارد.'
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($manifest.schemaVersion -ne 1 -or !$manifest.files -or $manifest.files.Count -lt 1) {
        throw 'ساختار manifest معتبر نیست.'
    }

    if (!$manifest.sourceArchive -or $manifest.sourceArchive.path -cne 'corresponding-source.zip' -or
        [string]$manifest.sourceArchive.sha256 -notmatch '^[A-Fa-f0-9]{64}    $expected = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $appRoot = [System.IO.Path]::GetFullPath($app).TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
        [System.IO.Path]::DirectorySeparatorChar

    foreach ($entry in $manifest.files) {
        $relative = [string]$entry.path
        $normalized = $relative.Replace('\', '/')
        $segments = $normalized.Split('/')
        $invalidSegment = @($segments | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0
        if ([string]::IsNullOrWhiteSpace($relative) -or
            [System.IO.Path]::IsPathRooted($relative) -or $normalized.Contains(':') -or
            $normalized -match '[*?]' -or $invalidSegment) {
            throw "مسیر ناامن در manifest: $relative"
        }
        if ([string]$entry.sha256 -notmatch '^[A-Fa-f0-9]{64}$') {
            throw "هش SHA-256 نامعتبر است: $relative"
        }
        if (!$expected.Add($normalized)) {
            throw "مسیر تکراری در manifest: $relative"
        }

        $filePath = [System.IO.Path]::GetFullPath((Join-Path $app ($relative.Replace('/', '\'))))
        if (!$filePath.StartsWith($appRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "مسیر از پوشه app خارج می‌شود: $relative"
        }
        if (!(Test-Path -LiteralPath $filePath -PathType Leaf)) {
            throw "فایل manifest در بسته وجود ندارد: $relative"
        }
        $actual = (Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash
        if ($actual -ne ([string]$entry.sha256).ToUpperInvariant()) {
            throw "هش فایل با manifest مطابقت ندارد: $relative"
        }
    }

    $actualFiles = @(Get-ChildItem -LiteralPath $app -File -Recurse -Force)
    foreach ($file in $actualFiles) {
        $relative = $file.FullName.Substring($appRoot.Length).Replace('\', '/')
        if (!$expected.Contains($relative)) {
            throw "فایل اضافی خارج از manifest: $relative"
        }
    }
    if ($actualFiles.Count -ne $expected.Count) {
        throw 'تعداد فایل‌های بسته با manifest یکسان نیست.'
    }
    if (!$expected.Contains('PersianProofreader-CI.cer')) {
        throw 'گواهی نسخه در manifest ثبت نشده است.'
    }

    Write-Host ('بسته به‌روزرسانی معتبر است: ' + $actualFiles.Count + ' فایل، تمام هش‌ها و مسیرها تأیید شدند.')
}
finally {
    if (Test-Path -LiteralPath $temporaryRoot) {
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force
    }
}
) {
        throw 'آرشیو متناظر سورس یا هش SHA-256 آن در manifest معتبر نیست.'
    }
    $sourceArchivePath = Join-Path $packageRoot 'corresponding-source.zip'
    if (!(Test-Path -LiteralPath $sourceArchivePath -PathType Leaf)) {
        throw 'آرشیو متناظر سورس در بسته به‌روزرسانی وجود ندارد.'
    }
    $sourceHash = (Get-FileHash -LiteralPath $sourceArchivePath -Algorithm SHA256).Hash
    if ($sourceHash -ne ([string]$manifest.sourceArchive.sha256).ToUpperInvariant()) {
        throw 'هش آرشیو متناظر سورس با manifest مطابقت ندارد.'
    }
    $sourceCheckRoot = Join-Path $temporaryRoot 'source-check'
    [System.IO.Compression.ZipFile]::ExtractToDirectory($sourceArchivePath, $sourceCheckRoot)
    foreach ($requiredSource in @(
        'LICENSE',
        'docs/LICENSES.md',
        'src/PersianProofreader.Core/Upstream/Virastyar/Keyboard.cs',
        'src/PersianProofreader.Core/Upstream/Virastyar/KeyboardConfig.cs',
        'src/PersianProofreader.Core/Upstream/Virastyar/KeyboardKey.cs',
        'src/PersianProofreader.Rules/SpellAnalyzer.cs',
        'data/upstream/virastyar/COPYING',
        'vendor/wecantspell-hunspell/WeCantSpell.Hunspell/WeCantSpell.Hunspell.csproj',
        'vendor/wecantspell-hunspell/license.txt',
        'vendor/wecantspell-hunspell/hunspell-origin/README.md',
        'vendor/wecantspell-hunspell/SOURCE-REVISION.txt'
    )) {
        if (!(Test-Path -LiteralPath (Join-Path $sourceCheckRoot $requiredSource) -PathType Leaf)) {
            throw "فایل متناظر سورس وجود ندارد: $requiredSource"
        }
    }

    $expected = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
    $appRoot = [System.IO.Path]::GetFullPath($app).TrimEnd([System.IO.Path]::DirectorySeparatorChar) +
        [System.IO.Path]::DirectorySeparatorChar

    foreach ($entry in $manifest.files) {
        $relative = [string]$entry.path
        $normalized = $relative.Replace('\', '/')
        $segments = $normalized.Split('/')
        $invalidSegment = @($segments | Where-Object { $_ -eq '' -or $_ -eq '.' -or $_ -eq '..' }).Count -gt 0
        if ([string]::IsNullOrWhiteSpace($relative) -or
            [System.IO.Path]::IsPathRooted($relative) -or $normalized.Contains(':') -or
            $normalized -match '[*?]' -or $invalidSegment) {
            throw "مسیر ناامن در manifest: $relative"
        }
        if ([string]$entry.sha256 -notmatch '^[A-Fa-f0-9]{64}$') {
            throw "هش SHA-256 نامعتبر است: $relative"
        }
        if (!$expected.Add($normalized)) {
            throw "مسیر تکراری در manifest: $relative"
        }

        $filePath = [System.IO.Path]::GetFullPath((Join-Path $app ($relative.Replace('/', '\'))))
        if (!$filePath.StartsWith($appRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "مسیر از پوشه app خارج می‌شود: $relative"
        }
        if (!(Test-Path -LiteralPath $filePath -PathType Leaf)) {
            throw "فایل manifest در بسته وجود ندارد: $relative"
        }
        $actual = (Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash
        if ($actual -ne ([string]$entry.sha256).ToUpperInvariant()) {
            throw "هش فایل با manifest مطابقت ندارد: $relative"
        }
    }

    $actualFiles = @(Get-ChildItem -LiteralPath $app -File -Recurse -Force)
    foreach ($file in $actualFiles) {
        $relative = $file.FullName.Substring($appRoot.Length).Replace('\', '/')
        if (!$expected.Contains($relative)) {
            throw "فایل اضافی خارج از manifest: $relative"
        }
    }
    if ($actualFiles.Count -ne $expected.Count) {
        throw 'تعداد فایل‌های بسته با manifest یکسان نیست.'
    }
    if (!$expected.Contains('PersianProofreader-CI.cer')) {
        throw 'گواهی نسخه در manifest ثبت نشده است.'
    }

    Write-Host ('بسته به‌روزرسانی معتبر است: ' + $actualFiles.Count + ' فایل، تمام هش‌ها و مسیرها تأیید شدند.')
}
finally {
    if (Test-Path -LiteralPath $temporaryRoot) {
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force
    }
}
