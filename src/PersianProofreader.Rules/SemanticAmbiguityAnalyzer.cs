using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Review-only warnings for Persian homophone and near-homophone mistakes.
    /// No rule in this analyzer may silently rewrite user text.
    /// Selected examples are based on the MIT-licensed Persian Typo Fixer word list.
    /// </summary>
    public sealed class SemanticAmbiguityAnalyzer : TextAnalyzerBase
    {
        private sealed class Rule
        {
            public string Id;
            public Regex Pattern;
            public string Replacement;
            public string Explanation;
        }

        private const string PersianLetter = @"\u0621-\u064A\u067E\u0686\u0698\u06A9\u06AF\u06CC\u06BE\u06C0";
        private static readonly string LeftBoundary = @"(?<![" + PersianLetter + @"])";
        private static readonly string RightBoundary = @"(?![" + PersianLetter + @"])";
        private readonly Rule[] _rules;

        public SemanticAmbiguityAnalyzer()
        {
            _rules = new[]
            {
                Make("SEM-BAZAR-BAZAR", LeftBoundary + @"بزارم" + RightBoundary, "بذارم",
                    "«بزارم» ممکن است با «بذارم» به معنی اجازه‌دادن یا قرار دادن اشتباه شده باشد؛ معنی جمله را بررسی کنید."),
                Make("SEM-BAZAR-BAZAR", LeftBoundary + @"بزاریم" + RightBoundary, "بذاریم",
                    "«بزاریم» ممکن است با «بذاریم» اشتباه شده باشد؛ صورت درست به معنی موردنظر جمله بستگی دارد."),
                Make("SEM-BAZAR-BAZAR", LeftBoundary + @"بزارید" + RightBoundary, "بذارید",
                    "«بزارید» ممکن است با «بذارید» اشتباه شده باشد؛ صورت درست به معنی موردنظر جمله بستگی دارد."),
                Make("SEM-BAZAR-BAZAR", LeftBoundary + @"بزار" + RightBoundary, "بذار",
                    "«بزار» معمولاً صورت نادرست محاوره‌ای «بذار» است؛ پیش از اصلاح، معنی جمله را بررسی کنید."),

                Make("SEM-HAYAT-HAYAT", LeftBoundary + @"حیات\s+خلوت" + RightBoundary, "حیاط خلوت",
                    "اگر منظور فضای باز داخل یا کنار ساختمان است، «حیاط خلوت» درست است؛ «حیات» به معنی زندگی است."),
                Make("SEM-HAYAT-HAYAT", LeftBoundary + @"حیات\s+خانه" + RightBoundary, "حیاط خانه",
                    "اگر منظور محوطه خانه است، «حیاط خانه» درست است؛ «حیات» به معنی زندگی است."),
                Make("SEM-HAYAT-AMBIGUOUS", LeftBoundary + @"حیات" + RightBoundary, "حیاط؟",
                    "«حیات» و «حیاط» هر دو واژه‌های درست اما با معنی متفاوت‌اند؛ فقط با توجه به بافت جمله انتخاب کنید."),

                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"نمازگذار" + RightBoundary, "نمازگزار",
                    "برای کسی که نماز به‌جا می‌آورد، صورت درست «نمازگزار» از ریشه گزاردن است."),
                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"نمازگذاران" + RightBoundary, "نمازگزاران",
                    "صورت جمع درست «نمازگزاران» است."),
                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"خدمتگذار" + RightBoundary, "خدمتگزار",
                    "صورت درست «خدمتگزار» از ریشه گزاردن است."),
                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"خوابگذار" + RightBoundary, "خوابگزار",
                    "در ترکیب «خوابگزار»، صورت دارای «گزار» پیشنهاد می‌شود؛ کاربرد را با بافت بررسی کنید."),
                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"سپاسگذار" + RightBoundary, "سپاسگزار",
                    "صورت درست «سپاسگزار» از ریشه گزاردن است."),
                Make("SEM-GOZAR-GOZAR", LeftBoundary + @"شکرگذار" + RightBoundary, "شکرگزار",
                    "صورت درست «شکرگزار» از ریشه گزاردن است."),

                Make("SEM-HOWL-HOWL", LeftBoundary + @"حول\s+(شدم|شد|شده)" + RightBoundary, "هول $1",
                    "اگر منظور ترس یا دستپاچگی است، «هول» درست است؛ «حول» به معنی پیرامون است."),
                Make("SEM-HOWL-HOWL", LeftBoundary + @"هول\s+محور" + RightBoundary, "حول محور",
                    "در معنی «پیرامون محور»، صورت درست «حول محور» است."),
                Make("SEM-HAL-HAL", LeftBoundary + @"حل\s+(دادن|داد)" + RightBoundary, "هل $1",
                    "اگر منظور راندن یا فشار دادن است، «هل دادن» درست است؛ «حل» به معنی گشودن مسئله است."),

                Make("SEM-GHARIB-GHARIB", LeftBoundary + @"غریب‌الوقوع" + RightBoundary, "قریب‌الوقوع",
                    "در معنی «نزدیک به وقوع»، صورت درست «قریب‌الوقوع» است."),
                Make("SEM-KHASTAN-KHASTAN", LeftBoundary + @"می‌خاست" + RightBoundary, "می‌خواست",
                    "«خاستن» به معنی برخاستن و «خواستن» به معنی اراده کردن است؛ معنی جمله را بررسی کنید."),
                Make("SEM-KHASTEGAR-KHASTEGAR", LeftBoundary + @"خاستگار" + RightBoundary, "خواستگار",
                    "صورت درست این واژه «خواستگار» است.")
            };
        }

        public override string AnalyzerId { get { return "SEMANTIC-AMBIGUITY"; } }
        public override IssueCategory Category { get { return IssueCategory.SuspiciousStructure; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            foreach (Rule rule in _rules)
            {
                foreach (Match match in rule.Pattern.Matches(text))
                {
                    string replacement = match.Result(rule.Replacement);
                    yield return new TextIssue
                    {
                        Id = rule.Id,
                        RuleId = rule.Id,
                        Category = IssueCategory.SuspiciousStructure,
                        Severity = IssueSeverity.Information,
                        Confidence = IssueConfidence.Suspicious,
                        StartOffset = match.Index,
                        Length = match.Length,
                        OriginalText = match.Value,
                        Message = "احتمال اشتباه معنایی",
                        Explanation = rule.Explanation,
                        Suggestions = new[]
                        {
                            new CorrectionSuggestion
                            {
                                Replacement = replacement,
                                Description = "پس از بررسی معنی جمله انتخاب کنید",
                                Score = 0.75
                            }
                        },
                        CanAutoReplace = false
                    };
                }
            }
        }

        private static Rule Make(string id, string pattern, string replacement, string explanation)
        {
            return new Rule
            {
                Id = id,
                Pattern = new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant),
                Replacement = replacement,
                Explanation = explanation
            };
        }
    }
}