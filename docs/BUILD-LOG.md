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


## 2026-12-08 — Analysis engine contract hardening
- Cancellation requested by progress callbacks is now checked immediately after skipped/analyzing/completed notifications; an analyzer is not started after an `Analyzing` callback cancels the operation.
- Cancellation raised by the final analyzer progress callback is reflected in `AnalysisResult.IsCancelled`.
- Engine validates issue classification, requires each issue category to match its analyzer's declared category, validates correction suggestions, and rebuilds context snippets from the authoritative source range.

## 2026-12-08 — Spelling performance and dictionary expansion
- Suggestion lookup now snapshots dictionary words into length buckets and considers only candidates within the mathematically necessary edit-distance length bound.
- Suggestion generation is capped for tokens longer than 64 UTF-16 code units to avoid pathological matrix allocation.
- Bundled the Persian Lilak Hunspell dictionary from LibreOffice/dictionaries, pinned to upstream commit `79195b017e6d70151337856c59e7d13d311d6630`.
- Added strict Hunspell entry-count validation, flag stripping, and handling for `NEEDAFFIX` / `ONLYINCOMPOUND` entries. The current engine indexes standalone roots; it does not yet execute the complete Hunspell affix grammar.
- Added common Persian inflection suffix recognition in SpellAnalyzer and retained the source `.aff`, `.dic`, attribution, and Apache 2.0 license materials.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48116824354
- Verified commit: `c04cd314a6d66ac0e180286fa875f0a176ae1f10`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 53 passed, 0 failed, 0 skipped.
- Rules.Tests: 25 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; that test validates all 126 corpus rows.
- Total automated tests: 79 passed, 0 failed, 0 skipped.


## 2026-12-08 — Token context integrity and spelling persistence
- `TextAnalysisContext` now validates token enum values, positive lengths, exact source substrings, contiguous offsets, and complete coverage of the original UTF-16 text.
- Added regression tests for token gaps, source/value mismatch, incomplete coverage, and immutable snapshots.
- Personal vocabulary now has a save/load round-trip test covering Persian character normalization.
- Reused stateless normalizer instances in dictionary, personal-vocabulary, and spelling-analyzer hot paths.
- Added an integration assertion that spelling suggestions can retrieve `کتاب` from the bundled 100k+ Lilak word list for the transposition typo `کتبا`.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48117709939
- Verified commit: `517136ab3645388b600d85988cd802f1f48e3702`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 57 passed, 0 failed, 0 skipped.
- Rules.Tests: 25 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; that test validates all 126 corpus rows.
- Total automated tests: 83 passed, 0 failed, 0 skipped.


## 2026-12-08 — Defensive analysis options and Hunspell validation
- AnalysisEngine snapshots caller-supplied AnalysisOptions before validation and execution.
- TextAnalysisContext stores its own options snapshot and returns defensive copies, preventing caller or analyzer mutations from changing another analysis stage.
- Added regression coverage for context option isolation and mutation from progress callbacks.
- Hunspell loader now rejects malformed entries with odd-length long flags or an empty word stem.
- Added an end-to-end spelling regression using the bundled Lilak dictionary: clean Persian text remains clean and the typo `کتبب` produces `کتاب` as a suggestion.
- GitHub Actions now caches NuGet packages and cancels superseded builds on the same ref.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48119032578
- Verified commit: `f5cae456e61d0c29d87d0e01b9d04f825e6a57b3`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 60 passed, 0 failed, 0 skipped.
- Rules.Tests: 25 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; that test validates all 126 corpus rows.
- Total automated tests: 86 passed, 0 failed, 0 skipped.


## 2026-12-08 — Hunspell affix validation and offset-map property tests
- Hunspell loader now rejects cross-product (Y) affix groups instead of silently treating them as non-cross-product rules; the bundled Lilak file uses non-cross-product groups.
- Added a regression test for explicit rejection of unsupported cross-product rules.
- Added exhaustive short-sequence offset-map checks across Persian Yeh normalization, diacritic removal, tatweel removal and zero-width-space conversion. The test verifies every original boundary and every non-empty normalized range round-trip.
- Updated architecture and status documentation to reflect the actual bounded Hunspell support.

## Latest verified CI
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/48121500982
- Verified commit: `c4960de4f3f3aa008b4636e85be457c50468ef11`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 62 passed, 0 failed, 0 skipped.
- Rules.Tests: 25 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 88 passed, 0 failed, 0 skipped.


## 2026-12-08 — Affix capability boundary and exhaustive offset-map checks
- Hunspell cross-product affix groups are now rejected explicitly; the bundled Lilak affix file uses non-cross-product groups.
- Added a regression test for unsupported cross-product input.
- Added 625 short Unicode-sequence combinations to verify NormalizedText forward offsets and every normalized substring's round-trip source range.
- Updated the architecture description to match the actual supported Hunspell subset.

