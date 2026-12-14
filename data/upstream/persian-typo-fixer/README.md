# Persian Typo Fixer — upstream source

- Upstream: https://github.com/TheGreatAzizi/Persian-Typo-Fixer
- Author: TheAzizi (repository README identifies the developer as TheAzizi).
- Pinned upstream revision: `1cc5c73209379e042151739017f6f21d5d9d8986` (main, inspected 2026-12-12).
- License: MIT. The complete upstream license is preserved as `LICENSE` in this directory; copyright notice: Copyright (c) 2026 TheAzizi.
- Preserved upstream materials:
  - `fixes.js`: original JavaScript correction engine, retained for provenance and side-by-side audit; it is not loaded or executed by the Word add-in.
  - `WORDS.md`: upstream lexical/semantic examples, retained as reference material.
- Runtime integration: the Word add-in does not execute this browser extension. Its C# correction path uses the separately attributed C# implementation from Persian Typo Desktop; selected semantic cases and 357 lexical/compound rules have been reviewed and adapted into the project's own analyzers. See `docs/UPSTREAM-COMPONENTS-FA.md` and `docs/LICENSES.md`.
- Local changes: this README records provenance; no claim is made that the JavaScript extension itself is a runtime dependency.
