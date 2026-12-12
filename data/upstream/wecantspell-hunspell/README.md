# WeCantSpell.Hunspell — dependency provenance

- Upstream: https://github.com/aarondandy/WeCantSpell.Hunspell
- NuGet package used by this project: `WeCantSpell.Hunspell` version `7.0.1`.
- Exact corresponding source: upstream commit `ab5709d95b2d23541984d22baa0ab2d1e783582f` (release 7.0.1).
- Pinned Hunspell origin submodule: `96466a695cd1aabc2eb038e349a02b9970592d8c`.
- Port author / package author: Aaron Dandy (`aarondandy`).
- Upstream license: the Hunspell-derived tri-license, MPL-1.1 / GPL-2.0-or-later / LGPL-2.1-or-later. This project elects the **GPL-2.0-or-later** option; its "or later" grant permits use under GPLv3 and is compatible with this repository's GPL-3.0-only combined distribution.
- The original license text and upstream Hunspell contributor notices are preserved in `LICENSE.txt`.
- The complete upstream source and the pinned `hunspell-origin` submodule are copied into `vendor/wecantspell-hunspell` in the offline corresponding-source bundle; the build refuses to produce an update ZIP if this source is missing.
- Runtime use: `ManagedHunspellWordDictionary` calls the managed .NET `WordList` API to load the bundled `.dic` and `.aff` files, check words, and generate suggestions. No native Hunspell DLL is required.
- The dependency is consumed as a NuGet package; this repository does not copy or modify its implementation source.
