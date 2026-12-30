# Product requirements: confidence, safe editing, performance and deployment

This is the product contract for the next implementation milestones. It complements ADVANCED-WORKFLOWS-FA.md.

## 1. Confidence tiers and action policy

| Tier | Meaning | Default UI | Bulk action |
|---|---|---|---|
| CertainError | Deterministic orthographic/format normalization with unambiguous replacement | Auto-fix eligible, clearly labeled | Eligible after preview/selection |
| ProbableError | Strong language-rule signal, but context may change the correct form | Suggestion | User selects |
| Suspicious | Dictionary absence or weak/context-sensitive evidence | Informational suggestion | Never bulk-auto-fix |
| StyleSuggestion | Optional editorial preference | Suggestion only | Never automatic |

Initial CertainError candidates: Arabic Yeh→Persian Yeh (ي→ی), Arabic Kaf→Persian Kaf (ك→ک), and verified deterministic ZWNJ rules only when their lexical pattern has no known exception. Do not classify all character cleanup as certain: alef maksura, diacritics, tatweel, invisible controls and punctuation may be meaningful in quotations, Arabic passages, source code or specialist material.

Every analyzer must set CanAutoReplace consistently with confidence. The UI must not infer safety from Severity alone.

## 2. Numbers, punctuation and typography

- Persian digits in Persian prose; preserve Latin identifiers, version strings, URLs, emails, code, paths, formulas and explicitly English spans.
- Support Persian comma ، semicolon ؛ question mark ؟ Persian quotation marks «…» and ellipsis ….
- Check whitespace before/after punctuation, duplicate marks, bracket/quote balance and punctuation sequences.
- Never rewrite decimal/group separators without locale/context evidence.
- Every replacement retains exact original offsets and is revalidated against the live Word range before applying.
- Add a document-level preference: Persian typographic style / preserve source typography.

## 3. Personal and organization dictionaries

- Personal vocabulary remains local by default.
- Organization vocabulary is a separately managed, versioned package with import/export, domain tags, preferred term, synonyms, definition, source and approval status.
- Sharing is opt-in via a user-selected location or organization-managed endpoint; no silent sync.
- Conflict policy: organization approved terms are read-only to ordinary members; local additions stay personal until submitted for approval.
- Never assume an absent word is misspelled. Technical terms, names and inflections remain low-confidence until verified.
- A server sync feature requires explicit disclosure, authentication, encryption in transit/at rest, retention policy and an off switch.

## 4. Undo and transaction safety

- A single correction must be one Word undo step.
- "Apply selected" and "Apply all selected safe fixes" each form one named custom undo transaction, not one undo step per replacement.
- Use Word's CustomUndoRecord API where supported; open the record, apply edits in descending document-offset order, close the record in finally.
- Validate document identity, range boundaries and original text immediately before each replacement.
- If any replacement fails, abort remaining operations and roll back the transaction when possible; never report full success for partial application.
- Record a compact in-memory operation journal for diagnostics, not document text. Word remains the source of truth for Undo/Redo.
- Integration tests must verify Undo restores exact original text and one Undo reverses the complete batch.

## 5. Incremental background analysis

- Default Word workflow is page-by-page, not whole-document: when the caret moves to another page, capture and analyze only that page's main-story range.
- Cache each page result independently per document. Reuse it only when page number, absolute Word range start and exact captured text still match.
- Preserve other pages' cached findings when one page is edited or a page-local scan fails. Invalidate/reanalyze only the affected page; repagination is detected by range/text mismatch when a cached page is revisited.
- A full-document scan remains an explicit, optional user command. Selected-text and current-paragraph scans are not the default workflow.
- Subscribe to Word selection/document events and debounce page transitions and bursts of edits.
- Cancel superseded work; worker threads receive immutable strings only, never COM objects.
- Apply results only if document identity and captured page snapshot still match.
- For multi-page selections, keep page identity aligned with the first page of Word's predefined page bookmark rather than the selection's active end.
- Headers, footers, comments and text frames are story-specific; they must not be assigned body-page offsets. Page mode currently targets the main text story; non-body stories require an explicit story-aware scan.
- Keep a full-document scan command for cases where the user explicitly needs document-wide analysis.
- Add performance tests for 100k/500k character documents, page capture cost, typing latency and cancellation.

## 6. Privacy

- Offline-first: spelling, rules, feedback, dictionaries, report metrics and document comparison execute locally.
- Do not transmit document text, file names, snippets, or telemetry by default.
- If a future optional server feature exists, show the exact data categories and purpose before enabling it; provide per-feature off switches and a local-only mode.
- Diagnostics must redact document text. No external API dependency for the baseline product.

## 7. Accessibility and appearance

- Light/dark/high-contrast-aware palettes; do not rely on color alone for severity.
- Full keyboard navigation, visible focus, logical tab order, accessible names, screen-reader announcements for result counts and progress.
- Respect Word theme and Windows high-contrast settings where possible.
- Test Persian RTL layout at 100–200% scaling, keyboard-only operation and Narrator.

## 8. Document quality report

A local report should include:
- sentence count, average/median sentence length and distribution of long sentences;
- repeated-word and repeated-phrase counts;
- paragraph length distribution;
- spelling/orthography/punctuation issue counts by confidence;
- optional readability indicators only when the metric is calibrated for Persian and its limitations are explained.

Do not present a single readability score as an objective grade until a Persian-validated formula and corpus are available. Exclude headings, tables, references and code blocks when the user requests it.

## 9. Distribution, signing, updates and platform scope

- Windows Word VSTO is the first supported host. Release builds must be signed with a production publisher certificate; CI self-signed certificates are test-only and must never be represented as production trust.
- Updates: signed manifest/package, HTTPS endpoint, version/hash verification, staged download, user-visible release notes, rollback and opt-out. No silent binary replacement.
- macOS and Word on the web cannot load a Windows VSTO add-in. They require a separate Office.js add-in with a shared portable analysis core (e.g. a separately designed .NET Standard-compatible core or a TypeScript/WASM port). Do not advertise cross-platform support until those clients exist and pass their own integration tests.
- Keep platform-specific Word adapters separate from language rules and analysis contracts.

## 10. Acceptance gates

1. Rule-level tests for confidence and false-positive exceptions.
2. Corpus tests with Persian formal, informal, technical, Arabic quotations, English identifiers, mixed-script numbers and tables.
3. Word integration tests for exact offsets, stale snapshot rejection, Undo/Redo, batch atomicity, large documents and incremental edits.
4. Two clean Release builds from tagged commits, artifact hash verification and signed-package validation.
5. Manual smoke test on Word 2021 x64 Windows 10 before calling a release production-ready.
