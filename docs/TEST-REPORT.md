# گزارش آزمون

## آخرین اجرای تأییدشده — Workflow 538 (۱۱ دسامبر ۲۰۲۶)

- [GitHub Actions — run 538](https://github.com/mohamadm810/PersianProofreader/actions/runs/48769888830)
- Commit: `efe86b497c8b69a6853efff5233afc3870fd2ffc`
- اعتبارسنجی syntax اسکریپت‌های PowerShell: موفق
- اعتبارسنجی کاتالوگ نجفی و داده‌های پیکره: موفق
- ساخت میزبان واقعی Word VSTO با قالب رسمی VS 2022: موفق
- Restore و Build Release: موفق
- کامپایل سطح رابط Add-in: موفق
- بررسی بسته‌بندی واژه‌نامه آفلاین: موفق
- ساخت و بارگذاری بسته‌های میزبان VSTO، آزمون Word و به‌روزرسانی: موفق

| مجموعه آزمون | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 102 | 102 | 0 | 0 |
| Rules.Tests | 42 | 42 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 12 | 12 | 0 | 0 |
| **مجموع** | **157** | **157** | **0** | **0** |

نتایج بالا از فایل‌های TRX بارگذاری‌شده در artifact اجرای 538 مستقیماً خوانده شده‌اند. بسته‌های خروجی این اجرا شامل `word-vsto-release-build`، `word-test-bundle`، `word-update-package` و `test-results` هستند.

trigger مربوط به tagهای `v*` در workflow فعال است؛ اما هنوز یک tag واقعی ایجاد و اجرا نشده است، بنابراین مسیر trigger تگ تا زمان اجرای واقعی تأیید نهایی نشده است. این اجراها هنوز جایگزین دو Release نهایی از commitهای tagشده نیستند و گواهی امضای تولیدی نیز استفاده نشده است. گواهی خودامضای `CN=PersianProofreader CI Build` داخل خروجی صرفاً برای آزمون CI است و نباید به‌عنوان گواهی انتشار یا نسخهٔ نهایی توزیع شود.

**محدودیت آزمون:** ساخت میزبان واقعی VSTO در runner ویندوزی CI موفق است، اما CI جایگزین اجرای افزونه در Word نصب‌شده روی رایانه مقصد نیست. آزمون تعاملی Word 2021 x64، نصب/حذف/به‌روزرسانی واقعی و اعتبارسنجی امضای تولیدی همچنان باقی است.

## اجرای پیشین — Workflow 535

- [GitHub Actions — run 535](https://github.com/mohamadm810/PersianProofreader/actions/runs/48768090764)
- ۱۵۷ آزمون موفق، بدون شکست یا تست ردشده.

## اجرای پیشین — Workflow 462

- [GitHub Actions — run 462](https://github.com/mohamadm810/PersianProofreader/actions/runs/48711795750)
- ۱۴۹ آزمون موفق، بدون شکست یا تست ردشده.

## اجرای تاریخی — Workflow 253

- [GitHub Actions — run 253](https://github.com/mohamadm810/PersianProofreader/actions/runs/48236459296)
- ۱۱۶ آزمون موفق، بدون شکست یا تست ردشده.
