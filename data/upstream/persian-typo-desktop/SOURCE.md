# Persian Typo Fixer Desktop — source provenance

- Upstream repository: https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- Upstream snapshot: `31f14010b5b8a75147699f6d62db6352af3d9911`
- Source file reviewed: `dotnet/src/PersianTypoFixer.Core/Dictionaries.cs`
- License: MIT; copyright TheAzizi (2026). See this directory's `LICENSE`.
- Reused material: selected entries from `CommonTypos` and `StemFixes` in `Dictionaries.cs`, plus the `BareDomain`, `EllipsisRe` and `PercentRe` regex patterns in `Fixer.cs`, adapted into the existing review-only `UpstreamPersianLexiconAnalyzer` and `PunctuationAnalyzer`.
- Local changes: all entries remain suggestions requiring explicit user action; no automatic document mutation was imported. Unicode token boundaries, original-offset mapping, and regression tests are handled by this project.
- Not imported: the upstream `Fixer.cs` bulk automatic text-rewrite pipeline or platform/UI code. Only its bare-domain recognition and punctuation pattern declarations were adapted; the existing protocol/URL and email protection in this project predates this reuse; they generate review-only issues and never mutate Word text by themselves.
