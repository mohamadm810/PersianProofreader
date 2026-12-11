# گزارش آزمون

## آخرین اجرای تأییدشده — Workflow 462 (۱۱ دسامبر ۲۰۲۶)

- [GitHub Actions — run 462](https://github.com/mohamadm810/PersianProofreader/actions/runs/48711795750)
- Commit: `539c8e9b2ea923f42595e4955f24a3ebeaaa34c2`
- اعتبارسنجی syntax اسکریپت PowerShell: موفق
- اعتبارسنجی کاتالوگ نجفی و TSVهای واژه‌ای: موفق
- Build میزبان واقعی Word VSTO: موفق
- Restore و Build Release: موفق؛ بدون هشدار و خطای کامپایل
- Build سطح رابط Add-in: موفق
- بررسی بسته‌بندی واژه‌نامه آفلاین: موفق
- تولید و بارگذاری بسته VSTO و بسته آزمون Word: موفق

| مجموعه آزمون | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 102 | 102 | 0 | 0 |
| Rules.Tests | 34 | 34 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 12 | 12 | 0 | 0 |
| **مجموع** | **149** | **149** | **0** | **0** |

بسته‌های خروجی این اجرا شامل `word-vsto-release-build`، `word-test-bundle`، `word-update-package` و `test-results` هستند.

**محدودیت آزمون:** ساخت میزبان VSTO در runner ویندوز CI موفق است، اما آزمون تعاملی روی نصب واقعی Word 2021 x64 و بررسی رفتار افزونه در سند واقعی هنوز باید روی رایانه مقصد انجام شود. موفقیت آزمون‌های WordIntegration به‌تنهایی جایگزین آزمون میزبانی Office نیست.

## اجرای پیشین — Workflow 253

- [GitHub Actions — run 253](https://github.com/mohamadm810/PersianProofreader/actions/runs/48236459296)
- ۱۱۶ آزمون موفق، بدون شکست یا تست ردشده
- Build Release و بررسی اولیه رابط موفق

