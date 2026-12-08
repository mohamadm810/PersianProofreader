# راهنمای کاربر — وضعیت توسعه

## وضعیت فعلی
این مخزن هنوز افزونه قابل نصب Word نیست. فاز فعلی ساخت هسته مستقل است؛ WordAddIn و Installer در فاز بعدی ساخته می‌شوند.

## Build هسته در Windows
پیش‌نیاز: .NET SDK 8 و دسترسی NuGet در زمان restore.
```powershell
dotnet restore PersianProofreader.Headless.sln
dotnet build PersianProofreader.Headless.sln -c Release --no-restore
dotnet test PersianProofreader.Headless.sln -c Release --no-build
```

## اصل ایمنی متن
در طراحی نهایی، موتور فقط Issue و پیشنهاد تولید می‌کند. هیچ تغییری در سند Word بدون انتخاب صریح کاربر و اجرای فرمان «اعمال پیشنهاد» انجام نمی‌شود.

## داده‌ها و حریم خصوصی
هدف محصول اجرای محلی و آفلاین است. متن سند نباید در لاگ ذخیره یا به اینترنت ارسال شود. مسیر داده‌های محلی برنامه در نسخه نهایی `%LOCALAPPDATA%\\PersianProofreader` خواهد بود.
