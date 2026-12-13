# اتصال پوسته VSTO به Word 2021

مخزن اکنون اسکریپت بازتولیدپذیر `scripts/Build-WordVstoHost.ps1` را دارد. این اسکریپت فایل‌های Designer و پروژه را از snapshot قالب رسمی Word VSTO در Visual Studio 2022 می‌سازد و میزبان واقعی را با MSBuild کامپایل می‌کند؛ این مسیر در Windows CI اجرا شده است. بستهٔ نصب نهایی و آزمون تعاملی روی Word مقصد، مرحله‌های جداگانه‌اند.

## فایل‌های پیاده‌سازی‌شده

- `ProofreaderAddInController`: ساخت Task Pane و مدیریت چرخه عمر؛ ساخت موتور تحلیل را به اولین درخواست بررسی موکول می‌کند.
- `ProofreaderTaskPaneControl`: رابط فارسی راست‌به‌چپ، گرفتن snapshot روی ترد STA، اجرای تحلیل پس‌زمینه، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word.
- `ProofreaderRibbon`: XML تب اختصاصی Ribbon.
- `ThisAddIn.cs`: اتصال رویدادهای Startup/Shutdown و ساخت Ribbon با ارجاع lazy به Controller.
- `WordIntegration`: فقط مدل snapshot و اجرای تحلیل روی متن مدیریت‌شده را نگه می‌دارد و عمداً هیچ وابستگی COM یا Office PIA ندارد.

## ساخت خودکار میزبان در CI

- `scripts/Inspect-VstoToolchain.ps1` قالب رسمی Word VSTO و ابزارهای Office Developer Tools را در runner ویندوزی بررسی و snapshot قالب را آماده می‌کند.
- `scripts/Build-WordVstoHost.ps1` از آن snapshot پروژهٔ `PersianProofreader.WordAddIn` را می‌سازد، منابع Add-in و پروژه‌های Core/Rules/WordIntegration را به آن متصل می‌کند و با MSBuild نسخهٔ Release را کامپایل می‌کند.
- CI ساخت میزبان واقعی و تولید manifest را تأیید کرده است؛ این موفقیت، بارگذاری افزونه یا رفتار آن در Word نصب‌شده را اثبات نمی‌کند.

## اتصال دستی در پروژه Word VSTO

مراحل زیر فقط برای ساخت یا تغییر دستی میزبان خارج از اسکریپت CI هستند.

1. در Visual Studio یک **Word VSTO Add-in** با نام `PersianProofreader.AddIn` و .NET Framework 4.8 بسازید.
2. Referenceهای پروژه را به Core، Rules و WordIntegration اضافه کنید؛ همچنین Windows Forms، اسمبلی‌های واقعی VSTO و Office PIAهای نصب‌شده توسط Office Developer Tools را انتخاب کنید. Word PIA و Office Core PIA فقط در میزبان واقعی استفاده می‌شوند؛ هیچ Office PIA از NuGet به هسته یا لایه WordIntegration اضافه نکنید.
3. این پنج فایل را از مخزن به پروژه VSTO اضافه کنید: `ProofreaderAddInController.cs`، `ProofreaderTaskPaneControl.cs`، `ProofreaderRibbon.cs`، `VstoTaskPaneHost.cs` و `ThisAddIn.cs`.
4. قالب Word VSTO از قبل فایل `ThisAddIn.cs` و partial class اصلی را ایجاد می‌کند. کد `ThisAddIn.cs` مخزن را با کد همان فایل قالب ادغام کنید؛ فایل یا متد `InternalStartup` را دوبار تعریف نکنید. `ThisAddIn` باید همان namespace و همان partial class تولیدشده را ادامه دهد.
5. فیلد `_proofreaderController` و متدهای Startup/Shutdown و `CreateRibbonExtensibilityObject` را از نسخه مخزن نگه دارید. Startup باید Controller را با `new ProofreaderAddInController(this.Application, new VstoTaskPaneHost(this.CustomTaskPanes))` بسازد و Shutdown آن را Dispose کند. اگر قالب، اتصال رویدادهای Startup/Shutdown را در `InternalStartup` دارد، همان اتصال را حفظ کنید و فقط یک بار انجام دهید.
6. `CreateRibbonExtensibilityObject` باید `new ProofreaderRibbon(() => _proofreaderController)` برگرداند. چون Ribbon ممکن است پیش از رویداد Startup ساخته شود، Controller با `Func` و به‌صورت lazy از فیلد افزونه خوانده می‌شود.
7. فایل‌های واژه‌نامه و affix باید در مسیر داده مورد انتظار `ApplicationPaths` در دسترس باشند.

مسیر دادهٔ Virastyar با مسیر نصب واقعی همگام است: ابتدا `%LOCALAPPDATA%\\Programs\\PersianProofreader\\data\\upstream\\virastyar` بررسی می‌شود تا بارگذاری shadow-copy در VSTO باعث گم‌شدن داده نشود؛ در محیط توسعه و آزمون، مسیر پوشهٔ اسمبلی fallback است. این دو مسیر تست مستقل دارند.

## راهبرد شروع سریع و بارگذاری موتور

- رویداد Startup فقط پنل را می‌سازد و واژه‌نامه Hunspell را بارگذاری نمی‌کند.
- تمام دسترسی‌های Word COM (گرفتن متن، موقعیت‌ها و انتخاب Range) فقط در میزبان VSTO و روی ترد STA انجام می‌شوند.
- پس از snapshot، فقط رشته و offsetهای مدیریت‌شده به لایه تحلیل فرستاده می‌شوند؛ هیچ شیء COM به Task پس‌زمینه منتقل نمی‌شود.
- ساخت Analyzerها و بارگذاری واژه‌نامه با `Task.Run` انجام می‌شود؛ تحلیل روی snapshot مدیریت‌شده اجرا می‌شود.
- اگر بارگذاری واژه‌نامه شکست بخورد، پیام خطا در پنل نمایش داده می‌شود و Word نباید به‌خاطر شکست بارگذاری در Startup از اجرا بازبماند.

## محدودیت‌های ایمنی فعلی

- هیچ اصلاحی بدون کلیک صریح کاربر انجام نمی‌شود؛ پیش از اعمال پیشنهاد، snapshot، هویت سند، محدوده و متن اصلی دوباره اعتبارسنجی می‌شوند. موارد مشکوک و ترجیح‌های سبکی خودکار اعمال نمی‌شوند.
- پیش از انتخاب محل ایراد، هویت سند و متن محدوده بررسی‌شده دوباره کنترل می‌شود؛ اگر سند تغییر کرده باشد، انتخاب رد می‌شود.
- اجرای تعاملی روی Word 2021 x64، رویدادهای باز/بسته‌شدن سند، نصب/حذف/به‌روزرسانی روی رایانه مقصد و آزمون Undo/Redo واقعی هنوز لازم‌اند.
- گواهی خودامضای CI فقط آزمایشی است؛ برای انتشار باید از گواهی ناشر تولیدی استفاده و امضای manifest و بسته اعتبارسنجی شود.
