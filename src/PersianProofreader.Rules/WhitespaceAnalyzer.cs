using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class WhitespaceAnalyzer : TextAnalyzerBase
    {
        private static readonly Regex Protected = new Regex(
            @"(?:https?://|ftp://|www\.)[^\s]+|[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}|[A-Za-z]:\\[^\s]+|[A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)+|[A-Za-z0-9_]+[_][A-Za-z0-9_]+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public override string AnalyzerId { get { return "SPACE"; } }
        public override IssueCategory Category { get { return IssueCategory.Whitespace; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var protectedRanges = Protected.Matches(text).Cast<Match>()
                .Select(m => Tuple.Create(m.Index, m.Index + m.Length)).ToArray();

            foreach (Match m in Regex.Matches(text, @" {2,}"))
            {
                if (IsLineIndentation(text, m.Index) || IsSpecialSpacingRun(text, m.Index, m.Length) || Overlaps(protectedRanges, m.Index, m.Index + m.Length)) continue;
                yield return Create("SPACE-MULTIPLE", text, m.Index, m.Length, "فاصله‌های متوالی",
                    "بین واژه‌ها معمولاً یک فاصله کافی است.", " ", IssueConfidence.ProbableError);
            }

            foreach (Match m in Regex.Matches(text, @"[ \t]+(?=[،؛,:;.!?؟])"))
            {
                if (Overlaps(protectedRanges, m.Index, m.Index + m.Length)) continue;
                yield return Create("SPACE-BEFORE-PUNCTUATION", text, m.Index, m.Length,
                    "فاصله پیش از نشانه‌گذاری", "پیش از نشانه‌گذاری فاصله قرار نمی‌گیرد.",
                    string.Empty, IssueConfidence.ProbableError);
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (!IsPunctuation(text[i]) || i + 1 >= text.Length) continue;
                char next = text[i + 1];
                if (char.IsWhiteSpace(next) || IsClosing(text[i + 1]) || IsPunctuation(next)) continue;
                if (IsDecimalPoint(text, i) || Overlaps(protectedRanges, i, i + 1)) continue;
                if (!PersianCharacterUtility.IsPersianContext(text, i)) continue;
                yield return Create("SPACE-AFTER-PUNCTUATION", text, i + 1, 0,
                    "نبود فاصله پس از نشانه‌گذاری", "پس از نشانه‌گذاری و پیش از واژه بعدی فاصله لازم است.",
                    " ", IssueConfidence.ProbableError);
            }

            foreach (Match m in Regex.Matches(text, @"[\(\[\{«“‘][ \t]+(?=[^\r\n])"))
            {
                int start = m.Index + 1;
                int length = m.Length - 1;
                if (Overlaps(protectedRanges, m.Index, m.Index + m.Length)) continue;
                yield return Create("SPACE-AFTER-OPENING-BRACKET", text, start, length,
                    "فاصله پس از پرانتز باز", "پس از پرانتز باز فاصله اضافی قرار نمی‌گیرد.",
                    string.Empty, IssueConfidence.ProbableError);
            }

            foreach (Match m in Regex.Matches(text, @"[ \t]+[\)\]\}»”’]"))
            {
                int length = m.Length - 1;
                if (Overlaps(protectedRanges, m.Index, m.Index + m.Length)) continue;
                yield return Create("SPACE-BEFORE-CLOSING-BRACKET", text, m.Index, length,
                    "فاصله پیش از پرانتز بسته", "پیش از پرانتز بسته فاصله اضافی قرار نمی‌گیرد.",
                    string.Empty, IssueConfidence.ProbableError);
            }

            foreach (Match m in Regex.Matches(text, @"[ \t]+(?=\r?$)", RegexOptions.Multiline))
            {
                if (IsLineIndentation(text, m.Index) || Overlaps(protectedRanges, m.Index, m.Index + m.Length)) continue;
                yield return Create("SPACE-TRAILING-LINE", text, m.Index, m.Length,
                    "فاصله انتهای سطر", "فاصله انتهای سطر ضرورتی ندارد.",
                    string.Empty, IssueConfidence.ProbableError);
            }
        }

        private static TextIssue Create(string id, string source, int start, int length,
            string message, string explanation, string replacement, IssueConfidence confidence)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.Whitespace,
                Severity = IssueSeverity.Warning, Confidence = confidence,
                StartOffset = start, Length = length,
                OriginalText = source.Substring(start, length),
                Message = message, Explanation = explanation,
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement,
                    Description = replacement.Length == 0 ? "حذف فاصله" : replacement == " " ? "افزودن یک فاصله" : "اصلاح فاصله",
                    Score = 1.0
                }},
                CanAutoReplace = false
            };
        }


        private static bool IsSpecialSpacingRun(string text, int start, int length)
        {
            int after = start + length;
            if (after >= text.Length || text[after] == '\r' || text[after] == '\n' ||
                IsPunctuation(text[after]) || IsClosing(text[after])) return true;
            if (start > 0 && "([<{«“‘".IndexOf(text[start - 1]) >= 0) return true;
            return false;
        }

        private static bool IsLineIndentation(string text, int index)
        {
            int lineStart = index;
            while (lineStart > 0 && text[lineStart - 1] != '\r' && text[lineStart - 1] != '\n') lineStart--;
            for (int i = lineStart; i < index; i++) if (!char.IsWhiteSpace(text[i])) return false;
            return true;
        }

        private static bool Overlaps(Tuple<int, int>[] ranges, int start, int end)
        {
            return ranges.Any(r => start < r.Item2 && end > r.Item1);
        }

        private static bool IsPunctuation(char c)
        {
            return "،؛,:;.!?؟".IndexOf(c) >= 0;
        }

        private static bool IsClosing(char c) { return ")]}»”’".IndexOf(c) >= 0; }
        private static bool IsDecimalPoint(string text, int index)
        {
            return (text[index] == '.' || text[index] == ',') && index > 0 && index + 1 < text.Length &&
                   char.IsDigit(text[index - 1]) && char.IsDigit(text[index + 1]);
        }
    }
}
