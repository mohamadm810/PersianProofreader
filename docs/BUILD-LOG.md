# Build and Change Log

## 2026-12-08 — Headless foundation
- Created the .NET Framework 4.8 Core and Rules projects, three MSTest projects, the headless solution, and a Windows Server 2022 GitHub Actions workflow.
- Added reference assemblies so the net48 projects can be restored and built by the .NET 8 SDK on CI.
- Kept WordAddIn and Installer outside the current solution and build scope.

## 2026-12-08 — Core contracts and analysis engine
- Added `ITextAnalyzer.AnalyzerId`, `Category`, and `Analyze(TextAnalysisContext, CancellationToken)`; `TextAnalyzerBase` supplies the compatibility string entry point.
- Added `AnalysisOptions` with disabled RuleIds/Categories, confidence threshold, suggestion limit (default 5), issue limit, context length, and error policy.
- Added progress and result contracts, including elapsed milliseconds.
- Added `TextIssueFactory` with exact source substring, surrounding context, and deterministic SHA-256-based issue IDs.
- The engine validates every issue against the original source, applies options, deduplicates by stable source-range identity, sorts results, and supports cancellation/progress.
- Hardened normalized/original offset maps with range and monotonicity validation and defensive copies.

## 2026-12-08 — Offline spelling foundation
- Added dictionary indexing, comment/blank-line filtering, personal vocabulary load/save, unrestricted Damerau-Levenshtein distance, and ranked spelling suggestions.
- Dictionary lookup prefers a local user override and falls back to the bundled dictionary beside the Core assembly.
- Empty dictionaries deliberately disable spelling findings; personal vocabulary and common ZWNJ affixes are protected.

## 2026-12-08 — Nine analyzer implementations
- Character: Arabic Yeh/Kaf, Alef Maksura, Tatweel, diacritics, and invisible controls.
- Whitespace: repeated spaces, spacing before/after punctuation, bracket spacing, and trailing-line whitespace; protects indentation, URLs, email, technical tokens, and decimal numbers.
- Half-space: missing ZWNJ for verb prefixes, plural and comparative suffixes, extra/duplicate ZWNJ, and spaces around ZWNJ.
- Punctuation: Persian punctuation forms, duplicate/invalid sequences, balanced brackets/quotes; protects URLs, email, and decimal separators.
- Repeated words, number style, dictionary-backed spelling, common writing patterns, and sentence-structure diagnostics.
- Added a factory that composes the nine analyzers in the required order.

## 2026-12-08 — Corpus and regression coverage
- Added a 126-row Persian TSV corpus: 120+ positive/negative samples covering 38 expected rule IDs plus clean examples.
- Expanded unit tests for normalization maps, tokenization, dictionary behavior, spelling safeguards, analyzer rules, issue validity, stable IDs, filtering, suggestion limits, deduplication, cancellation, and progress.
- Fixed the issue-limit implementation so it counts unique findings during collection rather than truncating before deduplication.
- Empty issue IDs now receive stable IDs; token-driven cancellation is not misreported as an analyzer failure.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48111872322
- Verified commit: `7571ea125fb0eca2173bf24d7049f7ab19ab2f5e`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 31 passed, 0 failed, 0 skipped.
- Rules.Tests: 23 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; that test validates all 126 corpus rows.
- Total automated tests: 55 passed, 0 failed, 0 skipped.

## Previous baseline
- Workflow run 106: https://github.com/mohamadm810/PersianProofreader/actions/runs/48109067103
- Commit: `68d9157fa9345a4d9e96b324b5118e9590491df7`
- 53 automated tests passed.

## Explicitly not started
- WordAddIn/VSTO integration, Word UI, installer, and in-Word end-to-end testing remain out of scope until the user explicitly starts the Word add-in phase.
