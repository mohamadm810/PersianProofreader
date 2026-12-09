# Persian Proofreader

افزونه ویراستاری فارسی آفلاین برای Microsoft Word 2021 نسخه ۶۴ بیتی؛ هدف اجرا روی Windows 10 با VSTO و .NET Framework 4.8 است.

## وضعیت واقعی پروژه

- موتور مستقل Core و ۹ تحلیل‌گر فارسی پیاده‌سازی شده‌اند.
- واژه‌نامه آفلاین Lilak/Hunspell به‌همراه فایل‌های `.dic` و `.aff` وجود دارد؛ قواعد پیشوند/پسوند و continuation classهای پشتیبانی‌شده پردازش می‌شوند.
- رابط WinForms فارسی شامل بررسی کل سند، بررسی متن انتخاب‌شده، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word پیاده‌سازی شده است.
- لایه Word Integration snapshot متن، نگاشت offset و کنترل کهنه‌شدن نتیجه را فراهم می‌کند.
- بارگذاری موتور و واژه‌نامه به اولین درخواست بررسی موکول شده و خارج از ترد اصلی Word انجام می‌شود تا زمان شروع Word بی‌جهت افزایش پیدا نکند.
- رابط UI در CI کامپایل می‌شود و فایل‌های واژه‌نامه در خروجی آن کنترل می‌شوند.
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

این پروژه UI برای کنترل کامپایل کدهای WinForms و سطح اتصال، از stubهای VSTO استفاده می‌کند. برای ساخت افزونه واقعی باید کدها در پروژه Word VSTO با Office Developer Tools و اسمبلی‌های واقعی VSTO/Office میزبانی شوند؛ دستورالعمل در [راهنمای اتصال VSTO](docs/VSTO-INTEGRATION-FA.md) است.

## آخرین اجرای تأییدشده

[GitHub Actions run 246](https://github.com/mohamadm810/PersianProofreader/actions/runs/48233341117)

- Build Release و کامپایل Add-in UI: موفق، هر کدام ۰ هشدار و ۰ خطا
- بررسی وجود فایل‌های `fa-IR.dic` و `fa-IR.aff` در خروجی Add-in: موفق
- Core.Tests: ۸۱ موفق
- Rules.Tests: ۲۷ موفق
- Corpus.Tests: ۱ موفق (اعتبارسنجی ۱۲۶ ردیف)
- WordIntegration.Tests: ۳ موفق
- مجموع: ۱۱۲ آزمون موفق، بدون شکست یا تست ردشده

این اجرا تغییر بارگذاری تنبل و غیرهم‌زمان موتور/واژه‌نامه را نیز از نظر کامپایل UI و آزمون‌های موجود تأیید می‌کند. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.
