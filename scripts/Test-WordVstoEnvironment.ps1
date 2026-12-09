[CmdletBinding()]
param(
    [switch]$RequireAddinRegistration
)

$ErrorActionPreference = 'Stop'
$checks = New-Object System.Collections.Generic.List[object]

function Add-Check {
    param(
        [string]$Name,
        [ValidateSet('PASS', 'WARN', 'INFO', 'FAIL')][string]$Status,
        [string]$Details,
        [bool]$Required = $false
    )
    $checks.Add([pscustomobject]@{
        Check = $Name
        Status = $Status
        Required = $Required
        Details = $Details
    }) | Out-Null
}

function Get-RegistryValue {
    param([string[]]$Paths, [string]$Name)
    foreach ($path in $Paths) {
        if (Test-Path -LiteralPath $path) {
            try {
                $item = Get-ItemProperty -LiteralPath $path -ErrorAction Stop
                $property = $item.PSObject.Properties[$Name]
                if ($null -ne $property) { return $property.Value }
            }
            catch { }
        }
    }
    return $null
}

# Operating system and process architecture
$os64 = [Environment]::Is64BitOperatingSystem
if ($os64) {
    Add-Check 'Windows architecture' 'PASS' '64-bit operating system detected.' $true
}
else {
    Add-Check 'Windows architecture' 'FAIL' '64-bit Windows is required.' $true
}

# Office Click-to-Run and Word installation
$c2rPath = 'HKLM:\SOFTWARE\Microsoft\Office\ClickToRun\Configuration'
$officePlatform = Get-RegistryValue @($c2rPath) 'Platform'
$wordInstallRoots = @(
    'HKLM:\SOFTWARE\Microsoft\Office\16.0\Word\InstallRoot',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Office\16.0\Word\InstallRoot'
)
$wordInstallPath = Get-RegistryValue $wordInstallRoots 'Path'
$wordExe = $null
if ($wordInstallPath) {
    $candidate = Join-Path $wordInstallPath 'WINWORD.EXE'
    if (Test-Path -LiteralPath $candidate) { $wordExe = $candidate }
}

if ($wordExe) {
    $version = (Get-Item -LiteralPath $wordExe).VersionInfo.FileVersion
    Add-Check 'Microsoft Word' 'PASS' "Word executable found: $version ($wordExe)." $true
}
else {
    Add-Check 'Microsoft Word' 'FAIL' 'Word 2016/2019/2021/ Microsoft 365 installation was not found in the standard registry location.' $true
}

if ($officePlatform) {
    if ($officePlatform -match '^x64$') {
        Add-Check 'Office bitness' 'PASS' 'Click-to-Run reports x64 Office.' $true
    }
    else {
        Add-Check 'Office bitness' 'FAIL' "Click-to-Run reports '$officePlatform'; this project targets 64-bit Word." $true
    }
}
elseif ($wordExe) {
    Add-Check 'Office bitness' 'WARN' 'Click-to-Run platform value was not found. Confirm Word is 64-bit in File > Account > About Word.' $true
}
else {
    Add-Check 'Office bitness' 'WARN' 'Could not determine Office bitness because Word was not detected.' $true
}

# VSTO Runtime
$vstoPaths = @(
    'HKLM:\SOFTWARE\Microsoft\VSTO Runtime Setup\v4R',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\VSTO Runtime Setup\v4R'
)
$vstoVersion = Get-RegistryValue $vstoPaths 'Version'
$vstoInstall = Get-RegistryValue $vstoPaths 'Install'
if ($vstoVersion -or $vstoInstall -eq 1) {
    Add-Check 'VSTO Runtime' 'PASS' "VSTO Runtime detected (version: $vstoVersion)." $true
}
else {
    Add-Check 'VSTO Runtime' 'FAIL' 'VSTO Runtime v4 is not detected. Install the Microsoft Visual Studio Tools for Office Runtime before running the add-in.' $true
}

# .NET Framework 4.8 or later
$netRelease = Get-RegistryValue @('HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full') 'Release'
if ($netRelease -ge 528040) {
    Add-Check '.NET Framework 4.8+' 'PASS' "Full framework release key: $netRelease." $true
}
else {
    Add-Check '.NET Framework 4.8+' 'FAIL' "Required .NET Framework 4.8 or later was not detected (Release=$netRelease)." $true
}

