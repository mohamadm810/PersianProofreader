# گزارش آزمون

## آخرین اجراهای تأییدشده — Workflowهای 542 تا 548 (۱۱ دسامبر ۲۰۲۶)

| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
| [#548](https://github.com/mohamadm810/PersianProofreader/actions/runs/48775095020) | `b626c92f982fa9f96a2008539a9f10ca0c2b9e73` | 102/102 | 43/43 | 1/1 | 12/12 | **158/158** |
| [#547](https://github.com/mohamadm810/PersianProofreader/actions/runs/48774640959) | `23e8b176f79f27105d4feb53fbda26507be1640e` | 102/102 | 43/43 | 1/1 | 12/12 | **158/158** |
| [#544](https://github.com/mohamadm810/PersianProofreader/actions/runs/48774532216) | `1a24b84879268c2fdc7f89d4b358453ea0f032da` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#543](https://github.com/mohamadm810/PersianProofreader/actions/runs/48773364985) | `18cc20e8ef387a7ab71fb11df7c971c8e03c9981` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#542](https://github.com/mohamadm810/PersianProofreader/actions/runs/48772662000) | `46c9b8332921aeef1a43823273e01941777cfc6c` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |

تمام اعداد بالا از فایل‌های TRX هر اجرا مستقیماً خوانده شده‌اند؛ در هر پنج اجرا صفر شکست و صفر تست ردشده ثبت شده است.

در این اجراها موارد زیر نیز موفق بوده‌اند:
- اعتبارسنجی syntax اسکریپت‌های PowerShell
- اعتبارسنجی کاتالوگ نجفی و داده‌های پیکره
- ساخت میزبان واقعی Word VSTO با قالب رسمی VS 2022
- Restore و Build Release
- کامپایل سطح رابط Add-in
- بررسی بسته‌بندی واژه‌نامه آفلاین
- ساخت و بارگذاری بسته‌های میزبان VSTO، آزمون Word و به‌روزرسانی

Artifactهای #539 و #540 شامل `word-vsto-release-build`، `word-test-bundle`، `word-update-package` و `test-results` هستند.

trigger مربوط به tagهای `v*` در workflow فعال است؛ اما هنوز یک tag واقعی ایجاد و اجرا نشده است، بنابراین مسیر trigger تگ تا زمان اجرای واقعی تأیید نهایی نشده است. این اجراها جایگزین دو Release نهایی از commitهای tagشده نیستند و گواهی امضای تولیدی نیز استفاده نشده است. گواهی خودامضای `CN=PersianProofreader CI Build` داخل خروجی صرفاً برای آزمون CI است و نباید به‌عنوان گواهی انتشار یا نسخهٔ نهایی توزیع شود.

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
