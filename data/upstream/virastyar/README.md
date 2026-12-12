# Virastyar source attribution

- Upstream project: https://github.com/alishakiba/virastyar
- License: GNU General Public License version 3 (GPL-3.0).
- Original authors credited by upstream source: Omid Kashefi, Sina Iravanian, Mehrdad Senobari.
- Source files used:
  - `PersianTools/PersianTools.Lib/PersianCharFilter.cs`
  - `PersianTools/PersianTools.Lib/ICharFilter.cs`
  - `PersianTools/PersianTools.Lib/FilterResultsWithStats.cs`
  - `PersianTools/PersianTools.Lib/PersianConstants.cs` (the `StandardCharacters` subset)
  - `PersianTools/PersianTools.Lib/StringUtil.cs` (only the `StringFromCodes` compatibility helper)
- Integration location: `src/PersianProofreader.Rules/Upstream/Virastyar/`.
- Local changes: the full `StringUtil` dependency is reduced to the one helper required by `PersianCharFilter`; only the standard character constants needed by that filter are retained; the existing Word analyzer consumes the upstream mapping and emits review-only suggestions.
- The complete upstream GPLv3 text is preserved in `COPYING`. The combined project is distributed under GPL-3.0-only; see the root `LICENSE` and `docs/LICENSES.md`.
