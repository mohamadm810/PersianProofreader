# گزارش آزمون

## آخرین اجرای تأییدشده — Workflow 253 (۹ دسامبر ۲۰۲۶)

- Workflow: [GitHub Actions — run 253](https://github.com/mohamadm810/PersianProofreader/actions/runs/48236459296)
- Commit: `6b7b1a37b4098a49944e85139e5a8cf72bf8a01d`
- اعتبارسنجی syntax اسکریپت PowerShell پیش‌نیازهای Word/VSTO: موفق
- Restore و Build Release: موفق
- Build سطح کامپایل رابط Add-in: موفق
- کنترل حضور `fa-IR.dic` و `fa-IR.aff` در خروجی Add-in: موفق
- Build Release و Build UI: هر کدام ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 81 | 81 | 0 | 0 |
| Rules.Tests | 27 | 27 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| WordIntegration.Tests | 7 | 7 | 0 | 0 |
| **مجموع** | **116** | **116** | **0** | **0** |

چهار تست جدید به WordIntegration اضافه شد: رد موقعیت منفی و سرریز عددی، رد متن null، اعتبارسنجی issue با طول صفر در مرز انتهایی، و رد offsetهای خارج از محدوده. تست UTF-16 موجود نیز همچنان موفق است.

**محدودیت مهم:** این workflow، syntax اسکریپت را بررسی و لایه UI را با stubهای compile-only می‌سازد. هنوز میزبان واقعی VSTO با Office Developer Tools ساخته نشده و هیچ آزمون اجرایی داخل Word 2021 x64 انجام نشده است. بنابراین این نتیجه، تأیید موتور و سطح کامپایل فعلی است، نه تأیید نصب یا اجرای افزونه در Word.

## اجرای قبلی — Workflow 249

- [GitHub Actions — run 249](https://github.com/mohamadm810/PersianProofreader/actions/runs/48233620366)
- Build Release و Build رابط Add-in UI موفق؛ ۰ هشدار و ۰ خطا
- ۱۱۲ آزمون موفق، بدون شکست یا تست ردشده
- تأیید بارگذاری تنبل موتور و واژه‌نامه در اولین درخواست بررسی
