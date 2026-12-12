# Virastyar source provenance

- Upstream repository: https://github.com/alishakiba/virastyar
- Snapshot commit: 3100fd7c8be9506164c21294cb6eb6ae05533d14
- Upstream project: Virastyar 1.3.1; copyright © 2011 SCICT.
- Original authors of the reused keyboard files: Omid Kashefi and Mitra Nasri.
- License: GNU General Public License version 3, or (at the user's option) any later version. The complete upstream COPYING file is stored beside this document.
- Scope note: the upstream README describes Virastyar as a Microsoft Word add-in, but the explicit GPLv3 section 7 additional-permission notice was found in certain spell-checker source files, not in these three keyboard helper files. This project does not rely on that separate exception for the keyboard helper; the helper is treated as GPL-3.0-or-later.

## Files reused unchanged

| Upstream path | Local path |
|---|---|
| StringDistance/StringDistance.Lib/Keyboard.cs | src/PersianProofreader.Core/Upstream/Virastyar/Keyboard.cs |
| StringDistance/StringDistance.Lib/KeyboardConfig.cs | src/PersianProofreader.Core/Upstream/Virastyar/KeyboardConfig.cs |
| StringDistance/StringDistance.Lib/KeyboardKey.cs | src/PersianProofreader.Core/Upstream/Virastyar/KeyboardKey.cs |

The classes are used only to calculate normalized geometric proximity between Persian keyboard keys. The spelling ranker consults that proximity only after the existing score and edit distance are tied, as a final deterministic ranking tie-breaker. This does not classify a word as incorrect, change the maximum accepted edit distance, or authorize automatic document replacement.

No Virastyar spell-checker engine, UI, Word interop layer, or binary was copied. The upstream files listed above are included unchanged; the project-specific adapter/ranking call remains in SpellAnalyzer.
