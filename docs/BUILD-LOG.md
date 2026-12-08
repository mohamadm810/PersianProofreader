# Build and Change Log

## 2026-12-08 — Initial repository bootstrap
- Created a clean headless solution targeting .NET Framework 4.8.
- Added Core and Rules projects with reference-assemblies package for CI compilation.
- Added three MSTest projects and an initial smoke-test corpus.
- Added Windows Server 2022 GitHub Actions workflow for restore, Release build, tests, and TRX artifact upload.
- No build or test result is claimed yet; the workflow must run on GitHub Actions.

## 2026-12-08 — Integrity validation and CI test isolation
- Files: src/PersianProofreader.Core/Analysis/TextIssue.cs; src/PersianProofreader.Core/Analysis/AnalysisEngine.cs; .github/workflows/build.yml
- Problem: invalid analyzer offsets were silently discarded, zero-length insertion issues were rejected, and all test projects wrote to the same TRX filename (later projects overwrote earlier results).
- Fix: expanded issue metadata and confidence/category enums; allowed valid zero-length insertion ranges; changed the engine to fail fast on null/invalid analyzer output; assigned unique TRX files and explicit test steps per project.
- Reason: invalid offsets must fail tests rather than disappear, and CI evidence must preserve every project's results.
- Commit: recorded by the GitHub contents API in the next commits.

## 2026-12-08 — Compile-failure correction round
- Files: src/PersianProofreader.Rules/ArabicCharacterAnalyzer.cs; src/PersianProofreader.Rules/WhitespaceAnalyzer.cs; tests/PersianProofreader.Rules.Tests/AnalyzerTests.cs; src/PersianProofreader.Core/Text/PersianCharacterUtility.cs
- Problem: changing Suggestions from string[] to CorrectionSuggestion[] exposed two stale string assignments/assertions; the first tokenizer foundation build also referenced a non-existent UnicodeCategory.Letter enum member.
- Fix: converted both Analyzer suggestions to structured CorrectionSuggestion objects, asserted the Replacement property, and limited Latin letter detection to ASCII A-Z/a-z.
- Reason: keep the public suggestion model strongly typed and compile against the actual .NET Framework 4.8 API.
- Fix commits: e8544a779885a511173cb1bef066ea948ae9aeeb; 475ae1e335c102747a28747129e3dfe20dea830a; e94029875d8125d74c22bfc93269a41a9e659984; 6ad4b31b7eb324c90e990a180aa367a5365bff2c.
- Verification: the first CI runs for these intermediate commits failed as expected; the run for 6ad4b31 is pending and must be inspected before declaring green.
