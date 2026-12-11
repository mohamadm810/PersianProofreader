$ErrorActionPreference = 'Stop'
$catalogPath = 'KnowledgeBase/RuleCatalog/usage/ghalat-nanevisim-entry-extract-01.fa.json'
$casesPath = 'KnowledgeBase/Tests/ghalat-nanevisim-entry-cases-01.tsv'

$catalog = Get-Content -LiteralPath $catalogPath -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $catalog.entries -or $catalog.entries.Count -eq 0) {
    throw 'Najafi entry catalog is empty.'
}

$ids = @($catalog.entries | ForEach-Object { $_.id })
$duplicates = @($ids | Group-Object | Where-Object Count -gt 1)
if ($duplicates.Count -gt 0) {
    throw ('Duplicate rule IDs: ' + (($duplicates | ForEach-Object Name) -join ', '))
}

foreach ($entry in $catalog.entries) {
    if ([string]::IsNullOrWhiteSpace($entry.id) -or
        [string]::IsNullOrWhiteSpace($entry.summary) -or
        [string]::IsNullOrWhiteSpace($entry.normativity) -or
        -not $entry.printedPage) {
        throw ('Incomplete catalog entry: ' + $entry.id)
    }
}

$lines = @(Get-Content -LiteralPath $casesPath -Encoding UTF8)
if ($lines.Count -lt 2 -or $lines[0] -ne "ruleId`ttext`texpectation`tnote") {
    throw 'Najafi TSV header is invalid or the test file has no cases.'
}

$allowedExpectations = @('pass', 'flag', 'review', 'suggestion')
for ($i = 1; $i -lt $lines.Count; $i++) {
    if ([string]::IsNullOrWhiteSpace($lines[$i])) { continue }
    $columns = $lines[$i].Split("`t")
    if ($columns.Count -ne 4) {
        throw ("Malformed TSV row {0}: expected 4 columns, found {1}." -f ($i + 1), $columns.Count)
    }
    if ($columns[0] -notin $ids) {
        throw ("Unknown rule ID on TSV row {0}: {1}" -f ($i + 1), $columns[0])
    }
    if ($columns[2] -notin $allowedExpectations) {
        throw ("Invalid expectation on TSV row {0}: {1}" -f ($i + 1), $columns[2])
    }
}

$morphologyPath = 'KnowledgeBase/RuleCatalog/usage/ghalat-nanevisim-morphology-extract-01.fa.json'
$morphologyCasesPath = 'KnowledgeBase/Tests/ghalat-nanevisim-morphology-cases-01.tsv'
$morphology = Get-Content -LiteralPath $morphologyPath -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $morphology.rules -or $morphology.rules.Count -eq 0) {
    throw 'Najafi morphology catalog is empty.'
}
$morphIds = @($morphology.rules | ForEach-Object { $_.id })
$morphDuplicates = @($morphIds | Group-Object | Where-Object Count -gt 1)
if ($morphDuplicates.Count -gt 0) {
    throw ('Duplicate morphology rule IDs: ' + (($morphDuplicates | ForEach-Object Name) -join ', '))
}
foreach ($rule in $morphology.rules) {
    if ([string]::IsNullOrWhiteSpace($rule.id) -or
        [string]::IsNullOrWhiteSpace($rule.summary) -or
        [string]::IsNullOrWhiteSpace($rule.normativity) -or
        -not $rule.printedPages) {
        throw ('Incomplete morphology rule: ' + $rule.id)
    }
}
$morphLines = @(Get-Content -LiteralPath $morphologyCasesPath -Encoding UTF8)
if ($morphLines.Count -lt 2 -or $morphLines[0] -ne "ruleId`ttext`texpectation`tnote") {
    throw 'Najafi morphology TSV header is invalid or the test file has no cases.'
}
for ($i = 1; $i -lt $morphLines.Count; $i++) {
    if ([string]::IsNullOrWhiteSpace($morphLines[$i])) { continue }
    $columns = $morphLines[$i].Split("`t")
    if ($columns.Count -ne 4 -or $columns[0] -notin $morphIds -or $columns[2] -notin $allowedExpectations) {
        throw ("Invalid morphology TSV row {0}." -f ($i + 1))
    }
}

# Historical candidate records are not executable rules. In particular, keep
# the retired context-blind mibashad rewrite out of any future rule generation.
$candidatePath = 'KnowledgeBase/Tests/source-derived-candidates.tsv'
$candidateLines = @(Get-Content -LiteralPath $candidatePath -Encoding UTF8)
$expectedCandidateHeader = "CaseId`tSourceId`tRuleId`tText`tExpected`tSuggestion`tNotes"
if ($candidateLines.Count -lt 2 -or $candidateLines[0] -ne $expectedCandidateHeader) {
    throw 'Source-derived candidate TSV header is invalid or the file has no cases.'
}
$mibashadRows = @($candidateLines | Where-Object { ($_ -split "`t", 2)[0] -eq 'NAJAFI-001' })
if ($mibashadRows.Count -ne 1) {
    throw 'Expected exactly one retired NAJAFI-001 mibashad candidate record.'
}
$mibashad = $mibashadRows[0].Split("`t")
if ($mibashad.Count -ne 7 -or $mibashad[4] -ne 'manual-review' -or
    -not [string]::IsNullOrWhiteSpace($mibashad[5])) {
    throw 'The retired mibashad rewrite must remain manual-review with no replacement suggestion.'
}

Write-Host ("Najafi knowledge base validated: {0} entries, {1} entry cases, {2} morphology rules, {3} morphology cases; retired mibashad candidate guarded." -f $catalog.entries.Count, ($lines.Count - 1), $morphology.rules.Count, ($morphLines.Count - 1))
