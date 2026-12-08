# اتصال پوسته VSTO به Word 2021

این پوشه کدهای پوسته افزونه است؛ پروژه هنوز بسته نصب نهایی نیست. پروژه VSTO باید در Visual Studio 2022 با Workload مربوط به Office/SharePoint development ساخته شود تا فایل‌های Designer و manifest استاندارد VSTO توسط خود Visual Studio تولید شوند.

## فایل‌های پیاده‌سازی‌شده

- `ProofreaderAddInController`: ساخت موتور تحلیل و Task Pane و مدیریت چرخه عمر.
- `ProofreaderTaskPaneControl`: رابط فارسی راست‌به‌چپ، اجرای تحلیل روی snapshot غیر COM، فهرست ایرادها، توضیح و پیشنهادها، و انتخاب محل ایراد در سند.
- `ProofreaderRibbon`: XML تب اختصاصی Ribbon.
- `ThisAddIn.cs`: اتصال رویدادهای Startup/Shutdown و ساخت Ribbon با ارجاع lazy به Controller؛ فایل‌های Designer و manifest همچنان باید توسط قالب VSTO در Visual Studio تولید شوند.

## اتصال در پروژه Word VSTO

1. در Visual Studio یک **Word VSTO Add-in** با نام `PersianProofreader.AddIn` و .NET Framework 4.8 بسازید.
2. Referenceهای پروژه را به Core، Rules و WordIntegration اضافه کنید؛ همچنین Windows Forms و Microsoft Office Core/Word PIA از نصب Office Developer Tools را انتخاب کنید. لایه Controller و Ribbon در پروژه CI مستقل کامپایل می‌شوند؛ فایل‌های `ThisAddIn.cs` و `VstoTaskPaneHost.cs` فقط در پروژه میزبان VSTO و با اسمبلی‌های واقعی VSTO کامپایل می‌شوند.
3. چهار فایل C# این پوشه را به پروژه اضافه کنید؛ `ThisAddIn.cs` باید با partial class تولیدشده توسط قالب VSTO هم‌namespace باشد.
4. در کلاس partial تولیدشده `ThisAddIn` یک فیلد از نوع `ProofreaderAddInController` نگه دارید؛ در رویداد Startup آن را با `new ProofreaderAddInController(this.Application, new VstoTaskPaneHost(this.CustomTaskPanes))` بسازید و در Shutdown، Dispose کنید.
5. در `ThisAddIn` متد `CreateRibbonExtensibilityObject` را override کنید و `new ProofreaderRibbon(() => _proofreaderController)` برگردانید. چون Ribbon ممکن است پیش از رویداد Startup ساخته شود، Controller باید با `Func` و به‌صورت lazy از فیلد افزونه خوانده شود.
6. فایل‌های واژه‌نامه و affix باید در مسیر داده مورد انتظار `ApplicationPaths` در دسترس باشند.

## محدودیت‌های ایمنی فعلی

- این نسخه فقط گزارش می‌دهد؛ هیچ پیشنهاد یا اصلاحی به متن سند اعمال نمی‌شود.
- تحلیل فقط روی متن snapshot اجرا می‌شود و هیچ شیء COM به Task پس‌زمینه منتقل نمی‌شود.
- پیش از انتخاب محل ایراد، متن محدوده دوباره با متن اصلی Issue تطبیق داده می‌شود؛ اگر سند تغییر کرده باشد، انتخاب رد می‌شود.
- آزمون واقعی Word 2021 x64، رویدادهای باز/بسته‌شدن سند، نصب VSTO و امضای بسته هنوز لازم است.