## Latest verified CI
- Workflow run 164: https://github.com/mohamadm810/PersianProofreader/actions/runs/48127066852
- Commit: `cb97df3b1a891b17d763a09b04d1058b88b1588f`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 64 passed, 0 failed, 0 skipped.
- Rules.Tests: 25 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 90 passed, 0 failed, 0 skipped.


## 2026-12-08 — Engine validation, cancellation and dictionary hardening
- AnalysisEngine now rejects invalid classification enums, analyzer/category mismatches and malformed correction suggestions.
- Issue context is always rebuilt from the authoritative source text and offsets, preventing analyzers from supplying misleading surrounding context.
- Cancellation requested by progress callbacks is observed before analyzer invocation and after analyzer completion/skip notifications.
- Spelling suggestions now prune dictionary candidates by feasible word-length bounds before calculating edit distance.
- Bundled the licensed Lilak Persian dictionary (104,024 entries) and implemented bounded Hunspell long-flag prefix/suffix and continuation-class validation. Unsupported cross-product and compound behavior is documented; unsupported cross-product groups fail explicitly.
- Added real-dictionary integration coverage for affixed words, known clean text and typo suggestions.
- Corrected the protected Windows-path regression expectation to match the actual path containing a space.

## Latest verified CI
- Workflow run 174: https://github.com/mohamadm810/PersianProofreader/actions/runs/48129899216
- Verified commit: `4d4c109b1b5cc9aa3fbef286863c447d4563d132`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 71 passed, 0 failed, 0 skipped.
- Rules.Tests: 27 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 99 passed, 0 failed, 0 skipped.


## 2026-12-08 — Hunspell condition validation
- Hunspell affix conditions are compiled and validated at dictionary-load time rather than first use.
- Invalid condition patterns now fail with a clear `InvalidDataException`; valid patterns use a bounded regex timeout.
- Added a regression test that isolates malformed condition syntax from other dictionary-format errors.

## Latest verified CI
- Workflow run 175: https://github.com/mohamadm810/PersianProofreader/actions/runs/48130446766
- Verified commit: `37a320da83be49c47f1faac8a8d659ca20699f0f`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 72 passed, 0 failed, 0 skipped.
- Rules.Tests: 27 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 100 passed, 0 failed, 0 skipped.


## 2026-12-08 — Unicode diacritics and Hunspell homograph correctness
- Arabic combining marks throughout the BMP Arabic blocks U+0600–U+08FF are normalized by Unicode category, while Latin combining accents remain intact.
- Hunspell dictionary entries with the same spelling now retain separate flag sets. An `ONLYINCOMPOUND` homograph can no longer suppress or contaminate affix flags belonging to a separate standalone entry.
- Added regression coverage for Arabic Extended combining marks, Latin accent preservation and duplicate Hunspell entries with conflicting flags.

## Latest verified CI
- Workflow run 181: https://github.com/mohamadm810/PersianProofreader/actions/runs/48131223463
- Verified commit: `d348d28dd39656f227ff343edc007796274e3dd0`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 75 passed, 0 failed, 0 skipped.
- Rules.Tests: 27 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 103 passed, 0 failed, 0 skipped.


## 2026-12-08 — Protected URL boundary handling
- Tokenizer now preserves balanced parentheses and square brackets inside protected URLs while separating unmatched closing punctuation and sentence-ending punctuation.
- Added regression coverage for balanced and unmatched URL parentheses and exact source reconstruction.

## Latest verified CI
- Workflow run 183: https://github.com/mohamadm810/PersianProofreader/actions/runs/48131650599
- Verified commit: `05036cd731962c8f25b40cca98284bd52e06108f`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 76 passed, 0 failed, 0 skipped.
- Rules.Tests: 27 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 104 passed, 0 failed, 0 skipped.


## 2026-12-08 — Dictionary override precedence
- Dictionary path resolution now prefers a complete local Hunspell `.dic` + `.aff` pair, then a user's legacy `persian-dictionary.txt`, then the bundled Hunspell dictionary.
- An incomplete local Hunspell pair no longer shadows a valid legacy user dictionary.
- Added isolated temporary-directory tests for all three precedence cases.

## Latest verified CI
- Workflow run 185: https://github.com/mohamadm810/PersianProofreader/actions/runs/48132180617
- Verified commit: `6bc0033e4d2c6cf75543bb063ea723992bea85f9`
- Release build: successful, 0 warnings, 0 errors.
- Core.Tests: 77 passed, 0 failed, 0 skipped.
- Rules.Tests: 27 passed, 0 failed, 0 skipped.
- Corpus.Tests: 1 passed, 0 failed, 0 skipped; the test validates all 126 corpus rows.
- Total automated tests: 105 passed, 0 failed, 0 skipped.


