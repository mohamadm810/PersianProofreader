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
