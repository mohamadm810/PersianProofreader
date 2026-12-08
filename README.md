# Persian Proofreader

افزونه آفلاین ویراستاری فارسی برای Microsoft Word 2021 (64-bit)، با هسته مستقل و بدون تغییر خودکار متن سند.

## وضعیت فعلی
این مخزن از صفر راه‌اندازی شده است. در این مرحله فقط هسته مستقل و قواعد اولیه ساخته می‌شوند؛ اتصال VSTO و آزمون داخل Word هنوز انجام نشده‌اند.

## ساخت و آزمون هسته
نیازمند Windows و .NET SDK 8 است:
```powershell
dotnet restore PersianProofreader.Headless.sln
dotnet build PersianProofreader.Headless.sln -c Release --no-restore
dotnet test PersianProofreader.Headless.sln -c Release --no-build
```

هدف نهایی: Windows 10، Word 2021 نسخه ۶۴ بیتی، .NET Framework 4.8، VSTO، اجرای کاملاً آفلاین.

## وضعیت اعتبارسنجی
وضعیت سبز فقط وقتی معتبر است که اجرای GitHub Actions روی آخرین commit با Build و هر سه مرحله آزمون Core، Rules و Corpus موفق شده باشد. سبز بودن اجرای اولیه به معنی تکمیل مشخصات محصول نیست.

## محدوده فعلی
WordAddIn و Installer عمداً در فاز Headless وارد Build نشده‌اند و تا دستور صریح کاربر برای شروع فاز افزونه Word ساخته نخواهند شد.
