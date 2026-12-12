using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class RepeatedWordAnalyzer : TextAnalyzerBase
    {
        private const string PersianLetters = @"\u0621-\u064A\u067E\u0686\u0698\u06A9\u06AF\u06CC\u06BE\u06C0";
        private const string TokenContinuation = @"\p{L}\p{M}\p{N}\p{Pc}\u200C";
        private static readonly Regex Repeated = new Regex(
            @"(?<![" + TokenContinuation + @"])(?=(?<pair>(?<first>(?:[" + PersianLetters + @"]\p{M}*)+) (?<second>(?:[" + PersianLetters + @"]\p{M}*)+))(?![" + TokenContinuation + @"]))",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        private static readonly string[] Intentional = { "آرام", "یواش", "کم", "خیلی", "بسیار", "تند", "سریع", "آهسته", "یکی", "نه", "بله", "آره", "دسته", "گروه", "تکه", "قطره", "دانه", "قدم", "لحظه", "پاره", "ریز", "ذره", "بار", "روز", "شب", "سال", "ساعت" };

        public override string AnalyzerId { get { return "WORD-ACCIDENTAL-REPETITION"; } }
        public override IssueCategory Category { get { return IssueCategory.Repetition; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            foreach (Match m in Repeated.Matches(text))
            {
                string first = m.Groups["first"].Value;
                string second = m.Groups["second"].Value;
                if (!string.Equals(first, second, StringComparison.Ordinal)) continue;
                if (IsIntentional(first)) continue;
                yield return new TextIssue
                {
                    Id = RuleId, RuleId = RuleId, Category = IssueCategory.Repetition,
                    Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                    StartOffset = m.Groups["pair"].Index, Length = m.Groups["pair"].Length, OriginalText = m.Groups["pair"].Value,
                    Message = "تکرار واژه؛ نیازمند بررسی بافت", Explanation = "تکرار واژه ممکن است سهوی باشد، اما در فارسی برای تأکید، توزیع یا بیان تدریجی نیز به‌کار می‌رود؛ حذف آن را فقط پس از بررسی جمله انجام دهید.",
                    Suggestions = new[] { new CorrectionSuggestion
                    {
                        Replacement = first, Description = "فقط اگر تکرار سهوی است، یکی را حذف کنید", Score = 0.5
                    }},
                    CanAutoReplace = false
                };
            }
        }

        private static bool IsIntentional(string word)
        {
            string normalized = Normalizer.Normalize(word).Value;
            foreach (string value in Intentional)
                if (string.Equals(normalized, value, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}