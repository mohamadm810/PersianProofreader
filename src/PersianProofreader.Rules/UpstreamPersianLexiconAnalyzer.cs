using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Curated, review-only port of the MIT-licensed Persian Typo Fixer rule tables.
    /// It intentionally does not run the upstream auto-replacement pipeline.
    /// </summary>
    public sealed class UpstreamPersianLexiconAnalyzer : TextAnalyzerBase
    {
        private sealed class Rule
        {
            public readonly string Group;
            public readonly string Wrong;
            public readonly string Correct;
            public readonly Regex Pattern;

            public Rule(string group, string wrong, string correct)
            {
                Group = group;
                Wrong = wrong;
                Correct = correct;
                string boundary = @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])";
                string end = @"(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])";
                bool substringRule = group == "PTF_STEM_FIXES" || group == "PTF_SUB_FIXES";
                string pattern = substringRule ? Regex.Escape(wrong) : boundary + Regex.Escape(wrong) + end;
                Pattern = new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);
            }
        }

        private readonly IPersianTextNormalizer _normalizer = new DefaultPersianTextNormalizer();
        private readonly Rule[] _rules = new[]
        {
            new Rule("PTF_COMMON_TYPOS", "انشاالله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "انشااله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "انشالله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "انشاءالله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ان شاالله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "انشا الله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ان شاء الله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ماشاالله", "ماشاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ماشااله", "ماشاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ماشالله", "ماشاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ماشاء الله", "ماشاءالله"),
            new Rule("PTF_COMMON_TYPOS", "هوله", "حوله"),
            new Rule("PTF_COMMON_TYPOS", "حول شدم", "هول شدم"),
            new Rule("PTF_COMMON_TYPOS", "حول شد", "هول شد"),
            new Rule("PTF_COMMON_TYPOS", "حول شده", "هول شده"),
            new Rule("PTF_COMMON_TYPOS", "هول محور", "حول محور"),
            new Rule("PTF_COMMON_TYPOS", "حل دادن", "هل دادن"),
            new Rule("PTF_COMMON_TYPOS", "حل داد", "هل داد"),
            new Rule("PTF_COMMON_TYPOS", "غریب الوقوع", "قریب‌الوقوع"),
            new Rule("PTF_COMMON_TYPOS", "املاء", "املا"),
            new Rule("PTF_COMMON_TYPOS", "بلیط", "بلیت"),
            new Rule("PTF_COMMON_TYPOS", "ایشالا", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "ایشالله", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "عملت", "املت"),
            new Rule("PTF_COMMON_TYPOS", "غیمه", "قیمه"),
            new Rule("PTF_COMMON_TYPOS", "قرمه", "قورمه"),
            new Rule("PTF_COMMON_TYPOS", "ازر", "عذر"),
            new Rule("PTF_COMMON_TYPOS", "لطفا", "لطفاً"),
            new Rule("PTF_COMMON_TYPOS", "مثلا", "مثلاً"),
            new Rule("PTF_COMMON_TYPOS", "تقریبا", "تقریباً"),
            new Rule("PTF_COMMON_TYPOS", "معمولا", "معمولاً"),
            new Rule("PTF_COMMON_TYPOS", "حتما", "حتماً"),
            new Rule("PTF_COMMON_TYPOS", "اصلا", "اصلاً"),
            new Rule("PTF_COMMON_TYPOS", "فعلا", "فعلاً"),
            new Rule("PTF_COMMON_TYPOS", "اتفاقا", "اتفاقاً"),
            new Rule("PTF_COMMON_TYPOS", "مخصوصا", "مخصوصاً"),
            new Rule("PTF_COMMON_TYPOS", "خصوصا", "خصوصاً"),
            new Rule("PTF_COMMON_TYPOS", "قاعدتا", "قاعدتاً"),
            new Rule("PTF_COMMON_TYPOS", "نسبتا", "نسبتاً"),
            new Rule("PTF_COMMON_TYPOS", "کاملا", "کاملاً"),
            new Rule("PTF_COMMON_TYPOS", "دقیقا", "دقیقاً"),
            new Rule("PTF_COMMON_TYPOS", "سریعا", "سریعاً"),
            new Rule("PTF_COMMON_TYPOS", "فورا", "فوراً"),
            new Rule("PTF_COMMON_TYPOS", "اخیرا", "اخیراً"),
            new Rule("PTF_COMMON_TYPOS", "قویا", "قویاً"),
            new Rule("PTF_COMMON_TYPOS", "مکررا", "مکرراً"),
            new Rule("PTF_COMMON_TYPOS", "صریحا", "صریحاً"),
            new Rule("PTF_COMMON_TYPOS", "شخصا", "شخصاً"),
            new Rule("PTF_COMMON_TYPOS", "ضمنا", "ضمناً"),
            new Rule("PTF_COMMON_TYPOS", "واقعا", "واقعاً"),
            new Rule("PTF_COMMON_TYPOS", "راس", "رأس"),
            new Rule("PTF_COMMON_TYPOS", "راسا", "رأساً"),
            new Rule("PTF_COMMON_TYPOS", "مبدا", "مبدأ"),
            new Rule("PTF_COMMON_TYPOS", "منشا", "منشأ"),
            new Rule("PTF_COMMON_TYPOS", "انشاء", "انشا"),
            new Rule("PTF_COMMON_TYPOS", "امضاء", "امضا"),
            new Rule("PTF_COMMON_TYPOS", "اعضاء", "اعضا"),
            new Rule("PTF_COMMON_TYPOS", "اشیاء", "اشیا"),
            new Rule("PTF_COMMON_TYPOS", "اولیاء", "اولیا"),
            new Rule("PTF_COMMON_TYPOS", "انبیاء", "انبیا"),
            new Rule("PTF_COMMON_TYPOS", "اشالا", "ان‌شاءالله"),
            new Rule("PTF_COMMON_TYPOS", "سفر هفت سین", "سفره هفت‌سین"),
            new Rule("PTF_COMMON_TYPOS", "سفره هفت سین", "سفره هفت‌سین"),
            new Rule("PTF_COMMON_TYPOS", "این که", "اینکه"),
            new Rule("PTF_COMMON_TYPOS", "آن که", "آنکه"),
            new Rule("PTF_STEM_FIXES", "بنیانگزار", "بنیانگذار"),
            new Rule("PTF_STEM_FIXES", "قانونگزار", "قانونگذار"),
            new Rule("PTF_STEM_FIXES", "نمازگذار", "نمازگزار"),
            new Rule("PTF_STEM_FIXES", "خدمتگذار", "خدمتگزار"),
            new Rule("PTF_STEM_FIXES", "خوابگذار", "خوابگزار"),
            new Rule("PTF_STEM_FIXES", "سپاسگذار", "سپاسگزار"),
            new Rule("PTF_STEM_FIXES", "شکرگذار", "شکرگزار"),
            new Rule("PTF_SUB_FIXES", "تاثیر", "تأثیر"),
            new Rule("PTF_SUB_FIXES", "تاسیس", "تأسیس"),
            new Rule("PTF_SUB_FIXES", "تاخیر", "تأخیر"),
            new Rule("PTF_SUB_FIXES", "مایوس", "مأیوس"),
            new Rule("PTF_SUB_FIXES", "متاسف", "متأسف"),
            new Rule("PTF_SUB_FIXES", "تاسف", "تأسف"),

            new Rule("PTF_SUB_FIXES", "رویا", "رؤیا"),
            new Rule("PTF_SUB_FIXES", "رویت", "رؤیت"),
            new Rule("PTF_SUB_FIXES", "سوال", "سؤال"),
            new Rule("PTF_ATTACHED_FIXES", "همینطور", "همین‌طور"),
            new Rule("PTF_ATTACHED_FIXES", "همونطور", "همون‌طور"),
            new Rule("PTF_ATTACHED_FIXES", "درمورد", "در مورد"),
            new Rule("PTF_ATTACHED_FIXES", "بخاطر", "به‌خاطر"),
            new Rule("PTF_COMPOUNDS", "کتاب خانه", "کتابخانه"),
            new Rule("PTF_COMPOUNDS", "روز نامه", "روزنامه"),
            new Rule("PTF_COMPOUNDS", "دانش گاه", "دانشگاه"),
            new Rule("PTF_COMPOUNDS", "فرود گاه", "فرودگاه"),
            new Rule("PTF_COMPOUNDS", "کار خانه", "کارخانه"),
            new Rule("PTF_COMPOUNDS", "خوش حال", "خوشحال"),
            new Rule("PTF_COMPOUNDS", "خوش بخت", "خوشبخت"),
            new Rule("PTF_COMPOUNDS", "بد بخت", "بدبخت"),
            new Rule("PTF_COMPOUNDS", "خوش مزه", "خوشمزه"),
            new Rule("PTF_COMPOUNDS", "دانش جو", "دانشجو"),
            new Rule("PTF_COMPOUNDS", "هم کار", "همکار"),
            new Rule("PTF_COMPOUNDS", "هم فکر", "همفکر"),
            new Rule("PTF_COMPOUNDS", "غیر ممکن", "غیرممکن"),
            new Rule("PTF_COMPOUNDS", "غیر واقعی", "غیرواقعی"),
            new Rule("PTF_COMPOUNDS", "هم چنین", "همچنین"),
            new Rule("PTF_COMPOUNDS", "هم چون", "همچون"),
            new Rule("PTF_COMPOUNDS", "چنان چه", "چنانچه"),
            new Rule("PTF_COMPOUNDS", "آن چنان", "آنچنان"),
            new Rule("PTF_COMPOUNDS", "دانش آموز", "دانش‌آموز"),
            new Rule("PTF_COMPOUNDS", "پیش بینی", "پیش‌بینی"),
            new Rule("PTF_COMPOUNDS", "پیش فروش", "پیش‌فروش"),
            new Rule("PTF_COMPOUNDS", "پیش پرداخت", "پیش‌پرداخت"),
            new Rule("PTF_COMPOUNDS", "خوش آمد", "خوش‌آمد"),
            new Rule("PTF_COMPOUNDS", "نامه رسان", "نامه‌رسان"),
            new Rule("PTF_COMPOUNDS", "ساعت ساز", "ساعت‌ساز"),
            new Rule("PTF_COMPOUNDS", "کتاب ساز", "کتاب‌ساز"),
            new Rule("PTF_COMPOUNDS", "کمک رسان", "کمک‌رسان"),
            new Rule("PTF_COMPOUNDS", "خوش اخلاق", "خوش‌اخلاق"),
            new Rule("PTF_COMPOUNDS", "خوش رفتار", "خوش‌رفتار"),
            new Rule("PTF_COMPOUNDS", "بد اخلاق", "بداخلاق"),
            new Rule("PTF_COMPOUNDS", "هم زمان", "هم‌زمان"),
            new Rule("PTF_COMPOUNDS", "هم کلاسی", "هم‌کلاسی"),
            new Rule("PTF_COMPOUNDS", "هم اتاقی", "هم‌اتاقی"),
            new Rule("PTF_COMPOUNDS", "هم مدرسه", "هم‌مدرسه‌ای"),
            new Rule("PTF_COMPOUNDS", "به طور", "به‌طور"),
            new Rule("PTF_COMPOUNDS", "بنی آدم", "بنی‌آدم"),
            new Rule("PTF_COMPOUNDS", "بسم الله", "بسم‌الله"),
            new Rule("PTF_COMPOUNDS", "به هر حال", "به‌هرحال"),
            new Rule("PTF_COMPOUNDS", "به عنوان", "به‌عنوان"),
            new Rule("PTF_COMPOUNDS", "بعنوان", "به‌عنوان"),
            new Rule("PTF_COMPOUNDS", "به نفع", "به‌نفع"),
            new Rule("PTF_COMPOUNDS", "به ضرر", "به‌ضرر"),
            new Rule("PTF_COMPOUNDS", "به همراه", "به‌همراه"),
            new Rule("PTF_COMPOUNDS", "به علاوه", "به‌علاوه"),
            new Rule("PTF_COMPOUNDS", "به وسیله", "به‌وسیله"),
            new Rule("PTF_COMPOUNDS", "بوسیله", "به‌وسیله"),
            new Rule("PTF_COMPOUNDS", "به خاطر", "به‌خاطر"),
            new Rule("PTF_COMPOUNDS", "به نظر", "به‌نظر"),
            new Rule("PTF_COMPOUNDS", "از جمله", "ازجمله"),
            new Rule("PTF_COMPOUNDS", "از قبیل", "ازقبیل"),
            new Rule("PTF_COMPOUNDS", "با وجود", "باوجود"),
            new Rule("PTF_COMPOUNDS", "در نتیجه", "درنتیجه"),
            new Rule("PTF_COMPOUNDS", "در واقع", "درواقع"),
            new Rule("PTF_COMPOUNDS", "در عین حال", "درعین‌حال"),
            new Rule("PTF_COMPOUNDS", "پدر بزرگ", "پدربزرگ"),
            new Rule("PTF_COMPOUNDS", "مادر بزرگ", "مادربزرگ"),
            new Rule("PTF_COMPOUNDS", "خدا حافظ", "خداحافظ"),
            new Rule("PTF_COMPOUNDS", "بنابر این", "بنابراین"),
            new Rule("PTF_COMPOUNDS", "خوش آمدی", "خوش‌آمدی"),
            new Rule("PTF_COMPOUNDS", "خوش آمدید", "خوش‌آمدید"),
            new Rule("PTF_COMPOUNDS", "خوش آمدگویی", "خوش‌آمدگویی"),
            new Rule("PTF_COMPOUNDS", "فوق العاده", "فوق‌العاده"),
            new Rule("PTF_COMPOUNDS", "خارق العاده", "خارق‌العاده"),
            new Rule("PTF_COMPOUNDS", "حیرت انگیز", "حیرت‌انگیز"),
            new Rule("PTF_COMPOUNDS", "شگفت انگیز", "شگفت‌انگیز"),
            new Rule("PTF_COMPOUNDS", "دل نشین", "دلنشین"),
            new Rule("PTF_COMPOUNDS", "ماه عسل", "ماه‌عسل"),
            new Rule("PTF_COMPOUNDS", "هفته نامه", "هفته‌نامه"),
            new Rule("PTF_COMPOUNDS", "ماه نامه", "ماهنامه"),
            new Rule("PTF_COMPOUNDS", "سه شنبه", "سه‌شنبه"),
            new Rule("PTF_COMPOUNDS", "چهار شنبه", "چهارشنبه"),
            new Rule("PTF_COMPOUNDS", "پنج شنبه", "پنجشنبه"),
            new Rule("PTF_COMPOUNDS", "یک شنبه", "یکشنبه"),
            new Rule("PTF_COMPOUNDS", "دو شنبه", "دوشنبه"),
            new Rule("PTF_COMPOUNDS", "آخر هفته", "آخرهفته"),
            new Rule("PTF_COMPOUNDS", "پس فردا", "پس‌فردا"),
            new Rule("PTF_COMPOUNDS", "نیمه شب", "نیمه‌شب"),
            new Rule("PTF_COMPOUNDS", "نصف شب", "نصف‌شب"),
            new Rule("PTF_COMPOUNDS", "عید دیدنی", "عیددیدنی"),
            new Rule("PTF_COMPOUNDS", "سیزده بدر", "سیزده‌بدر"),
            new Rule("PTF_COMPOUNDS", "چهارشنبه سوری", "چهارشنبه‌سوری"),
            new Rule("PTF_COMPOUNDS", "صبح بخیر", "صبح‌بخیر"),
            new Rule("PTF_COMPOUNDS", "شب بخیر", "شب‌بخیر"),
            new Rule("PTF_COMPOUNDS", "خدا قوت", "خداقوت"),
            new Rule("PTF_COMPOUNDS", "دست مریزاد", "دست‌مریزاد"),
            new Rule("PTF_COMPOUNDS", "زنده باد", "زنده‌باد"),
            new Rule("PTF_COMPOUNDS", "مرده باد", "مرده‌باد"),
            new Rule("PTF_COMPOUNDS", "پاینده باد", "پاینده‌باد"),
            new Rule("PTF_COMPOUNDS", "نوش جان", "نوش‌جان"),
            new Rule("PTF_COMPOUNDS", "به به", "به‌به"),
            new Rule("PTF_COMPOUNDS", "ای ول", "ایول"),
            new Rule("PTF_COMPOUNDS", "بارک الله", "بارک‌الله"),
            new Rule("PTF_COMPOUNDS", "الحمد لله", "الحمدلله"),
            new Rule("PTF_COMPOUNDS", "استغفر الله", "استغفرالله"),
            new Rule("PTF_COMPOUNDS", "روزه دار", "روزه‌دار"),
            new Rule("PTF_COMPOUNDS", "روزه خواری", "روزه‌خواری"),
            new Rule("PTF_COMPOUNDS", "شراب خواری", "شراب‌خواری"),
            new Rule("PTF_COMPOUNDS", "خواب آلود", "خواب‌آلود"),
            new Rule("PTF_COMPOUNDS", "خواب آلودگی", "خواب‌آلودگی"),
            new Rule("PTF_COMPOUNDS", "فارغ التحصیل", "فارغ‌التحصیل"),
            new Rule("PTF_COMPOUNDS", "سر فراز", "سرفراز"),
            new Rule("PTF_COMPOUNDS", "سر نوشت", "سرنوشت"),
            new Rule("PTF_COMPOUNDS", "سر مایه", "سرمایه"),
            new Rule("PTF_COMPOUNDS", "سر گرم", "سرگرم"),
            new Rule("PTF_COMPOUNDS", "سر در گم", "سردرگم"),
            new Rule("PTF_COMPOUNDS", "دل خوش", "دلخوش"),
            new Rule("PTF_COMPOUNDS", "دل تنگ", "دلتنگ"),
            new Rule("PTF_COMPOUNDS", "دل شکسته", "دلشکسته"),
            new Rule("PTF_COMPOUNDS", "دل گرم", "دلگرم"),
            new Rule("PTF_COMPOUNDS", "دل سرد", "دلسرد"),
            new Rule("PTF_COMPOUNDS", "دل مرده", "دلمرده"),
            new Rule("PTF_COMPOUNDS", "خون گرم", "خونگرم"),
            new Rule("PTF_COMPOUNDS", "خون سرد", "خونسرد"),
            new Rule("PTF_COMPOUNDS", "سنگ دل", "سنگدل"),
            new Rule("PTF_COMPOUNDS", "یک دل", "یکدل"),
            new Rule("PTF_COMPOUNDS", "یک دست", "یکدست"),
            new Rule("PTF_COMPOUNDS", "یک صدا", "یکصدا"),
            new Rule("PTF_COMPOUNDS", "یک رنگ", "یکرنگ"),
            new Rule("PTF_COMPOUNDS", "هم صدا", "همصدا"),
            new Rule("PTF_COMPOUNDS", "هم رزم", "همرزم"),
            new Rule("PTF_COMPOUNDS", "هم سنگر", "همسنگر"),
            new Rule("PTF_COMPOUNDS", "هم پیمان", "هم‌پیمان"),
            new Rule("PTF_COMPOUNDS", "هم عقیده", "هم‌عقیده"),
            new Rule("PTF_COMPOUNDS", "غیر رسمی", "غیررسمی"),
            new Rule("PTF_COMPOUNDS", "غیر قانونی", "غیرقانونی"),
            new Rule("PTF_COMPOUNDS", "غیر انسانی", "غیرانسانی"),
            new Rule("PTF_COMPOUNDS", "غیر منتظره", "غیرمنتظره"),
            new Rule("PTF_COMPOUNDS", "پیش غذا", "پیش‌غذا"),
            new Rule("PTF_COMPOUNDS", "پیش درآمد", "پیش‌درآمد"),
            new Rule("PTF_COMPOUNDS", "پس لرزه", "پس‌لرزه"),
            new Rule("PTF_COMPOUNDS", "پس مانده", "پس‌مانده"),
            new Rule("PTF_COMPOUNDS", "میان وعده", "میان‌وعده"),
            new Rule("PTF_COMPOUNDS", "میان سال", "میانسال"),
            new Rule("PTF_COMPOUNDS", "بین المللی", "بین‌المللی"),
            new Rule("PTF_COMPOUNDS", "بین الملل", "بین‌الملل"),
            new Rule("PTF_COMPOUNDS", "چاره ساز", "چاره‌ساز"),
            new Rule("PTF_COMPOUNDS", "مشکل گشا", "مشکل‌گشا"),
            new Rule("PTF_COMPOUNDS", "گره گشا", "گره‌گشا"),
            new Rule("PTF_COMPOUNDS", "دل سوز", "دلسوز"),
            new Rule("PTF_COMPOUNDS", "دل سوخته", "دلسوخته"),
            new Rule("PTF_COMPOUNDS", "کار بلد", "کاربلد"),
            new Rule("PTF_COMPOUNDS", "کار کشته", "کارکشته"),
            new Rule("PTF_COMPOUNDS", "کار آزموده", "کارآزموده"),
            new Rule("PTF_COMPOUNDS", "راه بلد", "راهبلد"),
            new Rule("PTF_COMPOUNDS", "یاد آوری", "یادآوری"),
            new Rule("PTF_COMPOUNDS", "یاد داشت", "یادداشت"),
            new Rule("PTF_COMPOUNDS", "یاد بود", "یادبود"),
            new Rule("PTF_COMPOUNDS", "گوش زد", "گوشزد"),
            new Rule("PTF_COMPOUNDS", "کم حوصله", "کم‌حوصله"),
            new Rule("PTF_COMPOUNDS", "کم حرف", "کم‌حرف"),
            new Rule("PTF_COMPOUNDS", "کم خواب", "کم‌خواب"),
            new Rule("PTF_COMPOUNDS", "کم سواد", "کم‌سواد"),
            new Rule("PTF_COMPOUNDS", "کم سن", "کم‌سن"),
            new Rule("PTF_COMPOUNDS", "کم کار", "کم‌کار"),
            new Rule("PTF_COMPOUNDS", "کم بها", "کم‌بها"),
            new Rule("PTF_COMPOUNDS", "کم ارزش", "کم‌ارزش"),
            new Rule("PTF_COMPOUNDS", "کم یاب", "کمیاب"),
            new Rule("PTF_COMPOUNDS", "کم نظیر", "کم‌نظیر"),
            new Rule("PTF_COMPOUNDS", "پر حرف", "پرحرف"),
            new Rule("PTF_COMPOUNDS", "پر رو", "پررو"),
            new Rule("PTF_COMPOUNDS", "پر بیننده", "پربیننده"),
            new Rule("PTF_COMPOUNDS", "پر فروش", "پرفروش"),
            new Rule("PTF_COMPOUNDS", "پر طرفدار", "پرطرفدار"),
            new Rule("PTF_COMPOUNDS", "پر هزینه", "پرهزینه"),
            new Rule("PTF_COMPOUNDS", "پر خطر", "پرخطر"),
            new Rule("PTF_COMPOUNDS", "پر سر و صدا", "پرسروصدا"),
            new Rule("PTF_COMPOUNDS", "خوش بین", "خوش‌بین"),
            new Rule("PTF_COMPOUNDS", "خوش قول", "خوش‌قول"),
            new Rule("PTF_COMPOUNDS", "خوش سلیقه", "خوش‌سلیقه"),
            new Rule("PTF_COMPOUNDS", "خوش تیپ", "خوش‌تیپ"),
            new Rule("PTF_COMPOUNDS", "خوش شانس", "خوش‌شانس"),
            new Rule("PTF_COMPOUNDS", "خوش طعم", "خوش‌طعم"),
            new Rule("PTF_COMPOUNDS", "خوش بو", "خوشبو"),
            new Rule("PTF_COMPOUNDS", "بد بین", "بدبین"),
            new Rule("PTF_COMPOUNDS", "بد قول", "بدقول"),
            new Rule("PTF_COMPOUNDS", "بد سلیقه", "بدسلیقه"),
            new Rule("PTF_COMPOUNDS", "بد تیپ", "بدتیپ"),
            new Rule("PTF_COMPOUNDS", "بد شانس", "بدشانس"),
            new Rule("PTF_COMPOUNDS", "بد حال", "بدحال"),
            new Rule("PTF_COMPOUNDS", "بد دهن", "بددهن"),
            new Rule("PTF_COMPOUNDS", "بد زبان", "بدزبان"),
            new Rule("PTF_COMPOUNDS", "بد قدم", "بدقدم"),
            new Rule("PTF_COMPOUNDS", "نا خوشایند", "ناخوشایند"),
            new Rule("PTF_COMPOUNDS", "نا آشنا", "ناآشنا"),
            new Rule("PTF_COMPOUNDS", "نا امید", "ناامید"),
            new Rule("PTF_COMPOUNDS", "نا امن", "ناامن"),
            new Rule("PTF_COMPOUNDS", "نا برابر", "نابرابر"),
            new Rule("PTF_COMPOUNDS", "نا دیده", "نادیده"),
            new Rule("PTF_COMPOUNDS", "نا گفته", "ناگفته"),
            new Rule("PTF_COMPOUNDS", "نا کرده", "ناکرده"),
            new Rule("PTF_COMPOUNDS", "نا تمام", "ناتمام"),
            new Rule("PTF_COMPOUNDS", "نا شناس", "ناشناس"),
            new Rule("PTF_COMPOUNDS", "نا خوانا", "ناخوانا"),
            new Rule("PTF_COMPOUNDS", "نا هماهنگ", "ناهماهنگ"),
            new Rule("PTF_COMPOUNDS", "نا عادلانه", "ناعادلانه"),
            new Rule("PTF_COMPOUNDS", "نا ممکن", "ناممکن"),
            new Rule("PTF_COMPOUNDS", "نا محدود", "نامحدود"),
            new Rule("PTF_COMPOUNDS", "نا مرئی", "نامرئی"),
            new Rule("PTF_COMPOUNDS", "نا مفهوم", "نامفهوم"),
            new Rule("PTF_COMPOUNDS", "نا متعارف", "نامتعارف"),
            new Rule("PTF_COMPOUNDS", "با ادب", "باادب"),
            new Rule("PTF_COMPOUNDS", "با انصاف", "باانصاف"),
            new Rule("PTF_COMPOUNDS", "با وجدان", "باوجدان"),
            new Rule("PTF_COMPOUNDS", "با سلیقه", "باسلیقه"),
            new Rule("PTF_COMPOUNDS", "با کلاس", "باکلاس"),
            new Rule("PTF_COMPOUNDS", "بی کار", "بیکار"),
            new Rule("PTF_COMPOUNDS", "بی چاره", "بیچاره"),
            new Rule("PTF_COMPOUNDS", "بی نوا", "بینوا"),
            new Rule("PTF_COMPOUNDS", "بی کلاس", "بی‌کلاس"),
            new Rule("PTF_COMPOUNDS", "به روز", "به‌روز"),
            new Rule("PTF_COMPOUNDS", "به هنگام", "بهنگام"),
            new Rule("PTF_COMPOUNDS", "به موقع", "بموقع"),
            new Rule("PTF_COMPOUNDS", "به تدریج", "بتدریج"),
            new Rule("PTF_COMPOUNDS", "به مرور", "بمرور"),
            new Rule("PTF_COMPOUNDS", "به زودی", "به‌زودی"),
            new Rule("PTF_COMPOUNDS", "به زحمت", "به‌زحمت"),
            new Rule("PTF_COMPOUNDS", "به سختی", "به‌سختی"),
            new Rule("PTF_COMPOUNDS", "به آسانی", "به‌آسانی"),
            new Rule("PTF_COMPOUNDS", "به راحتی", "به‌راحتی"),
            new Rule("PTF_COMPOUNDS", "به آرامی", "به‌آرامی"),
            new Rule("PTF_COMPOUNDS", "به سرعت", "به‌سرعت"),
            new Rule("PTF_COMPOUNDS", "به کندی", "به‌کندی"),
            new Rule("PTF_COMPOUNDS", "نا گهان", "ناگهان"),
            new Rule("PTF_COMPOUNDS", "هر کس", "هرکس"),
            new Rule("PTF_COMPOUNDS", "هر چیز", "هرچیز"),
            new Rule("PTF_COMPOUNDS", "هر جا", "هرجا"),
            new Rule("PTF_COMPOUNDS", "هر کدام", "هرکدام"),
            new Rule("PTF_COMPOUNDS", "هر وقت", "هروقت"),
            new Rule("PTF_COMPOUNDS", "هر روز", "هرروز"),
            new Rule("PTF_COMPOUNDS", "هر شب", "هرشب"),
            new Rule("PTF_COMPOUNDS", "هر سال", "هرسال"),
            new Rule("PTF_COMPOUNDS", "هر ماه", "هرماه"),
            new Rule("PTF_COMPOUNDS", "هر هفته", "هرهفته"),
            new Rule("PTF_COMPOUNDS", "هیچ کس", "هیچ‌کس"),
            new Rule("PTF_COMPOUNDS", "هیچ چیز", "هیچ‌چیز"),
            new Rule("PTF_COMPOUNDS", "هیچ جا", "هیچ‌جا"),
            new Rule("PTF_COMPOUNDS", "هیچ کدام", "هیچ‌کدام"),
            new Rule("PTF_COMPOUNDS", "هیچ وقت", "هیچ‌وقت"),
            new Rule("PTF_COMPOUNDS", "همین جا", "همین‌جا"),
            new Rule("PTF_COMPOUNDS", "همین طور", "همین‌طور"),
            new Rule("PTF_COMPOUNDS", "همین وقت", "همین‌وقت"),
            new Rule("PTF_COMPOUNDS", "همین الان", "همین‌الان"),
            new Rule("PTF_COMPOUNDS", "همین امروز", "همین‌امروز"),
            new Rule("PTF_COMPOUNDS", "همان جا", "همان‌جا"),
            new Rule("PTF_COMPOUNDS", "همان طور", "همان‌طور"),
            new Rule("PTF_COMPOUNDS", "همان وقت", "همان‌وقت"),
            new Rule("PTF_COMPOUNDS", "آن جا", "آنجا"),
            new Rule("PTF_COMPOUNDS", "این جا", "اینجا"),
            new Rule("PTF_COMPOUNDS", "آن وقت", "آنوقت"),
            new Rule("PTF_COMPOUNDS", "آن روز", "آنروز"),
            new Rule("PTF_COMPOUNDS", "این روزها", "این‌روزها"),
            new Rule("PTF_COMPOUNDS", "آن روزها", "آن‌روزها"),
            new Rule("PTF_COMPOUNDS", "زیر نویس", "زیرنویس"),
            new Rule("PTF_COMPOUNDS", "زیر زمین", "زیرزمین"),
            new Rule("PTF_COMPOUNDS", "زیر مجموعه", "زیرمجموعه"),
            new Rule("PTF_COMPOUNDS", "رو نویس", "رونویس"),
            new Rule("PTF_COMPOUNDS", "گل فروش", "گل‌فروش"),
            new Rule("PTF_COMPOUNDS", "گل خانه", "گلخانه"),
            new Rule("PTF_COMPOUNDS", "ماهی تابه", "ماهیتابه"),
            new Rule("PTF_COMPOUNDS", "آشپز خانه", "آشپزخانه"),
            new Rule("PTF_COMPOUNDS", "اتاق خواب", "اتاق‌خواب"),
            new Rule("PTF_COMPOUNDS", "دست شویی", "دستشویی"),
            new Rule("PTF_COMPOUNDS", "رخت خواب", "رختخواب"),
            new Rule("PTF_COMPOUNDS", "کتاب فروشی", "کتاب‌فروشی"),
            new Rule("PTF_COMPOUNDS", "کتاب خوانی", "کتاب‌خوانی"),
            new Rule("PTF_COMPOUNDS", "سوء استفاده", "سوءاستفاده"),
            new Rule("PTF_COMPOUNDS", "سوء تفاهم", "سوءتفاهم"),
            new Rule("PTF_COMPOUNDS", "سوء نیت", "سوءنیت"),
            new Rule("PTF_COMPOUNDS", "سوء سابقه", "سوءسابقه"),
            new Rule("PTF_COMPOUNDS", "سوء ظن", "سوءظن"),
            new Rule("PTF_COMPOUNDS", "حسن نیت", "حسن‌نیت"),
            new Rule("PTF_COMPOUNDS", "عکس العمل", "عکس‌العمل"),
            new Rule("PTF_COMPOUNDS", "باز خورد", "بازخورد"),
            new Rule("PTF_COMPOUNDS", "باز بینی", "بازبینی"),
            new Rule("PTF_COMPOUNDS", "باز خوانی", "بازخوانی"),
            new Rule("PTF_COMPOUNDS", "پیش کسوت", "پیشکسوت"),
            new Rule("PTF_COMPOUNDS", "سنگ تمام", "سنگ‌تمام"),
            new Rule("PTF_COMPOUNDS", "جان فشانی", "جان‌فشانی"),
            new Rule("PTF_COMPOUNDS", "خون بها", "خون‌بها"),
            new Rule("PTF_COMPOUNDS", "شیر بها", "شیربها"),
            new Rule("PTF_COMPOUNDS", "چشم روشنی", "چشم‌روشنی"),
            new Rule("PTF_COMPOUNDS", "چشم زخم", "چشم‌زخم"),
            new Rule("PTF_COMPOUNDS", "روزنامه نگار", "روزنامه‌نگار"),
        };

        public override string AnalyzerId { get { return "UPSTREAM-PTF-LEXICON"; } }
        public override IssueCategory Category { get { return IssueCategory.WritingStyle; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            NormalizedText normalized = _normalizer.Normalize(text);
            foreach (Rule rule in _rules)
            {
                foreach (Match match in rule.Pattern.Matches(normalized.Value))
                {
                    bool substringRule = rule.Group == "PTF_STEM_FIXES" || rule.Group == "PTF_SUB_FIXES";
                    if (substringRule && IsEmbeddedInNonPersianIdentifier(normalized.Value,
                        match.Index, match.Length))
                        continue;

                    OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                    string original = text.Substring(range.Start, range.Length);
                    string replacement = rule.Group == "PTF_STEM_FIXES" || rule.Group == "PTF_SUB_FIXES"
                        ? match.Value.Replace(rule.Wrong, rule.Correct)
                        : rule.Correct;
                    if (string.Equals(original, replacement, StringComparison.Ordinal))
                        continue;
                    bool stylistic = rule.Group == "PTF_COMPOUNDS" ||
                        rule.Group == "PTF_ATTACHED_FIXES" || rule.Group == "PTF_SUB_FIXES";
                    string ruleId = "UPSTREAM-PTF-" + rule.Group + "-" +
                        Convert.ToBase64String(Encoding.UTF8.GetBytes(rule.Wrong))
                            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
                    yield return new TextIssue
                    {
                        Id = ruleId,
                        RuleId = ruleId,
                        Category = IssueCategory.WritingStyle,
                        Severity = IssueSeverity.Information,
                        Confidence = stylistic ? IssueConfidence.StyleSuggestion : IssueConfidence.Suspicious,
                        StartOffset = range.Start,
                        Length = range.Length,
                        OriginalText = original,
                        Message = stylistic ? "پیشنهاد یکدست‌سازی واژه یا ترکیب" : "احتمال غلط املایی",
                        Explanation = stylistic
                            ? "این پیشنهاد از فهرست Persian Typo Fixer اقتباس شده است؛ برخی صورت‌های پیوسته، جدا یا دارای همزه وابسته به شیوه‌نامه‌اند. پیش از پذیرش، بافت و شیوه‌نامه متن را بررسی کنید."
                            : "این صورت در فهرست غلط‌های رایج Persian Typo Fixer آمده است؛ پیشنهاد فقط برای بازبینی است و به‌صورت خودکار اعمال نمی‌شود.",
                        Suggestions = new[] { new CorrectionSuggestion
                        {
                            Replacement = replacement,
                            Description = "پیشنهاد برگرفته از فهرست متن‌باز؛ نیازمند تأیید کاربر",
                            Score = stylistic ? 0.72 : 0.86
                        }},
                        CanAutoReplace = false
                    };
                }
            }
        }

        private static bool IsEmbeddedInNonPersianIdentifier(string text, int start, int length)
        {
            int end = start + length;
            return HasNonPersianIdentifierContinuation(text, start - 1, -1) ||
                HasNonPersianIdentifierContinuation(text, end, 1);
        }

        private static bool HasNonPersianIdentifierContinuation(string text, int index, int direction)
        {
            // ZWNJ and combining marks can sit between the matched stem and the
            // surrounding token. Look through them before deciding whether the
            // match is attached to a Persian word or embedded in a Latin/numeric ID.
            while (index >= 0 && index < text.Length)
            {
                char value = text[index];
                System.Globalization.UnicodeCategory category =
                    System.Globalization.CharUnicodeInfo.GetUnicodeCategory(value);
                if (value == PersianCharacterUtility.Zwnj ||
                    category == System.Globalization.UnicodeCategory.NonSpacingMark ||
                    category == System.Globalization.UnicodeCategory.SpacingCombiningMark ||
                    category == System.Globalization.UnicodeCategory.EnclosingMark)
                {
                    index += direction;
                    continue;
                }

                if (PersianCharacterUtility.IsPersianLetter(value))
                {
                    index += direction;
                    continue;
                }

                return char.IsLetterOrDigit(value) ||
                    category == System.Globalization.UnicodeCategory.ConnectorPunctuation;
            }
            return false;
        }
    }
}