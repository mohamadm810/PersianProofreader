# Persian Proofreader

افزونه ویراستاری فارسی آفلاین برای Microsoft Word 2021 نسخه ۶۴ بیتی؛ هدف اجرا روی Windows 10 با VSTO و .NET Framework 4.8 است.

## وضعیت واقعی پروژه

- موتور مستقل Core و ۹ تحلیل‌گر فارسی پیاده‌سازی شده‌اند.
- واژه‌نامه آفلاین Lilak/Hunspell به‌همراه فایل‌های `.dic` و `.aff` وجود دارد؛ قواعد پیشوند/پسوند و continuation classهای پشتیبانی‌شده پردازش می‌شوند.
- رابط WinForms فارسی شامل بررسی کل سند، بررسی متن انتخاب‌شده، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word پیاده‌سازی شده است.
- لایه Word Integration فقط snapshot، نگاشت offset و اجرای تحلیل روی متن مدیریت‌شده را نگه می‌دارد و وابستگی COM/Office PIA ندارد؛ دسترسی COM فقط در میزبان واقعی VSTO باقی می‌ماند.
- بارگذاری موتور و واژه‌نامه به اولین درخواست بررسی موکول شده و خارج از ترد اصلی Word انجام می‌شود تا زمان شروع Word بی‌جهت افزایش پیدا نکند.
- میزبان واقعی Word VSTO با استفاده از قالب رسمی Visual Studio 2022 و اسکریپت `scripts/Build-WordVstoHost.ps1` در runner ویندوزی CI ساخته و کامپایل می‌شود؛ این موفقیت، اجرای تعاملی افزونه در Word را اثبات نمی‌کند.
- اسکریپت‌های نصب، حذف و به‌روزرسانی آفلاین وجود دارند. نصب و اجرای آن‌ها روی رایانه مقصد هنوز باید با Word 2021 x64 آزمایش شود.
- اسکریپت preflight نصب Word، مسیرهای Click-to-Run و Legacy، معماری Office، VSTO Runtime و .NET Framework را بررسی می‌کند؛ جایگزین آزمون داخل Word نیست.

## ایمنی و حریم خصوصی

