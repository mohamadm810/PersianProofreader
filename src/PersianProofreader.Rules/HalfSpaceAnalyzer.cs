using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class HalfSpaceAnalyzer : TextAnalyzerBase
    {
        private static readonly Regex Prefix = new Regex(@"(?<![\u0600-\u06FF])(?<prefix>نمی|می)(?<stem>[\u0600-\u06FF]{1,})(?![\u0600-\u06FF])", RegexOptions.Compiled);
        private static readonly Regex Plural = new Regex(@"(?<![\u0600-\u06FF])(?<stem>[\u0600-\u06FF]{2,})(?<suffix>های|ها)(?![\u0600-\u06FF])", RegexOptions.Compiled);
        private static readonly Regex Comparative = new Regex(@"(?<![\u0600-\u06FF])(?<stem>[\u0600-\u06FF]{2,})(?<suffix>ترین|تر)(?![\u0600-\u06FF])", RegexOptions.Compiled);
        private static readonly Regex Duplicate = new Regex(@"\u200C{2,}", RegexOptions.Compiled);
        private static readonly Regex Around = new Regex(@"[ \t]*\u200C[ \t]*", RegexOptions.Compiled);
        private static readonly string[] ProtectedWords = { "دکتر", "مهندس", "آقای", "خانم", "شهر", "کشور" };
        // Lexical exceptions: these are independent Persian words beginning with
        // the letters "می", not verbs carrying the productive prefix.
        private static readonly System.Collections.Generic.HashSet<string> MiPrefixExceptions =
            new System.Collections.Generic.HashSet<string>(new[]
            {
                "میز", "میزها", "میزبان", "میزبانی", "میزبانان",
                "میوه", "میوه‌ها", "میوههای", "میوه‌فروش",
                "میدان", "میدان‌ها", "میدانی", "میدانچه",
                "میزان", "میزان‌ها", "میزانسن",
                "میهن", "میهنی", "میهن‌پرست",
                "میل", "میله", "میله‌ها", "میلاد", "میلادی", "میلگرد", "میلی", "میلیون", "میلیارد",
                "میکروب", "میکروبی", "میکروسکوپ", "میکروفون", "میکرو", "میکرون",
                "میگرن", "مینا", "مینایی", "میناگری", "میکده", "میمون", "میخ", "میخ‌ها",
                "میان", "میانه", "میانی", "میانگین", "میانبر", "میانجی", "میانجیگری",
                "میعاد", "میعادگاه", "میراث", "میراثی", "میرزا", "میرا"
            }, StringComparer.Ordinal);

        public override string AnalyzerId { get { return "ZWNJ"; } }
        public override IssueCategory Category { get { return IssueCategory.HalfSpace; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            foreach (Match m in Prefix.Matches(text))
            {
                string prefix = m.Groups["prefix"].Value;
                string stem = m.Groups["stem"].Value;
                if (stem.Length < 1 || IsProtected(stem) || (prefix == "می" && MiPrefixExceptions.Contains(m.Value))) continue;
                string id = prefix == "می" ? "ZWNJ-MISSING-MI-PREFIX" : "ZWNJ-MISSING-NEMI-PREFIX";
                yield return CreatePrefixReview(id, m.Index, m.Length, m.Value,
                    prefix + "\u200C" + stem);
            }

            foreach (Match m in Plural.Matches(text))
            {
                string stem = m.Groups["stem"].Value;
                string suffix = m.Groups["suffix"].Value;
                if (stem.Length < 2 || IsProtected(stem) ||
                    !NeedsZwnjBeforeSuffix(stem)) continue;
                string id = suffix == "های" ? "ZWNJ-MISSING-PLURAL-HAYE" : "ZWNJ-MISSING-PLURAL-HA";
                yield return CreatePluralPreference(id, m.Index, m.Length, m.Value,
                    stem + "\u200C" + suffix);
            }

            foreach (Match m in Comparative.Matches(text))
            {
                string stem = m.Groups["stem"].Value;
                string suffix = m.Groups["suffix"].Value;
                if (stem.Length < 2 || IsProtected(stem) || IsComparativeException(stem + suffix) ||
                    !NeedsZwnjBeforeSuffix(stem)) continue;
                string id = suffix == "ترین" ? "ZWNJ-MISSING-SUFFIX-TARIN" : "ZWNJ-MISSING-SUFFIX-TAR";
                yield return Create(id, text, m.Index, m.Length, m.Value,
                    stem + "\u200C" + suffix, "نیم‌فاصله پیش از پسوند صفت جا افتاده است.");
            }

            foreach (Match m in Duplicate.Matches(text))
                yield return Create("ZWNJ-DUPLICATE", text, m.Index, m.Length, m.Value,
                    "\u200C", "نیم‌فاصله تکراری است.");

            foreach (Match m in Around.Matches(text))
            {
                if (m.Value.IndexOf('\u200C') < 0 || m.Value.Length == 1) continue;
                yield return Create("SPACE-AROUND-ZWNJ", text, m.Index, m.Length, m.Value,
                    "\u200C", "در اطراف نیم‌فاصله نباید فاصله معمولی باشد.");
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '\u200C') continue;
                if (i > 0 && text[i - 1] == '\u200C' || i + 1 < text.Length && text[i + 1] == '\u200C') continue;
                bool leftPersian = i > 0 && IsPersian(text[i - 1]);
                bool rightPersian = i + 1 < text.Length && IsPersian(text[i + 1]);
                if (leftPersian && rightPersian) continue;
                if (i > 0 && char.IsWhiteSpace(text[i - 1]) || i + 1 < text.Length && char.IsWhiteSpace(text[i + 1])) continue;
                int start = i;
                int end = i + 1;
                while (start > 0 && IsPersian(text[start - 1])) start--;
                while (end < text.Length && IsPersian(text[end])) end++;
                yield return Create("ZWNJ-EXTRA", text, start, end - start, text.Substring(start, end - start),
                    text.Substring(start, end - start).Replace("\u200C", string.Empty),
                    "نیم‌فاصله در جایگاه نامناسب به‌کار رفته است.");
            }
        }

        private static TextIssue CreatePrefixReview(string id, int start, int length,
            string original, string replacement)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.HalfSpace,
                Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                StartOffset = start, Length = length, OriginalText = original,
                Message = "جایگاه نیم‌فاصله نیازمند بررسی است",
                Explanation = "این الگو معمولاً پیشوند فعل «می/نمی» است، اما واژه‌های مستقل و نام‌های خاص نیز ممکن است با همین حروف آغاز شوند؛ پیشنهاد را فقط پس از بررسی بافت بپذیرید.",
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement, Description = "پیشنهاد نیم‌فاصله پس از پیشوند", Score = 0.8
                }},
                CanAutoReplace = false
            };
        }

        private static TextIssue CreatePluralPreference(string id, int start, int length,
            string original, string replacement)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.HalfSpace,
                Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                StartOffset = start, Length = length, OriginalText = original,
                Message = "صورت جدانویسی‌شده ترجیح دارد",
                Explanation = "طبق دستور خط فارسی، نشانۀ جمع «ها» در بسیاری از واژه‌ها می‌تواند پیوسته یا جدا نوشته شود؛ جدانویسی برای یکدستی و پردازش متن ترجیح دارد، اما صورت پیوسته به‌تنهایی خطای قطعی نیست.",
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement, Description = "صورت ترجیحی با نیم‌فاصله", Score = 0.8
                }},
                CanAutoReplace = false
            };
        }

        private static TextIssue Create(string id, string source, int start, int length, string original,
            string replacement, string explanation)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.HalfSpace,
                Severity = IssueSeverity.Warning, Confidence = IssueConfidence.ProbableError,
                StartOffset = start, Length = length, OriginalText = original,
                Message = "نیازمند اصلاح نیم‌فاصله", Explanation = explanation,
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement, Description = "اصلاح نیم‌فاصله", Score = 1.0
                }},
                CanAutoReplace = true
            };
        }


        // Based on APLL Dastour-e Khat (1402), p. 40: -تر/-ترین may be
        // written attached after non-joining letters; use ZWNJ only when
        // the preceding Persian letter joins to the following character.
        private static bool IsComparativeException(string word)
        {
            switch (word)
            {
                case "بهتر": case "بهترین":
                case "بیشتر": case "بیشترین":
                case "کمتر": case "کمترین":
                case "مهتر": case "مهترین":
                case "کهتر": case "کهترین":
                    return true;
                default:
                    return false;
            }
        }

        private static bool NeedsZwnjBeforeSuffix(string stem)
        {
            if (string.IsNullOrEmpty(stem)) return false;
            // After non-joining letters the natural glyph gap is sufficient.
            char last = stem[stem.Length - 1];
            return "ادذرزژوآ".IndexOf(last) < 0;
        }

        private static bool IsProtected(string value)
        {
            foreach (string item in ProtectedWords)
                if (string.Equals(item, value, StringComparison.Ordinal)) return true;
            return false;
        }

        private static bool IsPersian(char c) { return PersianCharacterUtility.IsPersianLetter(c); }
    }
}