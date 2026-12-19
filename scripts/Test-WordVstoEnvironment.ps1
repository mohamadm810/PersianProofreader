[CmdletBinding()]
param(
    [switch]$RequireAddinRegistration
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'WordArchitecture.ps1')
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

# Office Click-to-Run and Word installation. Word 2021 commonly uses
# Click-to-Run and may not populate the legacy InstallRoot registry key.
$c2rPath = 'HKLM:\SOFTWARE\Microsoft\Office\ClickToRun\Configuration'
$officeConfig = Get-ItemProperty -LiteralPath $c2rPath -ErrorAction SilentlyContinue
$officePlatform = if ($officeConfig) { $officeConfig.Platform } else { $null }
$wordCandidates = @()
$wordInstallRoots = @(
    'HKLM:\SOFTWARE\Microsoft\Office\16.0\Word\InstallRoot',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Office\16.0\Word\InstallRoot'
)
$wordInstallPath = Get-RegistryValue $wordInstallRoots 'Path'
if ($wordInstallPath) {
    $wordCandidates += Join-Path $wordInstallPath 'WINWORD.EXE'
}
if ($officeConfig -and $officeConfig.InstallationPath) {
    foreach ($relativePath in @('root\Office16\WINWORD.EXE', 'Office16\WINWORD.EXE', 'WINWORD.EXE')) {
        $wordCandidates += Join-Path $officeConfig.InstallationPath $relativePath
    }
}
$appPathKey = Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Winword.exe' -ErrorAction SilentlyContinue
if ($appPathKey -and $appPathKey.'(default)') {
    $wordCandidates += [string]$appPathKey.'(default)'
}
$wordExe = $wordCandidates |
    Select-Object -Unique |
    Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } |
    Select-Object -First 1

if ($wordExe) {
    $version = (Get-Item -LiteralPath $wordExe).VersionInfo.FileVersion
    Add-Check 'Microsoft Word' 'PASS' "Word executable found: $version ($wordExe)." $true
}
else {
    Add-Check 'Microsoft Word' 'FAIL' 'Word 2016/2019/2021 or Microsoft 365 installation was not found in the standard registry locations.' $true
}

if ($wordExe) {
    $wordArchitecture = $null
    try {
        $wordArchitecture = Get-PeArchitecture -Path $wordExe
    }
    catch {
        Add-Check 'Office bitness' 'FAIL' ("Could not validate WINWORD.EXE architecture: " + $_.Exception.Message) $true
    }

    if ($null -ne $wordArchitecture) {
        if ($officePlatform -and $officePlatform -ne 'x64') {
            Add-Check 'Office bitness' 'FAIL' "Click-to-Run reports '$officePlatform'; this project targets 64-bit Word." $true
        }
        elseif ($wordArchitecture -eq 'x64') {
            Add-Check 'Office bitness' 'PASS' 'WINWORD.EXE PE header confirms x64 architecture.' $true
        }
        else {
            Add-Check 'Office bitness' 'FAIL' "WINWORD.EXE is '$wordArchitecture'; this project targets 64-bit Word." $true
        }
    }
}
else {
    Add-Check 'Office bitness' 'WARN' 'Could not determine Office bitness because Word was not detected.' $true
}

# VSTO Runtime: Word is x64, so inspect only the native 64-bit registry view.
# The WOW6432Node runtime is 32-bit and cannot satisfy a 64-bit Word host.
$vstoInstalled = $false
$vstoVersion = $null
$vstoSource = $null
if ($wordArchitecture -eq 'x64') {
    $registry64 = [Microsoft.Win32.RegistryKey]::OpenBaseKey(
        [Microsoft.Win32.RegistryHive]::LocalMachine,
        [Microsoft.Win32.RegistryView]::Registry64)
    try {
        $redistKey = $registry64.OpenSubKey('SOFTWARE\Microsoft\VSTO Runtime Setup\v4R')
        $officeKey = $registry64.OpenSubKey('SOFTWARE\Microsoft\VSTO Runtime Setup\v4')
        try {
            if ($redistKey) {
                $candidateVersion = [string]$redistKey.GetValue('Version', '')
                $parsedVersion = $null
                if ([version]::TryParse($candidateVersion, [ref]$parsedVersion) -and
                    $parsedVersion -ge [version]'10.0.30319') {
                    $vstoInstalled = $true
                    $vstoVersion = $candidateVersion
                    $vstoSource = '64-bit v4R redistributable'
                }
            }
            if (!$vstoInstalled -and $officeKey) {
                $candidateVersion = [string]$officeKey.GetValue('Version', '')
                $parsedVersion = $null
                if ([version]::TryParse($candidateVersion, [ref]$parsedVersion) -and
                    $parsedVersion -ge [version]'10.0.21022') {
                    $vstoInstalled = $true
                    $vstoVersion = $candidateVersion
                    $vstoSource = '64-bit Office-installed v4 runtime'
                }
            }
        }
        finally {
            if ($redistKey) { $redistKey.Dispose() }
            if ($officeKey) { $officeKey.Dispose() }
        }
    }
    finally { $registry64.Dispose() }
}
if ($vstoInstalled) {
    Add-Check 'VSTO Runtime' 'PASS' "64-bit VSTO Runtime detected ($vstoSource; version: $vstoVersion)." $true
}
else {
    Add-Check 'VSTO Runtime' 'FAIL' 'Compatible 64-bit VSTO Runtime was not detected. A runtime under WOW6432Node is 32-bit and cannot load into 64-bit Word. Install the 64-bit Microsoft Visual Studio Tools for Office Runtime.' $true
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
$vsInstall = $null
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
    $officeToolsTargets += Join-Path $vsInstall 'MSBuild\Microsoft\VisualStudio\v17.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets'
    $officeToolsTargets += Join-Path $vsInstall 'MSBuild\Microsoft\VisualStudio\v16.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets'
    $officeToolsTargets += Join-Path $vsInstall 'Common7\IDE\Extensions\Microsoft\VSTO\Microsoft.VisualStudio.Tools.Office.targets'
}
$officeToolsTargets += Join-Path ${env:ProgramFiles(x86)} 'MSBuild\Microsoft\VisualStudio\v17.0\OfficeTools\Microsoft.VisualStudio.Tools.Office.targets'
$officeToolsFound = @($officeToolsTargets | Where-Object { $_ -and (Test-Path -LiteralPath $_) })
if ($officeToolsFound.Count -gt 0) {
    Add-Check 'Office Developer Tools' 'PASS' "VSTO MSBuild targets found: $($officeToolsFound[0])." $false
}
else {
    Add-Check 'Office Developer Tools' 'WARN' 'VSTO MSBuild targets were not found. Install the Office/SharePoint development workload in Visual Studio Installer before building the real Word add-in.' $false
}

# Registration is optional during preflight; the installation script creates it.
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
    Add-Check 'Add-in registration' 'INFO' 'Not registered yet. Run scripts/Install-WordAddIn.ps1 after extracting the complete package.' $false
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
