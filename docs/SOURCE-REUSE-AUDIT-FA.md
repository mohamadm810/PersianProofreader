# ممیزی بازاستفاده از کد و داده‌های متن‌باز

آخرین بررسی: ۱۲ دسامبر ۲۰۲۶

این سند برای جلوگیری از دوباره‌کاری و حفظ حقوق مؤلفان است. متن‌باز بودن به‌تنهایی مجوز کپی و توزیع هر فایل نیست؛ مجوز کد، واژه‌نامه، فایل‌های affix و داده باید جداگانه بررسی شوند.

## Lilak — واژه‌نامه فارسی

- مخزن: https://github.com/b00f/lilak
- مجوز بررسی‌شده: فایل LICENSE در مخزن، Apache License 2.0 را اعلام می‌کند.
- کاربرد: منبع واژگان فارسی و داده‌های سازگار با قالب Hunspell؛ برای افزایش پوشش واژگانی، استفاده از دادهٔ دارای مجوز روشن بر بازنویسی دستی فهرست واژگان اولویت دارد.
- رعایت حقوق: نگهداری متن مجوز، درج انتساب و اعلام تغییرات مطابق Apache-2.0. نسخه یا commit منبع و checksum فایل‌های واردشده باید ثبت شوند.

## Hunspell — موتور و قالب واژه‌نامه

- مخزن: https://github.com/hunspell/hunspell
- فایل COPYING بررسی‌شده، GNU GPL v2 را نشان می‌دهد.
- مجوز دادهٔ Lilak را نباید با مجوز کد موتور Hunspell یکی دانست. کپی‌کردن کد یا توزیع باینری Hunspell نیازمند بررسی جداگانهٔ تعهدات GPL است.
- تصمیم محافظه‌کارانه: از قالب و رفتار مستند فایل‌های dic و aff برای سازگاری استفاده شود؛ کد GPL وارد محصول نشود مگر پس از تصمیم آگاهانه دربارهٔ پیامدهای مجوز و توزیع.

## Hazm — دادهٔ بسامد واژگان

- منبع دادهٔ همراه: `data/upstream/hazm/words-frequency.txt` و `iwords.dat`.
- مجوز موجود در snapshot مخزن Hazm: MIT؛ اعلان حق مؤلف فایل LICENSE به نام Alireza Nourian و سال ۲۰۱۳ است.
- کاربرد در این پروژه: دادهٔ بسامد برای رتبه‌بندی واژگان/پیشنهادها؛ این داده نباید به‌تنهایی معیار قطعی درستی واژه تلقی شود. فایل `iwords.dat` نیز برای پیشنهادهای رسمی‌نویسیِ بازبینی‌محور استفاده می‌شود.
- تغییر محلی مستند: هدف نگاشت `ایشالا` از `انشاالله` به صورت معیار `ان‌شاءالله` تغییر داده شده تا پیشنهاد نهایی و بدون مرحلهٔ تکراری ارائه شود.
- parser محلی تمام بخش‌های پس از واژهٔ محاوره‌ای را به‌عنوان هدف نگاشت حفظ می‌کند؛ شش هدف چندواژه‌ای موجود در snapshot مانند `اونم → آن هم` و `همینجا → همین جا` نباید به نخستین واژه کوتاه شوند.
- برای ۱۸ صورت دارای تنوین که در فهرست PTF هم وجود دارند، فقط تحلیل‌گر Hazm پیشنهاد می‌دهد؛ نسخهٔ تکراری PTF از تحلیل‌گر فعال حذف شده تا یک محدوده دو ایراد موازی نگیرد.
- رعایت حقوق: نگهداری متن MIT و انتساب؛ تغییرات محلی و مسیر upstream باید همراه بسته ثبت شوند.

## WeCantSpell.Hunspell — کتابخانهٔ مدیریت‌شده

