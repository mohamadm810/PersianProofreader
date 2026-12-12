[CmdletBinding()]
param(
    [string]$TemplateDirectory = (Join-Path $PWD 'vsto-template-snapshot'),
    [string]$ProjectDirectory = (Join-Path $PWD 'src/PersianProofreader.WordAddIn')
)

$ErrorActionPreference = 'Stop'
$required = @('WordAddIn.csproj', 'ThisAddIn.Designer.cs', 'ThisAddIn.Designer.xml')
foreach ($name in $required) {
    if (!(Test-Path (Join-Path $TemplateDirectory $name))) {
        throw "Official VSTO template file is missing: $name"
    }
}

if (Test-Path $ProjectDirectory) {
    Remove-Item $ProjectDirectory -Recurse -Force
}
New-Item -ItemType Directory -Path $ProjectDirectory -Force | Out-Null
$namespace = 'PersianProofreader.AddIn'

# Reuse the generated host blueprint and designer produced by the installed VS 2022 VSTO template.
$designer = Get-Content (Join-Path $TemplateDirectory 'ThisAddIn.Designer.cs') -Raw
$designer = $designer.Replace('$safeprojectname$', $namespace).Replace('$clrversion$', '4.0.30319')
Set-Content -Path (Join-Path $ProjectDirectory 'ThisAddIn.Designer.cs') -Value $designer -Encoding UTF8

$blueprint = Get-Content (Join-Path $TemplateDirectory 'ThisAddIn.Designer.xml') -Raw
$blueprint = $blueprint.Replace('$safeprojectname$', $namespace)
Set-Content -Path (Join-Path $ProjectDirectory 'ThisAddIn.Designer.xml') -Value $blueprint -Encoding UTF8

$project = Get-Content (Join-Path $TemplateDirectory 'WordAddIn.csproj') -Raw
$project = $project.Replace('{$guid2$}', '{' + [guid]::NewGuid().ToString().ToUpperInvariant() + '}')
$project = $project.Replace('$safeprojectname$', $namespace).Replace('$targetframeworkversion$', '4.8')

$sourceGroupPattern = '(?s)  <ItemGroup>\s*<Compile Include="Properties\\AssemblyInfo\.cs">.*?</ItemGroup>'
$sourceItems = @'
  <ItemGroup>
    <Compile Include="..\PersianProofreader.AddIn\**\*.cs">
      <Link>%(RecursiveDir)%(Filename)%(Extension)</Link>
    </Compile>
    <Compile Include="ThisAddIn.Designer.cs">
      <DependentUpon>ThisAddIn.Designer.xml</DependentUpon>
    </Compile>
    <None Include="ThisAddIn.Designer.xml">
      <DependentUpon>ThisAddIn.cs</DependentUpon>
    </None>
    <Compile Include="Properties\AssemblyInfo.cs" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\PersianProofreader.Core\PersianProofreader.Core.csproj" />
    <ProjectReference Include="..\PersianProofreader.Rules\PersianProofreader.Rules.csproj" />
    <ProjectReference Include="..\PersianProofreader.WordIntegration\PersianProofreader.WordIntegration.csproj" />
  </ItemGroup>

'@
$project = [regex]::Replace($project, $sourceGroupPattern, $sourceItems, 1)
if ($project -notmatch 'PersianProofreader\.WordIntegration\.csproj') {
    throw 'Could not replace the sample VSTO source items with the production project references.'
}
Set-Content -Path (Join-Path $ProjectDirectory 'PersianProofreader.WordAddIn.csproj') -Value $project -Encoding UTF8

