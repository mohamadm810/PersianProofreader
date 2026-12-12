# مجوزها و وابستگی‌ها

## مجوز کد پروژه
به‌دلیل ادغام مستقیم کد GPL-3.0 از Virastyar، کد پروژه به‌صورت یک اثر ترکیبی تحت **GNU GPL version 3 only** منتشر می‌شود. فایل کامل مجوز در ریشه مخزن با نام `LICENSE` قرار دارد. توزیع نسخه اجرایی باید همراه کد منبع متناظر و رعایت شرایط بخش‌های ۴ تا ۶ GPLv3 باشد.

## کد و موتورهای متن‌باز ادغام‌شده

- **Persian Typo Fixer** — سازنده: TheAzizi؛ مخزن: [TheGreatAzizi/Persian-Typo-Fixer](https://github.com/TheGreatAzizi/Persian-Typo-Fixer)؛ نسخه منبع: `v1.11.0`؛ tag commit: `614f1c9c7eec2bad0af7b67a018c88254fba1acc`؛ نویسنده انتشار: Mohammad Mehdi Azizi؛ مجوز MIT. فایل اصلی `fixes.js` بدون بازنویسی در `data/upstream/persian-typo-fixer/` نگهداری و به‌صورت Embedded Resource اجرا می‌شود. در Word فقط موتور پیشنهاددهنده فراخوانی می‌شود؛ دستکاری خودکار سند و کدهای وابسته به DOM مرورگر استفاده نمی‌شوند. فایل LICENSE upstream همراه خروجی نگهداری می‌شود.

## کد ادغام‌شده: Virastyar
- پروژه: [alishakiba/virastyar](https://github.com/alishakiba/virastyar)، سازندگان اصلی: Omid Kashefi، Sina Iravanian و Mehrdad Senobari؛ مجوز مخزن: GPL-3.0.
- کد `PersianCharFilter.cs` و `ICharFilter.cs` از مسیر `PersianTools/PersianTools.Lib/` به‌صورت مستقیم وارد شده‌اند. `FilterResultsWithStats.cs` و زیرمجموعه ثابت‌های `StandardCharacters` نیز برای وابستگی‌های لازم استفاده شده‌اند.
- موتور املایی اصلی نیز از اسمبلی‌های upstream با نام‌های `SCICT.NLP.TextProofing.SpellChecker.dll`، `SCICT.NLP.Morphology.Inflection.dll`، `SCICT.NLP.Morphology.Inflection.Conjugation.dll`، `SCICT.NLP.Utility.StringDistance.dll`، `SCICT.NLP.Utility.WordContainer.dll`، `SCICT.NLP.Utility.WordGenerator.dll`، `SCICT.PersianTools.dll` و `SCICT.Utility.dll` استفاده می‌کند. این اسمبلی‌ها از پوشهٔ Lib نمونهٔ رسمی همان مخزن و commit پین‌شده برداشته شده‌اند؛ سورس متناظر پروژه‌ها در همان submodule و بستهٔ source همراه Build نگهداری می‌شود. در حال حاضر CI حضور و بارگذاری آن‌ها را کنترل می‌کند و ادعای Build مجدد این DLLهای قدیمی را ندارد.
- تغییرات این ادغام: کلاس‌های upstream در مسیر `src/PersianProofreader.Rules/Upstream/Virastyar/` قرار گرفته‌اند؛ `StringUtil` به تابع موردنیاز `StringFromCodes` محدود شده و ثابت‌های لازم استخراج شده‌اند. تحلیل‌گر نویسه از نگاشت upstream استفاده می‌کند.
- فایل `LICENSE` در ریشه، متن کامل GPLv3 است. تاریخچه و تغییرات محلی در commitهای Git قابل مشاهده‌اند. این ادغام باعث می‌شود کد ترکیبی پروژه نیز GPL-3.0-only باشد؛ انتشار باینری باید همراه Corresponding Source و اعلان‌های قانونی انجام شود.

## پروژه‌های بررسی‌شده ولی بدون کپی کد

- **Katip 4** — [berkesas/Katip4](https://github.com/berkesas/Katip4)، سازنده: Nazar Mammedov؛ مجوز GPL-3.0. سورس و ساختار آن بررسی شد. هسته پیاده‌سازی Word آن VBA و وابسته به DLL بومی Hunspell از مسیر Declareهای Win32 است؛ افزونه حاضر VSTO/C# است و از موتور مدیریت‌شده Hunspell و موتور اصلی Virastyar استفاده می‌کند. انتقال مستقیم ماژول‌های VBA به VSTO قابل انجام نیست و بازنویسی آن‌ها صرفاً موازی‌کاری ایجاد می‌کرد؛ بنابراین کد Katip در باینری یا سورس تولیدی کپی نشده است. منطق سفارشی‌سازی واژه‌نامه، تنظیم جداکننده‌ها، نادیده‌گرفتن خطاها و گردش کار اصلاح آن به‌عنوان معیار مقایسه بررسی شد. محدودیت‌های اعلام‌شده خود پروژه (بدنه متن ساده، پنجره جداگانه، ناوبری خطاپذیر) دلیل حفظ مسیر امن‌تر Word Integration فعلی است.
- کدهای VBA و فایل‌های اجرایی Katip در خروجی این افزونه توزیع نمی‌شوند؛ در نتیجه مجوز Katip به‌عنوان وابستگی اجرایی این محصول اعلام نمی‌شود. مخزن مرجع در مسیر vendor/katip4 برای ممیزی و مقایسه نگهداری شده است.

## منابع داده و واژه‌نامه‌های ادغام‌شده

- **Hazm** — [roshan-research/hazm](https://github.com/roshan-research/hazm)، مجوز MIT، copyright © 2013 Alireza Nourian؛ مشارکت‌کنندگان معرفی‌شده در README: Mojtaba Khallash و Mohsen Imany. مبنای provenance: commit a399c8293c5165544aaef76ead78bda9f4275888. فایل iwords.dat عیناً از hazm/data/iwords.dat برداشته شده و words-frequency.txt زیرمجموعهٔ ۲۷٬۱۴۳ ردیفی از hazm/data/words.dat است؛ تمام ردیف‌ها عیناً در upstream وجود دارند و فقط واژه‌های دارای frequency مثبت نگه داشته شده‌اند. این داده‌ها برای پوشش واژگانی و پیشنهادهای سبکی استفاده می‌شوند، نه برای صدور حکم قطعی دربارهٔ دستور زبان. متن MIT و منشأ/تغییرات محلی در data/upstream/hazm/ همراه خروجی است.
- **WeCantSpell.Hunspell 7.0.1** — [aarondandy/WeCantSpell.Hunspell](https://github.com/aarondandy/WeCantSpell.Hunspell)، پدیدآورندهٔ پورت .NET: Aaron Dandy؛ مشتق از Hunspell با مجوز سه‌گانهٔ MPL-1.1 / GPL-2.0-or-later / LGPL-2.1-or-later. این پروژه از گزینهٔ GPL-2.0-or-later استفاده می‌کند که با GPLv3 پروژه سازگار است؛ متن اصلی و فهرست پدیدآورندگان Hunspell در data/upstream/wecantspell-hunspell/LICENSE.txt حفظ شده است. این کتابخانه موتور اصلی پردازش فایل‌های .dic و .aff است و کد آن بازنویسی نشده است.

## وابستگی‌های فعلی
- Microsoft.NETFramework.ReferenceAssemblies 1.0.3 — بسته مرجع برای Build پروژه‌های net48 خارج از ماشین دارای .NET Framework Developer Pack.
- Microsoft.NET.Test.Sdk 17.14.1
- MSTest.TestAdapter 3.6.4
- MSTest.TestFramework 3.6.4

- Jint 4.18.2 — مفسر JavaScript برای اجرای مستقیم موتور upstream در .NET؛ پدیدآورنده Sebastien Ros؛ مجوز BSD 2-Clause. متن مجوز در `data/upstream/jint/LICENSE.txt` همراه خروجی است.
- Acornima 1.9.1 — وابستگی parser موردنیاز Jint؛ پدیدآورنده Adam Simon؛ مجوز BSD 3-Clause. متن مجوز در `data/upstream/acornima/LICENSE` همراه خروجی است.
- وابستگی‌های انتقالی .NET برای هدف net48 شامل `System.Memory`، `System.Buffers`، `System.Numerics.Vectors` و `System.Runtime.CompilerServices.Unsafe` هستند؛ مجوز MIT آن‌ها از .NET Foundation و مشارکت‌کنندگان در `data/upstream/dotnet-runtime/LICENSE.TXT` همراه خروجی نگهداری می‌شود. نسخه‌های دقیق resolveشده باید در SBOM هر Release ثبت شوند.
- DiffPlex 1.9.0 — محاسبه اختلاف نویسه‌ای برای نگاشت پیشنهادهای موتور به offsetهای متن اصلی Word؛ مخزن [mmanela/diffplex](https://github.com/mmanela/diffplex)؛ مجوز Apache-2.0. متن مجوز در `data/upstream/diffplex/LICENSE.txt` همراه خروجی است.

پیش از انتشار باید نسخه‌های دقیق resolveشده از metadata رسمی NuGet بازبینی و در SBOM/NOTICE ثبت شوند؛ فایل‌های مجوز upstream و وابستگی‌های مستقیم/انتقالی همراه خروجی آفلاین نگهداری می‌شوند.

## واژه‌نامه فارسی Lilak
- منبع: [LibreOffice/dictionaries — fa_IR](https://github.com/LibreOffice/dictionaries/tree/79195b017e6d70151337856c59e7d13d311d6630/fa_IR)
- upstream commit: `79195b017e6d70151337856c59e7d13d311d6630`
- پدیدآورنده: Mostafa Sedaghat Joo، 2015
- مجوز فایل‌های واژه‌نامه: Apache License 2.0
- فایل‌های منبع `fa-IR.dic`، `fa-IR.aff`، `LICENSE`، `README_fa_IR.txt` و متن کامل `APACHE-2.0.txt` در `data/upstream/fa_IR/` نگهداری و همراه خروجی Rules کپی می‌شوند.
- موتور فعلی، ریشه‌های مستقل را از فایل Hunspell استخراج می‌کند و پرچم‌های `NEEDAFFIX` و `ONLYINCOMPOUND` را به‌عنوان واژه مستقل نمی‌پذیرد. اجرای کامل قواعد صرفی Hunspell هنوز پیاده‌سازی نشده است.

متن مجوز Apache 2.0 همراه فایل upstream نگهداری می‌شود.