- وابستگی ثبت‌شده در `src/PersianProofreader.Core/PersianProofreader.Core.csproj`: نسخهٔ `7.0.1`.
- اعلان مجوز همراه پروژهٔ upstream، مجوزهای جایگزین MPL 1.1 / GPL 2.0-or-later / LGPL 2.1-or-later را برای کد مشتق‌شده از Hunspell بیان می‌کند.
- این وابستگی واقعاً در موتور واژه‌نامهٔ مدیریت‌شده استفاده می‌شود؛ بنابراین صرفاً نگهداری فایل اعلان کافی نیست.
- انتخاب فعلی برای توزیع: LGPL 2.1 از گزینه‌های مجاز در tri-license؛ متن کامل در `data/upstream/wecantspell-hunspell/LGPL-2.1.txt` و اعلان اصلی در همان پوشه نگهداری می‌شود.
- نسخهٔ NuGet بدون تغییر و به‌صورت اسمبلی جداگانه استفاده می‌شود؛ متن LGPL، اعلان اصلی و نشانی/نسخهٔ منبع باید همراه هر بستهٔ باینری بمانند. زنجیرهٔ وابستگی‌های NuGet و الزامات نهایی LGPL پیش از انتشار عمومی دوباره بررسی شوند.
- این ممیزی نظر حقوقی یا اثبات کامل انطباق توزیع نیست.

## Persian Typo Fixer — قواعد اقتباس‌شده و بازبینی‌شده

### افزونهٔ مرورگر
- منبع: https://github.com/TheGreatAzizi/Persian-Typo-Fixer
- فایل مجوز نگهداری‌شده در `data/upstream/persian-typo-fixer/LICENSE`، MIT و حق مؤلف TheAzizi (2026) را اعلام می‌کند.
- از جدول‌های منتخب `fixes.js` و فهرست `WORDS.md` در `UpstreamPersianLexiconAnalyzer` اقتباس شده است؛ موتور JavaScript اصلاح خودکار وارد پروژه نشده است.
- تطبیق جدول‌های snapshot محلی: ۲۸۳ زوج `PTF_COMPOUNDS`، ۷۷ زوج `PTF_COMMON_TYPOS`، ۷ زوج `PTF_STEM_FIXES`، ۱۰ زوج `PTF_SUB_FIXES` و ۴ زوج `PTF_ATTACHED_FIXES`. قواعدی که از قبل در تحلیل‌گر تخصصی موجود بودند دوباره در تحلیل‌گر upstream ثبت نشدند: ۱۰ صورت غلط رایج به `CommonWritingAnalyzer`، ۵ خانوادهٔ «گزار/گذار» و ۶ جفت نزدیک‌آوا به `SemanticAmbiguityAnalyzer`، و ۱۸ صورت تنوین مشترک به `HazmInformalToFormalAnalyzer` واگذار شده‌اند. این حذف عمدی برای جلوگیری از نمایش دو ایراد روی یک محدوده است و آزمون رگرسیون مستقل دارد.
- همهٔ موارد اقتباسی در Word فقط پیشنهاد بازبینی‌اند و `CanAutoReplace=false` دارند؛ تغییر سند فقط با اقدام صریح کاربر انجام می‌شود.
- از `ptfFixTashkeel` فقط استثنای نگهداری تنوین متعارف پس از الف (`اً`) اقتباس شد؛ حذف سراسری اعراب از متن سند وارد افزونه نشده است.
- برای قواعد زیررشته‌ای، یک محافظ محلی نیز در دو سوی نیم‌فاصله و پیشوند/پسوند فارسی حرکت می‌کند تا واژهٔ فارسیِ چسبیده به شناسهٔ لاتین یا عددی به‌اشتباه تطبیق داده نشود؛ این محافظ، کد ایمنی اختصاصی پروژه است.

