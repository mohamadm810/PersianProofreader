# WeCantSpell.Hunspell — dependency provenance

- Upstream: https://github.com/aarondandy/WeCantSpell.Hunspell
- NuGet package used by this project: `WeCantSpell.Hunspell` version `7.0.1`.
- Port author / package author: Aaron Dandy (`aarondandy`).
- Upstream license: the Hunspell-derived tri-license, MPL-1.1 / GPL-2.0-or-later / LGPL-2.1-or-later. This project elects the **GPL-2.0-or-later** option; its "or later" grant permits use under GPLv3 and is compatible with this repository's GPL-3.0-only combined distribution.
- The original license text and upstream Hunspell contributor notices are preserved in `LICENSE.txt`.
- Runtime use: `ManagedHunspellWordDictionary` calls the managed .NET `WordList` API to load the bundled `.dic` and `.aff` files, check words, and generate suggestions. No native Hunspell DLL is required.
- The dependency is consumed as a NuGet package; this repository does not copy or modify its implementation source.
