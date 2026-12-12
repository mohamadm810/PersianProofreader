# Corresponding source code

This Word add-in is a GPL-3.0-only combined work. Every binary distribution must be accompanied by the corresponding source under the same license terms.

The offline Word test bundle includes a `source/` directory containing:
- The complete project source, tests, build/install/update scripts, project files, and license notices from the exact repository commit used for the build.
- The complete pinned Virastyar source submodule at commit `3100fd7c8be9506164c21294cb6eb6ae05533d14`, including the source corresponding to the spell-checker assemblies and the character filter.
- The complete WeCantSpell.Hunspell source at release commit `ab5709d95b2d23541984d22baa0ab2d1e783582f`, together with the pinned Hunspell origin submodule at `96466a695cd1aabc2eb038e349a02b9970592d8c`. This is the exact source corresponding to NuGet package version 7.0.1; its tri-license text is preserved and this project elects GPL-2.0-or-later.
- The original Virastyar GPLv3 license, Hunspell upstream notices, and all project attribution records.

The lightweight update ZIP also carries `corresponding-source.zip`; its SHA-256 is recorded in `manifest.json` and validated before the updater changes installed files. The updater does not need internet access to obtain the source.

The source is also available in the repository at:
https://github.com/mohamadm810/PersianProofreader

For a release built from a tag, the release tag and commit identify the exact source revision. Do not distribute the binary separately from the corresponding source archive or a valid GPLv3 source offer.
