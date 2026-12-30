# Third-party notices

This offline application uses or incorporates the following third-party software and data. Their authors retain their respective copyrights.

## Lilak Persian Hunspell dictionary
- Original source: https://github.com/b00f/lilak
- Included snapshot: https://github.com/LibreOffice/dictionaries/tree/79195b017e6d70151337856c59e7d13d311d6630/fa_IR
- Copyright 2015 Mostafa Sedaghat Joo.
- License: Apache License 2.0.
- Files: `fa-IR.dic`, `fa-IR.aff`.
- License text: `fa_IR/LICENSE` and `fa_IR/APACHE-2.0.txt`.

## Hazm lexical frequency and informal-to-formal data
- Source: https://github.com/roshan-research/hazm
- Copyright 2013 Alireza Nourian.
- License: MIT.
- Files: `upstream/hazm/words-frequency.txt`, `upstream/hazm/iwords.dat`.
- Local adaptation: the `ایشالا` target in `iwords.dat` is normalized to the canonical `ان‌شاءالله` form; the upstream MIT license and attribution remain unchanged.
- License text: `upstream/hazm/LICENSE`.

## Persian Typo Fixer and Persian Typo Desktop
- Sources: https://github.com/TheGreatAzizi/Persian-Typo-Fixer and https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- Copyright 2026 TheAzizi.
- License: MIT.
- Use: the C# engine files `Fixer.cs`, `Dictionaries.cs` and `FixOptions.cs` are integrated through a review-only analyzer. Only common-typo and compound rules are enabled; character, spacing, ZWNJ, punctuation, digit and quote transformations remain disabled in this adapter.
- Output is diff-mapped to original document offsets. Every finding is non-automatic (`CanAutoReplace=false`); the Word document changes only after an explicit user action.
- License and provenance: `upstream/persian-typo-fixer/` and `upstream/persian-typo-desktop/`.

## DiffPlex
- NuGet version: 1.9.0; license: Apache-2.0.
- Use: computes character-level diffs for exact source-offset mapping of review suggestions.
- License text: `upstream/diffplex/LICENSE.txt`; .NET Foundation MIT notice: `upstream/dotnet-runtime/LICENSE.TXT`.

## WeCantSpell.Hunspell
- Source: https://github.com/aarondandy/WeCantSpell.Hunspell
- NuGet version: 7.0.1; tag commit `ab5709d95b2d23541984d22baa0ab2d1e783582f`.
- Copyright: original Hunspell/MySpell developers and contributors listed in the upstream notice.
- Upstream offers MPL-1.1, GPL-2.0-or-later, or LGPL-2.1-or-later. This distribution selects **LGPL-2.1-or-later**; it does not select the other alternatives.
- The library is used as an unmodified, separate dependency assembly.
- License texts and provenance: `upstream/wecantspell-hunspell/`.

The application’s own source code and third-party components are separately licensed. Consult the corresponding license files before redistributing or modifying any component.

## Virastyar Persian keyboard-distance helper
- Source: https://github.com/alishakiba/virastyar
- Snapshot: commit 3100fd7c8be9506164c21294cb6eb6ae05533d14.
- Copyright: Omid Kashefi and Mitra Nasri; Virastyar project copyright 2011 SCICT.
- Files reused: Keyboard.cs, KeyboardConfig.cs, and KeyboardKey.cs from StringDistance/StringDistance.Lib. In the local Keyboard.cs copy, only the helper class/constructor name is changed to PersianKeyboardKeyDistance to avoid a collision with the original DLL; the algorithm and layout data are unchanged.
- License: GNU GPL version 3 (GPL-3.0-only). The README describes Virastyar as a Microsoft Word add-in, but the explicit GPLv3 section 7 additional-permission notice appears in certain spell-checker source files, not in these keyboard helper files. The keyboard helper is therefore treated as GPL-3.0-only without relying on that separate exception. The upstream COPYING and source attribution are retained in data/upstream/virastyar.

## Virastyar Persian character-filter source

- Source: https://github.com/alishakiba/virastyar; pinned snapshot: `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- Files adapted: `ICharFilter.cs`, `PersianCharFilter.cs`, `StandardCharacters.cs`, `StringUtil.cs`, and `FilterResultsWithStats.cs`. Original source headers and author attributions are retained; the local `StringUtil` adaptation keeps the required `StringFromCodes` helper.
- Use: `ArabicCharacterAnalyzer` calls the upstream `PersianCharFilter.FilterChar` for additional Kaf/Yeh variants and Arabic presentation forms. Base Arabic Kaf/Yeh retain their stable dedicated rule IDs; digits, diacritics, and half-space categories remain owned by specialized analyzers. The legacy zero-width space receives a review-only ZWNJ suggestion only between Persian letters.
- Base Arabic Yeh/Kaf have dedicated high-confidence rules and may be included in the user's explicitly invoked safe batch correction, except inside recognized quotation spans. Additional upstream character variants and presentation-form compatibility suggestions remain review-only (`CanAutoReplace=false`). Legacy half-space and BOM handling remain review-only. Regression tests cover the distinction.
- License: GPL-3.0-only. The full upstream `COPYING` and attribution are preserved in `data/upstream/virastyar`; no section 7 additional permission is claimed for these files.

## Virastyar morphology-aware Persian spell checker
- Source: https://github.com/alishakiba/virastyar
- Pinned source commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- Project copyright: © 2011 Supreme Council for Information and Communication Technology (SCICT) of Iran. Spell-checker contributors credited upstream include Omid Kashefi, Sina Iravanian and Mehrdad Senobari.
- License: GNU GPL version 3; full text is `upstream/virastyar/COPYING`.
- Files used: eight original `SCICT.*.dll` assemblies and the matching `Dic.dat` and `Stem.dat` from the upstream sample distribution. The full corresponding source is pinned in `vendor/virastyar` and included in `corresponding-source.zip`.
- Integration: a thin adapter exposes the original engine as a secondary offline dictionary/suggestion provider. Findings remain review-only; no automatic replacement is performed.
