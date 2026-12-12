# Persian Proofreader

افزونه ویراستاری فارسی آفلاین برای Microsoft Word 2021 نسخه ۶۴ بیتی؛ هدف اجرا روی Windows 10 با VSTO و .NET Framework 4.8 است.

## مجوز و حقوق مؤلفان

به‌دلیل استفاده مستقیم از کد GPL-3.0 پروژه Virastyar، کد ترکیبی این افزونه تحت **GNU GPL-3.0-only** است. هنگام توزیع نسخه اجرایی باید کد منبع متناظر و متن مجوز نیز همراه آن باشد؛ بستهٔ کامل Word و ZIP به‌روزرسانی اکنون آرشیو سورس متناظر را آفلاین در خود دارند و SHA-256 آن در manifest ثبت و اعتبارسنجی می‌شود. کد Virastyar با ذکر نام سازندگان و مسیر منبع در `docs/LICENSES.md` مشخص شده است؛ سایر منابع و وابستگی‌ها نیز در همان سند فهرست شده‌اند. دکمه «مجوزها» در Ribbon اعلان حقوقی را نمایش می‌دهد.

## وضعیت واقعی پروژه

آخرین اجرای کامل [#884](https://github.com/mohamadm810/PersianProofreader/actions/runs/48993782190) روی PR head `57be0996e1af84ac735d30ccf8c7efe65fc8a0cf` با موفقیت پایان یافت: ۲۲۴/۲۲۴ آزمون داخلی (Core 109، Rules 98، Corpus 1، Word Integration 16)، ۱۷٬۴۵۰/۱۷٬۴۵۰ assertion parity و ۳۵/۳۵ مرحلهٔ CI. بستهٔ کامل و بستهٔ update هر دو سورس متناظر آفلاین WeCantSpell.Hunspell و Virastyar را همراه دارند؛ hash و فایل‌های کلیدی آرشیو سورس در artifact واقعی بررسی شدند. پیکرهٔ رگرسیون ۵۰۰ ورودی یکتا دارد: ۴۰۰ نمونهٔ دارای انتظار خطا و ۱۰۰ نمونهٔ پاک.


## اعتبارسنجی موتور upstream

موتور C# ادغام‌شدهٔ Persian Typo Desktop علاوه بر تست‌های داخلی، با ۱۷٬۴۵۰ assertion از مجموعهٔ parity رسمی سازنده (شامل corpus و fuzz متن، تایپ، مکان‌نما و تنظیمات) سنجیده می‌شود. fixtureها از commit پین‌شده با حفظ مجوز MIT و انتساب در `tests/UpstreamPersianTypoParity/` نگهداری می‌شوند. آخرین اجرای تأییدشده در [run #884](https://github.com/mohamadm810/PersianProofreader/actions/runs/48993782190) با `TOTAL=17450 FAILS=0` پایان یافت.


- هسته مستقل Core و تحلیل‌گرهای فارسی آماده‌اند؛ قابلیت‌های پایه‌ای موجود در پروژه‌های متن‌باز تا جای ممکن مستقیماً از منبع اصلی استفاده می‌شوند، نه با بازنویسی موازی.
- واژه‌نامه آفلاین Lilak/Hunspell به‌همراه فایل‌های `.dic` و `.aff` وجود دارد؛ قواعد پیشوند/پسوند و continuation classهای پشتیبانی‌شده پردازش می‌شوند.
- داده‌های واژگانی Hazm نیز مستقیماً استفاده می‌شوند: زیرمجموعهٔ واژه‌های پرتکرار برای تکمیل واژه‌نامه و فایل `iwords.dat` برای پیشنهادهای رسمی‌نویسی؛ نسخهٔ منبع، نویسنده، مجوز MIT و نحوهٔ استخراج زیرمجموعه در `data/upstream/hazm/README.md` ثبت شده است.
- برای کاهش خطاهای ناشی از واژه‌نامه محدود، موتور اصلی املایی Virastyar و داده‌های `Dic.dat`/`Stem.dat` به‌عنوان منبع واژگانی و پیشنهاد ثانویه به Hunspell متصل شده‌اند؛ بارگذاری موتور به‌صورت lazy و singleton است تا فرهنگ حجیم دوباره ساخته نشود. کد و DLLهای upstream با مسیر و commit دقیق در `docs/LICENSES.md` و `data/upstream/virastyar/README.md` معرفی شده‌اند.
- تحلیل‌گر نویسه از نگاشت مستقیم `PersianCharFilter` پروژه Virastyar (GPL-3.0) برای شکل‌های عربی/فارسی حروف، ارقام عربی، نیم‌فاصله‌های جایگزین و Presentation Forms استفاده می‌کند؛ نگاشت‌های قبلیِ کشیده، اعراب و نویسه‌های کنترلی نیز حفظ شده‌اند.
- موتور اصلاح ترکیب واژه و غلط‌های رایج مستقیماً از کد C# پروژه Persian Typo Desktop (MIT) استفاده می‌کند؛ دیگر مفسر Jint یا نسخهٔ موازی JavaScript لازم نیست. DiffPlex پیشنهادهای موتور را به محدوده‌های متن اصلی Word نگاشت می‌کند. قواعد نویسه، نیم‌فاصله، عدد و نشانه‌گذاری در تحلیل‌گرهای اختصاصی باقی مانده‌اند و تمام خروجی‌ها فقط پیشنهاد هستند.
- رابط WinForms فارسی شامل بررسی کل سند، بررسی متن انتخاب‌شده، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word پیاده‌سازی شده است.
- لایه Word Integration فقط snapshot، نگاشت offset و اجرای تحلیل روی متن مدیریت‌شده را نگه می‌دارد و وابستگی COM/Office PIA ندارد؛ دسترسی COM فقط در میزبان واقعی VSTO باقی می‌ماند.
- بارگذاری موتور و واژه‌نامه به اولین درخواست بررسی موکول شده و خارج از ترد اصلی Word انجام می‌شود تا زمان شروع Word بی‌جهت افزایش پیدا نکند.
- میزبان واقعی Word VSTO با استفاده از قالب رسمی Visual Studio 2022 و اسکریپت `scripts/Build-WordVstoHost.ps1` در runner ویندوزی CI ساخته و کامپایل می‌شود؛ این موفقیت، اجرای تعاملی افزونه در Word را اثبات نمی‌کند.
- اسکریپت‌های نصب، حذف و به‌روزرسانی آفلاین وجود دارند. نصب و اجرای آن‌ها روی رایانه مقصد هنوز باید با Word 2021 x64 آزمایش شود.
- اسکریپت preflight نصب Word، مسیرهای Click-to-Run و Legacy، معماری Office، VSTO Runtime و .NET Framework را بررسی می‌کند؛ جایگزین آزمون داخل Word نیست.

## ایمنی و حریم خصوصی

هیچ اصلاحی بدون اقدام صریح کاربر انجام نمی‌شود؛ اصلاح گروهی فقط پس از پیش‌نمایش، تأیید کاربر و اعتبارسنجی دوبارهٔ همهٔ محدوده‌ها اجرا می‌شود. موارد سبکی یا مشکوک وارد اصلاح گروهی نمی‌شوند. قالب‌بندی پاراگراف از Ribbon و با فرمان‌های مستقل انجام می‌شود: «تنظیم تورفتگی» فقط تورفتگی سطر اول را روی ۱ سانتی‌متر می‌گذارد و «تراز دوطرفه» فقط Alignment را روی Justify تنظیم می‌کند؛ هر فرمان ویژگی دیگر را دست‌نخورده می‌گذارد. اعمال پیشنهاد فقط پس از کلیک کاربر و اعتبارسنجی دوبارهٔ هویت سند، محدوده و متن اصلی مجاز است؛ پیشنهادهای صرفاً سبکی و موارد مشکوک خودکار اعمال نمی‌شوند. تحلیل روی snapshot متنی انجام می‌شود و شیء COM به ترد پس‌زمینه منتقل نمی‌شود. متن سند نباید در لاگ ذخیره یا به سرویس بیرونی ارسال شود.

## ساخت و آزمون هسته

روی Windows با .NET SDK 8:

```powershell
dotnet restore PersianProofreader.Headless.sln
dotnet build PersianProofreader.Headless.sln -c Release --no-restore
dotnet test PersianProofreader.Headless.sln -c Release --no-build
```

کامپایل مستقل رابط UI در CI:

```powershell
dotnet build src/PersianProofreader.AddIn/PersianProofreader.AddIn.UI.csproj -c Release
```

بررسی پیش‌نیازهای محیط Word/VSTO (PowerShell 5.1 یا PowerShell 7 روی ویندوز):

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Test-WordVstoEnvironment.ps1
```

پس از اجرای `scripts/Install-WordAddIn.ps1` و ثبت افزونه، می‌توان بررسی ثبت را هم اجباری کرد:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Test-WordVstoEnvironment.ps1 -RequireAddinRegistration
```

ساخت میزبان واقعی VSTO در CI با `scripts/Build-WordVstoHost.ps1` و قالب رسمی تولیدشده توسط Office Developer Tools انجام می‌شود. برای ساخت دستی یا تغییر میزبان، Word PIA و Office Core PIA فقط در پروژه VSTO واقعی و از نصب Office Developer Tools ارجاع داده می‌شوند؛ آن‌ها را به Core یا WordIntegration اضافه نکنید. دستورالعمل در [راهنمای اتصال VSTO](docs/VSTO-INTEGRATION-FA.md) است.

## آخرین اجراهای تأییدشده

| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
|---|---|---:|---:|---:|---:|---:|
| [#876](https://github.com/mohamadm810/PersianProofreader/actions/runs/48991621956) | `a42bd301678aaecd96fc64f6cddeccfb75af3ea2` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#875](https://github.com/mohamadm810/PersianProofreader/actions/runs/48991499480) | `3a1a7c3e018ad680be4f118c14654a3170a39054` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#874](https://github.com/mohamadm810/PersianProofreader/actions/runs/48990928641) | `35cf26f523259ed9dd0fed55cdfc1e3a20ecb675` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#873](https://github.com/mohamadm810/PersianProofreader/actions/runs/48990727985) | `7351f2db3bcf47490c6a1f4e3bd7685651e172c1` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#869](https://github.com/mohamadm810/PersianProofreader/actions/runs/48989703288) | `6e77e1b4cab80dc4e33bc4ff5b2abe1fbc77d8e1` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#868](https://github.com/mohamadm810/PersianProofreader/actions/runs/48989322654) | `297a272752d6021995554003c0cfb4964d55f149` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#665](https://github.com/mohamadm810/PersianProofreader/actions/runs/48961934529) | `109720626270e217e24110059d65ea880d6d64f6` | 105/105 | 61/61 | 1/1 | 13/13 | **180/180** |
| [#664](https://github.com/mohamadm810/PersianProofreader/actions/runs/48961571260) | `b8d5b36272253b00f0daa001b8fa8b31537116f4` | 105/105 | 61/61 | 1/1 | 13/13 | **180/180** |
| [#612](https://github.com/mohamadm810/PersianProofreader/actions/runs/48943412037) | `6503675614132116fb09b684bdcda3dc53f1aae5` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |
| [#611](https://github.com/mohamadm810/PersianProofreader/actions/runs/48943191146) | `801df7077ddce270d4d6eb19d6aeb464febdaf18` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |
| [#610](https://github.com/mohamadm810/PersianProofreader/actions/runs/48942927814) | `683c6cf5709e1ee1d0d7b55e4e35218247885e93` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |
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

نتایج جدول از فایل‌های TRX اجراهای CI خوانده شده‌اند. چهار اجرای متوالی #873 تا #876 روی revisionهای اجرایی/مستنداتی جدید، Build/Release را با موفقیت گذراندند و هر کدام ۲۲۲/۲۲۲ آزمون داخلی و ۱۷٬۴۵۰ assertion parity بدون شکست داشتند. جزئیات و محدودیت‌های آزمون دستی Word در [گزارش آزمون](docs/TEST-REPORT.md) آمده است.

موتور پیشنهاد املایی اکنون از BK-tree برای جست‌وجوی محدود فاصلهٔ ویرایشی استفاده می‌کند؛ به‌جای اسکن ده‌ها هزار واژهٔ هم‌طول برای هر واژهٔ ناشناخته، ابتدا نامزدهای نزدیک بازیابی و سپس با فاصلهٔ Damerau–Levenshtein دقیق پالایش می‌شوند. آزمون واژه‌نامهٔ کامل نیز بازیابی جابه‌جایی حروف و نامزدهای دوویرایشی را تأیید می‌کند.

ساخت میزبان واقعی VSTO، Restore و Build Release، کامپایل رابط، بسته‌بندی واژه‌نامه و تولید بسته‌های آزمون و به‌روزرسانی در #664 و #665 موفق بوده‌اند. بستهٔ به‌روزرسانی شامل ۱۷ فایل است و اعتبارسنجی manifest، مسیرها و SHA-256 بدون فایل اضافی، مفقود یا hash نامعتبر موفق شده است.

تکرار واژه اکنون فقط با سطح اطلاعاتی و اطمینان مشکوک گزارش می‌شود؛ پیشنهاد حذف صراحتاً مشروط به سهوی بودن تکرار است و هرگز برای اصلاح گروهی امن علامت‌گذاری نمی‌شود. ساخت‌های تکراری رایج مانند «خیلی خیلی»، «یکی یکی»، «تکه تکه» و «قطره قطره» محافظت شده‌اند. دو تبدیل وابسته به بافت «در رابطه با» به «درباره» و «به وسیله» به «با» نیز حذف شدند تا تفاوت رابطه، عامل یا ابزار به پیشنهاد گمراه‌کننده تبدیل نشود.

Workflow برای tagهای `v*` پیکربندی شده، اما تا اجرای واقعی یک tag، مسیر انتشار مبتنی بر tag تأییدشده محسوب نمی‌شود. این اجرا جایگزین دو Release نهایی از commitهای tagشده و اعتبارسنجی امضای تولیدی نیست. گواهی `PersianProofreader CI Build` موقت و صرفاً آزمایشی است؛ آن را گواهی ناشر نهایی تلقی نکنید.

**محدودیت باقی‌مانده:** اجرای تعاملی روی Word 2021 x64 در Windows 10، آزمون نصب/حذف/به‌روزرسانی روی رایانه مقصد و امضای تولیدی هنوز لازم‌اند. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## قابلیت‌های پیشرفته و نقشهٔ توسعه

الزامات سطح اطمینان، اصلاح گروهی با یک Undo، تحلیل تدریجی، حریم خصوصی، گزارش خوانایی و محدودهٔ استقرار در [قرارداد محصول و معیارهای پذیرش](docs/PRODUCT-REQUIREMENTS-FA.md) نیز ثبت شده‌اند.

وضعیت و مرزبندی قابلیت‌های یادگیری محلی، فرهنگ تخصصی، تاریخ شمسی، مقایسه اسناد، پردازش دسته‌ای، بازنویسی علمی، زمان افعال، تم تیره و دسترس‌پذیری در [نقشهٔ قابلیت‌های پیشرفته](docs/ADVANCED-WORKFLOWS-FA.md) ثبت شده است. این سند بین سرویس‌های پیاده‌سازی‌شده در هسته و مواردی که هنوز به اتصال UI/Word نیاز دارند تفکیک می‌کند.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.

## طراحی رابط کاربری

مشخصات سبک بصری واحد و تم‌های روز/شب، ساختار Ribbon و معیارهای پذیرش رابط در [سند طراحی UI](docs/UI-DESIGN-SPEC-FA.md) ثبت شده است.
