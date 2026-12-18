using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class SentenceStructureAnalyzer : TextAnalyzerBase
    {
        private const int LongSentenceWordThreshold = 40;
        private static readonly Regex Words = new Regex(@"[\u0621-\u063A\u0641-\u064A\u066E-\u06D3\u06FA-\u06FC]+(?:\u200C[\u0621-\u063A\u0641-\u064A\u066E-\u06D3\u06FA-\u06FC]+)*", RegexOptions.Compiled);
        private static readonly Regex RepeatedConjunction = new Regex(
            @"(?<![\u0600-\u06FF])و\s+و(?![\u0600-\u06FF])", RegexOptions.Compiled);

        public override string AnalyzerId { get { return "STRUCT"; } }
        public override IssueCategory Category { get { return IssueCategory.SuspiciousStructure; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));

            foreach (Match m in RepeatedConjunction.Matches(text))
                yield return Create("STRUCT-REPEATED-CONJUNCTION", text, m.Index, m.Length,
                    "تکرار حرف ربط", "حرف ربط «و» پشت سر هم تکرار شده است.", string.Empty);

            // A paragraph boundary ends the current sentence for length analysis.
            // CRLF is naturally handled as two boundaries; the second segment is empty.
            int sentenceStart = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (!IsTerminator(text[i])) continue;
                AddLongSentenceIfNeeded(text, sentenceStart, i + 1, out TextIssue issue);
                if (issue != null) yield return issue;
                sentenceStart = i + 1;
            }
            AddLongSentenceIfNeeded(text, sentenceStart, text.Length, out TextIssue finalIssue);
            if (finalIssue != null) yield return finalIssue;

            bool endsAtParagraphBoundary = HasTrailingParagraphBoundary(text);
            int last = text.Length - 1;
            while (last >= 0 && char.IsWhiteSpace(text[last])) last--;
            while (last >= 0 && IsClosing(text[last])) last--;
            if (!endsAtParagraphBoundary && last >= 0 && HasPersianText(text) &&
                Words.Matches(text).Count >= 3 && !IsTerminator(text[last]))
            {
                yield return new TextIssue
                {
                    Id = "STRUCT-MISSING-SENTENCE-END", RuleId = "STRUCT-MISSING-SENTENCE-END",
                    Category = IssueCategory.SuspiciousStructure, Severity = IssueSeverity.Information,
                    Confidence = IssueConfidence.Suspicious, StartOffset = last + 1, Length = 0,
                    OriginalText = string.Empty, Message = "پایان جمله مشخص نیست",
                    Explanation = "متن پایانی نشانه پایان جمله ندارد؛ ممکن است جمله ناقص باشد.",
                    Suggestions = new[] { new CorrectionSuggestion
                    {
                        Replacement = ".", Description = "افزودن نشانه پایان جمله (نیازمند بازبینی)", Score = 0.5
                    }},
                    CanAutoReplace = false
                };
            }
        }

        private static void AddLongSentenceIfNeeded(string text, int start, int end, out TextIssue issue)
        {
            while (start < end && char.IsWhiteSpace(text[start])) start++;
            while (end > start && char.IsWhiteSpace(text[end - 1])) end--;
            if (end <= start)
            {
                issue = null;
                return;
            }

            string sentence = text.Substring(start, end - start);
            if (Words.Matches(sentence).Count <= LongSentenceWordThreshold)
            {
                issue = null;
                return;
            }

            issue = Create("STRUCT-LONG-SENTENCE", text, start, end - start,
                "جمله طولانی", "جمله بیش از ۴۰ واژه دارد و بهتر است از نظر خوانایی بازبینی شود.", string.Empty);
        }

        private static TextIssue Create(string id, string source, int start, int length,
            string message, string explanation, string replacement)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.SuspiciousStructure,
                Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                StartOffset = start, Length = length, OriginalText = source.Substring(start, length),
                Message = message, Explanation = explanation,
                Suggestions = replacement.Length == 0 ? new CorrectionSuggestion[0] :
                    new[] { new CorrectionSuggestion { Replacement = replacement, Description = "پیشنهاد", Score = 0.5 } },
                CanAutoReplace = false
            };
        }

        private static bool IsTerminator(char c)
        {
            return c == '.' || c == '!' || c == '?' || c == '؟' || IsParagraphBoundary(c);
        }

        // Word paragraph marks and plain-text line separators are all boundaries;
        // CRLF is processed safely as two consecutive separators.
        private static bool IsParagraphBoundary(char c)
        {
            return c == '\r' || c == '\n' || c == '\u000B' || c == '\u000C';
        }

        private static bool HasTrailingParagraphBoundary(string text)
        {
            for (int i = text.Length - 1; i >= 0 && char.IsWhiteSpace(text[i]); i--)
                if (IsParagraphBoundary(text[i])) return true;
            return false;
        }

        private static bool IsClosing(char c) { return ")]}»”’\\\"'".IndexOf(c) >= 0; }
        private static bool HasPersianText(string text)
        {
            for (int i = 0; i < text.Length; i++)
                if (PersianCharacterUtility.IsPersianLetter(text[i])) return true;
            return false;
        }
    }
}