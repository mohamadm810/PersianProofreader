# Virastyar source provenance

- Upstream repository: https://github.com/alishakiba/virastyar
- Pinned source commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`
- Upstream project: Virastyar 1.3.1; project copyright © 2011 Supreme Council for Information and Communication Technology (SCICT) of Iran.
- Spell-checker contributors credited upstream: Omid Kashefi, Sina Iravanian and Mehrdad Senobari.
- Keyboard helper contributors credited upstream: Omid Kashefi and Mitra Nasri.
- License: GNU General Public License version 3 (GPL-3.0-only for this combined project). The complete upstream `COPYING` file is stored beside this document. The project does not rely on any additional-permission exception for the keyboard helper.

## Keyboard geometry reused with a name-only compatibility adjustment

| Upstream path | Local path |
|---|---|
| StringDistance/StringDistance.Lib/Keyboard.cs | src/PersianProofreader.Core/Upstream/Virastyar/Keyboard.cs (class renamed locally) |
| StringDistance/StringDistance.Lib/KeyboardConfig.cs | src/PersianProofreader.Core/Upstream/Virastyar/KeyboardConfig.cs |
| StringDistance/StringDistance.Lib/KeyboardKey.cs | src/PersianProofreader.Core/Upstream/Virastyar/KeyboardKey.cs |

These classes calculate normalized geometric proximity between Persian keyboard keys. The local class and constructor name in `Keyboard.cs` were changed from `KeyboardKeyDistance` to `PersianKeyboardKeyDistance` only to avoid a type-name collision with the original Virastyar `SCICT.NLP.Utility.StringDistance.dll`; the algorithm and keyboard layout data are unchanged. The spelling ranker consults proximity only after its existing score and edit-distance criteria, as a final tie-breaker. This does not classify a word as incorrect, expand the maximum accepted edit distance, or authorize automatic document replacement.

## Original morphology-aware spell-checker reused through its published assemblies

- The adapter is `src/PersianProofreader.Rules/VirastyarSpellCheckerAdapter.cs`; it calls the original `SCICT.NLP.TextProofing.SpellChecker.PersianSpellChecker` API and does not reimplement the spell-checking algorithm.
- The eight unmodified `SCICT.*.dll` assemblies are taken from `Examples/Virastyar_SpellCheck_Sample1/Virastyar_SpellCheck_Sample1/Lib/` in the pinned upstream tree.
- The original `Dic.dat` and `Stem.dat` are taken from the matching `Data/` directory.
- The full pinned upstream repository is tracked as the `vendor/virastyar` submodule and is also copied into the offline corresponding-source archive. CI checks the exact submodule commit, required assemblies, dictionary data, and output packaging.
- The adapter exposes the original engine as a secondary dictionary and suggestion provider alongside Hunspell. Suggestions are filtered against the combined dictionaries and conservative edit-distance limits; all findings remain review-only and `CanAutoReplace=false`.
- Runtime processing is fully local. No network calls, telemetry, or document-text transmission are used.

## Distribution and source correspondence

The source archive contains the full upstream repository at the pinned commit, including the corresponding source for the referenced assemblies and the original license. The binaries are not claimed to have been rebuilt from source by this project; they are the unmodified sample-distribution assemblies from that same pinned upstream snapshot. Preserve this document and `COPYING` with every binary distribution.
