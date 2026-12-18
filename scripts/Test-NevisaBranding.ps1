[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

function Require-Text {
    param([string]$Path, [string]$Expected)
    $fullPath = Join-Path $RepositoryRoot $Path
    if (!(Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        throw "Required branding file is missing: $Path"
    }
    $content = Get-Content -LiteralPath $fullPath -Raw -Encoding UTF8
    if (!$content.Contains($Expected)) {
        throw "Expected branding text was not found in $Path : $Expected"
    }
}

function Reject-Legacy-Display-Name {
    param([string]$Path)
    $fullPath = Join-Path $RepositoryRoot $Path
    $content = Get-Content -LiteralPath $fullPath -Raw -Encoding UTF8
    if ($content.Contains('ویراستار فارسی')) {
        throw "Legacy product name remains in a user-facing file: $Path"
    }
}

$displayFiles = @(
    'src/PersianProofreader.AddIn/ProofreaderTaskPaneControl.cs',
    'src/PersianProofreader.AddIn/ProofreaderRibbon.cs',
    'src/PersianProofreader.AddIn/ProofreaderAddInController.cs',
    'scripts/Install-WordAddIn.ps1',
    'scripts/Uninstall-WordAddIn.ps1',
    'scripts/Apply-WordAddInUpdate.ps1',
    'scripts/Test-WordVstoEnvironment.ps1',
    'docs/WORD-UPDATE-FA.md',
    'docs/WORD-TEST-BUNDLE-FA.md'
)
foreach ($path in $displayFiles) { Reject-Legacy-Display-Name -Path $path }

Require-Text 'src/PersianProofreader.AddIn/ProofreaderRibbon.cs' 'idMso=""TabHome""'
Require-Text 'src/PersianProofreader.AddIn/ProofreaderRibbon.cs' 'نویسا'
Require-Text 'src/PersianProofreader.AddIn/ProofreaderAddInController.cs' 'panes.Add(_view, "نویسا")'
Require-Text 'scripts/Install-WordAddIn.ps1' "Name 'FriendlyName' -Value 'نویسا'"
Require-Text 'scripts/Install-WordAddIn.ps1' "Name 'Description' -Value 'افزونه ویراستاری فارسی نویسا برای Microsoft Word'"
Require-Text 'scripts/Uninstall-WordAddIn.ps1' 'افزونه نویسا حذف شد'
Require-Text 'scripts/Apply-WordAddInUpdate.ps1' 'به‌روزرسانی نویسا به نسخه'
Require-Text 'scripts/Build-WordVstoHost.ps1' 'AssemblyTitle("NEVISA - Persian Proofreader for Microsoft Word")'
Require-Text 'scripts/Build-WordVstoHost.ps1' 'AssemblyDescription("NEVISA offline Persian proofreading add-in for Microsoft Word")'
Require-Text 'scripts/Build-WordVstoHost.ps1' 'AssemblyCompany("NEVISA")'
Require-Text 'scripts/Build-WordVstoHost.ps1' 'AssemblyProduct("NEVISA")'
Require-Text 'tools/NEVISA.Manager/MainForm.cs' 'Text = "مدیریت نویسا | NEVISA";'
Require-Text 'README.md' 'نویسا (NEVISA)'

# Preserve the existing COM add-in identity so upgrades do not orphan existing installs.
Require-Text 'scripts/Install-WordAddIn.ps1' '$addinId = ''PersianProofreader.AddIn'''
Require-Text 'tools/NEVISA.Manager/MainForm.cs' 'PersianProofreader.AddIn'

Write-Host 'NEVISA branding and backward-compatible add-in identity: PASS'
