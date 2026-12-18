## Main branch verification after session-scoped ignore and document-switch safety — 2026-12-14

- PR #31, “Add safe session-scoped ignore action for findings”, merged to `main`.
- Main commit: `7c27b222fd094063ab35c60ffdf8ec721630de7b`.
- Build + Release round 1: [workflow #49242117682](https://github.com/mohamadm810/PersianProofreader/actions/runs/49242117682) — successful on the merged main commit.
- Build + Release round 2: [workflow #49242694528](https://github.com/mohamadm810/PersianProofreader/actions/runs/49242694528) — successful on the documentation-only follow-up commit; code was unchanged from the merged main commit. This second full Release round again passed the 17,450 parity assertions and all 282 regression tests; update package version `0.0.1258` was generated and its 61 manifest files validated.
- NuGet SBOM: [workflow #49242117743](https://github.com/mohamadm810/PersianProofreader/actions/runs/49242117743) and [workflow #49242694600](https://github.com/mohamadm810/PersianProofreader/actions/runs/49242694600) — both successful.
- Persian Typo Desktop parity: **17,450 assertions, zero mismatches**.
- Regression tests independently parsed from the uploaded TRX files: Core 124/124, Rules 143/143, Corpus 2/2, Word Integration 13/13; **282/282 passed**, zero failed, errors, timeouts, aborts or not-executed tests.
- The new CI source guard passed: ignore action revalidates the live document/range and cannot write Word text; ignored keys are scoped to rule, absolute location and exact source text; document activation compares the full snapshot and clears stale findings even when automatic rechecking is disabled or identity inspection fails.
- The session-scoped ignore action is in-memory only. It suppresses the same finding for the current document session while its rule, exact text and absolute location remain unchanged; switching documents or resetting findings clears the ignore set. It is not a permanent global dictionary rule.
- VSTO Release build artifact: 1,561,655 bytes; SHA-256 `c2cdd6fc7eaf466879fc5f09cc857db33652c7f5518b08a16ffc2bc763182571`; ZIP integrity passed.
- Offline Word test bundle: 64,905,295 bytes; SHA-256 `8c90d16244ca93d2b5c8e7a511fac94fb1e6baf771185a962b8f6edfb3704b28`; outer and nested ZIP integrity passed; 1,562 nested entries; contains Install/Uninstall scripts, VSTO Runtime installer and exact corresponding source. Embedded source revision matches `7c27b222fd094063ab35c60ffdf8ec721630de7b`.
- Lightweight update package: version `0.0.1257`, 61 manifest payload files, zero missing files or hash mismatches; 12,352,431 bytes; SHA-256 `ac7155aa89d503806d1ec7907df79d8ffaf49fed5cd1f3432dc02871b5aa6bc8`. Nested ZIP integrity passed; DiffPlex and both Virastyar data files are present; exact corresponding source is included; VSTO Runtime is correctly excluded.
- Test-results ZIP: 61,969 bytes; SHA-256 `38449630068a3ececa9cdfd2dd8cc0d9fc101c72a2f5a6911f9c0b41cf0e437b`; ZIP integrity passed and TRX counters match 282/282.
- Corpus limitation remains explicit: 532 rows are regression cases; 369 are controlled contextual variants derived from 131 base cases, not 532 independently sourced natural sentences.
- This remains Windows Server 2022 CI evidence. Interactive installation, Word 2021 x64 Ribbon/pane behavior, manual correction/Undo, offline operation and uninstall on the target Windows 10 machine are still unverified. Production publisher signing and final legal review also remain release gates.

---

## Main branch verification after Ribbon theme synchronization — 2026-12-14

- Commit: `617ca954d021219a14f2d1c208a0183187b218bb` (PR #30 merged to `main`).
- Build + Release workflow: [#49239790308](https://github.com/mohamadm810/PersianProofreader/actions/runs/49239790308) — completed successfully on `main`.
- NuGet SBOM workflow: [#49239790321](https://github.com/mohamadm810/PersianProofreader/actions/runs/49239790321) — completed successfully on the same commit.
- Release host build and Add-in UI compile succeeded. The dynamic Ribbon theme label is visible (`showLabel="true"`) and its controller forwarding method is compiled.
- Persian Typo Desktop upstream parity suite: **17,450 assertions, zero mismatches**.
- Test results: Core 124/124, Rules 143/143, Corpus 2/2, Word Integration 13/13; **282/282 passed**, zero failures or skipped tests.
- All dedicated Word safety guards passed: independent paragraph formatting commands, recovery from single-correction COM mutation failure, stale scan publication after Word document changes, paired-guillemet rollback, quote-only batch eligibility, and issue refresh after uncertain Word rollback.
- Offline Word test bundle: 64,900,583 bytes; SHA-256 `74efbf9a4b7fc237a9d1b50fcfa96e3ba4afa40c6806a39b93900d3780b7101a`.
- VSTO Release build artifact: 1,559,645 bytes; SHA-256 `ffa059e4d53cee77d54c3aae2a6662cbd612038a84d6830ee1b7c637e861af35`.
- Lightweight update package: version `0.0.1227`, 61 manifest payload files, all paths and hashes validated; 12,349,634 bytes; SHA-256 `24932fc858d994b2179602aa3484fcf40a1b969f14fdef882ad6f6dbf01d97bc`.
- Test-results ZIP: 61,797 bytes; SHA-256 `e40803f3f4e2d98ddaf1a6efda2de5bb17126fbde9cf270a062556b9a2bba354`.
- The SBOM workflow completed successfully. Its generated artifact remains the dependency inventory for this exact commit.
- Corpus limitation remains explicit: 532 rows are regression cases; 369 are controlled contextual variants derived from 131 base cases, not 532 independently sourced natural sentences.
- This is Windows Server 2022 CI evidence. It does **not** prove interactive installation or runtime behavior inside the user's Windows 10 + Word 2021 x64 environment. Target-machine acceptance, production publisher signing, and final legal review remain release gates.

---

## Main branch verification after engine integration — 2026-12-14

- Commit: `d910c6ac1927851693e95b6addace77f69071346` (PR #29, squash merge).
- Build + Release workflow: [#49211041772](https://github.com/mohamadm810/PersianProofreader/actions/runs/49211041772) — completed successfully on `main`.
- NuGet SBOM workflow: [#49211041794](https://github.com/mohamadm810/PersianProofreader/actions/runs/49211041794) — completed successfully.
- Independently downloaded and parsed all TRX files: Core 124/124, Rules 143/143, Corpus 2/2, Word Integration 13/13; **282/282 passed**, zero failures, errors, timeouts, aborts or skipped tests.
- Persian Typo Desktop upstream parity suite: **17,450 assertions, zero mismatches**.
- Corpus interpretation: the 532 unique rows are regression cases, not 532 independent naturally sourced sentences; 369 are controlled contextual variants derived from 131 base cases. Broader human-reviewed Persian coverage remains a quality-improvement task.
- Actual Word VSTO host build, Release build, Add-in UI compile, verification of bundled Hunspell/Virastyar/DiffPlex data, offline Word test bundle, lightweight update package and Windows PowerShell 5.1 updater validation all succeeded.
- Update package: version `0.0.1220`; 61 manifest payload files; all 61 payload hashes verified against the nested archive. DiffPlex and both Virastyar data files (`Dic.dat`, `Stem.dat`) are present. ZIP integrity passed; 12,348,711 bytes; SHA-256 `aaf3d4537fe96c478d42d0480d7103dc92580b95f6d47924e86617483dc5b8dd`.
- Offline Word test bundle: 64,898,825 bytes; outer and nested ZIP integrity passed; 1,562 nested entries; includes VSTO Runtime installer, Word install/environment scripts and the exact corresponding-source archive. SHA-256 `b312e0d78474328e539c8de7e4f3f9d49e6f20fd52e86e2eb35cf0d8cff113ea`.
- VSTO Release build artifact: 1,559,404 bytes; ZIP integrity passed; SHA-256 `85d8b8d9449f4d55b6a27b6c76f625d300078e445ce8f7ca9a8573295b5fd3ca`.
- TRX artifact: 62,043 bytes; ZIP integrity passed; SHA-256 `fd012e1bce0e2c5a618893f8a6eefad3855ab83a82092ecb0aaf9b7bcf1bad3d`.
- SPDX 2.3 SBOM: 32 package/project records and 124 relationships; artifact ZIP integrity passed; SPDX content SHA-256 `32b6874d30cf54610f23619e562f9a86d1ef93086d796a62bb074dbc860cfbaf`.
- This remains Windows CI evidence, not interactive acceptance on the target machine. Installation, Word 2021 x64 UI behavior, document editing/Undo, offline operation and uninstall still require the real target environment. The included CI certificate is self-signed and test-only; production publisher signing/trust and final release legal review remain open.

## Main branch verification — 2026-12-13 (532-case corpus, full-document guard and optimized snapshot capture)

- Commit: `d26ae3ef16e6c53e76fe31aa62e7dd67ef773e09`.
- Build + Release workflow: [49135188956](https://github.com/mohamadm810/PersianProofreader/actions/runs/49135188956) — completed successfully.
- NuGet SBOM workflow: [49135188986](https://github.com/mohamadm810/PersianProofreader/actions/runs/49135188986) — completed successfully.
- Independently downloaded and parsed all TRX files: Core 121/121, Rules 120/120, Corpus 2/2, Word Integration 13/13; **256/256 passed**, zero failures, errors, timeouts, aborts or not-executed tests.
- The Persian regression corpus contains **532 unique samples** (430 clean/negative examples and 102 expected-issue cases). The corpus test enforces the 500-case minimum and uniqueness; both corpus tests passed against the expanded set.
- Selected-range scans retain a full-document snapshot and reject stale results after document switches or edits. The capture path reuses the same immutable text string for full-document analysis and stale-snapshot validation, avoiding a second COM text read. CI guards verify the full captured main-story text before issue publication, navigation or correction.
- Installer rollback is source-guarded: failed first-time installs remove newly created registration, trust entries and install files without removing certificates that were already trusted.
- Actual Word VSTO host build, Release build, Add-in UI compile, offline Word test bundle build, lightweight update package build and Windows PowerShell 5.1 updater validation all succeeded.
- Release ZIP: 1,516,685 bytes, 56 entries; ZIP integrity passed; SHA-256 `8ecdef758d3cade1e9f64edd30f72c6b7a55ffaa66562325b10c3eba2f660eb3`. Add-in/Core/Rules/WordIntegration assemblies, Hunspell engine and dictionary, Virastyar assemblies/data, VSTO manifest and license notices are present.
- Update package ZIP: 11,782,562 bytes; nested ZIP integrity passed; all 56 manifest payload hashes and corresponding-source SHA-256 matched; no VSTO Runtime installer is included; SHA-256 `76ffe3e9a5f20c7842e3b380f681bde49db1811eaf6763b117fae6d7f25e0942`.
- Word test bundle: 63,811,581 bytes; outer and nested ZIP integrity passed; 1,527 nested entries; embedded source revision exactly matches the tested commit; installer script is UTF-8 with BOM and includes transactional rollback. SHA-256 `be05d0ea78a19210fd5ad4ed0b90c5cb953f17103292cb38bffcd322f3cab447`.
- TRX artifact: 56,987 bytes; ZIP integrity passed; SHA-256 `d693d2ab6bcab9fd4c3d8551364d6a1975e81ab87cc76252e57120a14e5e7ba6`.
- SPDX 2.3 SBOM: 31 package/project records and 120 relationships; declared-license inventory contains 22 MIT, 8 GPL-3.0-only project records and one tri-license Hunspell package. No package has `licenseDeclared=NOASSERTION`; 30 `licenseConcluded` values remain `NOASSERTION` because the inventory does not perform file-level license analysis. Artifact digest: `sha256:8f7932cc9c0785b122d843af78efe315a17bbbe34674d7bcef6975ca0657612a`.
- This remains Windows CI evidence, not interactive acceptance on the target machine. Installation, Word 2021 x64 UI behavior, document editing/Undo, offline operation and uninstall still require the real target environment. The CI self-signed certificate is test-only; production signing/trust and final LGPL relinkability/legal review remain open.


# گزارش آزمون

## اجرای CI شمارهٔ ۸۸۸ — ۱۲ دسامبر ۲۰۲۶

- Commit: `22c3dc53c8b9cf6c25741f77c2c9b5136f59c1f7`
- نتیجهٔ workflow: موفق؛ Build واقعی میزبان VSTO، Build Release، کامپایل UI، بسته‌بندی و اعتبارسنجی به‌روزرسانی همگی موفق.
- Core: 108/108
- Rules: 85/85
- Corpus: 1/1
- Word Integration: 13/13
- مجموع: **207/207**؛ صفر شکست، صفر تست skip‌شده.
- پایگاه دانش نجفی: ۱۱۱ مدخل، ۱۹۳ حالت آزمون مدخل، ۶ قاعدهٔ صرفی و ۲۷ حالت آزمون صرفی؛ محافظت از نامزد بازنشستهٔ «می‌باشد» تأیید شد.
- آزمون‌های حفاظتی مربوط به فرمان‌های مستقل قالب‌بندی پاراگراف، بازیابی تغییر COM در اصلاح تکی، rollback جفت گیومه و بازسازی فهرست ایرادها پس از rollback نامطمئن موفق شدند.
- بستهٔ به‌روزرسانی: ۲۸ فایل؛ مسیرها و SHA-256 معتبر.
- artifactهای خروجی: `test-results`, `word-vsto-release-build`, `word-test-bundle` و `word-update-package`.

این اجرا روی runner ویندوزی CI انجام شده است؛ موفقیت آن، اجرای تعاملی در نصب واقعی Word 2021 x64 روی رایانهٔ مقصد را اثبات نمی‌کند.


## آخرین اجراهای تأییدشده — ۱۲ دسامبر ۲۰۲۶

| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
|---|---|---:|---:|---:|---:|---:|
| [#611](https://github.com/mohamadm810/PersianProofreader/actions/runs/48943191146) | `801df7077ddce270d4d6eb19d6aeb464febdaf18` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |
| [#610](https://github.com/mohamadm810/PersianProofreader/actions/runs/48942927814) | `683c6cf5709e1ee1d0d7b55e4e35218247885e93` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |

فایل‌های TRX هر چهار مجموعه در هر دو اجرا جداگانه بررسی شدند؛ هر دو اجرای Release موفق بودند و هیچ شکست، خطا، timeout، abort یا تست اجرا‌نشده نداشتند. #610 روی سرشاخهٔ PR و #611 پس از ادغام همان محتوای اجرایی روی main اجرا شد.

تغییرهای پوشش‌داده‌شده در این دور: حفظ فهرست ایرادها پس از اصلاح تکی و گروهی، اصلاح گروهی همهٔ پیشنهادهای قطعی و امن با پیش‌نمایش و تأیید، انتقال قالب‌بندی پاراگراف به Ribbon ورد، تورفتگی ۱ سانتی‌متری همراه با Justify، انتخاب قابل‌مشاهدهٔ محل ایرادهای صفرطول، سازگاری عرض کنترل‌ها با پنل باریک، حفظ رقم‌های فارسی در متن فارسی و محدودسازی پیشنهادهای املایی دور از واژهٔ اصلی.


## آخرین اجراهای تأییدشده — ۱۱ دسامبر ۲۰۲۶

| [#597](https://github.com/mohamadm810/PersianProofreader/actions/runs/48834875879) | `ee955ba3fb799031e38f5372a74f71c6c260f746` | 105/105 | 53/53 | 1/1 | 13/13 | **172/172** |
| [#596](https://github.com/mohamadm810/PersianProofreader/actions/runs/48833728400) | `6fe087b69a84ace431ed64f88a07218620745fbd` | 105/105 | 53/53 | 1/1 | 13/13 | **172/172** |
| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
| [#577](https://github.com/mohamadm810/PersianProofreader/actions/runs/48811982056) | `b1fc3f3bc4c0c3e99057ac6c405caff53a3ad6e8` | 104/104 | 52/52 | 1/1 | 12/12 | **169/169** |
| [#576](https://github.com/mohamadm810/PersianProofreader/actions/runs/48811274477) | `ab93450eaa4401772ac9e417a2f0a434f25a896a` | 104/104 | 52/52 | 1/1 | 12/12 | **169/169** |
| [#572](https://github.com/mohamadm810/PersianProofreader/actions/runs/48809248995) | `e28354bc36a5aaa631e2d0d075759a56bfbdaab9` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#571](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808735417) | `a0b18ba4f24dc66cc46e8257a45f2056b4712807` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#570](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808516630) | `ba9f8904142963f88e1623ee36e5dfa6dfab6f2a` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#569](https://github.com/mohamadm810/PersianProofreader/actions/runs/48791303422) | `55f1e8a01b008a8a26051ec8149bd592919bdca8` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#566](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790550639) | `8bbec3aac6e89aea81424a588405cc684a0cb43e` | 103/103 | 47/47 | 1/1 | 12/12 | **163/163** |
| [#565](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790058556) | `cdfa2d2700e3cebdb57e0224b93d2be6b890a3bd` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#564](https://github.com/mohamadm810/PersianProofreader/actions/runs/48789309400) | `fc3006b940583cdb3db04eebc39b21402a74096a` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#560](https://github.com/mohamadm810/PersianProofreader/actions/runs/48785614874) | `557eff86631cc0e1e892f0afcdba4546706ec544` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#559](https://github.com/mohamadm810/PersianProofreader/actions/runs/48784370896) | `13f1e77a5115951f729894ba641a63cca37e28c6` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#556](https://github.com/mohamadm810/PersianProofreader/actions/runs/48781111477) | `5a8e204f34ddd6675423a82ba6358eef15885352` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |

تمام اعداد بالا از فایل‌های TRX هر اجرا مستقیماً خوانده شده‌اند.

دو اجرای متوالی نهایی روی کد اجرایی یکسان (commit `6fe087b69a84ace431ed64f88a07218620745fbd` و سپس commit مستندسازی) انجام شد: #596 و #597 هر دو با ساخت Release موفق و ۱۷۲/۱۷۲ آزمون موفق، بدون شکست، خطا، timeout، abort یا تست اجرا‌نشده پایان یافتند. فایل‌های TRX هر دو اجرا جداگانه بررسی شدند. فایل‌های TRX اجرای #577 به‌صورت مستقل بررسی شدند: Core برابر ۱۰۴/۱۰۴، Rules برابر ۵۲/۵۲، Corpus برابر ۱/۱ و Word Integration برابر ۱۲/۱۲؛ مجموع ۱۶۹ آزمون موفق، بدون شکست، خطا، timeout، abort یا تست اجرا‌نشده. اجرای #576 نیز با همین تعداد و نتیجه موفق بوده است.

### رگرسیون‌های نگارشی و واژه‌نامه

- پیشنهادهای ثابت و بی‌بافت برای بازنویسی «می‌باشد» و «می‌بایست» حذف شده‌اند؛ این تبدیل‌ها ممکن است توافق دستوری، زمان یا وجه جمله را تغییر دهند.
- صورت‌های مثبت و منفی این ساخت‌ها، در هر دو شکل پیوسته و نیم‌فاصله‌دار، از اتهام غلط املایی و پیشنهادهای حدسی محافظت می‌شوند.
- «بعضا» و «بعضاً» به‌عنوان صورت‌های واژگانی پذیرفته شده‌اند؛ نبودن یک صورت در واژه‌نامهٔ همراه نباید به پیشنهاد جایگزین معنایی نادرست منجر شود.
- قواعد نگارشی باقی‌مانده صرفاً پیشنهاد اطلاعاتی هستند و قابلیت اعمال خودکار ندارند.

### جست‌وجوی املایی با BK-tree

نسخهٔ پیشین برای هر واژهٔ ناشناخته، همهٔ واژه‌های چند گروه طول را با فاصلهٔ Damerau–Levenshtein مقایسه می‌کرد؛ در واژه‌نامهٔ همراه، این کار می‌توانست ده‌ها هزار مقایسه برای هر واژه ایجاد کند. اکنون یک BK-tree بر پایهٔ فاصلهٔ متریک Levenshtein هنگام ساخت سرویس ایجاد می‌شود. جست‌وجو شعاع محافظه‌کارانهٔ دوبرابر فاصلهٔ مجاز را می‌گردد تا جابه‌جایی حروف نیز از قلم نیفتد، سپس نامزدها با فاصلهٔ دقیق Damerau–Levenshtein فیلتر و مرتب می‌شوند. آزمون‌های Core و آزمون واژه‌نامهٔ کامل این مسیر را پوشش می‌دهند.

### محافظه‌کاری در پیشنهادهای وابسته به بافت

- تبدیل «در رابطه با» به «درباره» و «به وسیله» به «با» حذف شد؛ این عبارت‌ها در همهٔ جمله‌ها هم‌معنا نیستند.
- تکرار واژه از «خطای محتمل» به «اطلاعاتی/مشکوک» تنزل یافت؛ پیشنهاد حذف فقط در صورت سهوی بودن است و قابلیت اصلاح گروهی ندارد.
- ساخت‌های تکراری رایج مانند «خیلی خیلی»، «یکی یکی»، «نه نه»، «تکه تکه»، «قطره قطره» و «قدم قدم» در این قاعده محافظت می‌شوند.

دو اجرای #574 و #575 فقط در آزمون Corpus شکست داشتند، چون دو نمونهٔ دارای واژه‌های خارج از واژه‌نامه پس از حذف قواعد سبکی، به‌اشتباه به‌عنوان نمونهٔ کاملاً پاک (`NONE`) باقی مانده بودند. نمونه‌های نامناسب از پیکره حذف شدند؛ آزمون‌های Rules در #575 برابر ۵۲/۵۲ موفق بودند و اجرای اصلاح‌شدهٔ #576 هر چهار مجموعه را با موفقیت گذراند.

### دامنهٔ موفقیت CI در #577

- اعتبارسنجی syntax اسکریپت‌های PowerShell
- اعتبارسنجی کاتالوگ نجفی و داده‌های پیکره
- ساخت میزبان واقعی Word VSTO با قالب رسمی VS 2022
- Restore و Build Release
- کامپایل سطح رابط Add-in
- بررسی و stage کردن واژه‌نامهٔ آفلاین
- ساخت و بارگذاری بسته‌های میزبان VSTO، آزمون Word و به‌روزرسانی
- اجرای چهار مجموعه آزمون Core، Rules، Corpus و Word Integration
- اعتبارسنجی بسته به‌روزرسانی از روی ZIP نهایی: پوشش کامل ۱۷ فایل در manifest، کنترل مسیرها، بررسی SHA-256 و رد فایل‌های اضافی

Artifactهای #577 شامل `word-vsto-release-build`، `word-test-bundle`، `word-update-package` و `test-results` هستند.

Workflow برای tagهای `v*` پیکربندی شده، اما هنوز یک tag واقعی ایجاد و اجرا نشده است؛ بنابراین مسیر trigger تگ تا زمان اجرای واقعی تأیید نهایی نشده است. این اجراها جایگزین دو Release نهایی از commitهای tagشده نیستند و گواهی امضای تولیدی نیز استفاده نشده است. گواهی خودامضای `CN=PersianProofreader CI Build` داخل خروجی صرفاً برای آزمون CI است و نباید به‌عنوان گواهی انتشار یا نسخهٔ نهایی توزیع شود.

**محدودیت آزمون:** ساخت میزبان واقعی VSTO در runner ویندوزی CI موفق است، اما CI جایگزین اجرای افزونه در Word نصب‌شده روی رایانه مقصد نیست. آزمون تعاملی Word 2021 x64، نصب/حذف/به‌روزرسانی واقعی و اعتبارسنجی امضای تولیدی همچنان باقی است.

## اجرای پیشین — Workflow 535

- [GitHub Actions — run 535](https://github.com/mohamadm810/PersianProofreader/actions/runs/48768090764)
- ۱۵۷ آزمون موفق، بدون شکست یا تست ردشده.

## اجرای پیشین — Workflow 462

- [GitHub Actions — run 462](https://github.com/mohamadm810/PersianProofreader/actions/runs/48711795750)
- ۱۴۹ آزمون موفق، بدون شکست یا تست ردشده.

## اجرای تاریخی — Workflow 253

- [GitHub Actions — run 253](https://github.com/mohamadm810/PersianProofreader/actions/runs/48236459296)
- ۱۱۶ آزمون موفق، بدون شکست یا تست ردشده.


## اجرای نهایی پس از اصلاحات رابط و جریان اصلاح — Workflow 636

- [GitHub Actions — run 636](https://github.com/mohamadm810/PersianProofreader/actions/runs/48949182446)
- commit: `39751c45b30d672de05ee2c9ca13fbfeb63da4f8`
- ساخت میزبان واقعی Word VSTO و Build Release موفق بود.
- آزمون‌ها: Core برابر ۱۰۵/۱۰۵، Rules برابر ۵۹/۵۹، Corpus برابر ۱/۱ و Word Integration برابر ۱۳/۱۳؛ مجموع ۱۷۸ آزمون موفق، بدون شکست.
- بستهٔ آفلاین Word و بستهٔ به‌روزرسانی ساخته شدند؛ اعتبارسنجی بستهٔ به‌روزرسانی در Windows PowerShell 5.1 موفق بود.
- این اجرا آزمون تعاملی در Word نصب‌شده را جایگزین نمی‌کند.


## اجرای کامل موتور Virastyar و بستهٔ آفلاین — ۱۳ دسامبر ۲۰۲۶

- [GitHub Actions — run 49082005550](https://github.com/mohamadm810/PersianProofreader/actions/runs/49082005550)
- commit: `d998a5d5a694e18f391d9aab35d976eedbe94c62`
- ساخت میزبان واقعی Word VSTO، Build Release و کامپایل رابط Add-in موفق بود.
- نتیجهٔ TRX: Core برابر ۱۰۹/۱۰۹، Rules برابر ۱۱۴/۱۱۴، Corpus برابر ۲/۲ و Word Integration برابر ۱۳/۱۳؛ مجموع **۲۳۸ آزمون موفق و صفر شکست**.
- آزمون adapter موتور اصلی Virastyar در فرایند ۶۴بیتی اجرا و موفق شد؛ فایل‌های DLL و داده‌های آفلاین نیز در خروجی واقعی VSTO بررسی شدند.
- بستهٔ آزمون Word حدود ۶۳٫۷ مگابایت و بستهٔ به‌روزرسانی حدود ۱۱٫۷ مگابایت است.
- manifest بستهٔ به‌روزرسانی به‌صورت مستقل بررسی شد: هر ۵۶ مقدار SHA-256 منطبق بود. بستهٔ corresponding-source شامل ۱۴۵۰ ورودی، از جمله سورس کامل Virastyar در commit پین‌شده و فایل `SOURCE-REVISION.txt` است.
- این نتیجه آزمون تعاملی در Word نصب‌شده را جایگزین نمی‌کند؛ نصب و اجرای واقعی روی Word 2021 x64 همچنان باید در محیط مقصد انجام شود.



## دور دوم کامل Build + Release — ۱۳ دسامبر ۲۰۲۶

- [GitHub Actions — run 49082292160](https://github.com/mohamadm810/PersianProofreader/actions/runs/49082292160)
- commit: `c1fb3123b4045f347e4f320755cca7cddcb09536`
- Core: ۱۰۹/۱۰۹، Rules: ۱۱۶/۱۱۶، Corpus: ۲/۲، Word Integration: ۱۳/۱۳.
- مجموع **۲۴۰ آزمون موفق، صفر شکست و صفر آزمون اجرا‌نشده**.
- ساخت میزبان VSTO، Build Release، بستهٔ آفلاین و اعتبارسنجی بستهٔ به‌روزرسانی موفق بودند.
- آزمون بارگذاری موتور Virastyar در فرایند ۶۴بیتی موفق شد. دو آزمون جدید نیز اولویت مسیر نصب پایدار را نسبت به مسیر shadow-copy مربوط به VSTO و مسیر جایگزین پوشهٔ اسمبلی را بررسی کردند.
- این دومین دور کامل موفق Build + Release است؛ آزمون تعاملی روی Word 2021 x64 نصب‌شده هنوز باقی است.

## اجرای کامل Build + Release — ۱۳ دسامبر ۲۰۲۶ (آخرین سرشاخه)

- [GitHub Actions — run 49089755103](https://github.com/mohamadm810/PersianProofreader/actions/runs/49089755103)
- commit: `d14aefe691275b9cce9b853287f1af10bc56e413`
- Core: ۱۲۱/۱۲۱، Rules: ۱۱۹/۱۱۹، Corpus: ۲/۲، Word Integration: ۱۳/۱۳.
- مجموع **۲۵۵ آزمون موفق، صفر شکست و صفر آزمون اجرا‌نشده**؛ فایل‌های TRX هر چهار مجموعه به‌صورت مستقل خوانده شدند.
- ساخت میزبان واقعی Word VSTO، Build Release، کامپایل UI، اعتبارسنجی اسکریپت‌های PowerShell، stage کردن داده‌های واژه‌نامه و تولید بسته‌های Release و به‌روزرسانی موفق بودند.
- محتویات ZIP خروجی Release بررسی شد: اسمبلی‌های Add-in/Core/Rules/WordIntegration، manifestهای VSTO، واژه‌نامه و داده‌های Hazm/Virastyar، مجوزها و اعلان‌های شخص ثالث موجود بودند.
- این نتیجه ساخت و آزمون خودکار روی runner ویندوزی است؛ اجرای تعاملی، نصب/حذف و اصلاح واقعی سند در Word 2021 x64 نصب‌شده هنوز انجام نشده و نباید موفق فرض شود.


## تأیید پس از ادغام روی main — ۱۳ دسامبر ۲۰۲۶

- [GitHub Actions — run 49091265655](https://github.com/mohamadm810/PersianProofreader/actions/runs/49091265655)
- commit نهایی main: `a1e0a9d19dd2c5771bc4314f2aef1713cebb0f66`.
- Core: ۱۲۱/۱۲۱، Rules: ۱۱۹/۱۱۹، Corpus: ۲/۲، Word Integration: ۱۳/۱۳.
- مجموع **۲۵۵/۲۵۵ آزمون موفق**؛ صفر شکست، خطا، timeout یا تست اجرا‌نشده.
- Build واقعی میزبان VSTO، Build Release، کامپایل UI، کنترل‌های COM و گیومه، بستهٔ آفلاین Word و بستهٔ به‌روزرسانی همگی موفق شدند.
- درخت فایل commit ادغام‌شده با commit آزموده‌شدهٔ پیش از ادغام یکسان است؛ بنابراین دو اجرای کامل Build + Release قبلی و این اجرای موفق روی main به محتوای اجرایی یکسان اشاره دارند.
- این نتیجه همچنان آزمون تعاملی روی Word 2021 x64 نصب‌شده را اثبات نمی‌کند. نصب واقعی، اجرای افزونه، اصلاح سند و آزمون نصب/حذف/به‌روزرسانی روی رایانهٔ مقصد باقی است.


### بازرسی مستقل artifactهای main — run 49091265655

- فایل‌های TRX داخل artifact آزمون دوباره مستقیماً خوانده شدند: Core ۱۲۱/۱۲۱، Rules ۱۱۹/۱۱۹، Corpus ۲/۲ و Word Integration ۱۳/۱۳؛ مجموع ۲۵۵/۲۵۵.
- ZIP خروجی VSTO با موفقیت باز و فهرست شد: ۵۶ ورودی، اندازهٔ ۱٬۵۱۴٬۲۴۶ بایت.
- اسمبلی‌های Add-in/Core/Rules/WordIntegration، manifestهای VSTO، واژه‌نامهٔ Hunspell و affix، داده‌های Hazm و Virastyar، مجوزها و اعلان‌های شخص ثالث در بسته حاضر بودند.
- این بازرسی ساختار و محتویات ZIP را تأیید می‌کند؛ نصب یا اجرای تعاملی Word را تأیید نمی‌کند.


## Main branch verification after combined fallback regression — 2026-12-13

- Commit: `dd080c7f93a3312d15bc8d8efb5e4d13a543d0e2`.
- GitHub Actions run: [49093848663](https://github.com/mohamadm810/PersianProofreader/actions/runs/49093848663) — completed successfully.
- The run rebuilt the actual VSTO host and Release configuration, checked the Windows PowerShell 5.1 updater and architecture guards, validated the pinned Virastyar submodule and knowledge-base cases, and passed all four automated test projects.
- TRX artifact was downloaded and parsed independently:
  - Core: 121/121 passed.
  - Rules: 120/120 passed.
  - Corpus: 2/2 passed.
  - Word Integration: 13/13 passed.
  - Total: **256/256 passed**, 0 failed.
- Release artifact: `word-vsto-release-build`, 1,514,245 bytes. Offline Word test bundle: 63,780,894 bytes. Update package: 11,766,225 bytes.
- Added regression coverage that combines primary and secondary dictionaries and suggestion sources, including recognition of secondary-only words and retaining review-only correction behavior.
- These CI checks do not constitute interactive installation or use inside Microsoft Word 2021 x64. That acceptance test remains outstanding.


## Independent second Build + Release verification — 2026-12-13

- Documentation commit: `07f456938ce26d1d1f2e26e5e5e4d83a12446d81`.
- GitHub Actions run: [49094130310](https://github.com/mohamadm810/PersianProofreader/actions/runs/49094130310) — completed successfully.
- The second full run after the combined spell-fallback change completed the actual VSTO host build, Release build, packaging, updater validation and all automated test projects.
- Independently downloaded and parsed TRX results:
  - Core: 121/121 passed.
  - Rules: 120/120 passed.
  - Corpus: 2/2 passed.
  - Word Integration: 13/13 passed.
  - Total: **256/256 passed**, 0 failed, 0 not executed.
- Independently inspected the Release ZIP: 56 entries, 1,514,260 bytes. It contains Add-in/Core/Rules assemblies, VSTO manifest assets, Persian Hunspell dictionary and affix data, Hazm lexical data, Virastyar assemblies/data, and license/third-party notices.
- This provides the second consecutive successful CI Build + Release verification for the current source. It still does not replace interactive installation and use in Microsoft Word 2021 x64; that acceptance remains outstanding.


## Second full Build + Release verification after test-report update — 2026-12-13

- Commit under test: `07f456938ce26d1d1f2e26e5e5e4d83a12446d81` (documentation-only update to the preceding verified source tree).
- GitHub Actions run: [49094130310](https://github.com/mohamadm810/PersianProofreader/actions/runs/49094130310) — completed successfully.
- Full actual VSTO host build, Release build, updater validation and all automated test projects succeeded.
- Independently downloaded and parsed TRX results:
  - Core: 121/121 passed.
  - Rules: 120/120 passed.
  - Corpus: 2/2 passed.
  - Word Integration: 13/13 passed.
  - Total: **256/256 passed**, 0 failed, 0 not executed.
- Independently inspected the Release ZIP: 1,514,260 bytes, 56 entries, ZIP integrity test passed. Add-in/Core/Rules assemblies, Persian Hunspell data, Hazm lexical data, Virastyar data, and license/third-party notices were present.
- The second full CI Build + Release round is therefore verified. Interactive installation and operation in Microsoft Word 2021 x64 remains untested and is still a release-acceptance requirement.


## Final main-branch verification after SPDX dependency inventory — 2026-12-13

- Merge commit: `789acbc1019b4a6ed0423cda034ccb57f8792190` (PR #27).
- GitHub Actions run: [49128207227](https://github.com/mohamadm810/PersianProofreader/actions/runs/49128207227) — completed successfully on main.
- Full Windows CI Build + Release completed, including actual VSTO host build, Release packaging, updater validation and all four automated test projects.
- Independently downloaded and parsed TRX results:
  - Core: 121/121 passed.
  - Rules: 120/120 passed.
  - Corpus: 2/2 passed.
  - Word Integration: 13/13 passed.
  - Total: **256/256 passed**, 0 failed, 0 not executed.
- Release artifact: 56 entries, 1,515,880 bytes; test bundle and update package also generated. This CI result is not an interactive Word 2021 test.
- PR #27 adds an SPDX 2.3 NuGet inventory workflow. The latest artifact for the merged source was independently checked: 31 package entries (8 project components and 23 NuGet packages), 120 relationships, all relationship references resolve, ZIP integrity valid. Seven packages remain `NOASSERTION` because their nuspec metadata lacks an SPDX expression; the SBOM retains upstream license references in comments and deliberately does not guess. Manual license review and LGPL relinkability review remain release gates.



### Independent artifact integrity check — main run #49128207227

- Release ZIP SHA-256: `ae058249ea2e5b407e05356e5bc3eb2280724a86f2b3b5713abd67d66ba2810d`; 1,515,880 bytes, 56 entries, ZIP CRC/integrity check passed.
- Test-results artifact SHA-256: `1fcf82d2fd7effcfae0d31329501b4e8a67a716701e1cccccf0d2f9ef3402f91`; all four TRX files were independently parsed and report 256/256 passed, with zero failed, errored, timed out, aborted or not-executed tests.
- Word test-bundle artifact SHA-256: `d731e6d07c17b055d6741802a178bbf758a5f405912380677003b08f8cd65731`; outer and nested ZIP integrity checks passed. The nested bundle contains 1,527 entries, including Install/Uninstall scripts, the acceptance checklist, and the corresponding-source archive. The corresponding-source archive SHA-256 is `d33d801ecd19ff771e557579dce812b608be14c521fa6cad2a5b6ce946a70615`.
- These checks establish artifact integrity and source/binary handoff contents only. They do not establish that the temporary CI certificate is suitable for production trust or that the add-in loads and behaves correctly in interactive Word 2021 x64.


## Re-verification after artifact-integrity documentation — 2026-12-13

- Commit under test: `921fe7ebc624e1c7fee392cf6cee1ca97e84b31f`.
- GitHub Actions Build + Release run: [49130350897](https://github.com/mohamadm810/PersianProofreader/actions/runs/49130350897) — completed successfully.
- Separate SPDX SBOM workflow: [49130350823](https://github.com/mohamadm810/PersianProofreader/actions/runs/49130350823) — completed successfully.
- Actual VSTO host build, Release build, UI compile, offline Word test-bundle build, updater validation and package staging all succeeded.
- Downloaded and independently parsed the four TRX files: Core 121/121, Rules 120/120, Corpus 2/2, Word Integration 13/13; **256/256 passed**, zero failed, zero errors, zero timeouts, zero aborted and zero not-executed tests.
- Test-results ZIP integrity check passed. The run produced Release, Word test-bundle, update-package and VSTO-template-snapshot artifacts.
- This is a Windows CI build and automated-test verification only. It does not replace installation and interactive acceptance in Microsoft Word 2021 x64 on the target Windows 10 machine.


### Independent artifact verification — Build #49130350897 / SPDX #49130350823

- Commit: `921fe7ebc624e1c7fee392cf6cee1ca97e84b31f`.
- Release ZIP: 1,515,857 bytes, 56 entries; ZIP integrity passed. SHA-256: `94faa908c116d3399320a2632693f0c6fdd83917b3b6a32b9d2c844a70c5d10b`.
- TRX ZIP: 56,042 bytes, four suites independently parsed; Core 121/121, Rules 120/120, Corpus 2/2, Word Integration 13/13; **256/256 passed**, no failed, errored, timed-out, aborted or not-executed tests. SHA-256: `c7537c8ed4232f85f74da9e005d554ee3b1dca7b88dc5da57a598a5302fba68c`.
- Word test bundle outer ZIP: 63,796,555 bytes, integrity passed; SHA-256: `412aac0a93635762e56cb27b5162041e0275f63c9ccc4ce12cebecba8df00ffa`. Nested installer/source bundle: 64,464,685 bytes, 1,527 entries, integrity passed; SHA-256: `9a7d7c0025c315369c9d099096a2ef2f8a3332328486e7df48942aeba18a44ca`. Its source revision file identifies the exact project commit above.
- SPDX ZIP: 4,284 bytes, integrity passed; SPDX-2.3 document contains 31 package components and 120 relationships, with no unresolved relationship IDs. Seven NuGet packages remain `NOASSERTION`; manual license verification is still required.
- Both workflows completed successfully. These checks verify CI outputs and archive integrity, not interactive operation in Word 2021 x64. The real-machine acceptance checklist and production certificate/licensing review remain outstanding.


## Re-verification after latest test-report commit — 2026-12-13

- Commit under test: `8bb4e0ccf863dd033e307d752110614b0e3a72d1`.
- Build + Release run: [49130972191](https://github.com/mohamadm810/PersianProofreader/actions/runs/49130972191) — completed successfully.
- SPDX SBOM run: [49130972122](https://github.com/mohamadm810/PersianProofreader/actions/runs/49130972122) — completed successfully.
- Independently downloaded and parsed TRX results: Core 121/121, Rules 120/120, Corpus 2/2, Word Integration 13/13; **256/256 passed**, zero failed, errors, timeouts, aborts or not-executed tests.
- Actual VSTO host build, Release build, UI compile, offline Word test-bundle build, updater validation and package staging all succeeded.
- Release ZIP: 1,515,886 bytes, 56 entries, integrity check passed. SHA-256: `74cf8022e60bcc62e7afd8e071c6edc7764327152320e2206b05453a4b68e25f`.
- Test-results ZIP: 55,862 bytes, four TRX files, integrity check passed. SHA-256: `18a0c42f4892379fcd6194e329b0576f47c3d8c063ca11257bf82ab3ed02d7dc`.
- Word test-bundle ZIP: 63,798,140 bytes, integrity passed; SHA-256: `22594d01f873dc92ff4ad274f725555e0f07bd2e7b380441af37630ce21ddbe0`. Nested bundle: 64,466,204 bytes, 1,527 entries, integrity passed; SHA-256: `745cbc651a97ea96de72d07f6fd5c3dae9a4fcd3952ada5862fb48e626225e57`. Its source revision file matches this exact commit.
- SPDX ZIP: 4,262 bytes, integrity passed; SPDX 2.3 contains 31 package entries and 120 relationships, with no unresolved relationship references. Seven NuGet packages still have `NOASSERTION` license declarations; no license was guessed.
- These checks verify CI build outputs, test execution and archive integrity. They do not prove interactive installation/use in Microsoft Word 2021 x64. Real-machine acceptance, production signing/trust and manual license/LGPL relinkability review remain open release gates.


## Independent re-verification of latest main Build + Release — 2026-12-13

- Commit: `09fd24b90fb673e450aeeb05426672661ce31eda`.
- GitHub Actions run: [49131376264](https://github.com/mohamadm810/PersianProofreader/actions/runs/49131376264) — completed successfully.
- All build, VSTO host, Release, UI compile, offline Word bundle, updater validation and four automated test stages completed successfully.
- Independently downloaded and parsed all TRX files: Core 121/121, Rules 120/120, Corpus 2/2, Word Integration 13/13; **256/256 passed**, with zero failures, errors, timeouts, aborts or not-executed tests.
- Test-results ZIP: 56,781 bytes; ZIP integrity passed; SHA-256: `68c060e012751a14f9ceb14c3fff445cb6bc8bc041141c84b93d9f5511a87cad`.
- Release ZIP: 1,515,853 bytes, 56 entries; ZIP integrity passed; SHA-256: `18bfc9389a02288a671cefb7294832affcaafc414117a79643305f6d3d279371`. The archive contains the Add-in/Core/Rules assemblies, Hunspell runtime and license texts, project license, combined license inventory and third-party notices.
- This confirms another successful Windows CI Build + Release and artifact-integrity pass. It does not replace interactive installation and acceptance in Microsoft Word 2021 x64, production signing/trust, or the remaining manual dependency-license and LGPL relinkability review.


## Phase 3 verification — 2026-12-18

- Tested commit: `bd1b932be852527bbdb250b556bcdad00f94899d` (incremental analysis now verifies the live Word document snapshot on the Word STA before publishing offsets).
- GitHub Actions Build + Release run: [50347652069](https://github.com/mohamadm810/PersianProofreader/actions/runs/50347652069) — completed successfully.
- Separate NuGet SBOM workflow: [50347652152](https://github.com/mohamadm810/PersianProofreader/actions/runs/50347652152) — completed successfully.
- Actual Word VSTO host build, Release build, Add-in UI compile, Office Ribbon XML/callback validation, GPL notice validation, offline dictionary staging, updater security guards and upstream parity checks all succeeded.
- Automated test results: Core 130/130, Rules 153/153, Corpus 2/2, Word Integration 15/15; **300/300 passed**, zero failed or skipped.
- The run uploaded only the raw `word-vsto-release-build` artifact (61 files; 1,564,340 bytes), `test-results` and `vsto-template-snapshot`. Installer EXE, offline Word test bundle and update ZIP steps were skipped by the explicit opt-in packaging gate; no installer/update package was produced.
- The separate SBOM workflow completed successfully. This statement does not imply a manual approval of every third-party license or remove the need for legal review.
- This is automated Windows CI verification, not interactive acceptance in Microsoft Word 2021 x64 on the target Windows installation. Real Word 2021 GUI checks, installation/upgrade/uninstall acceptance, production signing/trust and remaining manual dependency-license review remain release gates.

## Phase 1/2 branch synchronization — 2026-12-18

- Phase 2 was synchronized with the latest Phase 1 Home-tab Ribbon and safe-callback changes using merge commit `beb15333824159bd261e05d57087c67662bc53af`; the Phase 2 pull request now has a clean merge path and remains Draft.
- Post-synchronization Build + Release run: [50349073140](https://github.com/mohamadm810/PersianProofreader/actions/runs/50349073140) — successful. Actual Word VSTO host, Release build, Home-tab Ribbon validation, callback validation and visible GPL notice checks passed.
- Post-synchronization tests: Core 128/128, Rules 153/153, Corpus 2/2, Word Integration 13/13; **296/296 passed**.
- Installer EXE, offline Word test bundle and update ZIP steps were skipped by the explicit opt-in packaging gate.
- Phase 3's two independent prior Build + Release runs each passed 300/300 tests. Phase 3 is now based on the synchronized Phase 2 branch; a fresh CI run on the combined branch chain is required before this report can be treated as final for the updated base.

## Phase 3 final verification after branch synchronization and null-entry guard — 2026-12-18

- Tested commit: `51b705f808ffa1cbfa358113caa5235fb6190176`.
- Build + Release run: [50349759352](https://github.com/mohamadm810/PersianProofreader/actions/runs/50349759352) — completed successfully on the synchronized Phase 1 → Phase 2 → Phase 3 branch chain.
- Separate NuGet SBOM run: [50349759318](https://github.com/mohamadm810/PersianProofreader/actions/runs/50349759318) — completed successfully.
- Actual Word VSTO host and Release builds succeeded. Home-tab Ribbon XML, required callbacks, visible GPL notice, updater safety checks and upstream parity checks passed.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 15/15; **301/301 passed**, zero failed or skipped.
- Added a defensive Core regression: the personal-vocabulary filter now discards invalid null issue entries rather than allowing them to reach UI consumers; valid unrelated findings remain unchanged.
- Only raw VSTO output and test results were uploaded. Installer EXE, offline Word test bundle and update ZIP steps remained skipped by the explicit opt-in packaging gate.
- This remains automated Windows CI verification. Interactive Microsoft Word 2021 x64 acceptance, production signing/trust and remaining manual dependency-license review remain release gates.

## Phase 3 performance verification — 2026-12-18

- Tested commit: `1f83abaec2c2c97eaa7cfb180c6cd018aa11f292`.
- Build + Release run: [50353793035](https://github.com/mohamadm810/PersianProofreader/actions/runs/50353793035) — successful; separate NuGet SBOM run [50353792865](https://github.com/mohamadm810/PersianProofreader/actions/runs/50353792865) — successful.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 26/26; **312/312 passed**, zero failed or skipped.
- Incremental refresh now skips the full-document debounce when the caret moves inside a uniquely mapped unchanged paragraph. Ambiguous/repeated paragraphs and COM probe failures deliberately fail closed and request a fresh snapshot.
- Before publishing an incremental result, Word is rechecked on its STA using only the dirty paragraph ranges; the full-document verification remains in place for post-correction refreshes where user edits can occur during the operation.
- Added tests for changed-paragraph-only verification, absolute Word offsets, high-coverage fallback, paragraph mapping, duplicate-paragraph ambiguity and short unique paragraphs.
- Actual Word VSTO host and Release builds succeeded. Installer EXE, offline Word test bundle and update ZIP steps remained skipped by the explicit opt-in packaging gate.
- This remains automated Windows CI verification, not interactive Word 2021 x64 acceptance.

## Phase 3 performance and warning cleanup — 2026-12-18

- Tested commit: `3f8261cae2f50dcabf733a49e2c336a0ee3f797b`.
- Build + Release run: [50356001962](https://github.com/mohamadm810/PersianProofreader/actions/runs/50356001962) — successful; separate NuGet SBOM run [50356001886](https://github.com/mohamadm810/PersianProofreader/actions/runs/50356001886) — successful.
- Actual Word VSTO host and Release builds succeeded. The upstream Persian Typo Desktop parity suite passed **17,450 assertions with zero mismatches**.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 26/26; **312/312 passed**, zero failed or skipped.
- Removed the remaining CS4014 fire-and-forget compiler warning by explicitly discarding the returned analysis Task. The method handles its own cancellation and exceptions; the CI source guard was updated to accept this explicit task discard.
- The previous CI failure on commit `7ed0477` was a stale source-guard pattern expecting the old call syntax; the guard now accepts both direct invocation and explicit discard. The corrected run passed all checks.
- Only raw VSTO output, test results and the VSTO template snapshot were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.
- This is automated Windows CI verification, not interactive acceptance in Microsoft Word 2021 x64. Real-machine install/upgrade/uninstall, ribbon and task-pane behavior, correction/Undo, offline operation, production signing/trust and remaining manual dependency-license review remain release gates.

## Phase 3 responsive chunked document capture — 2026-12-18

- Tested commit: `3dde51527ee94d8ad55f6c097a3a5e2e9d5cf05f`.
- Build + Release run: [50358626137](https://github.com/mohamadm810/PersianProofreader/actions/runs/50358626137) — successful; separate NuGet SBOM run [50358626127](https://github.com/mohamadm810/PersianProofreader/actions/runs/50358626127) — successful.
- Actual Word VSTO host and Release builds succeeded. The upstream Persian Typo Desktop parity suite passed **17,450 assertions with zero mismatches**.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 31/31; **317/317 passed**, zero failed or skipped.
- Full-document text capture now reads bounded 32,768-character Word ranges on Word's main STA and yields between chunks so the task pane can repaint and process Stop/selection events. A visible percentage progress bar reports capture progress.
- Each chunk validates active-document identity and document-range bounds. A selection/content event that cannot be mapped to an unchanged captured paragraph cancels the capture/analysis token; ambiguous repeated paragraphs and COM probe failures fail closed. Selected-text analysis still reads the selected range directly and captures the full-document stale-result guard in chunks.
- Chunk reader tests cover absolute range boundaries, ordered reassembly, progress values, cancellation between COM reads, empty ranges, invalid inputs and fail-closed length mismatches.
- The initial chunk-reader CI attempt exposed a test-fixture typo (the supposedly short fixture had exactly the expected length); the fixture was corrected and the complete run passed.
- Only raw VSTO output, test results and the VSTO template snapshot were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.
- The automated checks cannot exercise actual Word COM behavior, rendering or user-driven Undo on the target installation. Interactive Word 2021 x64 acceptance remains required before release.

## Phase 3 incremental capture completion — 2026-12-18

- Tested commit: `ae7ff05e8abc94f5c2cab9df13b782b52897d969`.
- Build + Release run: [50360425565](https://github.com/mohamadm810/PersianProofreader/actions/runs/50360425565) — successful; separate NuGet SBOM run [50360425562](https://github.com/mohamadm810/PersianProofreader/actions/runs/50360425562) — successful.
- Both manual full-document scans and automatic incremental refreshes now capture the main Word story through bounded 32,768-character ranges, yielding between chunks on Word's main STA and updating the visible progress bar.
- Newer edits cancel in-flight incremental capture/analysis revisions; the selection event clears stale progress and queues a fresh debounced pass. Document switches cancel both manual and incremental capture tokens. Incremental results still pass changed-paragraph verification before publication.
- Actual Word VSTO host and Release builds succeeded. The upstream Persian Typo Desktop parity suite passed **17,450 assertions with zero mismatches**.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 31/31; **317/317 passed**, zero failed or skipped.
- The CI source guard now verifies incremental capture uses the cancellable chunk reader, checks changed-paragraph verification and requires document-switch cancellation.
- Only raw VSTO output, test results and the VSTO template snapshot were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.
- Automated Windows CI does not validate Word's actual COM range length semantics on real documents, UI responsiveness on the user's 350-page document, or live Ctrl+Z behavior. Those remain interactive Word 2021 x64 acceptance checks before release.

## Incremental caret-probe optimization — 2026-12-19

- Tested commit: `198b1297efe33f582fffcd2eb33e5c4a5bbc67c0`.
- Manually dispatched Windows Build + Release run: [50389393053](https://github.com/mohamadm810/PersianProofreader/actions/runs/50389393053) — completed successfully.
- Actual Word VSTO host build succeeded; Release build succeeded.
- Tests: Core 131/131, Rules 153/153, Corpus 2/2, Word Integration 31/31; **317/317 passed**, zero failed or skipped.
- Caret-only selection probes now use the absolute Word paragraph offset as the identity anchor and compare only that paragraph; duplicate paragraph text elsewhere no longer forces an O(document length) scan. The dirty-range verifier still rechecks changed paragraphs before publishing incremental issue offsets.
- No warnings were emitted from the Add-in task-pane source in this run. Existing XML documentation / legacy warnings remain within the pinned upstream Virastyar dependencies.
- Only raw VSTO build output, the official VSTO template snapshot and test results were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.
- This remains automated Windows CI verification, not interactive acceptance in Microsoft Word 2021 x64. Installation/upgrade/uninstall, real-document Undo behavior, production signing/trust and remaining manual dependency-license review are still release gates.

## Number-style regression coverage — 2026-12-19

- Tested commit: `afade5e75940cba9061277cbf64a038c3abcdb99`.
- Windows Build + Release run: [50390075184](https://github.com/mohamadm810/PersianProofreader/actions/runs/50390075184) — successful.
- Actual Word VSTO host and Release builds succeeded.
- Tests: Core 131/131, Rules 154/154, Corpus 2/2, Word Integration 31/31; **318/318 passed**, zero failed or skipped.
- Added exact regression coverage for `۱۰ سال` (Persian digits must not be flagged), `۱.۶۲ میکرومتر` (only decimal separator normalization is suggested), standalone `2026` (no Persian context, so no classification), and `سال 2026` (Latin digits in Persian prose remain eligible for normalization).
- No product rule change was made in this step: the current analyzer already distinguishes these cases. Whether Word displays Latin-stored digits using its numeral setting is a separate host/display question; source text alone cannot prove what Word visually rendered.
- Only raw VSTO build output, the official VSTO template snapshot and test results were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.

## Privacy-safe Word snapshot diagnostics — 2026-12-19

- Tested commit: `4af428cdfc40524fa3da4f796effd906deb77dcf`.
- Windows Build + Release run: [50390913559](https://github.com/mohamadm810/PersianProofreader/actions/runs/50390913559) — successful.
- Actual Word VSTO host and Release builds succeeded.
- Tests: Core 131/131, Rules 154/154, Corpus 2/2, Word Integration 33/33; **320/320 passed**, zero failed or skipped.
- Added privacy-safe diagnostics under `%LOCALAPPDATA%\\Nevisa\\logs` for Word range-read failures, document snapshot verification failures, stale manual snapshots and stale incremental ranges.
- Log records contain only UTC timestamp, fixed event code, numeric range metadata, exception type and HRESULT. They deliberately exclude document text, document path, exception message and stack trace. Logging failures are swallowed so they cannot interrupt editing.
- Only raw VSTO build output, the official VSTO template snapshot and test results were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.
- The diagnostics are intended to collect evidence for thesis-like documents; they do not prove or fix field, footnote, endnote or page-layout offset mapping. A representative document is still required before changing that mapping.

## Word range-length mismatch instrumentation — 2026-12-19

- Tested commit: `76eaeb4843b8e212a2afd4a132438c4f8d0b4a01`.
- Windows Build + Release run: [50391475948](https://github.com/mohamadm810/PersianProofreader/actions/runs/50391475948) — successful.
- Actual Word VSTO host and Release builds succeeded.
- Tests: Core 131/131, Rules 154/154, Corpus 2/2, Word Integration 33/33; **320/320 passed**, zero failed or skipped.
- The chunk reader now records a metadata-only diagnostic when Word's returned `Range.Text.Length` differs from the corresponding Word range span. A document-level length mismatch is also recorded if capture completes with a different total length.
- This instrumentation is diagnostic only: it does not change range mapping, discard text, or claim to fix fields, tables, footnotes, endnotes or TOC offsets. The actual thesis-like sample is still required to identify the failing structure safely.
- Only raw VSTO build output, the official VSTO template snapshot and test results were uploaded. Installer EXE, offline Word test bundle and update ZIP remained skipped by the explicit opt-in packaging gate.

## NEVISA product branding and stable Word add-in identity — 2026-12-19

- Tested commit: `c255a5883c0c7b32077652c6c56d06560f18188f`.
- Windows Build + Release run: [50392679171](https://github.com/mohamadm810/PersianProofreader/actions/runs/50392679171) — successful.
- Actual Word VSTO host and Release builds succeeded.
- Tests: Core 131/131, Rules 154/154, Corpus 2/2, Word Integration 33/33; **320/320 passed**, zero failed or skipped.
- The branding guard passed: Ribbon/About, task pane, installer registry FriendlyName/Description, uninstall/update messages, preflight heading, README and assembly metadata use NEVISA.
- Existing COM add-in identity `PersianProofreader.AddIn`, namespaces, assembly filenames, installation directory and user-data paths were deliberately preserved for upgrade compatibility.
- The installer manager already displayed NEVISA; its identity is now included in the branding guard.
- No installer, offline test bundle or update ZIP was generated. Packaging remains explicitly opt-in.
- Separate NuGet SBOM workflow: [50392679174](https://github.com/mohamadm810/PersianProofreader/actions/runs/50392679174) — successful on the same tested commit.
