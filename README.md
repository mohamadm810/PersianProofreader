# Persian Proofreader

افزونه ویراستاری فارسی آفلاین برای Microsoft Word 2021 نسخه ۶۴ بیتی؛ هدف اجرا روی Windows 10 با VSTO و .NET Framework 4.8 است.

## وضعیت واقعی پروژه

- موتور مستقل Core و ۹ تحلیل‌گر فارسی پیاده‌سازی شده‌اند.
- واژه‌نامه آفلاین Lilak/Hunspell به‌همراه فایل‌های `.dic` و `.aff` وجود دارد؛ قواعد پیشوند/پسوند و continuation classهای پشتیبانی‌شده پردازش می‌شوند.
- رابط WinForms فارسی شامل بررسی کل سند، بررسی متن انتخاب‌شده، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word پیاده‌سازی شده است.
- لایه Word Integration snapshot متن، نگاشت offset و کنترل کهنه‌شدن نتیجه را فراهم می‌کند.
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

## آخرین اجرای تأییدشده پیش از تغییرات آزمون مسیر واژه‌نامه

[GitHub Actions run 239](https://github.com/mohamadm810/PersianProofreader/actions/runs/48220847382)

- Build Release و کامپایل Add-in UI: موفق
- بررسی وجود فایل‌های `fa-IR.dic` و `fa-IR.aff` در خروجی Add-in: موفق
- Core.Tests: ۷۸ موفق
- Rules.Tests: ۲۷ موفق
- Corpus.Tests: ۱ موفق (اعتبارسنجی ۱۲۶ ردیف)
- WordIntegration.Tests: ۳ موفق
- مجموع: ۱۰۹ آزمون موفق، بدون شکست یا تست ردشده

تغییرات جدید آزمون مسیر واژه‌نامه هنوز باید در CI اجرا شوند؛ تا پایان اجرای موفق، نتیجه تازه‌ای اعلام نمی‌شود. گزارش تفصیلی در [TEST-REPORT](docs/TEST-REPORT.md) نگهداری می‌شود.

## هدف نهایی

افزونه VSTO واقعی و قابل نصب برای Word 2021 x64، کاملاً آفلاین، با رابط فارسی RTL، واژه‌نامه محلی و رفتار read-only در نسخه اول. تحویل نهایی فقط پس از دو دور Build/Release موفق و آزمون عملی در Word انجام می‌شود.
