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

## Persian Typo Fixer rule data
- Sources: https://github.com/TheGreatAzizi/Persian-Typo-Fixer and https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- Copyright 2026 TheAzizi.
- License: MIT.
- Use: selected rule tables, lexical pairs and punctuation patterns are adapted into review-only analyzers; the upstream bulk automatic rewriting engine is not included.
- License and provenance: `upstream/persian-typo-fixer/` and `upstream/persian-typo-desktop/`.

## WeCantSpell.Hunspell
- Source: https://github.com/aarondandy/WeCantSpell.Hunspell
- NuGet version: 7.0.1; tag commit `ab5709d95b2d23541984d22baa0ab2d1e783582f`.
- Copyright: original Hunspell/MySpell developers and contributors listed in the upstream notice.
- Upstream offers MPL-1.1, GPL-2.0-or-later, or LGPL-2.1-or-later. This distribution selects **LGPL-2.1-or-later**; it does not select the other alternatives.
- The library is used as an unmodified, separate dependency assembly.
- This distribution selects **LGPL-2.1-or-later** from the upstream alternatives; it does not select MPL-1.1 or GPL-2.0-or-later.
- License texts and provenance: `upstream/wecantspell-hunspell/`.

The application’s own source code and third-party components are separately licensed. Consult the corresponding license files before redistributing or modifying any component.

## Virastyar Persian keyboard-distance helper
- Source: https://github.com/alishakiba/virastyar
- Snapshot: commit 3100fd7c8be9506164c21294cb6eb6ae05533d14.
- Copyright: Omid Kashefi and Mitra Nasri; Virastyar project copyright 2011 SCICT.
- Files reused: Keyboard.cs, KeyboardConfig.cs, and KeyboardKey.cs from StringDistance/StringDistance.Lib. In the local Keyboard.cs copy, only the helper class/constructor name is changed to PersianKeyboardKeyDistance to avoid a collision with the original DLL; the algorithm and layout data are unchanged.
- License: GNU GPL version 3 (GPL-3.0-only). The README describes Virastyar as a Microsoft Word add-in, but the explicit GPLv3 section 7 additional-permission notice appears in certain spell-checker source files, not in these keyboard helper files. The keyboard helper is therefore treated as GPL-3.0-only without relying on that separate exception. The upstream COPYING and source attribution are retained in data/upstream/virastyar.


## Virastyar morphology-aware Persian spell checker
- Source: https://github.com/alishakiba/virastyar
- Pinned source commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- Project copyright: © 2011 Supreme Council for Information and Communication Technology (SCICT) of Iran. Spell-checker contributors credited upstream include Omid Kashefi, Sina Iravanian and Mehrdad Senobari.
- License: GNU GPL version 3; full text is `upstream/virastyar/COPYING`.
- Files used: eight original `SCICT.*.dll` assemblies and the matching `Dic.dat` and `Stem.dat` from the upstream sample distribution. The full corresponding source is pinned in `vendor/virastyar` and included in `corresponding-source.zip`.
- Integration: a thin adapter exposes the original engine as a secondary offline dictionary/suggestion provider. Findings remain review-only; no automatic replacement is performed.