هیچ اصلاحی بدون اقدام صریح کاربر انجام نمی‌شود. اعمال پیشنهاد فقط پس از کلیک کاربر و اعتبارسنجی دوبارهٔ هویت سند، محدوده و متن اصلی مجاز است؛ پیشنهادهای صرفاً سبکی و موارد مشکوک خودکار اعمال نمی‌شوند. تحلیل روی snapshot متنی انجام می‌شود و شیء COM به ترد پس‌زمینه منتقل نمی‌شود. متن سند نباید در لاگ ذخیره یا به سرویس بیرونی ارسال شود.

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
| [#572](https://github.com/mohamadm810/PersianProofreader/actions/runs/48809248995) | `e28354bc36a5aaa631e2d0d075759a56bfbdaab9` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#571](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808735417) | `a0b18ba4f24dc66cc46e8257a45f2056b4712807` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#570](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808516630) | `ba9f8904142963f88e1623ee36e5dfa6dfab6f2a` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#569](https://github.com/mohamadm810/PersianProofreader/actions/runs/48791303422) | `55f1e8a01b008a8a26051ec8149bd592919bdca8` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#566](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790550639) | `8bbec3aac6e89aea81424a588405cc684a0cb43e` | 103/103 | 47/47 | 1/1 | 12/12 | **163/163** |
| [#565](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790058556) | `cdfa2d2700e3cebdb57e0224b93d2be6b890a3bd` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#564](https://github.com/mohamadm810/PersianProofreader/actions/runs/48789309400) | `fc3006b940583cdb3db04eebc39b21402a74096a` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#560](https://github.com/mohamadm810/PersianProofreader/actions/runs/48785614874) | `557eff86631cc0e1e892f0afcdba4546706ec544` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#559](https://github.com/mohamadm810/PersianProofreader/actions/runs/48784370896) | `13f1e77a5115951f729894ba641a63cca37e28c6` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |

نتایج تعداد تست‌ها از فایل‌های TRX اجراها مستقیماً بررسی شده‌اند. اجرای #572 شامل ۱۶۶ آزمون موفق و بدون شکست، خطا، timeout، abort یا تست اجرا‌نشده است. این اجرا صورت‌های مثبت و منفی «می‌باشد/می‌بایست» را در شکل‌های پیوسته و نیم‌فاصله‌دار در برابر گزارش غلط املایی محافظت می‌کند؛ همچنین «بعضا/بعضاً» را به‌عنوان صورت‌های واژگانی معتبر می‌پذیرد تا کمبود پوشش واژه‌نامه به پیشنهاد املایی گمراه‌کننده تبدیل نشود.

موتور پیشنهاد املایی اکنون از BK-tree برای جست‌وجوی محدود فاصلهٔ ویرایشی استفاده می‌کند؛ به‌جای اسکن ده‌ها هزار واژهٔ هم‌طول برای هر واژهٔ ناشناخته، ابتدا نامزدهای نزدیک بازیابی و سپس با فاصلهٔ Damerau–Levenshtein دقیق پالایش می‌شوند. آزمون واژه‌نامهٔ کامل نیز بازیابی جابه‌جایی حروف و نامزدهای دوویرایشی را تأیید می‌کند.

ساخت میزبان واقعی VSTO، Restore و Build Release، کامپایل رابط، بسته‌بندی واژه‌نامه و تولید بسته‌های آزمون و به‌روزرسانی در #572 نیز موفق بوده‌اند. بسته به‌روزرسانی ۱۷ فایل دارد و اعتبارسنجی مستقل manifest، مسیرها و SHA-256 آن بدون فایل اضافی یا مفقود موفق شده است.

Workflow برای tagهای `v*` پیکربندی شده، اما تا اجرای واقعی یک tag، مسیر انتشار مبتنی بر tag تأییدشده محسوب نمی‌شود. این اجرا جایگزین دو Release نهایی از commitهای tagشده و اعتبارسنجی امضای تولیدی نیست. گواهی `PersianProofreader CI Build` موقت و صرفاً آزمایشی است؛ آن را گواهی ناشر نهایی تلقی نکنید.

**محدودیت باقی‌مانده:** اجرای تعاملی روی Word 2021 x64 در Windows 10، آزمون نصب/حذف/به‌روزرسانی روی رایانه مقصد و امضای تولیدی هنوز لازم‌اند. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## قابلیت‌های پیشرفته و نقشهٔ توسعه

الزامات سطح اطمینان، اصلاح گروهی با یک Undo، تحلیل تدریجی، حریم خصوصی، گزارش خوانایی و محدودهٔ استقرار در [قرارداد محصول و معیارهای پذیرش](docs/PRODUCT-REQUIREMENTS-FA.md) نیز ثبت شده‌اند.

وضعیت و مرزبندی قابلیت‌های یادگیری محلی، فرهنگ تخصصی، تاریخ شمسی، مقایسه اسناد، پردازش دسته‌ای، بازنویسی علمی، زمان افعال، تم تیره و دسترس‌پذیری در [نقشهٔ قابلیت‌های پیشرفته](docs/ADVANCED-WORKFLOWS-FA.md) ثبت شده است. این سند بین سرویس‌های پیاده‌سازی‌شده در هسته و مواردی که هنوز به اتصال UI/Word نیاز دارند تفکیک می‌کند.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.

## طراحی رابط کاربری

مشخصات چهار حالت رابط کاربری (مدرن/کلاسیک × شب/روز) و معیارهای پذیرش آن‌ها در [سند طراحی UI](docs/UI-DESIGN-SPEC-FA.md) ثبت شده است.