### نسخهٔ دسکتاپ
- منبع: https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- مجوز: MIT؛ حق مؤلف TheAzizi، سال ۲۰۲۶.
- snapshot بررسی‌شده: commit `31f14010b5b8a75147699f6d62db6352af3d9911`.
- جدول‌های `Dictionaries.cs` با قواعد موجود مقایسه شدند؛ زوج‌های «حول شدم/حول شد/حول شده»، «هول محور»، «حل دادن/حل داد» و پنج ترکیب «گزار/گذار» از قبل در `SemanticAmbiguityAnalyzer` پوشش داشتند و برای جلوگیری از نمایش دو ایراد روی یک محدوده، دوباره در تحلیل‌گر upstream کپی نشدند. صورت «غریب الوقوع» که با الگوی فاصله‌دار تحلیل‌گر معنایی هم‌پوشانی نداشت، به `UpstreamPersianLexiconAnalyzer` افزوده شد.
- الگوی `BareDomain` برای شناسایی دامنهٔ بدون پروتکل و الگوهای `EllipsisRe` و `PercentRe` برای پیشنهادهای شیوه‌نامه‌ای از `Fixer.cs` اقتباس شدند؛ محافظت پروتکل/ایمیل موجود در پروژه پیش از این اقتباس وجود داشت و pipeline اصلاح خودکار وارد نشده است.
- pipeline خودکار و UI پروژهٔ upstream کپی نشده‌اند. اما پس از ممیزی و افزودن آزمون تطبیق، فایل‌های اصلی C# یعنی `Fixer.cs`، `Dictionaries.cs` و `FixOptions.cs` اکنون در مسیر `src/PersianProofreader.Rules/Upstream/PersianTypoDesktop/` استفاده می‌شوند.
- در `PersianTypoFixerRuntime` فقط `FixCommonTypos` و `FixCompounds` فعال‌اند؛ تبدیل نویسه، فاصله/نیم‌فاصله، علائم، اعداد، گیومه و سایر تغییرهای مستقیم غیرفعال‌اند تا با تحلیل‌گرهای تخصصی پروژه تداخل نداشته باشند.
- `PersianTypoFixerAnalyzer` خروجی preview را با DiffPlex به محدودهٔ متن اصلی نگاشت می‌کند؛ همهٔ یافته‌ها `CanAutoReplace=false` هستند و سند Word فقط پس از اقدام صریح کاربر تغییر می‌کند. مجموعهٔ مستقل fixtureهای upstream شامل ۱۷٬۴۵۰ assertion است و در CI اجرا می‌شود.
- تحلیل‌گر قدیمی `UpstreamPersianLexiconAnalyzer` برای ممیزی و آزمون‌های مستقل در سورس باقی مانده، اما در factory پیش‌فرض ثبت نمی‌شود؛ بنابراین موتور کامل و زیرمجموعهٔ قدیمی هم‌زمان اجرا نمی‌شوند و یافته‌های تکراری ایجاد نمی‌کنند.

## منابع واژگانی و پیکره‌ای بررسی‌شده، اما ادغام‌نشده

### PerSpellData
- منبع: https://github.com/rominaoji/PerSpellData
- مجوز مخزن: MIT؛ حق مؤلف Romina Oji، سال ۲۰۲۲.
- شامل پیکرهٔ موازی خطاهای واژگانی و ماتریس ابهام است؛ README منشأهای متفاوتی از جمله logهای Virastman را ذکر می‌کند.
- نمونه‌های `common` و `gozar` در بررسی اولیه، ناسازگاری و خطا در برخی سطرهای «صورت درست» نشان دادند؛ بنابراین داده به‌صورت کامل وارد واژه‌نامه یا آزمون طلایی نشده است. استفادهٔ بعدی فقط پس از پالایش نمونه‌به‌نمونه و ثبت منشأ مجاز است.

### Persian Lexicon / Uppsala Persian Corpus
- منبع مشتق‌شده: https://github.com/samanvp/persian-lexicon
- مجوز فایل‌های کد مخزن MIT است، اما خود README می‌گوید واژه‌نامه از Uppsala Persian Corpus ساخته شده است.
- صفحهٔ رسمی UPC مجوز GNU GPL را برای پیکره اعلام می‌کند؛ فایل واژگان نیز طبق README بدون پالایش گسترده است و ممکن است شامل واژه‌های نامناسب یا نویزی باشد.
- تصمیم: داده وارد محصول نشود تا مجوز دقیق دادهٔ مشتق‌شده و کیفیت واژگان روشن و ممیزی شود.

### Persian-Spell-checker
- منبع: https://github.com/reza1615/Persian-Spell-checker
- README مجوز LGPL 2.1 و آمار واژگانی مربوط به سال ۲۰۱۴ را اعلام می‌کند.
- فایل `fa_IR.dic` با ۱۰۳٬۹۲۳ مدخل بررسی شد؛ پس از مقایسهٔ ریشه‌ها با واژه‌نامهٔ فعلی Lilak، فقط ۲۴۹ ریشهٔ یکتا باقی ماند و نمونه‌هایی از واژه‌های مشکوک/نام خاص نیز دیده شد.
- تصمیم: به‌دلیل افزایش پوشش محدود، قدمت داده و نیاز به ممیزی کیفیت و تعهدات LGPL، فایل به‌صورت کامل ادغام نشود.