$properties = Join-Path $ProjectDirectory 'Properties'
New-Item -ItemType Directory -Path $properties -Force | Out-Null
$assemblyInfo = @'
using System.Reflection;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("Persian Proofreader for Microsoft Word")]
[assembly: AssemblyDescription("Offline Persian proofreading add-in for Microsoft Word")]
[assembly: AssemblyCompany("PersianProofreader")]
[assembly: AssemblyProduct("PersianProofreader")]
[assembly: ComVisible(false)]
[assembly: Guid("8A75A36D-7F0D-4A6A-A3F1-5D94C4D24E1A")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
'@
Set-Content -Path (Join-Path $properties 'AssemblyInfo.cs') -Value $assemblyInfo -Encoding UTF8

$programFilesX86 = [Environment]::GetFolderPath('ProgramFilesX86')
$vswhere = Join-Path $programFilesX86 'Microsoft Visual Studio\Installer\vswhere.exe'
$installPath = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.TeamOffice -property installationPath
if (!$installPath) { throw 'Visual Studio with Office Developer Tools was not found.' }

$msbuild = Join-Path $installPath 'MSBuild\Current\Bin\MSBuild.exe'
$vstoToolsPath = Join-Path $installPath 'MSBuild\Microsoft\VisualStudio\v17.0'
if (!(Test-Path $msbuild)) { throw "MSBuild.exe was not found: $msbuild" }

# VSTO requires signed ClickOnce manifests. Use a short-lived CI-only code-signing certificate.
$certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=PersianProofreader CI Build' -CertStoreLocation 'Cert:\CurrentUser\My' -KeyExportPolicy Exportable -KeyLength 2048 -HashAlgorithm SHA256 -NotAfter (Get-Date).AddDays(365)
if (!$certificate) { throw 'Could not create the temporary CI manifest-signing certificate.' }

# Restore the headless solution first so PackageReference dependencies (including
# the managed Hunspell engine) are available to the generated legacy VSTO project.
$solutionPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'PersianProofreader.Headless.sln'
& dotnet restore $solutionPath
if ($LASTEXITCODE -ne 0) { throw "NuGet restore failed before the real Word VSTO build with exit code $LASTEXITCODE." }

Write-Host "Building real Word VSTO host project: $ProjectDirectory"
& $msbuild (Join-Path $ProjectDirectory 'PersianProofreader.WordAddIn.csproj') /t:Rebuild /m /v:minimal /p:Configuration=Release /p:Platform=AnyCPU /p:VisualStudioVersion=17.0 /p:SignManifests=true "/p:ManifestCertificateThumbprint=$($certificate.Thumbprint)" "/p:VSToolsPath=$vstoToolsPath"
if ($LASTEXITCODE -ne 0) { throw "Real Word VSTO host build failed with exit code $LASTEXITCODE." }

$output = Join-Path $ProjectDirectory 'bin\Release'
$assembly = Join-Path $output 'PersianProofreader.AddIn.dll'
if (!(Test-Path $assembly)) { throw "VSTO host assembly was not produced: $assembly" }
$noticesSource = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\LICENSES.md'
$noticesTarget = Join-Path $output 'THIRD-PARTY-NOTICES.md'
Copy-Item $noticesSource $noticesTarget -Force
if (!(Test-Path $noticesTarget)) { throw 'Third-party notices were not copied into the real VSTO output.' }
$licenseSource = Join-Path (Split-Path -Parent $PSScriptRoot) 'LICENSE'
$licenseTarget = Join-Path $output 'LICENSE'
Copy-Item $licenseSource $licenseTarget -Force
if (!(Test-Path $licenseTarget)) { throw 'The GPL-3.0 license was not copied into the real VSTO output.' }
$sourceNoticeSource = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\SOURCE-CODE.md'
$sourceNoticeTarget = Join-Path $output 'SOURCE-CODE.md'
Copy-Item $sourceNoticeSource $sourceNoticeTarget -Force
if (!(Test-Path $sourceNoticeTarget)) { throw 'The corresponding-source notice was not copied into the real VSTO output.' }
Export-Certificate -Cert $certificate -FilePath (Join-Path $output 'PersianProofreader-CI.cer') -Force | Out-Null
Write-Host "REAL_VSTO_BUILD_OK: $assembly"
