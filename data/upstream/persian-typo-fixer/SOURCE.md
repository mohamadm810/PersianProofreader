# Persian Typo Fixer — source provenance

- Upstream repository: https://github.com/TheGreatAzizi/Persian-Typo-Fixer
- Reviewed upstream commit: `1cc5c73209379e042151739017f6f21d5d9d8986` (2026-10-21).
- Source files reviewed: `fixes.js` (header version `v1.11.0`) and `WORDS.md`.
- License: MIT; copyright TheAzizi (2026). See this directory's `LICENSE`.
- Reused material: selected rule tables and lexical pairs, ported into `UpstreamPersianLexiconAnalyzer` and related review-only analyzers; the `ptfFixTashkeel` exception preserving conventional Persian tanwin after alef (`اً`) is applied in `ArabicCharacterAnalyzer`.
- Not imported: browser content-script automation, popup/options UI, settings storage, and automatic rewrite pipeline.
- Local changes: Word issue model, Unicode token boundaries, original-offset mapping, and tests; all adapted suggestions require explicit user action.