## 2026-12-12 — Virastyar Persian keyboard-distance reuse
- Reused the upstream Virastyar keyboard geometry classes unchanged (Keyboard.cs, KeyboardConfig.cs, KeyboardKey.cs) and retained the complete GPL COPYING, author attribution, source URL, and pinned commit.
- Applied keyboard proximity only as a final tie-breaker after the existing score and edit distance are tied; the existing edit-distance threshold, dictionary checks, contextual ranking, and manual-only correction rule remain authoritative.
- Added a regression test for the adjacent Persian keys ش/س and verified that the candidate remains review-only.
- Added the upstream license/provenance files to the offline package validation list.

## Verified CI result — 2026-12-12
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/49012679693
- Verified source commit: `c1519c0938d218a1581b36ca958843fc0ccb857e`.
- Actual Word VSTO host: built successfully with the Windows runner's Visual Studio 2022 Office tooling.
- Release build and Add-in UI compile surface: successful.
- Core tests: 109 passed, 0 failed.
- Rules tests: 104 passed, 0 failed; includes the Virastyar keyboard-ranking regression test and guillemet planner tests.
- Corpus tests: 1 passed, 0 failed.
- Word integration tests: 13 passed, 0 failed.
- Total automated tests: 227 passed, 0 failed.
- Offline Word test bundle: generated and uploaded (about 42.8 MB); lightweight update package: generated and uploaded (about 1.0 MB).
- The CI build does not substitute for launching Word 2021 x64 on the target PC; that final real-Office acceptance test remains outstanding.


## GPL corresponding-source packaging — 2026-12-12
- Added the root GPL-3.0-only project license and documented the Virastyar keyboard helper's exact license scope.
- The full offline Word test bundle now includes a `git archive` source snapshot and its exact revision marker.
- The lightweight update ZIP now includes the same corresponding-source ZIP and SHA-256 manifest entry.
- Both the package validator and the in-place updater reject a missing or hash-mismatched source archive; package validation also checks that the key source files and license are present.
- This compliance packaging is not a substitute for final legal review of all third-party dependencies and redistribution terms.


## 2026-12-13 — Original Virastyar spell engine as an offline secondary dictionary
- Reused the original Virastyar Persian spell-checker API through a thin, lock-protected adapter; Hunspell remains the primary dictionary and suggestion engine.
- Bundled the upstream SCICT assemblies plus the matching `Dic.dat` and `Stem.dat`; all runtime lookup and suggestions remain local.
- The fallback is conservative: a suggestion is emitted only if one of the two dictionaries accepts it and it passes the existing edit-distance filter. Manual-only correction and `CanAutoReplace=false` remain unchanged.
- Added deterministic fallback tests, original-engine dictionary/transposition tests, and a production clean-corpus test using Hunspell + Hazm + Virastyar.
- Pinned the full upstream source as a Git submodule; the offline corresponding-source archive contains the complete pinned source tree and license attribution. The local keyboard-helper class name was changed only to avoid a type-name collision with the original Virastyar DLL; its algorithm/layout data are unchanged.

## Verified CI — Virastyar integration, 2026-12-13
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/49082005550
- Verified commit: `d998a5d5a694e18f391d9aab35d976eedbe94c62`
- Actual Word VSTO host build: successful.
- Release build and Add-in UI compile surface: successful.
- Core: 109/109; Rules: 114/114; Corpus: 2/2; Word Integration: 13/13.
- Total: **238 passed, 0 failed, 0 skipped, 0 not executed**; TRX counters were parsed independently.
- The original Virastyar engine loaded and passed its adapter tests in a 64-bit test process; the CI submodule/assembly check also passed.
- Offline Word test bundle: 63,746,278 bytes. Lightweight update package: 11,744,342 bytes.
- Independently checked the update ZIP manifest: all 56 SHA-256 entries matched. The corresponding-source ZIP contains 1,450 entries, including the exact pinned Virastyar source and `SOURCE-REVISION.txt`.
- This does not substitute for launching the add-in inside the user's installed Word 2021 x64. That real-Office acceptance test remains outstanding.


## Second full Build + Release verification — 2026-12-13
- Workflow run: https://github.com/mohamadm810/PersianProofreader/actions/runs/49082292160
- Commit: `c1fb3123b4045f347e4f320755cca7cddcb09536`
- Actual Word VSTO host build, Release build, offline test bundle, and updater validation: all successful.
- Core: 109/109; Rules: 116/116; Corpus: 2/2; Word Integration: 13/13.
- Total: **240 passed, 0 failed, 0 skipped, 0 not executed**.
- The 64-bit engine smoke test passed. Two additional tests verify that Virastyar data is resolved from the stable installation directory before VSTO shadow-copy paths, and falls back to the assembly directory for development/test deployments.
- This is the second full successful Build + Release verification after the Virastyar integration. Actual Word 2021 x64 interactive acceptance remains outstanding.
