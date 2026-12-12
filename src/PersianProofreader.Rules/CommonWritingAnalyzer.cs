using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class CommonWritingAnalyzer : TextAnalyzerBase
    {
        private sealed class PatternRule
        {
            public string Id;
            public Regex Pattern;
            public string Replacement;
            public string Explanation;
        }

        private readonly IPersianTextNormalizer _normalizer;
        private readonly PatternRule[] _rules;

        public CommonWritingAnalyzer() : this(new DefaultPersianTextNormalizer()) { }

        public CommonWritingAnalyzer(IPersianTextNormalizer normalizer)
        {
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
            _rules = new[]
            {
                Rule("WRITE-TYPO-RAAJEB", @"(?<![\u0600-\u06FF])راجب(?![\u0600-\u06FF])", "راجع", "در معنی «درباره»، صورت درست «راجع» است."),
                Rule("WRITE-TYPO-AZOGHE", @"(?<![\u0600-\u06FF])آزوقه(?![\u0600-\u06FF])", "آذوقه", "صورت درست واژه «آذوقه» است."),
                Rule("WRITE-TYPO-SAANIEH", @"(?<![\u0600-\u06FF])سانیه(?![\u0600-\u06FF])", "ثانیه", "صورت درست واحد زمان «ثانیه» است."),
                Rule("WRITE-TYPO-GHORBAGHE", @"(?<![\u0600-\u06FF])(?:غورباقه|قورباقه)(?![\u0600-\u06FF])", "قورباغه", "صورت درست نام این جانور «قورباغه» است."),
                Rule("WRITE-TYPO-MAAZERAT", @"(?<![\u0600-\u06FF])معزرت(?![\u0600-\u06FF])", "معذرت", "صورت درست واژه «معذرت» با ذال است."),
                Rule("WRITE-TYPO-ZEHN", @"(?<![\u0600-\u06FF])زهن(?![\u0600-\u06FF])", "ذهن", "صورت درست واژه «ذهن» با ذال است."),
                Rule("WRITE-TYPO-LEZAT", @"(?<![\u0600-\u06FF])لزت(?![\u0600-\u06FF])", "لذت", "صورت درست واژه «لذت» با ذال است."),
                Rule("WRITE-TYPO-LAZIZ", @"(?<![\u0600-\u06FF])لذیز(?![\u0600-\u06FF])", "لذیذ", "صورت درست صفت «لذیذ» با ذال است."),
                Rule("WRITE-TYPO-OTAGH", @"(?<![\u0600-\u06FF])اطاق(?![\u0600-\u06FF])", "اتاق", "در فارسی معیار امروز، صورت «اتاق» پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])بمن(?![\u0600-\u06FF])", "به من", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])بشما(?![\u0600-\u06FF])", "به شما", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])باو(?![\u0600-\u06FF])", "به او", "صورت معیار عبارت پیشنهاد می‌شود."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])به\s+منظور(?![\u0600-\u06FF])", "برای", "عبارت کوتاه‌تر و روشن‌تر پیشنهاد می‌شود."),
                Rule("GN-JANA-MALAN", @"(?<![\u0600-\u06FF])جانا\s+و\s+مالا(?![\u0600-\u06FF])", "از لحاظ جانی و مالی", "در این ساخت، افزودن تنوین عربی به واژه فارسی «جان» قیاسی نادرست است؛ عبارت «از لحاظ جانی و مالی» روشن‌تر است."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])علی\u200C?رغم(?![\u0600-\u06FF])", "با وجود", "«با وجود» در فارسی امروز روان‌تر است."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])مورد\s+بررسی\s+قرار\s+گرفت(?![\u0600-\u06FF])", "بررسی شد", "ساخت معلوم و کوتاه‌تر پیشنهاد می‌شود."),
            };
        }

        public override string AnalyzerId { get { return "WRITE"; } }
        public override IssueCategory Category { get { return IssueCategory.WritingStyle; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            NormalizedText normalized = _normalizer.Normalize(text);
            foreach (PatternRule rule in _rules)
            {
                foreach (Match match in rule.Pattern.Matches(normalized.Value))
                {
                    OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                    string original = text.Substring(range.Start, range.Length);
                    yield return new TextIssue
                    {
                        Id = rule.Id, RuleId = rule.Id, Category = IssueCategory.WritingStyle,
                        Severity = IssueSeverity.Information, Confidence = IssueConfidence.StyleSuggestion,
                        StartOffset = range.Start, Length = range.Length, OriginalText = original,
                        Message = "پیشنهاد بهبود نگارش", Explanation = rule.Explanation,
                        Suggestions = new[] { new CorrectionSuggestion
                        {
                            Replacement = rule.Replacement, Description = "پیشنهاد نگارشی", Score = 0.9
                        }},
                        CanAutoReplace = false
                    };
                }
            }
        }

        private static PatternRule Rule(string id, string pattern, string replacement, string explanation)
        {
            return new PatternRule
            {
                Id = id, Pattern = new Regex(pattern, RegexOptions.Compiled),
                Replacement = replacement, Explanation = explanation
            };
        }
    }
}