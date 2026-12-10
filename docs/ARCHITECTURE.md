# معماری PersianProofreader

## مرز فاز فعلی
هسته مستقل و قواعد قابل آزمون تثبیت شده‌اند. فاز بعدی، اتصال کنترل‌شده به Word 2021 نسخه ۶۴ بیتی و پوسته VSTO است. Installer و بسته‌بندی نهایی پس از تکمیل و آزمون داخل Word انجام می‌شوند.

## اصول
- Core به Word، VSTO، WinForms یا UI وابسته نیست.
- Rules فقط به Core وابسته است.
- متن اصلی سند تغییر نمی‌کند؛ همه تشخیص‌ها با offsetهای متن اصلی گزارش می‌شوند.
- اعمال پیشنهاد فقط پس از اقدام صریح کاربر در لایه UI مجاز خواهد بود.
- پردازش هسته و واژه‌نامه کاملاً محلی است؛ متن سند به سرویس بیرونی ارسال نمی‌شود.
- هر Issue باید RuleId، Category، بازه معتبر و OriginalText دقیقاً برابر substring متن اصلی داشته باشد.

## Core
- مدل‌های Issue، Suggestion، Category، Severity و Confidence.
- `ITextAnalyzer`: شناسه Analyzer، دسته‌بندی و تحلیل مبتنی بر `TextAnalysisContext` و `CancellationToken`.
- `TextAnalyzerBase`: پل سازگاری برای Analyzerهای همگام.
- `AnalysisOptions`: غیرفعال‌سازی Rule/Category، حداقل اطمینان، سقف پیشنهاد، سقف Issue و طول context؛ Engine ورودی را snapshot می‌گیرد و Context فقط defensive copy برمی‌گرداند.
- `AnalysisProgress` و `AnalysisResult`.
- `TextIssueFactory`: substring دقیق، context قبل/بعد و شناسه پایدار.
- `AnalysisEngine`: اعتبارسنجی، فیلتر، deduplication، مرتب‌سازی، cancellation و progress.
- Normalizer با نگاشت دوطرفه offset و حفظ متن اصلی؛ اعراب ترکیبی بلوک‌های عربی بر اساس Unicode category حذف می‌شوند، اما accent لاتین حفظ می‌شود.
- Tokenizer روی متن اصلی با حفاظت URL، ایمیل و مسیرها؛ پرانتزهای متوازن داخل URL حفظ و نشانه‌های پایانی جدا می‌شوند؛ توکن‌ها باید کل متن را با offsetهای پیوسته و substring دقیق پوشش دهند.
- Spelling services: DictionaryWordIndex، HunspellWordDictionary، PersonalVocabulary، Damerau-Levenshtein و suggestion service با bucketهای طول واژه برای کاهش جست‌وجو.
- جست‌وجوی affix در Hunspell با ایندکس نویسه اول/آخر Add برای محدودکردن قواعد کاندید انجام می‌شود؛ قواعد دارای Add خالی در مسیر جداگانه بررسی می‌شوند تا رفتار معتبر آن‌ها حذف نشود.
- واژه‌نامه Lilak/Hunspell بیش از ۱۰۰ هزار مدخل دارد. Loader پرچم‌های long، NEEDAFFIX، ONLYINCOMPOUND و NOSUGGEST، شمارنده مدخل‌ها، قواعد پیشوند/پسوند و continuation classها را پردازش می‌کند؛ پرچم‌های مدخل‌های هم‌نام جدا نگهداری می‌شوند و الگوهای شرط affix هنگام بارگذاری اعتبارسنجی و با timeout محدود اجرا می‌شوند. ترکیب‌سازی واژه‌ها و cross-product affixها پشتیبانی نمی‌شوند و گروه cross-product با خطای صریح رد می‌شود.
- مسیرهای محلی در `ApplicationPaths`؛ اولویت با جفت Hunspell محلی، سپس واژه‌نامه متنی قدیمی کاربر و در پایان نسخه همراه برنامه است.

## Rules — ۹ Analyzer
1. `ArabicCharacterAnalyzer`: نویسه‌های عربی، کشیده، اعراب و نویسه‌های نامرئی.
2. `WhitespaceAnalyzer`: فاصله‌های تکراری و فاصله‌گذاری نشانه‌ها/پرانتزها/انتهای سطر.
3. `HalfSpaceAnalyzer`: نیم‌فاصله پیشوندها و پسوندها و ZWNJ نامعتبر.
4. `PunctuationAnalyzer`: شکل فارسی نشانه‌ها، توالی‌های تکراری/نامعتبر و جفت نشانه‌ها.
5. `RepeatedWordAnalyzer`: تکرار ناخواسته واژه با استثناهای تکرار عمدی.
6. `NumberStyleAnalyzer`: ارقام مخلوط، رقم لاتین در متن فارسی و جداکننده اعشار.
7. `SpellAnalyzer`: واژه‌نامه آفلاین و واژه‌نامه شخصی با حفاظت از پیشوندها/پسوندهای ZWNJ.
8. `CommonWritingAnalyzer`: خطاهای رایج و عبارت‌های طولانی با نگاشت به متن اصلی.
9. `SentenceStructureAnalyzer`: جمله طولانی، پایان نامشخص و تکرار حرف ربط.

## داده و آزمون
- منبع واژه‌نامه فارسی Lilak در `data/upstream/fa_IR/` و فایل‌های `.dic` و `.aff` در خروجی Rules با مسیرهای `data/fa-IR.dic` و `data/fa-IR.aff` قرار دارند.
- واژه‌نامه شخصی و legacy text dictionary در مسیر محلی کاربر همچنان قابل استفاده‌اند.
- Corpus در `data/persian-corpus.tsv` با بیش از ۱۲۰ نمونه و RuleIdهای مورد انتظار؛ نمونه‌های استخراج‌شده از دستور خط در `KnowledgeBase/Tests/source-derived-candidates.tsv` نگهداری می‌شوند.
- سه پروژه آزمون مستقل Core، Rules و Corpus در Workflow ویندوز.

## فاز Word
- لایه اتصال Word باید COM را فقط روی ترد اصلی Word فراخوانی کند و متن سند را برای تحلیل به‌صورت snapshot به Core بدهد.
- هیچ رویداد تحلیل نباید متن سند را تغییر دهد.
- اعمال پیشنهاد فقط از فرمان صریح UI، پس از کنترل مجدد متن و محدوده انتخاب‌شده مجاز است.
- آزمون end-to-end روی Word 2021 x64 و نصب‌کننده هنوز باید اجرا شوند.


## پایگاه دانش منابع نگارش

- قواعد منتخب دستور خط فرهنگستان با ارجاع به صفحۀ چاپی در `KnowledgeBase/RuleCatalog/orthography/apll-dastour-khat-rules.fa.json` ثبت شده‌اند.
- نامزدهای دشواری‌های کاربردی «غلط ننویسیم» در `KnowledgeBase/RuleCatalog/usage/` نگهداری می‌شوند و تا بررسی متن کامل/تأیید صفحه، فعال محسوب نمی‌شوند.
- Naab فقط برای شواهد کاربردی و آمار تجمیعی استفاده می‌شود؛ پیکرۀ خام در runtime یا مخزن افزونه توزیع نمی‌شود.
- هر قاعده قبل از فعال‌شدن باید آزمون مثبت، منفی، استثنا، متن فارسی/لاتین و عدم تغییر ناخواسته را بگذراند.
