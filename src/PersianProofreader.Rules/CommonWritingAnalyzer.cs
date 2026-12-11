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
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])بمن(?![\u0600-\u06FF])", "به من", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])بشما(?![\u0600-\u06FF])", "به شما", "صورت جدا‌نویسی معیار پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])باو(?![\u0600-\u06FF])", "به او", "صورت معیار عبارت پیشنهاد می‌شود."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])می\u200C?باشد(?![\u0600-\u06FF])", "است", "«است» ساده‌تر و روان‌تر است."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])می\u200C?بایست(?![\u0600-\u06FF])", "باید", "«باید» صورت موجزتر عبارت است."),
                Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])بعضا(?![\u0600-\u06FF])", "گاهی", "در این کاربرد «گاهی» روشن‌تر است."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])در\s+رابطه\s+با(?![\u0600-\u06FF])", "درباره", "عبارت کوتاه‌تر و روشن‌تر پیشنهاد می‌شود."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])به\s+منظور(?![\u0600-\u06FF])", "برای", "عبارت کوتاه‌تر و روشن‌تر پیشنهاد می‌شود."),
                                Rule("GN-JANA-MALAN", @"(?<![\u0600-\u06FF])جاناً\s+و\s+مالاً(?![\u0600-\u06FF])", "از لحاظ جانی و مالی", "در این ساخت، افزودن تنوین عربی به واژه فارسی «جان» قیاسی نادرست است؛ عبارت «از لحاظ جانی و مالی» روشن‌تر است."),
Rule("WRITE-COMMON-MISTAKE", @"(?<![\u0600-\u06FF])علی\u200C?رغم(?![\u0600-\u06FF])", "با وجود", "«با وجود» در فارسی امروز روان‌تر است."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])به\s+وسیله(?![\u0600-\u06FF])", "با", "صورت کوتاه‌تر پیشنهاد می‌شود."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])مورد\s+بررسی\s+قرار\s+گرفت(?![\u0600-\u06FF])", "بررسی شد", "ساخت معلوم و کوتاه‌تر پیشنهاد می‌شود."),
                Rule("WRITE-WORDY-PHRASE", @"(?<![\u0600-\u06FF])مورد\s+استفاده\s+قرار\s+گرفت(?![\u0600-\u06FF])", "استفاده شد", "ساخت کوتاه‌تر پیشنهاد می‌شود.")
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