$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$vendorRoot = Join-Path $repositoryRoot 'vendor/virastyar'
$expectedRevision = '3100fd7c8be9506164c21294cb6eb6ae05533d14'
$actualRevision = (& git -C $vendorRoot rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $actualRevision -ne $expectedRevision) {
    throw "Refusing to patch an unexpected Virastyar revision: $actualRevision"
}

$assemblyInfoPath = Join-Path $vendorRoot 'PersianVerb/PersianVerb.Lib/Properties/AssemblyInfo.cs'
$assemblyInfo = [System.IO.File]::ReadAllText($assemblyInfoPath)
$wildcardVersion = '[assembly: AssemblyVersion("1.3.1.*")]'
$fixedVersion = '[assembly: AssemblyVersion("1.3.1.23122")]'
if ($assemblyInfo.Contains($wildcardVersion)) {
    $assemblyInfo = $assemblyInfo.Replace($wildcardVersion, $fixedVersion)
    [System.IO.File]::WriteAllText($assemblyInfoPath, $assemblyInfo, [System.Text.UTF8Encoding]::new($true))
}
elseif (!$assemblyInfo.Contains($fixedVersion)) {
    throw 'Unexpected pinned Virastyar assembly version declaration.'
}
Write-Host 'Pinned conjugation assembly identity to the version required by the bundled spell-checker.'

$sourcePath = Join-Path $vendorRoot 'PersianVerb/PersianVerb.Lib/VSpellChecker.cs'
$source = [System.IO.File]::ReadAllText($sourcePath)
$broken = 'patternMaker.setNamingMode(ENUM_PATTERN_NAMING.UNNAMED);'
$fixed = 'patternMaker.setNamingMode(ENUM_PATTERN_NAMING.NAMED);'

if ($source.Contains($fixed)) {
    Write-Host 'Virastyar named-capture fix is already applied.'
}
else {
    $occurrences = ([regex]::Matches($source, [regex]::Escape($broken))).Count
    if ($occurrences -ne 1) {
        throw "Expected exactly one incompatible UNNAMED pattern mode call; found $occurrences."
    }

    $source = $source.Replace($broken, $fixed)
    [System.IO.File]::WriteAllText(
        $sourcePath,
        $source,
        [System.Text.UTF8Encoding]::new($true)
    )
    Write-Host 'Applied the minimal named-capture compatibility patch.'
}

# Add fail-fast diagnostics around the legacy pattern loop. The original
# NullReferenceException was swallowed by the adapter, so this identifies
# whether the pattern list contains a null entry or a specific pattern fails.
$diagnosticPatched = @'
        public bool CheckSpell(string word)
        {
            if (this.m_ptternList == null)
                throw new InvalidOperationException("Virastyar pattern list is null.");
            if (this.m_ptternList.Count == 0)
                throw new InvalidOperationException("Virastyar pattern list is empty.");

            List<VerbMatch> vmL = new List<VerbMatch>();
            bool correct = false;

            for (int i = 0; i < this.m_ptternList.Count; i++)
            {
                VerbPattern pattern = this.m_ptternList[i];
                if (pattern == null)
                    throw new InvalidOperationException("Virastyar pattern list contains a null entry at index " + i + ".");

                try
                {
                    vmL = pattern.findMe(word);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        "Virastyar pattern execution failed at index " + i +
                        "; count=" + pattern.count +
                        "; tense=" + pattern.verbTime +
                        "; passivity=" + pattern.verbPassivity +
                        "; type=" + pattern.verbType + ".", ex);
                }

                if (vmL == null)
                    throw new InvalidOperationException("Virastyar pattern returned a null match list at index " + i + ".");
                if (vmL.Count > 0)
                {
                    correct = true;
                    break;
                }
            }
            return correct;
        }
'@
if ($source.Contains('Virastyar pattern list is null.')) {
    Write-Host 'Virastyar pattern diagnostics are already applied.'
}
else {
    $diagnosticPattern = '(?ms)^        public bool CheckSpell\(string word\)\s*\{.*?^        \}'
    $diagnosticRegex = [regex]::new($diagnosticPattern)
    if ($diagnosticRegex.Matches($source).Count -ne 1) {
        throw 'Expected exactly one VSpellChecker.CheckSpell method for diagnostic instrumentation.'
    }
    $source = $diagnosticRegex.Replace($source, [System.Text.RegularExpressions.MatchEvaluator]{
        param($match)
        $diagnosticPatched
    }, 1)
    [System.IO.File]::WriteAllText(
        $sourcePath,
        $source,
        [System.Text.UTF8Encoding]::new($true)
    )
    Write-Host 'Added fail-fast diagnostics to the Virastyar pattern loop.'
}

