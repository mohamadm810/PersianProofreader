using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Text;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Finds missing ZWNJ before possessive pronoun endings after stems ending in heh.
    /// The stem must be a known dictionary word; suggestions remain review-only.
    /// </summary>
    public sealed class PronounSuffixHalfSpaceAnalyzer : TextAnalyzerBase
    {
        private const string Letters = @"\u0621-\u064A\u067E\u0686\u0698\u06A9\u06AF\u06CC\u06BE\u06C0";
        private const string Suffixes = "ام|ات|اش|ایم|اید|اند|مان|تان|شان";
        private static readonly Regex Attached = new Regex(
            @"(?<![" + Letters + @"\u200C])(?<stem>[" + Letters + @"]{2,}ه)(?<suffix>" + Suffixes + @")(?![" + Letters + @"\u200C])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex Separated = new Regex(
            @"(?<![" + Letters + @"\u200C])(?<stem>[" + Letters + @"]{2,}ه)[ \t]+(?<suffix>" + Suffixes + @")(?![" + Letters + @"\u200C])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly IWordDictionary _dictionary;
        private readonly IPersianTextNormalizer _normalizer;

        public PronounSuffixHalfSpaceAnalyzer(IWordDictionary dictionary)
            : this(dictionary, new DefaultPersianTextNormalizer()) { }

        public PronounSuffixHalfSpaceAnalyzer(IWordDictionary dictionary, IPersianTextNormalizer normalizer)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
        }

        public override string AnalyzerId { get { return "ZWNJ-PRONOUN-SUFFIX"; } }
        public override IssueCategory Category { get { return IssueCategory.HalfSpace; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            NormalizedText normalized = _normalizer.Normalize(text);

            foreach (Match match in Attached.Matches(normalized.Value))
            {
                string stem = match.Groups["stem"].Value;
                if (!_dictionary.Contains(stem)) continue;
                OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                string replacement = stem + "\u200C" + match.Groups["suffix"].Value;
                if (string.Equals(text.Substring(range.Start, range.Length), replacement, StringComparison.Ordinal))
                    continue;
                yield return CreateIssue("ZWNJ-PRONOUN-SUFFIX-ATTACHED", text, range, replacement,
                    "پسوند ضمیر به واژه پایان‌یافته به «ه» چسبیده است");
            }

            foreach (Match match in Separated.Matches(normalized.Value))
            {
                string stem = match.Groups["stem"].Value;
                if (!_dictionary.Contains(stem)) continue;
                OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                string replacement = stem + "\u200C" + match.Groups["suffix"].Value;
                if (string.Equals(text.Substring(range.Start, range.Length), replacement, StringComparison.Ordinal))
                    continue;
                yield return CreateIssue("ZWNJ-PRONOUN-SUFFIX-SEPARATED", text, range, replacement,
                    "پسوند ضمیر با فاصله معمولی جدا شده است");
            }
        }

        private static TextIssue CreateIssue(string id, string source, OriginalTextRange range,
            string replacement, string message)
        {
            string original = source.Substring(range.Start, range.Length);
            string ruleId = id + "-" +
                Convert.ToBase64String(Encoding.UTF8.GetBytes(original))
                    .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return new TextIssue
            {
                Id = ruleId,
                RuleId = ruleId,
                Category = IssueCategory.HalfSpace,
                Severity = IssueSeverity.Information,
                Confidence = IssueConfidence.StyleSuggestion,
                StartOffset = range.Start,
                Length = range.Length,
                OriginalText = original,
                Message = message,
                Explanation = "برای پسوندهای ضمیری پس از واژه پایان‌یافته به «ه»، نیم‌فاصله پیشنهاد می‌شود. تشخیص فقط وقتی انجام می‌شود که پایه واژه در واژه‌نامه وجود داشته باشد؛ بافت جمله و شیوه‌نامه را بررسی کنید.",
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement,
                    Description = "صورت پیشنهادی با نیم‌فاصله؛ نیازمند تأیید کاربر",
                    Score = 0.84
                }},
                CanAutoReplace = false
            };
        }
    }
}