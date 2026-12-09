$ErrorActionPreference = 'Stop'

$programFilesX86 = [Environment]::GetFolderPath('ProgramFilesX86')
$vswhere = Join-Path $programFilesX86 'Microsoft Visual Studio\Installer\vswhere.exe'
if (!(Test-Path $vswhere)) { throw "vswhere.exe was not found: $vswhere" }

$installPath = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.TeamOffice -property installationPath
if (!$installPath) { throw 'Visual Studio with the VSTO TeamOffice component was not found.' }
Write-Host "Visual Studio installation: $installPath"

$targetsCandidates = @(
    (Join-Path $installPath 'MSBuild\Microsoft\VisualStudio\v17.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets'),
    (Join-Path $installPath 'MSBuild\Microsoft\VisualStudio\v16.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets')
)
$targets = @($targetsCandidates | Where-Object { Test-Path $_ })
if ($targets.Count -eq 0) { throw 'VSTO MSBuild targets were not found in standard Visual Studio locations.' }
$selectedTargets = $targets | Select-Object -First 1
Write-Host "VSTO MSBuild targets: $selectedTargets"

$templatePath = Join-Path $installPath 'Common7\IDE\ProjectTemplates\CSharp\Office\Addins\1033\VSTOWord15AddInV4'
if (!(Test-Path (Join-Path $templatePath 'WordAddIn.csproj'))) {
    throw "The official Word VSTO add-in project template was not found: $templatePath"
}

$snapshot = Join-Path $PWD 'vsto-template-snapshot'
if (Test-Path $snapshot) { Remove-Item $snapshot -Recurse -Force }
New-Item -ItemType Directory -Path $snapshot -Force | Out-Null
Copy-Item -Path (Join-Path $templatePath '*') -Destination $snapshot -Recurse -Force
Copy-Item -Path $selectedTargets -Destination (Join-Path $snapshot 'Microsoft.VisualStudio.Tools.Office.targets') -Force

Write-Host "Official Word VSTO template snapshot prepared: $snapshot"
Get-ChildItem -Path $snapshot -Recurse -File | ForEach-Object {
    Write-Host "  $($_.FullName.Substring($snapshot.Length + 1)) ($($_.Length) bytes)"
}
Write-Host 'VSTO toolchain inspection completed.'
