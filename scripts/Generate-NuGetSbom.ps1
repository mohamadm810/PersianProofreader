[CmdletBinding()]
param(
    [string]$SolutionPath = "PersianProofreader.Headless.sln",
    [string]$OutputPath = "dist/nuget-dependencies.spdx.json"
)

$ErrorActionPreference = "Stop"

function New-SpdxIdentifier([string]$Prefix, [string]$Value) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Value))
        $suffix = [BitConverter]::ToString($bytes).Replace("-", "").Substring(0, 12).ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
    $safe = $Value -replace '[^A-Za-z0-9.-]', '-'
    return "$Prefix-$safe-$suffix"
}
$solution = (Resolve-Path -LiteralPath $SolutionPath).Path
$repoRoot = Split-Path -Parent $solution
$assetsFiles = @(Get-ChildItem -Path $repoRoot -Filter "project.assets.json" -Recurse -File |
    Where-Object { $_.Directory.Name -eq "obj" })
if ($assetsFiles.Count -eq 0) {
    throw "No project.assets.json files were found. Run dotnet restore first."
}

$packages = @{}
$relationships = @()
$projectIds = @()
$projectPackages = @()
foreach ($assetsFile in $assetsFiles) {
    $assets = Get-Content -LiteralPath $assetsFile.FullName -Raw | ConvertFrom-Json
    $projectPath = $assets.project.restore.projectPath
    if ([string]::IsNullOrWhiteSpace($projectPath)) {
        throw "The restored project path is missing from $($assetsFile.FullName)."
    }
    $projectName = [IO.Path]::GetFileNameWithoutExtension($projectPath)
    $projectId = New-SpdxIdentifier "SPDXRef-Project" $projectPath
    if ($projectIds -contains $projectId) {
        throw "Duplicate project SPDX identifier: $projectId"
    }
    $projectIds += $projectId
    $projectPackages += @{
        SPDXID = $projectId
        name = $projectName
        versionInfo = "source-snapshot"
        downloadLocation = "NOASSERTION"
        filesAnalyzed = $false
        licenseConcluded = "NOASSERTION"
        licenseDeclared = "GPL-3.0-only"
        copyrightText = "NOASSERTION"
    }
    $relationships += @{
        spdxElementId = "SPDXRef-DOCUMENT"
        relationshipType = "DESCRIBES"
        relatedSpdxElement = $projectId
    }

    $projectPackageKeys = @()
    foreach ($property in $assets.libraries.PSObject.Properties) {
        $library = $property.Value
        if ($library.type -ne "package") { continue }

        $parts = $property.Name -split '/', 2
        if ($parts.Count -ne 2) { continue }
        $id = $parts[0]
        $version = $parts[1]
        $key = "$id|$version"
        $projectPackageKeys += $key
        if ($packages.ContainsKey($key)) { continue }

        $versionRoot = Join-Path (Join-Path (Join-Path $env:USERPROFILE ".nuget/packages") $id.ToLowerInvariant()) $version.ToLowerInvariant()
        $nuspec = Get-ChildItem -LiteralPath $versionRoot -Filter "*.nuspec" -File -ErrorAction SilentlyContinue | Select-Object -First 1
        $license = "NOASSERTION"
        $licenseConcluded = "NOASSERTION"
        $licenseComments = $null
        $licenseReference = $null
        $repositoryUrl = $null
        $checksums = @()
        if ($nuspec) {
            [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
            $licenseNode = $metadata.SelectSingleNode("//*[local-name()='license']")
            if ($licenseNode -and $licenseNode.InnerText.Trim()) {
                if ($licenseNode.GetAttribute("type") -eq "expression") {
                    $license = $licenseNode.InnerText.Trim()
                }
                elseif ($licenseNode.GetAttribute("type") -eq "file") {
                    $licenseReference = "file: " + $licenseNode.InnerText.Trim()
                }
            }
            $licenseUrlNode = $metadata.SelectSingleNode("//*[local-name()='licenseUrl']")
            if ($licenseUrlNode -and $licenseUrlNode.InnerText.Trim()) {
                $licenseReference = $licenseUrlNode.InnerText.Trim()
            }
            $repositoryNode = $metadata.SelectSingleNode("//*[local-name()='repository']")
            if ($repositoryNode -and $repositoryNode.GetAttribute("url")) {
                $repositoryUrl = $repositoryNode.GetAttribute("url")
            }
        }

        if ($id -eq "WeCantSpell.Hunspell" -and $version -eq "7.0.1") {
            $license = "MPL-1.1 OR GPL-2.0-or-later OR LGPL-2.1-or-later"
            $licenseConcluded = "LGPL-2.1-or-later"
            $licenseComments = "Upstream 7.0.1 license.txt offers the MPL/GPL/LGPL tri-license; this project elects the LGPL-2.1-or-later option. See docs/LICENSES.md and the bundled upstream license texts."
        }
        elseif (
            ($id -eq "Microsoft.NETFramework.ReferenceAssemblies" -and $version -eq "1.0.3") -or
            ($id -eq "Microsoft.NETFramework.ReferenceAssemblies.net48" -and $version -eq "1.0.3")
        ) {
            $license = "MIT"
            $licenseComments = "NuGet Gallery License Info for this exact package/version links to the Microsoft/dotnet upstream MIT license. The license is declared from that package-specific upstream reference; licenseConcluded remains NOASSERTION because this inventory does not perform file-level license analysis."
        }
        elseif (
            ($id -eq "System.Buffers" -and $version -eq "4.5.1") -or
            ($id -eq "System.Collections.Immutable" -and $version -eq "1.5.0") -or
            ($id -eq "System.Memory" -and $version -eq "4.5.4") -or
            ($id -eq "System.Numerics.Vectors" -and $version -eq "4.5.0") -or
            ($id -eq "System.Reflection.Metadata" -and $version -eq "1.6.0")
        ) {
            $license = "MIT"
            $licenseComments = "NuGet Gallery License Info for this exact package/version links to the dotnet/corefx upstream MIT license. The license is declared from that package-specific upstream reference; licenseConcluded remains NOASSERTION because this inventory does not perform file-level license analysis."
        }
        elseif ($license -eq "NOASSERTION") {
            $licenseComments = "NuGet nuspec did not provide an SPDX license expression and no package/version-specific verified license mapping exists. License reference: $licenseReference. Repository metadata: $repositoryUrl. Manual review required."
        }

        $nupkg = Get-ChildItem -LiteralPath $versionRoot -Filter "*.nupkg" -File -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($nupkg) {
            $checksums += @{
                algorithm = "SHA256"
                checksumValue = (Get-FileHash -LiteralPath $nupkg.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        }

        $packageSpdxId = New-SpdxIdentifier "SPDXRef-Package" $key
        $purl = "pkg:nuget/$($id.ToLowerInvariant())@$version"
        $packages[$key] = @{
            SPDXID = $packageSpdxId
            name = $id
            versionInfo = $version
            downloadLocation = "NOASSERTION"
            filesAnalyzed = $false
            licenseConcluded = $licenseConcluded
            licenseDeclared = $license
            copyrightText = "NOASSERTION"
            checksums = $checksums
            externalRefs = @(@{
                referenceCategory = "PACKAGE-MANAGER"
                referenceType = "purl"
                referenceLocator = $purl
            })
        }
        if ($licenseComments) {
            $packages[$key].licenseComments = $licenseComments
        }
    }

    foreach ($key in ($projectPackageKeys | Select-Object -Unique)) {
        $relationships += @{
            spdxElementId = $projectId
            relationshipType = "DEPENDS_ON"
            relatedSpdxElement = $packages[$key].SPDXID
        }
    }
}

if ($packages.Count -eq 0) {
    throw "The restored solution did not resolve any NuGet packages; refusing to emit an empty SBOM."
}

$document = @{
    spdxVersion = "SPDX-2.3"
    dataLicense = "CC0-1.0"
    SPDXID = "SPDXRef-DOCUMENT"
    name = "PersianProofreader-NuGet-Dependencies"
    documentNamespace = "https://spdx.org/spdxdocs/PersianProofreader-NuGet-$([Guid]::NewGuid().ToString())"
    creationInfo = @{
        creators = @("Tool: PersianProofreader-Generate-NuGetSbom.ps1")
        created = [DateTime]::UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
        comment = "NuGet package inventory from restored project.assets.json files. Non-NuGet vendored code, dictionaries, and data are covered separately by LICENSES.md and THIRD-PARTY-NOTICES.md."
    }
    packages = @($projectPackages) + @($packages.Values | Sort-Object name, versionInfo)
    relationships = $relationships
}

$outputFullPath = Join-Path $repoRoot $OutputPath
$outputDirectory = Split-Path -Parent $outputFullPath
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$document | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $outputFullPath -Encoding UTF8

$written = Get-Content -LiteralPath $outputFullPath -Raw | ConvertFrom-Json
$declaredIds = @("SPDXRef-DOCUMENT") + @($written.packages | ForEach-Object { $_.SPDXID })
$relationshipTargets = @($written.relationships | ForEach-Object { $_.relatedSpdxElement })
$relationshipSources = @($written.relationships | ForEach-Object { $_.spdxElementId })
$unresolved = @($relationshipTargets + $relationshipSources | Where-Object { $_ -notin $declaredIds })
$describedProjects = @($written.relationships | Where-Object {
    $_.spdxElementId -eq "SPDXRef-DOCUMENT" -and $_.relationshipType -eq "DESCRIBES"
})
if ($written.spdxVersion -ne "SPDX-2.3" -or
    $written.packages.Count -ne ($packages.Count + $projectPackages.Count) -or
    $written.relationships.Count -ne $relationships.Count -or
    $describedProjects.Count -ne $projectPackages.Count -or
    $unresolved.Count -gt 0) {
    throw "Generated SPDX document failed its structural self-check."
}
Write-Host "Generated SPDX 2.3 NuGet SBOM: $($packages.Count) unique packages, $($projectIds.Count) restored projects."
Write-Host "Output: $outputFullPath"