# Fix the upstream primary verb-type bit mask. The enum's INVALID
# sentinel (0x00010000) is not the storage mask for SADE/PISHVANDI/
# PISHVANDI_MORAKKAB/MORAKKAB (bits 24-27). Using the sentinel as a mask
# made getTenseType() return INVALID, so PatternMaker inserted null entries.
$verbSourcePath = Join-Path $vendorRoot 'PersianVerb/PersianVerb.Lib/Verb.cs'
$verbSource = [System.IO.File]::ReadAllText($verbSourcePath)
$brokenGetMask = 'Int32 mask = Convert.ToInt32(ENUM_VERB_TYPE.INVALID);'
$fixedGetMask = 'Int32 mask = 0x0F000000;'
$brokenSetMask = 'this.ID = this.ID & ~Convert.ToInt32(ENUM_VERB_TYPE.INVALID);'
$fixedSetMask = 'this.ID = this.ID & ~0x0F000000;'

if ($verbSource.Contains($brokenGetMask)) {
    $verbSource = $verbSource.Replace($brokenGetMask, $fixedGetMask)
}
elseif (!$verbSource.Contains($fixedGetMask)) {
    throw 'Unexpected Verb.getTenseType bit-mask implementation.'
}
if ($verbSource.Contains($brokenSetMask)) {
    $verbSource = $verbSource.Replace($brokenSetMask, $fixedSetMask)
}
elseif (!$verbSource.Contains($fixedSetMask)) {
    throw 'Unexpected Verb.setTenseType bit-mask implementation.'
}
[System.IO.File]::WriteAllText(
    $verbSourcePath,
    $verbSource,
    [System.Text.UTF8Encoding]::new($true)
)
Write-Host 'Fixed Virastyar primary verb-type bit mask (0x0F000000).'

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
if (!(Test-Path $vswhere)) {
    throw "Visual Studio locator was not found: $vswhere"
}
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/MSBuild.exe' | Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($msbuild) -or !(Test-Path $msbuild)) {
    throw 'Visual Studio MSBuild was not found.'
}

$project = Join-Path $vendorRoot 'PersianVerb/PersianVerb.Lib/PersianVerb.Lib.csproj'
# The pinned upstream project resolves SCICT.Utility from vendor/Lib, while
# the repository stores the redistributable binary in the sample application's Lib folder.
$sampleLibrary = Join-Path $vendorRoot 'Examples/Virastyar_SpellCheck_Sample1/Virastyar_SpellCheck_Sample1/Lib'
$utilitySource = Join-Path $sampleLibrary 'SCICT.Utility.dll'
$buildLibrary = Join-Path $vendorRoot 'Lib'
if (!(Test-Path $utilitySource)) {
    throw "Required upstream build reference is missing: $utilitySource"
}
New-Item -ItemType Directory -Path $buildLibrary -Force | Out-Null
Copy-Item -LiteralPath $utilitySource -Destination (Join-Path $buildLibrary 'SCICT.Utility.dll') -Force
Write-Host 'Staged SCICT.Utility.dll at the pinned upstream project HintPath.'
& $msbuild $project /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "Patched Virastyar morphology build failed with exit code $LASTEXITCODE."
}

$builtAssembly = Join-Path $buildLibrary 'SCICT.NLP.Morphology.Inflection.Conjugation.dll'
$targetDirectory = Join-Path $vendorRoot 'Examples/Virastyar_SpellCheck_Sample1/Virastyar_SpellCheck_Sample1/Lib'
$targetAssembly = Join-Path $targetDirectory 'SCICT.NLP.Morphology.Inflection.Conjugation.dll'
if (!(Test-Path $builtAssembly)) {
    throw "The patched morphology assembly was not produced: $builtAssembly"
}

# The checked-in sample SpellChecker binary was compiled against the old
# public-key token (ff2cf56caa65669b). The pinned source tree contains the
# matching private signing key, but rebuilding Conjugation with it produces
# a different token (d824f80df75598a7). Rebuild SpellChecker against that
# exact output instead of shipping an incompatible prebuilt SpellChecker DLL.
$spellCheckerDependencies = @(
    'SCICT.NLP.Morphology.Inflection.dll',
    'SCICT.NLP.Utility.StringDistance.dll',
    'SCICT.NLP.Utility.WordContainer.dll',
    'SCICT.NLP.Utility.WordGenerator.dll',
    'SCICT.PersianTools.dll'
)
foreach ($dependency in $spellCheckerDependencies) {
    $source = Join-Path $sampleLibrary $dependency
    if (!(Test-Path $source)) {
        throw "Required upstream SpellChecker reference is missing: $source"
    }
    Copy-Item -LiteralPath $source -Destination (Join-Path $buildLibrary $dependency) -Force
}
Write-Host 'Staged the pinned SpellChecker reference set in the upstream build directory.'

