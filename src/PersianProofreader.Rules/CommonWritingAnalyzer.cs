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
                Rule("WRITE-TYPO-RAAJEB", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])راجب(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "راجع", "در معنی «درباره»، صورت درست «راجع» است."),
                Rule("WRITE-TYPO-AZOGHE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])آزوقه(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "آذوقه", "صورت درست واژه «آذوقه» است."),
                Rule("WRITE-TYPO-SAANIEH", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])سانیه(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "ثانیه", "صورت درست واحد زمان «ثانیه» است."),
                Rule("WRITE-TYPO-GHORBAGHE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])(?:غورباقه|قورباقه)(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "قورباغه", "صورت درست نام این جانور «قورباغه» است."),
                Rule("WRITE-TYPO-MAAZERAT", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])معزرت(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "معذرت", "صورت درست واژه «معذرت» با ذال است."),
                Rule("WRITE-TYPO-ZEHN", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])زهن(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "ذهن", "صورت درست واژه «ذهن» با ذال است."),
                Rule("WRITE-TYPO-LEZAT", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])لزت(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "لذت", "صورت درست واژه «لذت» با ذال است."),
                Rule("WRITE-TYPO-LAZIZ", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])لذیز(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "لذیذ", "صورت درست صفت «لذیذ» با ذال است."),
                Rule("WRITE-TYPO-OTAGH", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])اطاق(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "اتاق", "در فارسی معیار امروز، صورت «اتاق» پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])بمن(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "به من", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])بشما(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "به شما", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])باو(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "به او", "صورت معیار عبارت پیشنهاد می‌شود."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])به\s+منظور(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "برای", "عبارت کوتاه‌تر و روشن‌تر پیشنهاد می‌شود."),
                Rule("GN-JANA-MALAN", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])جانا\s+و\s+مالا(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "از لحاظ جانی و مالی", "در این ساخت، افزودن تنوین عربی به واژه فارسی «جان» قیاسی نادرست است؛ عبارت «از لحاظ جانی و مالی» روشن‌تر است."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])علی\u200C?رغم(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "با وجود", "«با وجود» در فارسی امروز روان‌تر است."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])مورد\s+بررسی\s+قرار\s+گرفت(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])", "بررسی شد", "ساخت معلوم و کوتاه‌تر پیشنهاد می‌شود."),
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