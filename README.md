# Persian Proofreader

هسته آفلاین ویراستاری فارسی برای افزونه آینده Microsoft Word 2021 نسخه ۶۴ بیتی. هسته فقط ایراد و پیشنهاد تولید می‌کند و متن سند را خودکار تغییر نمی‌دهد.

## وضعیت فعلی
- هسته Headless مبتنی بر .NET Framework 4.8
- ۹ Analyzer پیاده‌سازی‌شده
- واژه‌نامه و پیشنهاد املایی کاملاً آفلاین
- Corpus فارسی ۱۲۶ نمونه‌ای
- آزمون‌های رگرسیون برای شناسه Issue، حذف تکراری، سقف نتایج و cancellation
- WordAddIn/VSTO و Installer هنوز شروع نشده‌اند.

## ساخت و آزمون
روی Windows با .NET SDK 8:
```powershell
dotnet restore PersianProofreader.Headless.sln
dotnet build PersianProofreader.Headless.sln -c Release --no-restore
dotnet test PersianProofreader.Headless.sln -c Release --no-build
```

## آخرین CI تأییدشده
[GitHub Actions run 115](https://github.com/mohamadm810/PersianProofreader/actions/runs/48111872322)

- Commit: `7571ea125fb0eca2173bf24d7049f7ab19ab2f5e`
- Build Release: موفق، بدون هشدار یا خطای کامپایل
- Core.Tests: 31 موفق
- Rules.Tests: 23 موفق
- Corpus.Tests: 126 نمونه در یک آزمون جامع، موفق
- مجموع: 55 تست خودکار موفق، بدون شکست یا تست ردشده

## هدف نهایی
Windows 10، Microsoft Word 2021 نسخه ۶۴ بیتی، VSTO، .NET Framework 4.8 و اجرای کاملاً آفلاین. فاز WordAddIn و Installer فقط پس از دستور صریح کاربر آغاز می‌شود.
