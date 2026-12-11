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
| [#559](https://github.com/mohamadm810/PersianProofreader/actions/runs/48784370896) | `13f1e77a5115951f729894ba641a63cca37e28c6` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#556](https://github.com/mohamadm810/PersianProofreader/actions/runs/48781111477) | `5a8e204f34ddd6675423a82ba6358eef15885352` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#548](https://github.com/mohamadm810/PersianProofreader/actions/runs/48775095020) | `b626c92f982fa9f96a2008539a9f10ca0c2b9e73` | 102/102 | 43/43 | 1/1 | 12/12 | **158/158** |
| [#547](https://github.com/mohamadm810/PersianProofreader/actions/runs/48774640959) | `23e8b176ce57886cfa06ec97580cfc552f45b51d` | 102/102 | 43/43 | 1/1 | 12/12 | **158/158** |
| [#544](https://github.com/mohamadm810/PersianProofreader/actions/runs/48774532216) | `1a24b84879268c2fdc7f89d4b358453ea0f032da` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#543](https://github.com/mohamadm810/PersianProofreader/actions/runs/48773364985) | `18cc20e8ef387a7ab71fb11df7c971c8e03c9981` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#542](https://github.com/mohamadm810/PersianProofreader/actions/runs/48772662000) | `46c9b8332921aeef1a43823273e01941777cfc6c` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |

نتایج تعداد تست‌ها از فایل‌های TRX اجراها مستقیماً بررسی شده‌اند. آخرین اجرا (#559) شامل ۱۶۰ آزمون موفق و بدون شکست یا تست ردشده است. این اجرا صورت‌های مثبت و منفی «می‌باشد/می‌بایست» را در شکل‌های پیوسته و نیم‌فاصله‌دار در برابر گزارش غلط املایی محافظت می‌کند. ساخت میزبان واقعی VSTO، Build Release، کامپایل رابط، بسته‌بندی واژه‌نامه و تولید بسته‌های آزمون و به‌روزرسانی نیز موفق بوده‌اند.

Workflow برای tagهای `v*` پیکربندی شده، اما تا اجرای واقعی یک tag، مسیر انتشار مبتنی بر tag تأییدشده محسوب نمی‌شود. این اجراها جایگزین دو Release نهایی از commitهای tagشده و اعتبارسنجی امضای تولیدی نیستند. گواهی `PersianProofreader CI Build` موقت و صرفاً آزمایشی است؛ آن را گواهی ناشر نهایی تلقی نکنید.

**محدودیت باقی‌مانده:** اجرای تعاملی روی Word 2021 x64 در Windows 10، آزمون نصب/حذف/به‌روزرسانی روی رایانه مقصد و امضای تولیدی هنوز لازم‌اند. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## قابلیت‌های پیشرفته و نقشهٔ توسعه

الزامات سطح اطمینان، اصلاح گروهی با یک Undo، تحلیل تدریجی، حریم خصوصی، گزارش خوانایی و محدودهٔ استقرار در [قرارداد محصول و معیارهای پذیرش](docs/PRODUCT-REQUIREMENTS-FA.md) نیز ثبت شده‌اند.

وضعیت و مرزبندی قابلیت‌های یادگیری محلی، فرهنگ تخصصی، تاریخ شمسی، مقایسه اسناد، پردازش دسته‌ای، بازنویسی علمی، زمان افعال، تم تیره و دسترس‌پذیری در [نقشهٔ قابلیت‌های پیشرفته](docs/ADVANCED-WORKFLOWS-FA.md) ثبت شده است. این سند بین سرویس‌های پیاده‌سازی‌شده در هسته و مواردی که هنوز به اتصال UI/Word نیاز دارند تفکیک می‌کند.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.

## طراحی رابط کاربری

مشخصات چهار حالت رابط کاربری (مدرن/کلاسیک × شب/روز) و معیارهای پذیرش آن‌ها در [سند طراحی UI](docs/UI-DESIGN-SPEC-FA.md) ثبت شده است.
