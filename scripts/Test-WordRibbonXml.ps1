[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$ribbonPath = Join-Path $PSScriptRoot '..\src\PersianProofreader.AddIn\ProofreaderRibbon.cs'
$ribbonPath = [System.IO.Path]::GetFullPath($ribbonPath)
if (!(Test-Path -LiteralPath $ribbonPath -PathType Leaf)) {
    throw "Ribbon implementation was not found: $ribbonPath"
}

$source = Get-Content -LiteralPath $ribbonPath -Raw
$match = [regex]::Match(
    $source,
    'return\s+@"(?<xml>.*?)";',
    [System.Text.RegularExpressions.RegexOptions]::Singleline)
if (!$match.Success) {
    throw 'Could not extract the Ribbon XML literal from ProofreaderRibbon.GetCustomUI.'
}

# C# verbatim strings escape a quote by doubling it.
$xmlText = $match.Groups['xml'].Value.Replace('""', '"')
$document = New-Object System.Xml.XmlDocument
$document.XmlResolver = $null
try {
    $document.LoadXml($xmlText)
}
catch {
    throw "The Word Ribbon XML is not well-formed: $($_.Exception.GetType().FullName)"
}

$namespace = New-Object System.Xml.XmlNamespaceManager($document.NameTable)
$namespace.AddNamespace('r', 'http://schemas.microsoft.com/office/2009/07/customui')
$root = $document.DocumentElement
if ($root.LocalName -ne 'customUI' -or $root.NamespaceURI -ne 'http://schemas.microsoft.com/office/2009/07/customui') {
    throw 'Ribbon XML must use the Office 2009/07 customUI namespace and customUI root.'
}
if (!$root.SelectSingleNode('/r:customUI/r:ribbon/r:tabs/r:tab[@id="tabPersianProofreader"]', $namespace)) {
    throw 'The Persian Proofreader Ribbon tab is missing.'
}

$ids = @($document.SelectNodes('//*[@id]') | ForEach-Object { $_.GetAttribute('id') })
$duplicates = @($ids | Group-Object | Where-Object { $_.Count -gt 1 })
if ($duplicates.Count -gt 0) {
    throw ('Ribbon control IDs must be unique: ' + (($duplicates | ForEach-Object { $_.Name }) -join ', '))
}

$callbacks = @{}
foreach ($attribute in @('onAction','getLabel','onLoad')) {
    foreach ($node in $document.SelectNodes("//*[@$attribute]")) {
        $callbacks[$node.GetAttribute($attribute)] = $true
    }
}
foreach ($callback in $callbacks.Keys) {
    if ($source -notmatch ('\b' + [regex]::Escape($callback) + '\s*\(')) {
        throw "Ribbon callback '$callback' is declared in XML but has no matching implementation."
    }
}

foreach ($required in @('btnToggleProofreader','btnIndent','btnJustify','btnCheckIndent','btnToggleTheme','btnAboutLicense')) {
    if (!$document.SelectSingleNode("//*[@id='$required']")) {
        throw "Required Ribbon control is missing: $required"
    }
}

Write-Host ("Word Ribbon XML is well-formed; {0} unique control IDs and {1} callback implementations verified." -f $ids.Count, $callbacks.Count)
