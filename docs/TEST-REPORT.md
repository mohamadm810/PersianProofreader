## اجرای جدید PR #21 — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #858](https://github.com/mohamadm810/PersianProofreader/actions/runs/48987124652)
- commit اجرایی: `5118342f228ade35b3bd38c5c19b551f6bccb108`
- وضعیت workflow: موفق؛ ساخت میزبان واقعی Word VSTO، Restore، Build Release، کامپایل UI، بسته‌بندی آفلاین، updater و تمام ۳۱ مرحله موفق شدند.
- آزمون‌های داخلی: Core برابر ۱۰۹/۱۰۹، Rules برابر ۹۶/۹۶، Corpus برابر ۱/۱ و Word Integration برابر ۱۶/۱۶؛ مجموع **۲۲۲/۲۲۲**، بدون شکست یا تست ردشده.
- آزمون برابری upstream: **۱۷٬۴۵۰ assertion موفق، صفر شکست** (`TOTAL=17450 FAILS=0`) با fixtureهای اصلی Persian Typo Desktop و سورس C# vendored.
- این اجرا Build و آزمون خودکار را تأیید می‌کند؛ آزمون تعاملی روی Word 2021 x64 نصب‌شده در Windows 10، نصب/حذف/به‌روزرسانی روی رایانه مقصد و امضای تولیدی همچنان باقی است.

## اجرای تازه PR #21 — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #863](https://github.com/mohamadm810/PersianProofreader/actions/runs/48987638053)
- commit اجرایی: `1e488501d444a20f3fc0968da09b7ae1141fc9b8`
- وضعیت: موفق؛ ساخت میزبان واقعی Word VSTO، Release، UI، بسته‌بندی به‌روزرسانی، اعتبارسنجی PowerShell 5.1 و بارگذاری artifactها موفق.
- فایل‌های TRX همین اجرا مستقیماً بررسی شدند: Core برابر ۱۰۹/۱۰۹، Rules برابر ۹۶/۹۶، Corpus برابر ۱/۱ و Word Integration برابر ۱۶/۱۶؛ مجموع **۲۲۲/۲۲۲**. شکست، خطا، timeout، abort یا تست اجرا‌نشده وجود نداشت.
- این اجرا نیز آزمون تعاملی روی Word 2021 x64 نصب‌شده در Windows 10 یا نصب/حذف واقعی روی رایانه مقصد را اثبات نمی‌کند.

## اجرای نهایی توسعه PR #21 — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #868](https://github.com/mohamadm810/PersianProofreader/actions/runs/48989322654)
- commit اجرایی: `297a272752d6021995554003c0cfb4964d55f149`
- وضعیت: موفق؛ ساخت میزبان واقعی Word VSTO، Build Release، کامپایل UI، بسته‌بندی آفلاین، اعتبارسنجی updater در Windows PowerShell 5.1 و بارگذاری artifactها موفق.
- فایل‌های TRX همین اجرا جداگانه بررسی شدند: Core برابر ۱۰۹/۱۰۹، Rules برابر ۹۶/۹۶، Corpus برابر ۱/۱ و Word Integration برابر ۱۶/۱۶؛ مجموع **۲۲۲/۲۲۲**. هیچ شکست، خطا، timeout، abort یا تست اجرا‌نشده وجود نداشت.
- مجموعهٔ parity بالادستی Persian Typo Desktop: **۱۷٬۴۵۰ assertion موفق، صفر شکست**.
- پیکرهٔ فارسی: **۵۰۰ ورودی یکتا** شامل **۴۰۰ نمونهٔ دارای انتظار خطا و ۱۰۰ نمونهٔ پاک**؛ همهٔ offsetها در برابر متن اصلی اعتبارسنجی می‌شوند. نمونه‌های پاک برای سنجش false positive نیز آزموده می‌شوند.
- این اجرا Build و آزمون خودکار را تأیید می‌کند؛ آزمون تعاملی روی Word 2021 x64 نصب‌شده در Windows 10، نصب/حذف واقعی روی رایانه مقصد و امضای تولیدی همچنان باقی است.

