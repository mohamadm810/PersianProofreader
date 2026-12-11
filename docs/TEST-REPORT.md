# گزارش آزمون

## آخرین اجراهای تأییدشده — Workflowهای 538 تا 542 (۱۱ دسامبر ۲۰۲۶)

| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
| [#542](https://github.com/mohamadm810/PersianProofreader/actions/runs/48772662000) | `46c9b8332921aeef1a43823273e01941777cfc6c` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#541](https://github.com/mohamadm810/PersianProofreader/actions/runs/48772111600) | `9ce6d5cba89ab59500401dd6172033cb058ce37c` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
|---|---|---:|---:|---:|---:|---:|
| [#540](https://github.com/mohamadm810/PersianProofreader/actions/runs/48771159229) | `edeb8cabd3f69ff80a346e0d7c49309ed9b505c2` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#539](https://github.com/mohamadm810/PersianProofreader/actions/runs/48771128152) | `282eb380c81c63bc1edcf153c6efc6a6be646e07` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |
| [#538](https://github.com/mohamadm810/PersianProofreader/actions/runs/48769888830) | `efe86b497c8b69a6853efff5233afc3870fd2ffc` | 102/102 | 42/42 | 1/1 | 12/12 | **157/157** |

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
