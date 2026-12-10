# Persian Proofreader

افزونه ویراستاری فارسی آفلاین برای Microsoft Word 2021 نسخه ۶۴ بیتی؛ هدف اجرا روی Windows 10 با VSTO و .NET Framework 4.8 است.

## وضعیت واقعی پروژه

- موتور مستقل Core و ۹ تحلیل‌گر فارسی پیاده‌سازی شده‌اند.
- واژه‌نامه آفلاین Lilak/Hunspell به‌همراه فایل‌های `.dic` و `.aff` وجود دارد؛ قواعد پیشوند/پسوند و continuation classهای پشتیبانی‌شده پردازش می‌شوند.
- رابط WinForms فارسی شامل بررسی کل سند، بررسی متن انتخاب‌شده، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word پیاده‌سازی شده است.
- لایه Word Integration فقط snapshot، نگاشت offset و اجرای تحلیل روی متن مدیریت‌شده را نگه می‌دارد و وابستگی COM/Office PIA ندارد؛ دسترسی COM فقط در میزبان واقعی VSTO باقی می‌ماند.
- بارگذاری موتور و واژه‌نامه به اولین درخواست بررسی موکول شده و خارج از ترد اصلی Word انجام می‌شود تا زمان شروع Word بی‌جهت افزایش پیدا نکند.
- اسکریپت preflight برای بررسی نصب Word، معماری Office، VSTO Runtime و .NET Framework اضافه شده است؛ این ابزار فقط پیش‌نیازها را تشخیص می‌دهد و جایگزین آزمون داخل Word نیست.
- **میزبان واقعی VSTO، اجرای عملی داخل Word 2021، امضای کد و نصب‌کننده هنوز تکمیل و تأیید نشده‌اند.** کامپایل UI در CI با stubهای compile-only انجام می‌شود و اثبات اجرای واقعی Office نیست.

## ایمنی و حریم خصوصی

نسخه فعلی فقط ایراد و پیشنهاد نمایش می‌دهد؛ هیچ اصلاحی به متن سند اعمال نمی‌کند. تحلیل روی snapshot متنی انجام می‌شود و شیء COM به ترد پس‌زمینه منتقل نمی‌شود. پیش از انتخاب محل ایراد، هویت سند و متن محدوده بررسی‌شده دوباره کنترل می‌شود. متن سند نباید در لاگ ذخیره یا به سرویس بیرونی ارسال شود.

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

پس از تکمیل نصب‌کننده و ثبت افزونه، می‌توان بررسی ثبت افزونه را هم اجباری کرد:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/Test-WordVstoEnvironment.ps1 -RequireAddinRegistration
```

برای ساخت افزونه واقعی باید کدها در پروژه Word VSTO با Office Developer Tools و اسمبلی‌های واقعی VSTO/Office میزبانی شوند؛ Word PIA و Office Core PIA فقط در میزبان واقعی و از نصب Office Developer Tools ارجاع داده می‌شوند. دستورالعمل در [راهنمای اتصال VSTO](docs/VSTO-INTEGRATION-FA.md) است.

## آخرین اجرای تأییدشده

[GitHub Actions run 253](https://github.com/mohamadm810/PersianProofreader/actions/runs/48236459296)

- اعتبارسنجی syntax اسکریپت PowerShell: موفق
- Build Release و کامپایل Add-in UI: موفق، هر کدام ۰ هشدار و ۰ خطا
- بررسی وجود فایل‌های `fa-IR.dic` و `fa-IR.aff` در خروجی Add-in: موفق
- Core.Tests: ۸۱ موفق
- Rules.Tests: ۲۷ موفق
- Corpus.Tests: ۱ موفق
- WordIntegration.Tests: ۷ موفق
- **مجموع: ۱۱۶ آزمون موفق، صفر شکست و صفر تست ردشده**

این نتایج مربوط به کد پیش از جداسازی جدید COM هستند و تا اجرای مجدد CI برای نسخه فعلی، نباید به‌عنوان تأیید build جدید تلقی شوند. این نتایج نیز آزمون اجرای واقعی VSTO در Word 2021 x64 نیستند. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## قابلیت‌های پیشرفته و نقشهٔ توسعه

الزامات سطح اطمینان، اصلاح گروهی با یک Undo، تحلیل تدریجی، حریم خصوصی، گزارش خوانایی و محدودهٔ استقرار در [قرارداد محصول و معیارهای پذیرش](docs/PRODUCT-REQUIREMENTS-FA.md) نیز ثبت شده‌اند.

وضعیت و مرزبندی قابلیت‌های یادگیری محلی، فرهنگ تخصصی، تاریخ شمسی، مقایسه اسناد، پردازش دسته‌ای، بازنویسی علمی، زمان افعال، تم تیره و دسترس‌پذیری در [نقشهٔ قابلیت‌های پیشرفته](docs/ADVANCED-WORKFLOWS-FA.md) ثبت شده است. این سند بین سرویس‌های پیاده‌سازی‌شده در هسته و مواردی که هنوز به اتصال UI/Word نیاز دارند تفکیک می‌کند.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.

## طراحی رابط کاربری

مشخصات چهار حالت رابط کاربری (مدرن/کلاسیک × شب/روز) و معیارهای پذیرش آن‌ها در [سند طراحی UI](docs/UI-DESIGN-SPEC-FA.md) ثبت شده است. طرح لایهٔ مستقل [Knowledge Base](docs/KNOWLEDGE-BASE-PLAN-FA.md)، ساختار پیشنهادی داده‌ها، گردش کار ارزیابی منابع و مجموعهٔ Naab نیز ثبت شده‌اند؛ این بخش فعلاً فقط برنامه‌ریزی است و پیاده‌سازی آن آغاز نشده است.