## اجرای کامل پیشین — PR #21

- [GitHub Actions — run #866](https://github.com/mohamadm810/PersianProofreader/actions/runs/48988476769) روی commit `ce304829b8aa75c4f0f69d3a273256bdff8a3bca` موفق شد؛ ساخت VSTO و Release و **۲۲۲/۲۲۲ آزمون** به همراه ۱۷٬۴۵۰ assertion parity بدون شکست.
- در run #867، آزمون پیکره یک نمونهٔ منفیِ فاقد نشانهٔ پایان را به‌درستی به‌عنوان جملهٔ ناقص شناسایی کرد. ورودی‌های پاکِ ساخته‌شده برای پیکره با پایان جملهٔ صریح اصلاح شدند؛ نسخهٔ متوازن نهایی در run #868 با ۱۰۰ نمونهٔ پاک و ۴۰۰ نمونهٔ دارای انتظار خطا موفق شد.

## دو دور Release متوالی روی پیکرهٔ نهایی — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #868](https://github.com/mohamadm810/PersianProofreader/actions/runs/48989322654) — commit `297a272752d6021995554003c0cfb4964d55f149`.
- [GitHub Actions — run #869](https://github.com/mohamadm810/PersianProofreader/actions/runs/48989703288) — commit `6e77e1b4cab80dc4e33bc4ff5b2abe1fbc77d8e1`.
- هر دو اجرا ساخت میزبان واقعی Word VSTO، Restore، Build Release، کامپایل UI، بسته‌بندی آفلاین، اعتبارسنجی updater در Windows PowerShell 5.1 و بارگذاری artifactها را با موفقیت گذراندند.
- فایل‌های TRX هر دو اجرا جداگانه بررسی شدند: Core برابر ۱۰۹/۱۰۹، Rules برابر ۹۶/۹۶، Corpus برابر ۱/۱ و Word Integration برابر ۱۶/۱۶؛ مجموع هر اجرا **۲۲۲/۲۲۲**. هیچ شکست، خطا، timeout، abort یا تست اجرا‌نشده وجود نداشت.
- مجموعهٔ parity بالادستی Persian Typo Desktop در هر دو اجرا **۱۷٬۴۵۰ assertion موفق، صفر شکست** داشت.
- پیکرهٔ نهایی در هر دو اجرا شامل **۵۰۰ ورودی یکتا** بود: **۴۰۰ نمونهٔ دارای انتظار خطا و ۱۰۰ نمونهٔ پاک**. تست، یکتایی متن‌ها، تعداد نمونه‌های پاک و اعتبار offsetهای تمام یافته‌ها را بررسی می‌کند.
- **محدودیت مهم پیکره:** عدد ۵۰۰ به معنی ۵۰۰ جملهٔ مستقل و طبیعی نیست. ۱۳۱ ورودی از نمونه‌های پایهٔ قبلی آمده‌اند و ۳۶۹ ورودی با افزودن بافت‌های کنترل‌شده به همان نمونه‌ها ساخته شده‌اند؛ همهٔ ۵۰۰ متن یکتا هستند و ۱۰۰ مورد پاک/۴۰۰ مورد دارای انتظار خطا دارند، اما تنوع زبانی مستقل هنوز باید با داده‌های دارای مجوز روشن و بازبینی انسانی افزایش یابد. بنابراین این پیکره فعلاً برای رگرسیون و offset/false-positive smoke test مناسب است، نه ادعای پوشش جامع زبان فارسی.
- این دو دور Build/Release خودکار را تأیید می‌کنند؛ آزمون تعاملی روی Word 2021 x64 نصب‌شده در Windows 10، نصب/حذف واقعی روی رایانه مقصد و امضای تولیدی همچنان باقی است.

# گزارش آزمون

دو دور کامل ساخت و Release پس از ادغام مستقیم موتور C# موفق بوده‌اند: #852 و #858. اجرای #858 علاوه بر ۲۲۲ آزمون داخلی، مجموعهٔ parity upstream را نیز با ۱۷٬۴۵۰ assertion و صفر شکست گذراند.


## آزمون برابری upstream — Persian Typo Desktop

مجموعهٔ رسمی آزمون برابری پروژهٔ Persian Typo Desktop مستقیماً از commit `b3d744efab21a58ae37b544d43584df0712b352c` وارد مسیر `tests/UpstreamPersianTypoParity/Fixtures/` شده و runner اصلی نیز با حفظ منطق تست‌های خروجی/متن/مکان‌نما، برای کد vendored اجرا می‌شود. مجموعه شامل دقیقاً **۱۷٬۴۵۰ assertion** است: ۱۷۰ ورودی متن، ۲۶ سناریوی تایپ با بررسی متن و cursor، ۲۲۸ حالت تنظیمات، ۳٬۰۰۰ fuzz اول، ۵٬۰۰۰ fuzz متن، ۳٬۰۰۰ fuzz تایپ با بررسی متن و cursor و ۳٬۰۰۰ fuzz تنظیمات تصادفی. این شمارش از طول آرایه‌های fixture و منطق runner upstream محاسبه شده است؛ فقط تست‌های Semantic Notices حذف شده‌اند چون آن بخش در Word افزونه، موتور جداگانه‌ای دارد. مجوز MIT و انتساب سازنده همراه داده‌ها ثبت شده است.


## آخرین اجراهای تأییدشده — ۱۲ دسامبر ۲۰۲۶

| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
|---|---|---:|---:|---:|---:|---:|
| [#858](https://github.com/mohamadm810/PersianProofreader/actions/runs/48987124652) | `5118342f228ade35b3bd38c5c19b551f6bccb108` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#852](https://github.com/mohamadm810/PersianProofreader/actions/runs/48986616267) | `22b470391606d3f002d1258e8af19d5c47976090` | 109/109 | 96/96 | 1/1 | 16/16 | **222/222** |
| [#611](https://github.com/mohamadm810/PersianProofreader/actions/runs/48943191146) | `801df7077ddce270d4d6eb19d6aeb464febdaf18` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |
| [#610](https://github.com/mohamadm810/PersianProofreader/actions/runs/48942927814) | `683c6cf5709e1ee1d0d7b55e4e35218247885e93` | 105/105 | 55/55 | 1/1 | 13/13 | **174/174** |

فایل‌های TRX هر چهار مجموعه در هر دو اجرا جداگانه بررسی شدند؛ هر دو اجرای Release موفق بودند و هیچ شکست، خطا، timeout، abort یا تست اجرا‌نشده نداشتند. #610 روی سرشاخهٔ PR و #611 پس از ادغام همان محتوای اجرایی روی main اجرا شد.

تغییرهای پوشش‌داده‌شده در این دور: حفظ فهرست ایرادها پس از اصلاح تکی و گروهی، اصلاح گروهی همهٔ پیشنهادهای قطعی و امن با پیش‌نمایش و تأیید، انتقال قالب‌بندی پاراگراف به Ribbon ورد، تورفتگی ۱ سانتی‌متری همراه با Justify، انتخاب قابل‌مشاهدهٔ محل ایرادهای صفرطول، سازگاری عرض کنترل‌ها با پنل باریک، حفظ رقم‌های فارسی در متن فارسی و محدودسازی پیشنهادهای املایی دور از واژهٔ اصلی.


## آخرین اجراهای تأییدشده — ۱۱ دسامبر ۲۰۲۶

| [#597](https://github.com/mohamadm810/PersianProofreader/actions/runs/48834875879) | `ee955ba3fb799031e38f5372a74f71c6c260f746` | 105/105 | 53/53 | 1/1 | 13/13 | **172/172** |
| [#596](https://github.com/mohamadm810/PersianProofreader/actions/runs/48833728400) | `6fe087b69a84ace431ed64f88a07218620745fbd` | 105/105 | 53/53 | 1/1 | 13/13 | **172/172** |
| اجرا | Commit | Core | Rules | Corpus | Word Integration | مجموع |
| [#577](https://github.com/mohamadm810/PersianProofreader/actions/runs/48811982056) | `b1fc3f3bc4c0c3e99057ac6c405caff53a3ad6e8` | 104/104 | 52/52 | 1/1 | 12/12 | **169/169** |
| [#576](https://github.com/mohamadm810/PersianProofreader/actions/runs/48811274477) | `ab93450eaa4401772ac9e417a2f0a434f25a896a` | 104/104 | 52/52 | 1/1 | 12/12 | **169/169** |
| [#572](https://github.com/mohamadm810/PersianProofreader/actions/runs/48809248995) | `e28354bc36a5aaa631e2d0d075759a56bfbdaab9` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#571](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808735417) | `a0b18ba4f24dc66cc46e8257a45f2056b4712807` | 104/104 | 49/49 | 1/1 | 12/12 | **166/166** |
| [#570](https://github.com/mohamadm810/PersianProofreader/actions/runs/48808516630) | `ba9f8904142963f88e1623ee36e5dfa6dfab6f2a` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#569](https://github.com/mohamadm810/PersianProofreader/actions/runs/48791303422) | `55f1e8a01b008a8a26051ec8149bd592919bdca8` | 104/104 | 48/48 | 1/1 | 12/12 | **165/165** |
| [#566](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790550639) | `8bbec3aac6e89aea81424a588405cc684a0cb43e` | 103/103 | 47/47 | 1/1 | 12/12 | **163/163** |
| [#565](https://github.com/mohamadm810/PersianProofreader/actions/runs/48790058556) | `cdfa2d2700e3cebdb57e0224b93d2be6b890a3bd` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#564](https://github.com/mohamadm810/PersianProofreader/actions/runs/48789309400) | `fc3006b940583cdb3db04eebc39b21402a74096a` | 102/102 | 47/47 | 1/1 | 12/12 | **162/162** |
| [#560](https://github.com/mohamadm810/PersianProofreader/actions/runs/48785614874) | `557eff86631cc0e1e892f0afcdba4546706ec544` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#559](https://github.com/mohamadm810/PersianProofreader/actions/runs/48784370896) | `13f1e77a5115951f729894ba641a63cca37e28c6` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |
| [#556](https://github.com/mohamadm810/PersianProofreader/actions/runs/48781111477) | `5a8e204f34ddd6675423a82ba6358eef15885352` | 102/102 | 45/45 | 1/1 | 12/12 | **160/160** |

تمام اعداد بالا از فایل‌های TRX هر اجرا مستقیماً خوانده شده‌اند.

دو اجرای متوالی نهایی روی کد اجرایی یکسان (commit `6fe087b69a84ace431ed64f88a07218620745fbd` و سپس commit مستندسازی) انجام شد: #596 و #597 هر دو با ساخت Release موفق و ۱۷۲/۱۷۲ آزمون موفق، بدون شکست، خطا، timeout، abort یا تست اجرا‌نشده پایان یافتند. فایل‌های TRX هر دو اجرا جداگانه بررسی شدند. فایل‌های TRX اجرای #577 به‌صورت مستقل بررسی شدند: Core برابر ۱۰۴/۱۰۴، Rules برابر ۵۲/۵۲، Corpus برابر ۱/۱ و Word Integration برابر ۱۲/۱۲؛ مجموع ۱۶۹ آزمون موفق، بدون شکست، خطا، timeout، abort یا تست اجرا‌نشده. اجرای #576 نیز با همین تعداد و نتیجه موفق بوده است.

### رگرسیون‌های نگارشی و واژه‌نامه

- پیشنهادهای ثابت و بی‌بافت برای بازنویسی «می‌باشد» و «می‌بایست» حذف شده‌اند؛ این تبدیل‌ها ممکن است توافق دستوری، زمان یا وجه جمله را تغییر دهند.
- صورت‌های مثبت و منفی این ساخت‌ها، در هر دو شکل پیوسته و نیم‌فاصله‌دار، از اتهام غلط املایی و پیشنهادهای حدسی محافظت می‌شوند.
- «بعضا» و «بعضاً» به‌عنوان صورت‌های واژگانی پذیرفته شده‌اند؛ نبودن یک صورت در واژه‌نامهٔ همراه نباید به پیشنهاد جایگزین معنایی نادرست منجر شود.
- قواعد نگارشی باقی‌مانده صرفاً پیشنهاد اطلاعاتی هستند و قابلیت اعمال خودکار ندارند.

### جست‌وجوی املایی با BK-tree

نسخهٔ پیشین برای هر واژهٔ ناشناخته، همهٔ واژه‌های چند گروه طول را با فاصلهٔ Damerau–Levenshtein مقایسه می‌کرد؛ در واژه‌نامهٔ همراه، این کار می‌توانست ده‌ها هزار مقایسه برای هر واژه ایجاد کند. اکنون یک BK-tree بر پایهٔ فاصلهٔ متریک Levenshtein هنگام ساخت سرویس ایجاد می‌شود. جست‌وجو شعاع محافظه‌کارانهٔ دوبرابر فاصلهٔ مجاز را می‌گردد تا جابه‌جایی حروف نیز از قلم نیفتد، سپس نامزدها با فاصلهٔ دقیق Damerau–Levenshtein فیلتر و مرتب می‌شوند. آزمون‌های Core و آزمون واژه‌نامهٔ کامل این مسیر را پوشش می‌دهند.

### محافظه‌کاری در پیشنهادهای وابسته به بافت

- تبدیل «در رابطه با» به «درباره» و «به وسیله» به «با» حذف شد؛ این عبارت‌ها در همهٔ جمله‌ها هم‌معنا نیستند.
- تکرار واژه از «خطای محتمل» به «اطلاعاتی/مشکوک» تنزل یافت؛ پیشنهاد حذف فقط در صورت سهوی بودن است و قابلیت اصلاح گروهی ندارد.
- ساخت‌های تکراری رایج مانند «خیلی خیلی»، «یکی یکی»، «نه نه»، «تکه تکه»، «قطره قطره» و «قدم قدم» در این قاعده محافظت می‌شوند.

دو اجرای #574 و #575 فقط در آزمون Corpus شکست داشتند، چون دو نمونهٔ دارای واژه‌های خارج از واژه‌نامه پس از حذف قواعد سبکی، به‌اشتباه به‌عنوان نمونهٔ کاملاً پاک (`NONE`) باقی مانده بودند. نمونه‌های نامناسب از پیکره حذف شدند؛ آزمون‌های Rules در #575 برابر ۵۲/۵۲ موفق بودند و اجرای اصلاح‌شدهٔ #576 هر چهار مجموعه را با موفقیت گذراند.

### دامنهٔ موفقیت CI در #577

- اعتبارسنجی syntax اسکریپت‌های PowerShell
- اعتبارسنجی کاتالوگ نجفی و داده‌های پیکره
- ساخت میزبان واقعی Word VSTO با قالب رسمی VS 2022
- Restore و Build Release
- کامپایل سطح رابط Add-in
- بررسی و stage کردن واژه‌نامهٔ آفلاین
- ساخت و بارگذاری بسته‌های میزبان VSTO، آزمون Word و به‌روزرسانی
- اجرای چهار مجموعه آزمون Core، Rules، Corpus و Word Integration
- اعتبارسنجی بسته به‌روزرسانی از روی ZIP نهایی: پوشش کامل ۱۷ فایل در manifest، کنترل مسیرها، بررسی SHA-256 و رد فایل‌های اضافی

Artifactهای #577 شامل `word-vsto-release-build`، `word-test-bundle`، `word-update-package` و `test-results` هستند.

Workflow برای tagهای `v*` پیکربندی شده، اما هنوز یک tag واقعی ایجاد و اجرا نشده است؛ بنابراین مسیر trigger تگ تا زمان اجرای واقعی تأیید نهایی نشده است. این اجراها جایگزین دو Release نهایی از commitهای tagشده نیستند و گواهی امضای تولیدی نیز استفاده نشده است. گواهی خودامضای `CN=PersianProofreader CI Build` داخل خروجی صرفاً برای آزمون CI است و نباید به‌عنوان گواهی انتشار یا نسخهٔ نهایی توزیع شود.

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


## اجرای نهایی پس از اصلاحات رابط و جریان اصلاح — Workflow 636

- [GitHub Actions — run 636](https://github.com/mohamadm810/PersianProofreader/actions/runs/48949182446)
- commit: `39751c45b30d672de05ee2c9ca13fbfeb63da4f8`
- ساخت میزبان واقعی Word VSTO و Build Release موفق بود.
- آزمون‌ها: Core برابر ۱۰۵/۱۰۵، Rules برابر ۵۹/۵۹، Corpus برابر ۱/۱ و Word Integration برابر ۱۳/۱۳؛ مجموع ۱۷۸ آزمون موفق، بدون شکست.
- بستهٔ آفلاین Word و بستهٔ به‌روزرسانی ساخته شدند؛ اعتبارسنجی بستهٔ به‌روزرسانی در Windows PowerShell 5.1 موفق بود.
- این اجرا آزمون تعاملی در Word نصب‌شده را جایگزین نمی‌کند.


## Pull-request validation — Workflow #766

- Run: [GitHub Actions #766](https://github.com/mohamadm810/PersianProofreader/actions/runs/48973254333)
- Tested branch: `feature/user-customization`
- Tested commit: `123a56bc67dd4964d53ca3cb58d4a4259e3af27c`
- Overall workflow: **success**; all 30 build, validation, packaging, and test steps completed successfully.
- Build validation: official Word VSTO host build, Release build, Add-in UI compile, offline dictionary staging, offline test-bundle packaging, and lightweight update-package validation all succeeded.
- Test results were read from the workflow log: Core **109/109**, Rules **85/85**, Corpus **1/1**, Word Integration **16/16**; total **211/211**, with zero failures and zero skipped tests.
- Artifacts were produced for the VSTO host build, offline Word test bundle, update package, and test results. The Word test bundle is 42,737,753 bytes; its existence does not prove installation or interactive execution on the user's PC.
- This run validates the PR branch in CI only. It does **not** replace the required manual test in Microsoft Word 2021 x64 on Windows 10, nor does it validate production code signing or two tagged release builds.


## دو اجرای متوالی پس از اصلاح وضعیت انتخاب ایراد — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #873](https://github.com/mohamadm810/PersianProofreader/actions/runs/48990727985) — commit `7351f2db3bcf47490c6a1f4e3bd7685651e172c1` — موفق.
- [GitHub Actions — run #874](https://github.com/mohamadm810/PersianProofreader/actions/runs/48990928641) — commit `35cf26f523259ed9dd0fed55cdfc1e3a20ecb675` — موفق.
- فایل‌های TRX اجرای #874 مستقیماً استخراج و شمارش شدند: Core 109/109، Rules 96/96، Corpus 1/1 و Word Integration 16/16؛ مجموع **222/222**، با صفر شکست، خطا، timeout، abort، تست inconclusive یا اجرا‌نشده. اجرای #873 نیز جداگانه با همین شمارش کامل تأیید شد و لاگ هر دو اجرا خروجی `TOTAL=17450 FAILS=0` را برای آزمون parity رسمی ثبت می‌کند.
- هر دو اجرا میزبان واقعی Word VSTO را در runner ویندوزی Build کردند و artifactهای Release، بستهٔ به‌روزرسانی و Word test bundle را تولید کردند.
- اصلاح کد در #873 مانع باقی‌ماندن دکمه‌ها/پیشنهادهای فعال روی ایراد انتخاب‌شده‌ای می‌شود که پس از اصلاح از فهرست حذف شده است؛ در این حالت جزئیات پاک و کنترل‌های اعمال غیرفعال می‌شوند و پس از حذف انتخاب قبلی، اولین ایراد باقی‌مانده انتخاب می‌شود.
- چک‌لیست دستی نیز سناریوی چند اصلاح تکی پیاپی، چند occurrence از یک ایراد، اصلاح گروهی چنددسته‌ای و Undo را صریح‌تر می‌کند.
- این آزمون‌ها شبیه‌سازی/آزمون یکپارچگی و Build هستند؛ اجرای تعاملی روی Word 2021 x64 نصب‌شده در Windows 10، آزمون نصب/حذف/به‌روزرسانی روی رایانه مقصد و امضای تولیدی همچنان انجام نشده‌اند. تا آن زمان تحویل نهایی تأیید نمی‌شود.


## اجرای تکمیلی پس از اصلاح مستندات مجوز و گزارش — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #875](https://github.com/mohamadm810/PersianProofreader/actions/runs/48991499480) — commit `3a1a7c3e018ad680be4f118c14654a3170a39054` — موفق.
- [GitHub Actions — run #876](https://github.com/mohamadm810/PersianProofreader/actions/runs/48991621956) — commit `a42bd301678aaecd96fc64f6cddeccfb75af3ea2` — موفق.
- فایل‌های TRX اجرای #875 و #876 جداگانه بررسی شدند: Core 109/109، Rules 96/96، Corpus 1/1 و Word Integration 16/16؛ هر اجرا **222/222** با صفر شکست، خطا، timeout، abort، inconclusive یا تست اجرا‌نشده.
- لاگ هر دو اجرا خروجی آزمون برابری upstream را با **17,450 assertion موفق و صفر شکست** ثبت می‌کند (`TOTAL=17450 FAILS=0`).
- هر دو اجرا Build میزبان واقعی Word VSTO، Release، UI، بستهٔ آفلاین، Word test bundle و updater را با موفقیت تولید/اعتبارسنجی کردند.
- #875 شامل revision کد و چک‌لیست پذیرش دستی بود؛ #876 شامل اصلاح مستندات گزارش و انتخاب مجوز WeCantSpell.Hunspell بود. در سند upstream اکنون انتخاب GPL-2.0-or-later از مجوز سه‌گانه Hunspell با متن LICENSE upstream هماهنگ شده است.
- همچنان هیچ‌یک از این اجراها، اجرای تعاملی افزونه در Word 2021 نصب‌شده روی Windows 10 یا آزمون واقعی نصب/حذف/به‌روزرسانی روی رایانه مقصد را اثبات نمی‌کند.


## اعتبارسنجی سورس متناظر و بستهٔ به‌روزرسانی آفلاین — ۱۲ دسامبر ۲۰۲۶

- [GitHub Actions — run #884](https://github.com/mohamadm810/PersianProofreader/actions/runs/48993782190) — PR head `57be0996e1af84ac735d30ccf8c7efe65fc8a0cf` — موفق، ۳۵/۳۵ مرحلهٔ workflow.
- TRXهای همان اجرا مستقیماً بررسی شدند: Core برابر 109/109، Rules برابر 98/98، Corpus برابر 1/1 و Word Integration برابر 16/16؛ مجموع **224/224**، بدون شکست، خطا، timeout، abort، inconclusive یا تست اجرا‌نشده.
- لاگ parity همان اجرا `TOTAL=17450 FAILS=0` را ثبت می‌کند.
- بستهٔ واقعی به‌روزرسانی `word-update-package` از artifact دانلود و بازبینی شد: ZIP نهایی 12,275,665 بایت است و `corresponding-source.zip` را همراه دارد. SHA-256 سورس با مقدار ثبت‌شده در `manifest.json` مطابقت داشت.
- آرشیو سورس 1,465 ورودی دارد و فایل‌های ضروری متناظر با پروژه، Virastyar، WeCantSpell.Hunspell و Hunspell origin داخل آن تأیید شدند. `SOURCE-REVISION.txt`، commit دقیق پروژهٔ checkout‌شده در CI و commitهای پین‌شدهٔ Virastyar و Hunspell را ثبت می‌کند.
- بستهٔ کامل Word نیز همین پوشهٔ سورس متناظر را دارد. آزمون بستهٔ updater و بررسی syntax در Windows PowerShell 5.1 در همین اجرا موفق شدند.
- این اعتبارسنجی، همراهی سورس متناظر و صحت بستهٔ آفلاین را تأیید می‌کند؛ آزمون تعاملی روی Word 2021 نصب‌شده در Windows 10 و نصب/حذف/به‌روزرسانی روی رایانهٔ مقصد همچنان جداگانه باقی است.
