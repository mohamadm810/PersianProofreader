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

$targets = Get-ChildItem -Path $installPath -Filter 'Microsoft.VisualStudio.Tools.Office.targets' -Recurse -ErrorAction SilentlyContinue |
    Select-Object -First 5 -ExpandProperty FullName

if (!$targets) {
    throw 'VSTO MSBuild targets were not found in the selected Visual Studio installation.'
}

Write-Host 'VSTO MSBuild targets:'
$targets | ForEach-Object { Write-Host "  $_" }

$templateRoots = @(
    (Join-Path $installPath 'Common7\IDE\ProjectTemplates'),
    (Join-Path $installPath 'Common7\IDE\ItemTemplates')
)

foreach ($root in $templateRoots) {
    if (Test-Path $root) {
        Write-Host "Template root exists: $root"
        Get-ChildItem -Path $root -Recurse -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match 'Word.*AddIn|AddIn.*Word|WordAddIn' -or $_.Extension -eq '.vstemplate' } |
            Select-Object -First 30 -ExpandProperty FullName |
            ForEach-Object { Write-Host "  $_" }
    }
}

Write-Host 'VSTO toolchain inspection completed.'
