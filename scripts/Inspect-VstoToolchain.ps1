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
    if (!(Test-Path $root)) { continue }
    Write-Host "Inspecting template root: $root"

    $items = Get-ChildItem -Path $root -Recurse -Depth 4 -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Extension -in @('.zip', '.vstemplate', '.vstdir', '.vstman') -or $_.Name -match 'Word|AddIn|Office' } |
        Select-Object -First 100
    foreach ($item in $items) {
        Write-Host "  $($item.FullName)"
        if ($item.Extension -eq '.vstman') {
            Write-Host '    Manifest matches:'
            Select-String -Path $item.FullName -Pattern 'Word|AddIn|VSTO|Template|ProjectTemplates|\.zip' |
                Select-Object -First 40 |
                ForEach-Object { Write-Host "      $($_.Line.Trim())" }
        }
    }
}


$templatePath = Join-Path $installPath 'Common7\IDE\ProjectTemplates\CSharp\Office\Addins\1033\VSTOWord15AddInV4'
if (!(Test-Path (Join-Path $templatePath 'WordAddIn.csproj'))) {
    throw "The official Word VSTO add-in project template was not found: $templatePath"
}

$snapshot = Join-Path $PWD 'vsto-template-snapshot'
if (Test-Path $snapshot) { Remove-Item $snapshot -Recurse -Force }
New-Item -ItemType Directory -Path $snapshot -Force | Out-Null
Copy-Item -Path (Join-Path $templatePath '*') -Destination $snapshot -Recurse -Force
Copy-Item -Path $targets[0] -Destination (Join-Path $snapshot 'Microsoft.VisualStudio.Tools.Office.targets') -Force

Write-Host "Official Word VSTO template snapshot prepared: $snapshot"
Get-ChildItem -Path $snapshot -File | ForEach-Object { Write-Host "  $($_.Name) ($($_.Length) bytes)" }

Write-Host 'VSTO toolchain inspection completed.'
