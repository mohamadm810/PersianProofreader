[CmdletBinding()]
param(
    [string]$SolutionPath = "PersianProofreader.Headless.sln",
    [string]$OutputPath = "dist/nuget-dependencies.spdx.json"
)

$ErrorActionPreference = "Stop"
$solution = (Resolve-Path -LiteralPath $SolutionPath).Path
$repoRoot = Split-Path -Parent $solution
$assetsFiles = @(Get-ChildItem -LiteralPath $repoRoot -Path "obj/project.assets.json" -Recurse -File)
if ($assetsFiles.Count -eq 0) {
    throw "No project.assets.json files were found. Run dotnet restore first."
}

$packages = @{}
$projectIds = @()
foreach ($assetsFile in $assetsFiles) {
    $assets = Get-Content -LiteralPath $assetsFile.FullName -Raw | ConvertFrom-Json
    $projectName = [IO.Path]::GetFileName((Split-Path -Parent $assetsFile.FullName))
    $projectId = "SPDXRef-Project-" + ($projectName -replace '[^A-Za-z0-9.-]', '-')
    if ($projectIds -notcontains $projectId) { $projectIds += $projectId }

    foreach ($property in $assets.libraries.PSObject.Properties) {
        $library = $property.Value
        if ($library.type -ne "package") { continue }

        $parts = $property.Name -split '/', 2
        if ($parts.Count -ne 2) { continue }
        $id = $parts[0]
        $version = $parts[1]
        $key = "$id|$version"
        if ($packages.ContainsKey($key)) { continue }

        $packageRoot = Join-Path (Join-Path $env:USERPROFILE ".nuget/packages") $id.ToLowerInvariant()
        $versionRoot = Join-Path $packageRoot $version.ToLowerInvariant()
        $nuspec = Get-ChildItem -LiteralPath $versionRoot -Filter "*.nuspec" -File -ErrorAction SilentlyContinue | Select-Object -First 1
        $license = "NOASSERTION"
        $download = "NOASSERTION"
        $checksums = @()
        if ($nuspec) {
            [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
            $licenseNode = $metadata.SelectSingleNode("//*[local-name()='license']")
            if ($licenseNode -and $licenseNode.InnerText.Trim()) {
                if ($licenseNode.GetAttribute("type") -eq "expression") {
                    $license = $licenseNode.InnerText.Trim()
                }
            }
            $repositoryNode = $metadata.SelectSingleNode("//*[local-name()='repository']")
            if ($repositoryNode -and $repositoryNode.GetAttribute("url")) {
                $download = $repositoryNode.GetAttribute("url")
            }
        }

        $nupkg = Get-ChildItem -LiteralPath $versionRoot -Filter "*.nupkg" -File -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($nupkg) {
            $checksums += @{
                algorithm = "SHA256"
                checksumValue = (Get-FileHash -LiteralPath $nupkg.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            }
        }

        $safe = ($id + "-" + $version) -replace '[^A-Za-z0-9.-]', '-'
        $purl = "pkg:nuget/$($id.ToLowerInvariant())@$version"
        $packages[$key] = @{
            SPDXID = "SPDXRef-Package-$safe"
            name = $id
            versionInfo = $version
            downloadLocation = $download
            filesAnalyzed = $false
            licenseConcluded = "NOASSERTION"
            licenseDeclared = $license
            copyrightText = "NOASSERTION"
            checksums = $checksums
            externalRefs = @(@{
                referenceCategory = "PACKAGE-MANAGER"
                referenceType = "purl"
                referenceLocator = $purl
            })
        }
    }
}

if ($packages.Count -eq 0) {
    throw "The restored solution did not resolve any NuGet packages; refusing to emit an empty SBOM."
}

$relationships = @()
foreach ($projectId in $projectIds) {
    foreach ($package in $packages.Values) {
        $relationships += @{
            spdxElementId = $projectId
            relationshipType = "DEPENDS_ON"
            relatedSpdxElement = $package.SPDXID
        }
    }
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
    packages = @($packages.Values | Sort-Object name, versionInfo)
    relationships = $relationships
}

$outputFullPath = Join-Path $repoRoot $OutputPath
$outputDirectory = Split-Path -Parent $outputFullPath
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$document | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $outputFullPath -Encoding UTF8

$written = Get-Content -LiteralPath $outputFullPath -Raw | ConvertFrom-Json
if ($written.spdxVersion -ne "SPDX-2.3" -or $written.packages.Count -ne $packages.Count) {
    throw "Generated SPDX document failed its structural self-check."
}
Write-Host "Generated SPDX 2.3 NuGet SBOM: $($packages.Count) unique packages, $($projectIds.Count) restored projects."
Write-Host "Output: $outputFullPath"
