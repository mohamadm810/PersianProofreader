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
    /// Suggests ZWNJ for می/نمی only when the following verb form is present
    /// in the active dictionary and the attached token itself is not a known word.
    /// </summary>
    public sealed class VerbPrefixHalfSpaceAnalyzer : TextAnalyzerBase
    {
        private const string Letters = @"\u0621-\u064A\u067E\u0686\u0698\u06A9\u06AF\u06CC\u06BE\u06C0";
        private static readonly Regex Attached = new Regex(
            @"(?<![" + Letters + @"\u200C])(?<prefix>نمی|می)(?<stem>[" + Letters + @"]{3,})(?![" + Letters + @"\u200C])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex Separated = new Regex(
            @"(?<![" + Letters + @"\u200C])(?<prefix>نمی|می)[ \t]+(?<stem>[" + Letters + @"]{3,})(?![" + Letters + @"\u200C])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        // These are independent lexical words from Persian Typo Fixer's MIT-licensed list.
        // Prefixes of listed words are protected too, preventing partial tokens like "مید" from being split.
        private static readonly HashSet<string> AttachedLexicalExceptions =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "میز", "میزان", "میرزا", "میدان", "مینا", "مینو", "میوه",
                "میان", "میانگین", "میانی", "میهن", "میکده", "میخانه",
                "میل", "میلیون", "میلیارد", "مین", "میخ", "میخک",
                "میگو", "میمون", "میکروب", "میکروفون", "میکروسکوپ",
                "مینیمم", "میثم", "میثاق", "میعاد", "میقات",
                "میر", "میراث", "میزبان", "میزگرد", "میش", "میک",
                "مینوش", "میناگری", "نمین"
            };

        private readonly IWordDictionary _dictionary;
        private readonly IPersianTextNormalizer _normalizer;

        public VerbPrefixHalfSpaceAnalyzer(IWordDictionary dictionary)
            : this(dictionary, new DefaultPersianTextNormalizer()) { }

        public VerbPrefixHalfSpaceAnalyzer(IWordDictionary dictionary, IPersianTextNormalizer normalizer)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
        }

        public override string AnalyzerId { get { return "ZWNJ-VERBAL-PREFIX"; } }
        public override IssueCategory Category { get { return IssueCategory.HalfSpace; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            NormalizedText normalized = _normalizer.Normalize(text);

            foreach (Match match in Attached.Matches(normalized.Value))
            {
                string whole = match.Value;
                string prefix = match.Groups["prefix"].Value;
                string stem = match.Groups["stem"].Value;
                if (IsLexicalException(whole) || _dictionary.Contains(whole) || !_dictionary.Contains(stem))
                    continue;

                OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                string replacement = prefix + "\u200C" + stem;
                if (string.Equals(text.Substring(range.Start, range.Length), replacement, StringComparison.Ordinal))
                    continue;
                yield return CreateIssue("ZWNJ-VERBAL-PREFIX-ATTACHED", text, range,
                    replacement, "پیشوند فعلی به واژه چسبیده است");
            }

            foreach (Match match in Separated.Matches(normalized.Value))
            {
                string prefix = match.Groups["prefix"].Value;
                string stem = match.Groups["stem"].Value;
                if (IsLexicalException(stem) || !_dictionary.Contains(stem)) continue;

                OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                string replacement = prefix + "\u200C" + stem;
                if (string.Equals(text.Substring(range.Start, range.Length), replacement, StringComparison.Ordinal))
                    continue;
                yield return CreateIssue("ZWNJ-VERBAL-PREFIX-SEPARATED", text, range,
                    replacement, "پیشوند فعلی با فاصله معمولی جدا شده است");
            }
        }

        private bool IsLexicalException(string word)
        {
            foreach (string exception in AttachedLexicalExceptions)
                if (string.Equals(word, exception, StringComparison.Ordinal) ||
                    exception.StartsWith(word, StringComparison.Ordinal))
                    return true;
            return false;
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
                Confidence = IssueConfidence.Suspicious,
                StartOffset = range.Start,
                Length = range.Length,
                OriginalText = original,
                Message = message,
                Explanation = "این پیشنهاد فقط وقتی ساخته می‌شود که صورت پایه در واژه‌نامه فعال وجود داشته باشد و صورت چسبیده به‌عنوان واژه مستقل شناخته نشود. نام‌ها و واژه‌های مستقل شناخته‌شده محافظت می‌شوند؛ به‌دلیل امکان ابهام معنایی، پیشنهاد را با جمله بررسی کنید.",
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement,
                    Description = "صورت معیار با نیم‌فاصله؛ نیازمند تأیید کاربر",
                    Score = 0.88
                }},
                CanAutoReplace = false
            };
        }
    }
}