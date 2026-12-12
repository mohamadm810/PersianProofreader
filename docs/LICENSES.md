# مجوزها و وابستگی‌ها

## کد پروژه
مجوز نهایی کد پروژه هنوز انتخاب و تثبیت نشده است. تا پیش از انتشار عمومی، فایل LICENSE نهایی اضافه نخواهد شد.

## کد و موتورهای متن‌باز ادغام‌شده

- **Persian Typo Fixer** — سازنده: TheAzizi؛ مخزن: [TheGreatAzizi/Persian-Typo-Fixer](https://github.com/TheGreatAzizi/Persian-Typo-Fixer)؛ نسخه منبع: `v1.11.0`؛ tag commit: `614f1c9c7eec2bad0af7b67a018c88254fba1acc`؛ نویسنده انتشار: Mohammad Mehdi Azizi؛ مجوز MIT. فایل اصلی `fixes.js` بدون بازنویسی در `data/upstream/persian-typo-fixer/` نگهداری و به‌صورت Embedded Resource اجرا می‌شود. در Word فقط موتور پیشنهاددهنده فراخوانی می‌شود؛ دستکاری خودکار سند و کدهای وابسته به DOM مرورگر استفاده نمی‌شوند. فایل LICENSE upstream همراه خروجی نگهداری می‌شود.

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
