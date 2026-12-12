# Virastyar source attribution

- Upstream project: https://github.com/alishakiba/virastyar
- Pinned upstream commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`
- License applied to the copied character-filter source: GNU General Public License version 3 (GPL-3.0); full text in `COPYING`.
- Copyright notice in the upstream project: © 2011 Supreme Council for Information and Communication Technology (SCICT) of Iran. The upstream spell-checker source also credits Omid Kashefi, Sina Iravanian and Mehrdad Senobari; those names are preserved here as project contributors, not substituted for the upstream copyright notice.
- Source files used:
  - `PersianTools/PersianTools.Lib/PersianCharFilter.cs`
  - `PersianTools/PersianTools.Lib/ICharFilter.cs`
  - `PersianTools/PersianTools.Lib/FilterResultsWithStats.cs`
  - `PersianTools/PersianTools.Lib/PersianConstants.cs` (the `StandardCharacters` subset)
  - `PersianTools/PersianTools.Lib/StringUtil.cs` (only the `StringFromCodes` compatibility helper)
- Original spell-checker assemblies: the eight `SCICT.*.dll` files are taken from the upstream sample distribution at `Examples/Virastyar_SpellCheck_Sample1/Virastyar_SpellCheck_Sample1/Lib/`; their corresponding project sources remain in the pinned upstream tree. CI validates that the pinned assemblies and data files are present in the offline VSTO output; it does not claim to rebuild the legacy upstream DLLs.
- Original data: `Dic.dat` and `Stem.dat` are taken from the same upstream sample's `Data/` directory.
- Integration location: `src/PersianProofreader.Rules/Upstream/Virastyar/`.
- Local changes: the classes are placed in a project-specific namespace; the full `StringUtil` dependency is reduced to the one helper required by `PersianCharFilter`; only the standard character constants needed by that filter are retained; the existing Word analyzer consumes the upstream mapping and emits review-only suggestions.
- The complete upstream GPLv3 text is preserved in `COPYING`. No additional-permission exception is claimed for the copied character-filter files. The combined project is distributed under GPL-3.0-only; see the root `LICENSE` and `docs/LICENSES.md`.
