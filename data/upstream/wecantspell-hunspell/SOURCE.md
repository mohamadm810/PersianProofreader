# WeCantSpell.Hunspell — source provenance

- Upstream: https://github.com/aarondandy/WeCantSpell.Hunspell
- NuGet package: `WeCantSpell.Hunspell` version `7.0.1`.
- Tag commit: `ab5709d95b2d23541984d22baa0ab2d1e783582f`.
- Upstream notice: `LICENSE.txt` records the Hunspell tri-license: MPL 1.1 / GPL 2.0-or-later / LGPL 2.1-or-later.
- Distribution choice for this project: LGPL 2.1, with the full text in `LGPL-2.1.txt`. The original tri-license notice is retained.
- Use in this project: the package is referenced by `PersianProofreader.Core.csproj` and supplies Hunspell DIC/AFF parsing, word checking and suggestions.
- The upstream library is used unmodified and remains a separate dependency assembly. This project does not copy or modify its implementation.
- Corresponding source: the offline `corresponding-source.zip` includes the exact repository revision above and its `hunspell-origin` submodule at commit `96466a695cd1aabc2eb038e349a02b9970592d8c`; `SOURCE-REVISION.txt` records both identifiers.
- Distribution note: preserve all three notice/license files and the upstream source/version reference with every binary distribution. Recheck dependency packaging and LGPL obligations before public redistribution.
