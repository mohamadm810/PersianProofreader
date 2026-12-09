# گزارش آزمون PersianProofreader

## آخرین اجرای تأییدشده

- Workflow: [GitHub Actions — run 132](https://github.com/mohamadm810/PersianProofreader/actions/runs/48113820629)
- Commit: `d1152a10866ca558676b9e22a84b689d6e847a20`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 39 | 39 | 0 | 0 |
| Rules.Tests | 23 | 23 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **63** | **63** | **0** | **0** |

آزمون Corpus شامل ۱۲۶ نمونه مستقل است؛ بنابراین یک TestMethod تمام ۱۲۶ ردیف داده را بررسی می‌کند.

## پوشش فعلی
- نرمال‌سازی نویسه‌های فارسی/عربی و نگاشت offset در متن اصلی.
- اعتبارسنجی متقابل دو نگاشت original-to-normalized و normalized-to-original، علاوه بر بررسی محدوده و ترتیب.
- نگه‌داشتن نشانه‌های ترکیبی (combining marks) کنار نویسه پایه.
- توکن‌سازی emojiهای supplementary، توالی‌های ZWJ، variation selector و skin-tone modifier.
- پوشش پیوسته offsetها در UTF-16؛ بدون gap یا overlap و با بازسازی دقیق متن اصلی از توکن‌ها.
- اعتبارسنجی بازه Issue، OriginalText دقیق، شناسه پایدار و context.
- حذف تکراری‌ها هنگام جمع‌آوری؛ سقف MaximumIssues بر اساس تعداد Issueهای یکتا اعمال می‌شود.
- شناسه خالی Issue به شناسه پایدار تبدیل می‌شود.
- فیلتر RuleId و Category، حداقل Confidence، سقف پیشنهادها، لغو تحلیل و گزارش پیشرفت.
- لغو مبتنی بر CancellationToken به‌عنوان خطای Analyzer گزارش نمی‌شود.
- ۹ تحلیل‌گر و ۳۸ شناسه قاعده در Corpus، همراه با نمونه‌های بدون ایراد.
- واژه‌نامه آفلاین، واژه‌نامه شخصی، فاصله Damerau-Levenshtein و پیشنهاد املایی.

## تفسیر نتیجه
این نتیجه فقط هسته Headless و قواعد را روی Windows Server 2022 و هدف net48 تأیید می‌کند. هنوز آزمون داخل Microsoft Word، افزونه VSTO، رابط کاربری، نصب‌کننده و سازگاری عملی با Word 2021 اجرا نشده‌اند.


## آزمون‌های افزوده‌شده در سخت‌سازی اخیر
- بررسی لغو تحلیل از callbackهای `Analyzing`، `AnalyzerSkipped` و `AnalyzerCompleted`.
- جلوگیری از شروع Analyzer پس از لغو در callback پیش از اجرا.
- رد کردن Category ناسازگار با Analyzer و payload نامعتبر Suggestion.
- بازسازی ContextBefore/ContextAfter از متن اصلی و بازه معتبر Issue.
- آزمون بارگذاری Hunspell، حذف پرچم‌ها، رد ورودی‌های نیازمند affix/محدود به ترکیب و اعتبارسنجی شمارنده سربرگ.
- آزمون واژه‌نامه واقعی بسته‌بندی‌شده با بیش از ۹۰ هزار مدخل و آزمون پیشنهادهای املایی محدود و قطعی.
- آزمون حفاظت از پسوندهای رایج فارسی دارای نیم‌فاصله.

## آخرین CI تأییدشده
- Workflow: [GitHub Actions — run 137](https://github.com/mohamadm810/PersianProofreader/actions/runs/48116824354)
- Commit: `c04cd314a6d66ac0e180286fa875f0a176ae1f10`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 53 | 53 | 0 | 0 |
| Rules.Tests | 25 | 25 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **79** | **79** | **0** | **0** |

Corpus شامل ۱۲۶ نمونه است و یک TestMethod همه ردیف‌ها را اعتبارسنجی می‌کند. این CI فقط Headless Core و Rules را روی Windows Server 2022 و هدف net48 تأیید می‌کند؛ آزمون Word/VSTO هنوز اجرا نشده است.


## پوشش رگرسیون تکمیلی
- Token collection در TextAnalysisContext باید تمام متن اصلی را بدون gap یا overlap و با تطابق دقیق substring پوشش دهد.
- PersonalVocabulary ذخیره و دوباره بارگذاری می‌شود و شکل‌های عربی/فارسی حروف پس از round-trip یکسان باقی می‌مانند.
- پیشنهاد املایی با واژه‌نامه واقعی Lilak بررسی می‌شود؛ خطای جابه‌جایی حروف `کتبا` باید واژه `کتاب` را پیشنهاد دهد.

## آخرین CI تأییدشده
- Workflow: [GitHub Actions — run 143](https://github.com/mohamadm810/PersianProofreader/actions/runs/48117709939)
- Commit: `517136ab3645388b600d85988cd802f1f48e3702`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 57 | 57 | 0 | 0 |
| Rules.Tests | 25 | 25 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **83** | **83** | **0** | **0** |

Corpus شامل ۱۲۶ نمونه است و یک TestMethod همه ردیف‌ها را اعتبارسنجی می‌کند. این CI فقط Headless Core و Rules را روی Windows Server 2022 و هدف net48 تأیید می‌کند؛ آزمون Word/VSTO هنوز اجرا نشده است.


## پوشش رگرسیون نهایی این دور
- جداسازی AnalysisOptions از تغییرات هم‌زمان فراخواننده و Analyzer با snapshot و defensive copy.
- رد کردن ورودی Hunspell دارای پرچم long ناقص یا stem خالی.
- آزمون یکپارچه SpellAnalyzer با واژه‌نامه واقعی: متن فارسی صحیح بدون Issue باقی می‌ماند و `کتبب` پیشنهاد `کتاب` می‌گیرد.

## آخرین CI تأییدشده
- Workflow: [GitHub Actions — run 151](https://github.com/mohamadm810/PersianProofreader/actions/runs/48119032578)
- Commit: `f5cae456e61d0c29d87d0e01b9d04f825e6a57b3`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 60 | 60 | 0 | 0 |
| Rules.Tests | 25 | 25 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **86** | **86** | **0** | **0** |

Corpus شامل ۱۲۶ نمونه است و یک TestMethod همه ردیف‌ها را اعتبارسنجی می‌کند. این CI فقط Headless Core و Rules را روی Windows Server 2022 و هدف net48 تأیید می‌کند؛ آزمون Word/VSTO هنوز اجرا نشده است.


## آخرین اجرای تأییدشده — ۸ دسامبر ۲۰۲۶
- Workflow: [GitHub Actions — run 155](https://github.com/mohamadm810/PersianProofreader/actions/runs/48121500982)
- Commit: `c4960de4f3f3aa008b4636e85be457c50468ef11`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 62 | 62 | 0 | 0 |
| Rules.Tests | 25 | 25 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **88** | **88** | **0** | **0** |

این اجرا نسخه فعلی Headless را تأیید می‌کند؛ آزمون Word/VSTO هنوز در محدوده اجرا نیست.


## آخرین اجرای تأییدشده — Workflow 164
- Workflow: [GitHub Actions — run 164](https://github.com/mohamadm810/PersianProofreader/actions/runs/48127066852)
- Commit: `cb97df3b1a891b17d763a09b04d1058b88b1588f`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 64 | 64 | 0 | 0 |
| Rules.Tests | 25 | 25 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **90** | **90** | **0** | **0** |

آزمون جدید نگاشت offset، ۶۲۵ رشته کوتاه Unicode را بررسی می‌کند. آزمون Hunspell نیز رد صریح affixهای cross-product پشتیبانی‌نشده را تأیید می‌کند. این CI فقط Headless Core و Rules را روی Windows و net48 تأیید می‌کند؛ Word/VSTO هنوز در این فاز نیست.


## آخرین اجرای تأییدشده — Workflow 174
- Workflow: [GitHub Actions run 174](https://github.com/mohamadm810/PersianProofreader/actions/runs/48129899216)
- Commit: `4d4c109b1b5cc9aa3fbef286863c447d4563d132`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 71 | 71 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **99** | **99** | **0** | **0** |

واژه‌نامه واقعی Lilak با ۱۰۴٬۰۲۴ مدخل و قواعد صرفی پشتیبانی‌شده در آزمون یکپارچه بررسی شد. آزمون Corpus همه ۱۲۶ نمونه را اعتبارسنجی می‌کند. این اجرا فقط Headless Core و Rules را روی Windows و net48 تأیید می‌کند؛ آزمون Word/VSTO هنوز اجرا نشده است.


## آخرین اجرای تأییدشده — Workflow 175
- Workflow: [GitHub Actions run 175](https://github.com/mohamadm810/PersianProofreader/actions/runs/48130446766)
- Commit: `37a320da83be49c47f1faac8a8d659ca20699f0f`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 72 | 72 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **100** | **100** | **0** | **0** |

آزمون جدید، الگوی نامعتبر شرط affix در فایل Hunspell را هنگام بارگذاری رد می‌کند. آزمون Corpus همه ۱۲۶ نمونه را اعتبارسنجی می‌کند. این اجرا فقط Headless Core و Rules را روی Windows و net48 تأیید می‌کند؛ Word/VSTO هنوز اجرا نشده است.


## آخرین اجرای تأییدشده — Workflow 181
- Workflow: [GitHub Actions run 181](https://github.com/mohamadm810/PersianProofreader/actions/runs/48131223463)
- Commit: `d348d28dd39656f227ff343edc007796274e3dd0`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 75 | 75 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **103** | **103** | **0** | **0** |

آزمون‌های جدید، حفظ مستقل پرچم‌های مدخل‌های هم‌نام Hunspell و حذف اعراب ترکیبی بلوک‌های عربی بدون حذف accent لاتین را بررسی می‌کنند. این اجرا فقط Headless Core و Rules را روی Windows و net48 تأیید می‌کند؛ Word/VSTO هنوز اجرا نشده است.


## آخرین اجرای تأییدشده — Workflow 183
- Workflow: [GitHub Actions run 183](https://github.com/mohamadm810/PersianProofreader/actions/runs/48131650599)
- Commit: `05036cd731962c8f25b40cca98284bd52e06108f`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 76 | 76 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **104** | **104** | **0** | **0** |

Tokenizer اکنون پرانتزهای متوازن داخل URL را حفظ می‌کند و پرانتز بسته اضافی و نقطه پایانی جمله را جدا می‌سازد. آزمون Corpus همه ۱۲۶ نمونه را اعتبارسنجی می‌کند. آزمون Word/VSTO هنوز خارج از فاز فعلی است.


## آخرین اجرای تأییدشده — Workflow 185
- Workflow: [GitHub Actions run 185](https://github.com/mohamadm810/PersianProofreader/actions/runs/48132180617)
- Commit: `6bc0033e4d2c6cf75543bb063ea723992bea85f9`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 77 | 77 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **105** | **105** | **0** | **0** |

مسیر واژه‌نامه اکنون واژه‌نامه شخصی قدیمی را پس از جفت Hunspell محلی و پیش از واژه‌نامه همراه برنامه انتخاب می‌کند؛ فایل ناقص Hunspell باعث نادیده‌گرفتن واژه‌نامه متنی معتبر نمی‌شود. آزمون Corpus همه ۱۲۶ نمونه را اعتبارسنجی می‌کند.


## آخرین اجرای تأییدشده — Workflow 190
- Workflow: [GitHub Actions run 190](https://github.com/mohamadm810/PersianProofreader/actions/runs/48132972470)
- Commit: `92b90a981adf600f603905e8f48f4a56d13cfb5e`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **106** | **106** | **0** | **0** |

آزمون جدید، قواعد پیشوند و پسوند Hunspell با Add خالی را پوشش می‌دهد. Corpus شامل ۱۲۶ نمونه است و یک TestMethod همه ردیف‌ها را اعتبارسنجی می‌کند.

## لایه اتصال Word — در انتظار CI
- پروژه `PersianProofreader.WordIntegration` برای جداسازی مرز COM از موتور تحلیل اضافه شده است.
- متن محدوده Word روی ترد اصلی به snapshot تغییرناپذیر تبدیل می‌شود؛ تحلیل async فقط رشته و داده‌های managed را دریافت می‌کند.
- بازه Issue پیش از استفاده مجدد با متن زنده سند تطبیق داده می‌شود تا نتیجه stale به محدوده اشتباه اشاره نکند.
- دو آزمون مستقل برای نگاشت offsetهای UTF-16 و اجرای تحلیل snapshot اضافه شده‌اند.
- این پروژه هنوز پوسته VSTO، Ribbon، نصب‌کننده یا آزمون end-to-end در Word نیست؛ نتیجه CI جدید باید پیش از تأیید این لایه بررسی شود.


## آخرین اجرای تأییدشده — Workflow 220
- Workflow: [GitHub Actions run 220](https://github.com/mohamadm810/PersianProofreader/actions/runs/48150289556)
- Commit: `73cc72aba07078e8d0e9519d5885b1d6e686370e`
- Build Release: موفق، ۰ هشدار و ۰ خطا
- پروژه رابط کاربری `PersianProofreader.AddIn.UI` نیز در Solution کامپایل شد.

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

این CI کامپایل پنل WinForms و لایه اتصال Word را تأیید می‌کند. فایل‌های میزبان VSTO و Ribbon به اسمبلی‌های نصب‌شده Office Developer Tools وابسته‌اند و هنوز در محیط واقعی Visual Studio/Word 2021 ساخته و آزمایش نشده‌اند. این موفقیت به‌معنای تأیید نصب یا اجرای افزونه در Word نیست.


## آخرین اجرای تأییدشده — Workflow 226
- Workflow: [GitHub Actions run 226](https://github.com/mohamadm810/PersianProofreader/actions/runs/48150922963)
- Commit: `c4d5b7a1ba288a27eb0c1324e48ec299e05699c8`
- Build Release: موفق، ۰ هشدار و ۰ خطا
- پروژه WinForms UI شامل Task Pane، Controller و Ribbon در Solution کامپایل شد.

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

فایل‌های `ThisAddIn.cs` و `VstoTaskPaneHost.cs` به اسمبلی‌های اختصاصی VSTO وابسته‌اند و در این CI مستقل کامپایل نمی‌شوند. آزمون واقعی Word 2021 x64 و ساخت/امضای نصب‌کننده همچنان الزامی است.


## آخرین اجرای تأییدشده — Workflow 233 (۹ دسامبر ۲۰۲۶)
- Workflow: [GitHub Actions — run 233](https://github.com/mohamadm810/PersianProofreader/actions/runs/48220107476)
- Commit: `bcb233a073baabfec4725b113f453d2f95c21283`
- Build Release: موفق، ۰ هشدار و ۰ خطا
- Build رابط Add-in UI: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

پروژه UI با قراردادهای compile-only شبیه‌سازی‌شده برای VSTO کامپایل شده است؛ این نتیجه جایگزین کامپایل با اسمبلی واقعی VSTO یا آزمون داخل Word نیست. آزمون واقعی Word 2021 x64، نصب VSTO، Ribbon/Task Pane در میزبان واقعی و نصب‌کننده همچنان انجام نشده‌اند.


## آخرین اجرای تأییدشده — Workflow 235 (۹ دسامبر ۲۰۲۶)
- Workflow: [GitHub Actions — run 235](https://github.com/mohamadm810/PersianProofreader/actions/runs/48220362343)
- Commit: `4b6c67efb4f1dee9ce5f8bf47252ce77441354b6`
- Build Release و Build رابط Add-in UI: هر دو موفق، هر کدام ۰ هشدار و ۰ خطا
- فایل‌های `fa-IR.dic` و `fa-IR.aff` در مسیر `data` خروجی Add-in بررسی و تأیید شدند.

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

محدودیت: UI همچنان با stubهای compile-only برای سطح VSTO ساخته می‌شود؛ وجود فایل‌های واژه‌نامه در خروجی تأیید شده، اما این CI اجرای واقعی VSTO یا Word 2021 را انجام نمی‌دهد.


## آخرین اجرای تأییدشده — Workflow 237 (۹ دسامبر ۲۰۲۶)
- Workflow: [GitHub Actions — run 237](https://github.com/mohamadm810/PersianProofreader/actions/runs/48220635088)
- Commit: `1bb5c3c20af97f07e5a2ae40cfe7a93466aff842`
- Build Release و Build رابط Add-in UI: هر دو موفق، هر کدام ۰ هشدار و ۰ خطا
- بررسی خروجی واژه‌نامه و فایل affix نیز در Workflow موفق است.
- رابط UI اکنون مسیر تحلیل کل سند و متن انتخاب‌شده را کامپایل می‌کند؛ اعتبارسنجی زنده این دو مسیر در Word واقعی هنوز انجام نشده است.

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

محدودیت: UI با stubهای compile-only برای سطح VSTO ساخته می‌شود. این نتیجه اثبات‌کننده اجرای واقعی افزونه، COM، Ribbon یا Task Pane در Word 2021 نیست.


## آخرین اجرای تأییدشده — Workflow 239 (۹ دسامبر ۲۰۲۶)
- Workflow: [GitHub Actions — run 239](https://github.com/mohamadm810/PersianProofreader/actions/runs/48220847382)
- Commit: `f684fccbadf93f0e1a3db8261cbfdbfc79cdee3e`
- Build Release و Build رابط Add-in UI: موفق، هر کدام ۰ هشدار و ۰ خطا
- بررسی وجود واژه‌نامه و فایل affix در خروجی Add-in: موفق
- تغییر رابط برای پشتیبانی از تحلیل متن انتخاب‌شده و کل سند: کامپایل موفق

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 78 | 78 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **109** | **109** | **0** | **0** |

محدودیت: آزمون UI از stubهای compile-only برای VSTO استفاده می‌کند. اجرای واقعی Word 2021 x64 و آزمون عملی انتخاب متن، Ribbon، Task Pane و نصب هنوز باقی است.


## آخرین اجرای تأییدشده — Workflow 242 (۹ دسامبر ۲۰۲۶)
- Workflow: [GitHub Actions — run 242](https://github.com/mohamadm810/PersianProofreader/actions/runs/48222780946)
- Commit: `da4f67cfa1a20b99bb5eb2f418f05bf11375c25b`
- Build Release و کامپایل Add-in UI: هر دو موفق، ۰ هشدار و ۰ خطا
- بررسی فایل‌های واژه‌نامه و affix در خروجی Add-in: موفق
- سه آزمون جدید برای اولویت واژه‌نامه محلی، رد جفت ناقص و حفظ واژه‌نامه متنی قدیمی اضافه شد.

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 81 | 81 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 3 | 3 | 0 | 0 |
| **مجموع** | **112** | **112** | **0** | **0** |

محدودیت: کامپایل UI با stubهای compile-only انجام می‌شود و هنوز آزمون عملی VSTO/Word 2021 نیست.