# Visual Studio is a build prerequisite, not a runtime prerequisite.
$vswhereCandidates = @(
    (Join-Path $env:ProgramFiles(x86) 'Microsoft Visual Studio\Installer\vswhere.exe'),
    (Join-Path $env:ProgramFiles 'Microsoft Visual Studio\Installer\vswhere.exe')
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }
if ($vswhereCandidates.Count -gt 0) {
    $vsInstall = & $vswhereCandidates[0] -latest -products '*' -property installationPath
    if ($vsInstall) {
        Add-Check 'Visual Studio' 'PASS' "Visual Studio installation found: $vsInstall. Confirm the Office/SharePoint development workload is installed." $false
    }
    else {
        Add-Check 'Visual Studio' 'WARN' 'vswhere was found, but no Visual Studio installation was returned.' $false
    }
}
else {
    Add-Check 'Visual Studio' 'INFO' 'Not detected. Required to build/debug the VSTO host, but not required merely to run an already-installed add-in.' $false
}

# Office Developer Tools / VSTO MSBuild targets are needed to build the actual host.
$officeToolsTargets = @()
if ($vsInstall) {
    $officeToolsTargets += Join-Path $vsInstall 'MSBuild\\Microsoft\\VisualStudio\\v17.0\\OfficeTools\\Microsoft.VisualStudio.Tools.Office.targets'
    $officeToolsTargets += Join-Path $vsInstall 'MSBuild\\Microsoft\\VisualStudio\\v16.0\\OfficeTools\\Microsoft.VisualStudio.Tools.Office.targets'
    $officeToolsTargets += Join-Path $vsInstall 'Common7\\IDE\\Extensions\\Microsoft\\VSTO\\Microsoft.VisualStudio.Tools.Office.targets'
}
$officeToolsTargets += Join-Path ${env:ProgramFiles(x86)} 'MSBuild\\Microsoft\\VisualStudio\\v17.0\\OfficeTools\\Microsoft.VisualStudio.Tools.Office.targets'
$officeToolsFound = @($officeToolsTargets | Where-Object { $_ -and (Test-Path -LiteralPath $_) })
if ($officeToolsFound.Count -gt 0) {
    Add-Check 'Office Developer Tools' 'PASS' "VSTO MSBuild targets found: $($officeToolsFound[0])." $false
}
else {
    Add-Check 'Office Developer Tools' 'WARN' 'VSTO MSBuild targets were not found. Install the Office/SharePoint development workload in Visual Studio Installer before building the real Word add-in.' $false
}

# Add-in registration is intentionally optional until the VSTO host and installer exist.
$addinPaths = @(
    'HKCU:\SOFTWARE\Microsoft\Office\Word\Addins\PersianProofreader.AddIn',
    'HKLM:\SOFTWARE\Microsoft\Office\Word\Addins\PersianProofreader.AddIn'
)
$loadBehavior = Get-RegistryValue $addinPaths 'LoadBehavior'
$manifest = Get-RegistryValue $addinPaths 'Manifest'
if ($loadBehavior -eq 3 -and $manifest) {
    Add-Check 'Add-in registration' 'PASS' "LoadBehavior=3; Manifest=$manifest." $RequireAddinRegistration.IsPresent
}
elseif ($RequireAddinRegistration) {
    Add-Check 'Add-in registration' 'FAIL' 'PersianProofreader.AddIn is not registered for Word with LoadBehavior=3 and a manifest path.' $true
}
else {
    Add-Check 'Add-in registration' 'INFO' 'Not registered yet. This is expected until the VSTO host and installer are completed.' $false
}

Write-Host ''
Write-Host 'Persian Proofreader - Word/VSTO environment preflight' -ForegroundColor Cyan
$checks | Format-Table -AutoSize -Wrap
$failedRequired = @($checks | Where-Object { $_.Required -and $_.Status -eq 'FAIL' })
if ($failedRequired.Count -gt 0) {
    Write-Host ("Preflight failed: {0} required check(s) need attention." -f $failedRequired.Count) -ForegroundColor Red
    exit 1
}

Write-Host 'Required environment checks passed. This script does not prove that the add-in loads or behaves correctly inside Word.' -ForegroundColor Green
exit 0
