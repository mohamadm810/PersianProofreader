$ErrorActionPreference = 'Stop'

$programFilesX86 = [Environment]::GetFolderPath('ProgramFilesX86')
$vswhere = Join-Path $programFilesX86 'Microsoft Visual Studio\Installer\vswhere.exe'
if (!(Test-Path $vswhere)) {
    throw "vswhere.exe was not found: $vswhere"
}

$installPath = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.TeamOffice -property installationPath
if (!$installPath) {
    throw 'Visual Studio with the VSTO TeamOffice component was not found.'
}

Write-Host "Visual Studio installation: $installPath"

$targetsCandidates = @(
    (Join-Path $installPath 'MSBuild\Microsoft\VisualStudio\v17.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets'),
    (Join-Path $installPath 'MSBuild\Microsoft\VisualStudio\v16.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets')
)
$targets = $targetsCandidates | Where-Object { Test-Path $_ }
if (!$targets) {
    throw 'VSTO MSBuild targets were not found in the standard Visual Studio MSBuild locations.'
}

Write-Host 'VSTO MSBuild targets:'
$targets | ForEach-Object { Write-Host "  $_" }

$templateRoots = @(
    (Join-Path $installPath 'Common7\IDE\ProjectTemplates\CSharp\Office'),
    (Join-Path $installPath 'Common7\IDE\ProjectTemplates\VisualBasic\Office'),
    (Join-Path $installPath 'Common7\IDE\ProjectTemplates')
)
foreach ($root in $templateRoots) {
    if (Test-Path $root) {
        Write-Host "Template root exists: $root"
        Get-ChildItem -Path $root -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match 'Word|AddIn|Office' } |
            Select-Object -First 30 -ExpandProperty FullName |
            ForEach-Object { Write-Host "  $_" }
    }
}

Write-Host 'VSTO toolchain inspection completed.'
