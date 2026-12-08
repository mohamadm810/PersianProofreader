# Persian Proofreader

هسته آفلاین ویراستاری فارسی برای افزونه آینده Microsoft Word 2021 نسخه ۶۴ بیتی. هسته فقط ایراد و پیشنهاد تولید می‌کند و متن سند را خودکار تغییر نمی‌دهد.

## وضعیت فعلی
- هسته Headless مبتنی بر .NET Framework 4.8
- ۹ Analyzer پیاده‌سازی‌شده
- واژه‌نامه آفلاین Lilak با بیش از ۱۰۰ هزار مدخل پایه و پیشنهاد املایی محلی
- Corpus فارسی ۱۲۶ نمونه‌ای
- توکن‌سازی نویسه‌های ترکیبی و emojiهای چندبخشی با حفظ offsetهای UTF-16
- آزمون‌های رگرسیون برای تحلیل، توکن‌سازی، نگاشت offset، شناسه Issue، حذف تکراری و cancellation
- WordAddIn/VSTO و Installer هنوز شروع نشده‌اند.

## ساخت و آزمون
روی Windows با .NET SDK 8:
```powershell
dotnet restore PersianProofreader.Headless.sln
dotnet build PersianProofreader.Headless.sln -c Release --no-restore
dotnet test PersianProofreader.Headless.sln -c Release --no-build
```

## آخرین CI تأییدشده
[GitHub Actions run 137](https://github.com/mohamadm810/PersianProofreader/actions/runs/48116824354)

- Commit: `c04cd314a6d66ac0e180286fa875f0a176ae1f10`
- Build Release: موفق، ۰ هشدار و ۰ خطا
- Core.Tests: ۵۳ موفق
- Rules.Tests: ۲۵ موفق
- Corpus.Tests: ۱ موفق؛ این تست تمام ۱۲۶ ردیف corpus را اعتبارسنجی می‌کند
- مجموع: ۷۹ تست موفق، بدون شکست یا تست ردشده

## هدف نهایی
Windows 10، Microsoft Word 2021 نسخه ۶۴ بیتی، VSTO، .NET Framework 4.8 و اجرای کاملاً آفلاین. فاز WordAddIn و Installer فقط پس از دستور صریح کاربر آغاز می‌شود.
