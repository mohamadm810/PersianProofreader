# Build and Change Log

## 2026-12-08 — Headless foundation
- Created the .NET Framework 4.8 Core and Rules projects, three MSTest projects, the headless solution, and a Windows Server 2022 GitHub Actions workflow.
- Added reference assemblies so the net48 projects can be restored and built by the .NET 8 SDK on CI.
- Kept WordAddIn and Installer outside the current solution and build scope.

## 2026-12-08 — Core contracts and analysis engine
- Added analyzer contracts, analysis options, progress/result contracts, stable issue IDs, source-range validation, filtering, sorting, deduplication, and cancellation handling.
- MaximumIssues now counts unique findings during collection; empty issue IDs receive stable IDs.
- Token-driven cancellation is not misreported as an analyzer failure.
- TextAnalysisContext snapshots its token list into a read-only collection and rejects null tokens or a normalized-text object derived from a different source string.

## 2026-12-08 — Offline spelling foundation
- Added dictionary indexing, comment/blank-line filtering, personal vocabulary load/save, unrestricted Damerau-Levenshtein distance, and ranked spelling suggestions.
- Dictionary lookup prefers a local user override and falls back to the bundled dictionary beside the Core assembly.
- Empty dictionaries deliberately disable spelling findings; personal vocabulary and common ZWNJ affixes are protected.

## 2026-12-08 — Nine analyzer implementations
- Character, whitespace, half-space, punctuation, repeated-word, number-style, spelling, common-writing, and sentence-structure analyzers.
- Added a factory that composes the nine analyzers in the required order.

## 2026-12-08 — Unicode tokenizer hardening
- Combining marks now remain attached to their preceding word character instead of becoming separate tokens.
- Supplementary Unicode scalars are emitted as complete UTF-16 token ranges; emoji variation selectors, skin-tone modifiers, and ZWJ-linked sequences are kept together.
- Corrected classification of single-character Latin tokens.
- Added regression coverage for combining diacritics, emoji family sequences, skin-tone modifiers, and contiguous token offset coverage across Persian, Latin, CRLF, numbers, and supplementary characters.

## 2026-12-08 — Bidirectional normalization-map validation
- NormalizedText now checks that the original-to-normalized and normalized-to-original offset maps are mutually consistent, in addition to validating monotonicity and range bounds.
- Added a regression test that rejects internally inconsistent maps.

## 2026-12-08 — Corpus and regression coverage
- Added a 126-row Persian TSV corpus covering 38 expected rule IDs plus clean examples.
- Expanded tests for normalization maps, tokenization, dictionary behavior, spelling safeguards, analyzer rules, issue validity, stable IDs, filtering, suggestion limits, deduplication, cancellation, and progress.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48113820629
- Verified commit: `d1152a10866ca558676b9e22a84b689d6e847a20`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 39 passed, 0 failed, 0 skipped.
- Rules.Tests: 23 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; that test validates all 126 corpus rows.
- Total automated tests: 63 passed, 0 failed, 0 skipped.

## Previous verified baseline
- Workflow run 127: https://github.com/mohamadm810/PersianProofreader/actions/runs/48113365555
- Commit: `5f2efd007a6135a32744b9d7a4e68c0efcc56581`
- 62 automated tests passed.

## Explicitly not started
- WordAddIn/VSTO integration, Word UI, installer, and in-Word end-to-end testing remain out of scope until the user explicitly starts the Word add-in phase.