## سیاست پذیرش منبع جدید

1. URL مخزن اصلی و مسیر دقیق فایل ثبت شود.
2. مجوز در همان نسخه/commit بررسی و متن LICENSE یا COPYING نگهداری شود.
3. نام مؤلف، پروژه، URL، نسخه یا commit، مجوز، فایل‌های اخذشده و تغییرات محلی ثبت شوند.
4. مجوزهای copyleft مانند GPL جدا از مجوزهای permissive بررسی شوند.
5. حق بازتوزیع واژه‌نامه و داده مستقل از مجوز کد موتور بررسی شود.
6. وابستگی جدید باید با .NET Framework 4.8، Word 2021 x64 و اجرای کاملاً آفلاین سازگار باشد؛ telemetry و دانلود زمان اجرا پذیرفته نیست.
7. پیش از ادغام، آزمون‌ها و corpus فارسی اجرا و نرخ مثبت/منفی کاذب، سرعت و حجم بسته مقایسه شوند.

## اولویت‌های بازاستفاده

- ابتدا قابلیت‌ها و آزمون‌های موجود در همین مخزن بازاستفاده شوند؛ کلاس یا قاعدهٔ موازی با همان مسئولیت ساخته نشود.
- برای واژگان و قواعد صرفی، منابع فارسی دارای مجوز روشن بررسی شوند؛ توسعهٔ دستی فقط برای شکاف‌های بدون منبع قابل استفاده انجام شود.
- برای الگوریتم‌های عمومی، ابتدا کتابخانه‌های دارای مجوز سازگار و پشتیبانی net48 ارزیابی شوند؛ در صورت ناسازگاری، adapter کوچک نوشته شود.
- اقتباس الگوریتمی باید منبع و تغییراتش را ثبت کند؛ کپی کد بدون مجوز صریح ممنوع است.

## وضعیت آزمون

این سند ممیزی مهندسی و مجوز است، نه ادعای اجرای آزمون جدید یا تأیید حقوقی محصول نهایی. موفقیت CI جای بررسی مجوز و آزمون عملی Word 2021 x64 را نمی‌گیرد.


## Virastyar — Persian keyboard-distance helper

- مخزن اصلی: https://github.com/alishakiba/virastyar
- snapshot: commit 3100fd7c8be9506164c21294cb6eb6ae05533d14؛ فایل‌های استفاده‌شده در این snapshot با fork عمومی PC-Pedia نیز تطبیق داده شدند.
- فایل‌های بازاستفاده‌شده: Keyboard.cs، KeyboardConfig.cs و KeyboardKey.cs از پروژه StringDistance.Lib؛ در Keyboard.cs فقط نام کلاس/سازنده به PersianKeyboardKeyDistance تغییر کرده تا با نوع هم‌نام داخل اسمبلی اصلی برخورد نکند. الگوریتم هندسه و چیدمان دست‌نخورده‌اند؛ حق مؤلف Omid Kashefi و Mitra Nasri حفظ شده است.
- کاربرد محدود: محاسبهٔ نزدیکی دو کلید روی صفحه‌کلید فارسی برای رتبه‌بندی پیشنهادهای هم‌فاصله؛ این معیار فقط پس از برابر بودن امتیاز رتبه‌بندی و فاصلهٔ ویرایشی، tie-breaker نهایی است و تشخیص غلط، فاصلهٔ ویرایشی یا اجازهٔ اصلاح خودکار را تغییر نمی‌دهد.
- مجوز فایل‌های صفحه‌کلید GPL-3.0-only است. اجازهٔ تکمیلی بند ۷ که در برخی فایل‌های موتور غلط‌یاب Virastyar دیده می‌شود، در سربرگ این سه فایل صفحه‌کلید وجود ندارد؛ بنابراین برای این کد به آن استثنا استناد نمی‌کنیم. متن کامل COPYING و انتساب در data/upstream/virastyar حفظ شده‌اند.
- آزمون رگرسیون: برای واژهٔ «شلام»، دو نامزد هم‌فاصله «سلام» و «کلام» با ترتیب اولیهٔ معکوس داده می‌شوند؛ مجاورت کلیدهای «ش» و «س» باید «سلام» را بالاتر ببرد، در حالی که CanAutoReplace=false باقی می‌ماند.


