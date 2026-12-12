# Upstream Persian Typo Desktop parity fixtures

These fixtures are copied unchanged from:
- Project: https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- Pinned commit: `b3d744efab21a58ae37b544d43584df0712b352c`
- Original paths: `dotnet/tests/ParityRunner/Fixtures/`
- Copyright/author: Mohammad Mehdi Azizi / TheAzizi
- License: MIT; the complete upstream license is preserved at `data/upstream/persian-typo-desktop/LICENSE`.

The parity runner is adapted from the upstream `dotnet/tests/ParityRunner/Program.cs`. It reuses the upstream expected outputs and fuzz-generated cases to validate the exact C# source vendored into the Word add-in. Semantic notice tests were excluded because the current Word add-in uses its own separate review-only notice analyzer; no upstream test expectations were altered.

Fixtures: corpus2, fuzz2, fuzz3, fuzz_js_results, py_results and py_results2. They include deterministic examples and generated parity cases. The upstream project's stated 17,450-check suite is not assumed to be the exact number run here: the CI log's TOTAL is the authoritative count.
