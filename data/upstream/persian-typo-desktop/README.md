# Persian Typo Desktop source attribution

- Upstream project: https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- Pinned upstream commit: `b3d744efab21a58ae37b544d43584df0712b352c` (main as inspected on 2026-12-12).
- Author/copyright: Mohammad Mehdi Azizi / TheAzizi.
- License: MIT; full upstream text is preserved in `LICENSE`.
- Directly integrated source files:
  - `dotnet/src/PersianTypoFixer.Core/Fixer.cs`
  - `dotnet/src/PersianTypoFixer.Core/Dictionaries.cs`
- Integration path: `src/PersianProofreader.Rules/Upstream/PersianTypoDesktop/`.
- Local compatibility changes: project-specific namespace, explicit framework usings, nullable annotation adjustment, and a culture-invariant ordinal replacement helper for .NET Framework 4.8. The correction algorithms and dictionary tables are otherwise retained from upstream. The two upstream calls using the newer three-argument `String.Replace` overload use the .NET Framework 4.8 two-argument overload. This overload uses the framework's ordinary string replacement semantics; the integration avoids compiling a regular expression in the large stem/substitution loops.
- `FixOptions.cs` is a small local compatibility surface matching only the option properties used by the copied upstream fixer. The Word integration enables only compound and common-typo rules to avoid duplicating dedicated character, half-space, punctuation, digit and quote analyzers.
- The upstream `Dictionaries.cs` states that its dictionary data was ported from the Persian Typo Fixer browser extension. Its MIT attribution and license remain in `data/upstream/persian-typo-fixer/`.
- The upstream project's 17,450-check parity fixtures and adapted runner are included under `tests/UpstreamPersianTypoParity/` and executed in this repository's CI against the vendored C# source. On local CI run #858 (commit `5118342f228ade35b3bd38c5c19b551f6bccb108`), the exact output was `TOTAL=17450 FAILS=0`. The upstream project's own CI is not substituted for local execution.
