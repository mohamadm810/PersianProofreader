# اتصال پوسته VSTO به Word 2021

این پوشه کدهای پوسته افزونه است؛ پروژه هنوز بسته نصب نهایی نیست. پروژه VSTO باید در Visual Studio 2022 با Workload مربوط به Office/SharePoint development ساخته شود تا فایل‌های Designer و manifest استاندارد VSTO توسط خود Visual Studio تولید شوند.

## فایل‌های پیاده‌سازی‌شده

- `ProofreaderAddInController`: ساخت Task Pane و مدیریت چرخه عمر؛ ساخت موتور تحلیل را به اولین درخواست بررسی موکول می‌کند.
- `ProofreaderTaskPaneControl`: رابط فارسی راست‌به‌چپ، گرفتن snapshot روی ترد STA، اجرای تحلیل پس‌زمینه، نمایش ایرادها و پیشنهادها و انتخاب محل ایراد در Word.
- `ProofreaderRibbon`: XML تب اختصاصی Ribbon.
- `ThisAddIn.cs`: اتصال رویدادهای Startup/Shutdown و ساخت Ribbon با ارجاع lazy به Controller.
- `WordIntegration`: فقط مدل snapshot و اجرای تحلیل روی متن مدیریت‌شده را نگه می‌دارد و عمداً هیچ وابستگی COM یا Office PIA ندارد.

## اتصال در پروژه Word VSTO

1. در Visual Studio یک **Word VSTO Add-in** با نام `PersianProofreader.AddIn` و .NET Framework 4.8 بسازید.
2. Referenceهای پروژه را به Core، Rules و WordIntegration اضافه کنید؛ همچنین Windows Forms، اسمبلی‌های واقعی VSTO و Office PIAهای نصب‌شده توسط Office Developer Tools را انتخاب کنید. Word PIA و Office Core PIA فقط در میزبان واقعی استفاده می‌شوند؛ هیچ Office PIA از NuGet به هسته یا لایه WordIntegration اضافه نکنید.
3. این پنج فایل را از مخزن به پروژه VSTO اضافه کنید: `ProofreaderAddInController.cs`، `ProofreaderTaskPaneControl.cs`، `ProofreaderRibbon.cs`، `VstoTaskPaneHost.cs` و `ThisAddIn.cs`.
4. قالب Word VSTO از قبل فایل `ThisAddIn.cs` و partial class اصلی را ایجاد می‌کند. کد `ThisAddIn.cs` مخزن را با کد همان فایل قالب ادغام کنید؛ فایل یا متد `InternalStartup` را دوبار تعریف نکنید. `ThisAddIn` باید همان namespace و همان partial class تولیدشده را ادامه دهد.
5. فیلد `_proofreaderController` و متدهای Startup/Shutdown و `CreateRibbonExtensibilityObject` را از نسخه مخزن نگه دارید. Startup باید Controller را با `new ProofreaderAddInController(this.Application, new VstoTaskPaneHost(this.CustomTaskPanes))` بسازد و Shutdown آن را Dispose کند. اگر قالب، اتصال رویدادهای Startup/Shutdown را در `InternalStartup` دارد، همان اتصال را حفظ کنید و فقط یک بار انجام دهید.
6. `CreateRibbonExtensibilityObject` باید `new ProofreaderRibbon(() => _proofreaderController)` برگرداند. چون Ribbon ممکن است پیش از رویداد Startup ساخته شود، Controller با `Func` و به‌صورت lazy از فیلد افزونه خوانده می‌شود.
7. فایل‌های واژه‌نامه و affix باید در مسیر داده مورد انتظار `ApplicationPaths` در دسترس باشند.

## راهبرد شروع سریع و بارگذاری موتور

- رویداد Startup فقط پنل را می‌سازد و واژه‌نامه Hunspell را بارگذاری نمی‌کند.
- تمام دسترسی‌های Word COM (گرفتن متن، موقعیت‌ها و انتخاب Range) فقط در میزبان VSTO و روی ترد STA انجام می‌شوند.
- پس از snapshot، فقط رشته و offsetهای مدیریت‌شده به لایه تحلیل فرستاده می‌شوند؛ هیچ شیء COM به Task پس‌زمینه منتقل نمی‌شود.
- ساخت Analyzerها و بارگذاری واژه‌نامه با `Task.Run` انجام می‌شود؛ تحلیل روی snapshot مدیریت‌شده اجرا می‌شود.
- اگر بارگذاری واژه‌نامه شکست بخورد، پیام خطا در پنل نمایش داده می‌شود و Word نباید به‌خاطر شکست بارگذاری در Startup از اجرا بازبماند.

## محدودیت‌های ایمنی فعلی

- این نسخه فقط گزارش می‌دهد؛ هیچ پیشنهاد یا اصلاحی به متن سند اعمال نمی‌شود.
- پیش از انتخاب محل ایراد، هویت سند و متن محدوده بررسی‌شده دوباره کنترل می‌شود؛ اگر سند تغییر کرده باشد، انتخاب رد می‌شود.
- آزمون واقعی Word 2021 x64، رویدادهای باز/بسته‌شدن سند، نصب VSTO و امضای بسته هنوز لازم است.
