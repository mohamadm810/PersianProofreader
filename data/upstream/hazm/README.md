# Hazm data attribution

- Upstream project: https://github.com/roshan-research/hazm
- Pinned source commit used for provenance: `a399c8293c5165544aaef76ead78bda9f4275888`
- License: MIT; full text is preserved in `LICENSE`.
- Copyright notice: © 2013 Alireza Nourian. The upstream README also credits contributors Mojtaba Khallash and Mohsen Imany.
- `iwords.dat`: copied byte-for-byte from `hazm/data/iwords.dat`; used for review-only informal-to-formal suggestions.
- `words-frequency.txt`: a local reduced subset of `hazm/data/words.dat`. All 27,143 retained rows match exact upstream rows; the subset retains positive-frequency entries only. The original three-column format (word, frequency, POS tags) is preserved. It is used as a supplementary offline lexicon and ranking source, not as a grammar verdict.
- No Hazm Python runtime is bundled or required; only the data files are reused by the C# analyzers.
