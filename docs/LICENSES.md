# مجوزها و وابستگی‌ها

## مجوز کد پروژه
کد ترکیبی PersianProofreader تحت **GNU GPL-3.0-only** منتشر می‌شود؛ انتخاب این مجوز به‌دلیل ادغام مستقیم کد صفحه‌کلید فارسی و فیلتر نویسهٔ Virastyar با مجوز GPL-3.0 انجام شده است. متن کامل مجوز در فایل `LICENSE` ریشه مخزن قرار دارد. بسته‌های اجرایی باید همراه Corresponding Source متناظر و اعلان‌های قانونی لازم توزیع شوند.

## وابستگی‌های زمان ساخت و آزمون
- Microsoft.NETFramework.ReferenceAssemblies 1.0.3 — بستهٔ مرجع برای Build پروژه‌های net48 خارج از ماشین دارای .NET Framework Developer Pack؛ با `PrivateAssets=all` و خارج از وابستگی زمان اجرای افزونه.
- DiffPlex 1.9.0 — مجوز Apache-2.0؛ برای محاسبهٔ تفاوت متن خروجی موتور upstream و نگاشت دقیق محدوده‌ها به متن اصلی استفاده می‌شود. متن مجوز در `data/upstream/diffplex/LICENSE.txt` و اعلان MIT مربوط به اجزای .NET در `data/upstream/dotnet-runtime/LICENSE.TXT` حفظ شده است.
- بسته‌های زیر در نسخه‌های دقیق قیدشده، از پیوند «License Info» در صفحهٔ رسمی همان بسته در NuGet Gallery به مجوز MIT مخزن upstream ارجاع می‌دهند: `Microsoft.NETFramework.ReferenceAssemblies 1.0.3`، `Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3` (مخزن [Microsoft/dotnet](https://github.com/microsoft/dotnet/blob/main/LICENSE))؛ `System.Buffers 4.5.1`، `System.Collections.Immutable 1.5.0`، `System.Memory 4.5.4`، `System.Numerics.Vectors 4.5.0` و `System.Reflection.Metadata 1.6.0` (مخزن [dotnet/corefx](https://github.com/dotnet/corefx/blob/master/LICENSE.TXT)). این نگاشت نسخه‌محور در تولید SBOM ثبت می‌شود؛ `licenseConcluded` همچنان `NOASSERTION` می‌ماند، چون تولید SBOM تحلیل مجوز در سطح فایل/باینری انجام نمی‌دهد.
- Microsoft.NET.Test.Sdk 17.14.1، MSTest.TestAdapter 3.6.4 و MSTest.TestFramework 3.6.4 — وابستگی‌های آزمون؛ در خروجی زمان اجرای Word نباید لازم باشند.
- پس از Restore، گردش‌کار مستقل `nuget-sbom` فایل SPDX 2.3 را از `project.assets.json` همه پروژه‌های solution تولید و به‌عنوان artifact با نام `nuget-sbom-spdx` منتشر می‌کند. اسکریپت `scripts/Generate-NuGetSbom.ps1` نسخهٔ دقیق تمام بسته‌های NuGet مستقیم/انتقالی، PURL و SHA-256 فایل nupkg موجود در cache را ثبت می‌کند؛ مجوز فقط وقتی به‌صورت expression اعلام می‌شود که nuspec همان نسخه آن را صریحاً ارائه کند، در غیر این صورت `NOASSERTION` می‌ماند. این SBOM صرفاً inventory بسته‌های NuGet است و جایگزین فهرست مجوز/انتساب اجزای vendored، DLLهای Virastyar، واژه‌نامه‌ها و داده‌ها در همین سند و `THIRD-PARTY-NOTICES.md` نیست.

## WeCantSpell.Hunspell — موتور واژه‌نامه
- بستهٔ NuGet: `WeCantSpell.Hunspell` نسخهٔ `7.0.1` در `src/PersianProofreader.Core/PersianProofreader.Core.csproj`.
- پروژهٔ upstream: https://github.com/aarondandy/WeCantSpell.Hunspell
- اعلان upstream برای کد مشتق‌شده از Hunspell سه گزینهٔ مستقل MPL-1.1، GPL-2.0-or-later و LGPL-2.1-or-later را اعلام می‌کند. مسیر انتخاب‌شده برای این وابستگی در پروژه **LGPL-2.1-or-later** است (نه LGPL-2.1-only)؛ بنابراین امکان انتخاب نسخهٔ بعدی LGPL طبق متن upstream محفوظ است. متن کامل LGPL و اعلان tri-license اصلی در `data/upstream/wecantspell-hunspell/` نگهداری می‌شوند.
- موتور مدیریت‌شده در `ManagedHunspellWordDictionary` برای خواندن فایل‌های DIC/AFF، بررسی واژه و تولید پیشنهاد استفاده می‌شود. وابستگی به‌صورت اسمبلی جداگانه و بدون تغییر upstream استفاده می‌شود؛ `SOURCE.md` نسخه و نشانی upstream را ثبت می‌کند.
- فایل‌های `LICENSE.txt`، `LGPL-2.1.txt` و `SOURCE.md` در خروجی آفلاین کپی و در CI بررسی می‌شوند. سورس دقیق نسخهٔ `7.0.1` به‌همراه زیرماژول منبع Hunspell و commitهای پین‌شده در `corresponding-source.zip` بسته‌های آفلاین نگهداری می‌شود. انطباق نهایی با LGPL، به‌ویژه شرایط بازتوزیع و امکان جایگزینی/پیوند مجدد کتابخانه، باید پیش از انتشار عمومی بررسی شود؛ این مستند نظر حقوقی قطعی نیست.

## واژه‌نامه فارسی Lilak / fa_IR
- منبع: [LibreOffice/dictionaries — fa_IR](https://github.com/LibreOffice/dictionaries/tree/79195b017e6d70151337856c59e7d13d311d6630/fa_IR)
- upstream commit: `79195b017e6d70151337856c59e7d13d311d6630`
- پدیدآورندهٔ اعلام‌شده: Mostafa Sedaghat Joo، 2015
- مجوز فایل‌های واژه‌نامه: Apache License 2.0
- فایل‌های منبع `fa-IR.dic`، `fa-IR.aff`، `LICENSE`، `README_fa_IR.txt` و متن کامل `APACHE-2.0.txt` در `data/upstream/fa_IR/` نگهداری می‌شوند.
- این داده با موتور مدیریت‌شدهٔ Hunspell خوانده می‌شود؛ مجوز دادهٔ واژه‌نامه از مجوز کد موتور مستقل است. انتساب و متن مجوز باید همراه خروجی باقی بماند.

## Hazm — دادهٔ بسامد واژگان
- فایل `data/upstream/hazm/words-frequency.txt` از snapshot پروژهٔ Hazm نگهداری می‌شود.
- مجوز اعلام‌شده در snapshot: MIT؛ انتساب مطابق فایل LICENSE upstream (Alireza Nourian، 2013).
- این داده برای افزودن واژگان مکمل و رتبه‌بندی پیشنهادها به‌کار می‌رود؛ بسامد به‌تنهایی معیار معنایی یا تضمین صحت واژه نیست.
- متن مجوز و انتساب باید همراه بسته باقی بماند؛ مجوز کد Hazm به معنی مجوز خودکار سایر داده‌ها یا اجزای آن نیست.

## Persian Typo Fixer — قواعد اقتباس‌شده
- منبع: https://github.com/TheGreatAzizi/Persian-Typo-Fixer؛ snapshot محلی در `data/upstream/persian-typo-fixer/`. سربرگ `fixes.js` نسخهٔ `v1.11.0` را اعلام می‌کند.
- مجوز: MIT؛ حق مؤلف TheAzizi (2026)، مطابق فایل LICENSE همراه snapshot.
- جدول‌های منتخب و فهرست قواعد در `UpstreamPersianLexiconAnalyzer` و تحلیل‌گرهای مرتبط به‌صورت قواعد بازبینی‌محور اقتباس شده‌اند؛ pipeline جاوااسکریپت اصلاح خودکار وارد Word نشده است.
- انتساب و متن MIT باید همراه خروجی باقی بماند. تغییرات محلی و محدودیت‌های اقتباس در `docs/SOURCE-REUSE-AUDIT-FA.md` ثبت شده‌اند.

### Persian Typo Desktop — قواعد تکمیلی اقتباس‌شده
- منبع: https://github.com/TheGreatAzizi/Persian-Typo-Desktop
- snapshot بررسی‌شده: commit `31f14010b5b8a75147699f6d62db6352af3d9911`.
- مجوز: MIT؛ حق مؤلف TheAzizi (2026)، طبق ممیزی منبع.
- فایل‌های اصلی `Fixer.cs`، `Dictionaries.cs` و `FixOptions.cs` با حفظ مجوز MIT در مسیر `src/PersianProofreader.Rules/Upstream/PersianTypoDesktop/` نگهداری و در موتور بازبینی‌محور استفاده می‌شوند. فقط گزینه‌های غلط‌های رایج و ترکیب‌ها فعال‌اند؛ تبدیل نویسه، فاصله، نیم‌فاصله، اعداد، علائم و گیومه به تحلیل‌گرهای مستقل پروژه واگذار شده‌اند.
- خروجی موتور با DiffPlex به متن اصلی نگاشت می‌شود و هر یافته `CanAutoReplace=false` دارد؛ هیچ تغییر خودکاری در سند Word انجام نمی‌شود. تطبیق رفتار موتور با fixtureهای upstream در مجموعهٔ مستقل ۱۷٬۴۵۰ assertion آزموده می‌شود.
- انتساب و متن مجوز MIT باید همراه خروجی حفظ شود.

## منابع بررسی‌شده ولی ادغام‌نشده
- منابعی که در ممیزی بازاستفاده نام برده شده‌اند اما به‌طور مشخص به‌عنوان ادغام‌شده علامت نخورده‌اند، در محصول یا واژه‌نامهٔ توزیعی فرض نمی‌شوند. هر استفادهٔ بعدی نیازمند بررسی جداگانهٔ مجوز همان داده/کد، کیفیت، نسخه و آزمون است.

## الزامات پیش از انتشار
1. مجوز GPL-3.0-only در `LICENSE` اضافه شده است؛ پیش از انتشار نهایی، سازگاری و الزامات بازتوزیع همه وابستگی‌های مستقیم و انتقالی باید با نسخه‌های دقیقشان بازبینی شود.
2. خروجی SPDX 2.3 باید در هر اجرای CI بررسی شود؛ هر مورد `NOASSERTION` و هر مجوز اعلام‌شده باید برای نسخهٔ دقیق بسته با metadata رسمی NuGet و فایل مجوز توزیعی آن تطبیق داده شود.
3. مسیر LGPL-2.1-or-later برای WeCantSpell.Hunspell انتخاب شده است؛ پیش از انتشار، انطباق نهایی با شرایط پیوند مجدد/جایگزینی کتابخانه و دسترسی به سورس متناظر بررسی شود.
4. SBOM NuGet در CI تولید می‌شود؛ NOTICE و ممیزی مجزا برای مؤلف، پروژه، URL، نسخه یا commit، مجوز، فایل‌های اخذشده و تغییرات محلی تمام منابع vendored همچنان باید کامل و بازبینی شود.
5. فایل‌های مجوز و انتساب در خروجی Add-in و سورس متناظر کنترل می‌شوند؛ CI باید حضورشان را در بستهٔ کامل و به‌روزرسانی آفلاین نیز تأیید کند.
6. مجوز واژه‌نامه و داده مستقل از مجوز موتور و کد افزونه بررسی شود.
7. این ممیزی مهندسی است و جایگزین نظر حقوقی دربارهٔ مدل توزیع نهایی نیست.


## Virastyar — original spell-checker assemblies and dictionary data
- Source: https://github.com/alishakiba/virastyar
- Pinned upstream commit: `3100fd7c8be9506164c21294cb6eb6ae05533d14`.
- The original spell-checker API is consumed through `VirastyarSpellCheckerAdapter`; the legacy engine is not reimplemented. Eight unmodified SCICT assemblies and the matching `Dic.dat`/`Stem.dat` are taken from the upstream sample distribution.
- The GPL-3.0-only character-filter source adaptation (`ICharFilter.cs`, `PersianCharFilter.cs`, `StandardCharacters.cs`, `StringUtil.cs`, and `FilterResultsWithStats.cs`) is also used. The production analyzer consumes `PersianCharFilter.FilterChar` for additional Kaf/Yeh variants and Arabic presentation-form mappings. The base Arabic Kaf/Yeh forms keep their stable dedicated rule IDs; digit, half-space, and diacritic categories remain owned by the project's specialized analyzers. Source headers, author attribution, and the full `COPYING` are preserved.
- The full pinned upstream repository is tracked in `vendor/virastyar` and included in the exact corresponding-source archive. The binaries are the unmodified upstream sample assemblies; this project does not claim to rebuild those legacy DLLs.
- License: GNU GPL version 3. The combined project remains GPL-3.0-only. The full `COPYING` text and upstream copyright/author attributions are preserved in `data/upstream/virastyar/`.
- Use is offline and secondary to Hunspell. Suggestions must be validated against the combined dictionaries and remain manual-only. No upstream Word UI, keyboard hook, clipboard, or network code is included.
