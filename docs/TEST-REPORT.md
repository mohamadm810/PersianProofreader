# گزارش آزمون PersianProofreader

## آخرین اجرای تأییدشده

- Workflow: [GitHub Actions — run 132](https://github.com/mohamadm810/PersianProofreader/actions/runs/48113820629)
- Commit: `d1152a10866ca558676b9e22a84b689d6e847a20`
- Build Release: موفق، ۰ هشدار و ۰ خطا

| پروژه | کل | موفق | شکست | پرش |
|---|---:|---:|---:|---:|
| Core.Tests | 39 | 39 | 0 | 0 |
| Rules.Tests | 23 | 23 | 0 | 0 |
| Corpus.Tests | 1 | 1 | 0 | 0 |
| **مجموع** | **63** | **63** | **0** | **0** |

آزمون Corpus شامل ۱۲۶ نمونه مستقل است؛ بنابراین یک TestMethod تمام ۱۲۶ ردیف داده را بررسی می‌کند.

## پوشش فعلی
- نرمال‌سازی نویسه‌های فارسی/عربی و نگاشت offset در متن اصلی.
- اعتبارسنجی متقابل دو نگاشت original-to-normalized و normalized-to-original، علاوه بر بررسی محدوده و ترتیب.
- نگه‌داشتن نشانه‌های ترکیبی (combining marks) کنار نویسه پایه.
- توکن‌سازی emojiهای supplementary، توالی‌های ZWJ، variation selector و skin-tone modifier.
- پوشش پیوسته offsetها در UTF-16؛ بدون gap یا overlap و با بازسازی دقیق متن اصلی از توکن‌ها.
- اعتبارسنجی بازه Issue، OriginalText دقیق، شناسه پایدار و context.
- حذف تکراری‌ها هنگام جمع‌آوری؛ سقف MaximumIssues بر اساس تعداد Issueهای یکتا اعمال می‌شود.
- شناسه خالی Issue به شناسه پایدار تبدیل می‌شود.
- فیلتر RuleId و Category، حداقل Confidence، سقف پیشنهادها، لغو تحلیل و گزارش پیشرفت.
- لغو مبتنی بر CancellationToken به‌عنوان خطای Analyzer گزارش نمی‌شود.
- ۹ تحلیل‌گر و ۳۸ شناسه قاعده در Corpus، همراه با نمونه‌های بدون ایراد.
- واژه‌نامه آفلاین، واژه‌نامه شخصی، فاصله Damerau-Levenshtein و پیشنهاد املایی.

## تفسیر نتیجه
این نتیجه فقط هسته Headless و قواعد را روی Windows Server 2022 و هدف net48 تأیید می‌کند. هنوز آزمون داخل Microsoft Word، افزونه VSTO، رابط کاربری، نصب‌کننده و سازگاری عملی با Word 2021 اجرا نشده‌اند.