$spellCheckerProject = Join-Path $vendorRoot 'SpellChecker/SpellChecker.Lib/SpellChecker.Lib.csproj'
& $msbuild $spellCheckerProject /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "Rebuilding SpellChecker against the patched Conjugation assembly failed with exit code $LASTEXITCODE."
}

$spellCheckerAssembly = Join-Path $buildLibrary 'SCICT.NLP.TextProofing.SpellChecker.dll'
if (!(Test-Path $spellCheckerAssembly)) {
    throw "The rebuilt SpellChecker assembly was not produced: $spellCheckerAssembly"
}
$builtName = [System.Reflection.AssemblyName]::GetAssemblyName($builtAssembly)
$builtToken = [BitConverter]::ToString($builtName.GetPublicKeyToken()).Replace('-', '').ToLowerInvariant()

# PowerShell 7/.NET Core does not support ReflectionOnlyLoadFrom. Run this
# metadata-only inspection in Windows PowerShell 5.1 (.NET Framework), which
# is present on the Windows CI runner and supports the API.
$frameworkPowerShell = Join-Path $env:SystemRoot 'System32/WindowsPowerShell/v1.0/powershell.exe'
if (!(Test-Path $frameworkPowerShell)) {
    throw "Windows PowerShell 5.1 was not found: $frameworkPowerShell"
}
$verificationScript = Join-Path $env:TEMP ("Verify-VirastyarReferences-" + [guid]::NewGuid().ToString('N') + '.ps1')
$verificationContent = @'
param(
    [Parameter(Mandatory = $true)][string]$AssemblyPath,
    [Parameter(Mandatory = $true)][string]$ExpectedToken
)
$ErrorActionPreference = 'Stop'
$references = [System.Reflection.Assembly]::ReflectionOnlyLoadFrom($AssemblyPath).GetReferencedAssemblies()
$reference = $references | Where-Object {
    $_.Name -eq 'SCICT.NLP.Morphology.Inflection.Conjugation'
} | Select-Object -First 1
if ($null -eq $reference) {
    throw 'Rebuilt SpellChecker does not reference the expected Conjugation assembly.'
}
$actualToken = [BitConverter]::ToString($reference.GetPublicKeyToken()).Replace('-', '').ToLowerInvariant()
if ($actualToken -ne $ExpectedToken) {
    throw "Strong-name mismatch remains: SpellChecker expects $actualToken but Conjugation provides $ExpectedToken."
}
Write-Output "Verified SpellChecker -> Conjugation strong-name token: $actualToken"
'@
[System.IO.File]::WriteAllText(
    $verificationScript,
    $verificationContent,
    [System.Text.UTF8Encoding]::new($true)
)
try {
    & $frameworkPowerShell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $verificationScript -AssemblyPath $spellCheckerAssembly -ExpectedToken $builtToken
    if ($LASTEXITCODE -ne 0) {
        throw "Windows PowerShell strong-name reference verification failed with exit code $LASTEXITCODE."
    }
}
finally {
    Remove-Item -LiteralPath $verificationScript -Force -ErrorAction SilentlyContinue
}
Write-Host "Verified rebuilt SpellChecker references Conjugation with public-key token $builtToken."

Copy-Item -LiteralPath $builtAssembly -Destination $targetAssembly -Force
Copy-Item -LiteralPath $spellCheckerAssembly -Destination (Join-Path $targetDirectory 'SCICT.NLP.TextProofing.SpellChecker.dll') -Force
$stagedConjugationName = [System.Reflection.AssemblyName]::GetAssemblyName($targetAssembly)
$stagedSpellCheckerName = [System.Reflection.AssemblyName]::GetAssemblyName((Join-Path $targetDirectory 'SCICT.NLP.TextProofing.SpellChecker.dll'))
Write-Host "Patched assembly staged: $($stagedConjugationName.FullName)"
Write-Host "Rebuilt SpellChecker staged: $($stagedSpellCheckerName.FullName)"