## Virastyar — Persian character filter

- مخزن و snapshot: https://github.com/alishakiba/virastyar ، commit `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- فایل‌های اقتباس‌شده: `ICharFilter.cs`، `PersianCharFilter.cs`، `StandardCharacters.cs`، `StringUtil.cs` و `FilterResultsWithStats.cs`؛ منبع هر فایل و نویسندگان اصلی در سربرگ حفظ شده‌اند. `StringUtil` فقط helper موردنیاز `StringFromCodes` را نگه می‌دارد.
- کاربرد واقعی: `ArabicCharacterAnalyzer` از `PersianCharFilter.FilterChar` برای تبدیل صورت‌های نمایشی عربی مانند U+FE8D به نویسه پایه استفاده می‌کند. دسته‌های رقم، نیم‌فاصله و اعراب در این فراخوانی عمداً نادیده گرفته می‌شوند تا تحلیل‌گرهای اختصاصی پروژه مالک آن‌ها باقی بمانند؛ نگاشت‌های کاف/یای جایگزین از جدول بالادستی مصرف می‌شوند، در حالی که کاف و یای عربی پایه همچنان RuleIdهای مستقل و پایدار خود را دارند. فاصلهٔ مجازی قدیمی فقط در بافت میان دو حرف فارسی به نیم‌فاصله پیشنهاد می‌شود.
- کاف و یای عربی پایه (`ك` و `ي`) در بافت متن فارسی قواعد مستقل با اطمینان `CertainError` دارند و فقط در مسیر اصلاح گروهیِ صریح و تأییدشدهٔ کاربر می‌توانند خودکار جایگزین شوند؛ در بازه‌های نقل‌قول شناخته‌شده از این تبدیل صرف‌نظر می‌شود. صورت‌های جایگزین کاف/یاء، فرم‌های نمایشی عربی، فاصلهٔ مجازی قدیمی، BOM و موارد مشابه همچنان پیشنهاد بازبینی‌اند و `CanAutoReplace=false` دارند. آزمون‌ها این مرزبندی را پوشش می‌دهند.
- مجوز: GPL-3.0-only؛ متن `COPYING` و انتساب در `data/upstream/virastyar` حفظ شده است. اجازهٔ تکمیلی بند ۷ در سربرگ این فایل‌های فیلتر وجود ندارد و به آن استناد نمی‌شود.

## Virastyar — original morphology-aware spell-checker

- Source: https://github.com/alishakiba/virastyar
- Pinned source commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- The three keyboard-geometry files, the PersianCharFilter source adaptation, and the original spell-checker assemblies/dictionary/stem data are reused from the pinned upstream snapshot and sample distribution.
- Adapter: `src/PersianProofreader.Rules/VirastyarSpellCheckerAdapter.cs`. It invokes the original `PersianSpellChecker` API; it does not reimplement the upstream morphology or suggestion engine.
- The eight unmodified SCICT assemblies and `Dic.dat`/`Stem.dat` are checked by CI and copied into the offline Add-in output. The full pinned upstream repository is tracked as `vendor/virastyar` and explicitly included in the corresponding-source archive because `git archive` does not include submodule contents.
- Integration is deliberately secondary: Hunspell remains the primary dictionary; Virastyar supplies additional recognition and suggestions. A suggestion must be accepted by at least one of the loaded dictionaries and pass the existing edit-distance filter. The adapter serializes access to the legacy engine because its thread-safety is not assumed.
- All findings remain informational/review-only; no automatic replacement is enabled. No Word UI, system keyboard hook, clipboard code, telemetry, or network behavior from the upstream application is imported.
- License: GPL-3.0-only for the combined project. The full upstream `COPYING` and author attribution remain in `data/upstream/virastyar/`; the exact corresponding source is included in the offline source archive. The project does not rely on an additional-permission exception for the keyboard helper.
- Regression tests cover the original adapter's dictionary load and transposition suggestion, fallback-only spelling suggestions, fallback recognition, and validation that suggestions belong to one of the bundled dictionaries.
- This is a source/provenance record, not a claim that the upstream legacy DLLs were rebuilt locally. The DLLs are distributed unmodified from the pinned upstream sample and the corresponding source is provided.
