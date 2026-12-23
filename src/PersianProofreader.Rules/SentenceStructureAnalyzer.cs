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

            int last = text.Length - 1;
            while (last >= 0 && char.IsWhiteSpace(text[last])) last--;
            while (last >= 0 && IsClosing(text[last])) last--;
            if (last >= 0 && HasPersianText(text) && Words.Matches(text).Count >= 3 &&
                !IsTerminator(text[last]) && !LooksLikeHeading(text, last))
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

        private static bool LooksLikeHeading(string text, int lastContentIndex)
        {
            int paragraphStart = Math.Max(text.LastIndexOf('\\r', lastContentIndex), text.LastIndexOf('\\n', lastContentIndex)) + 1;
            string paragraph = text.Substring(paragraphStart, lastContentIndex - paragraphStart + 1).Trim();
            if (paragraph.Length == 0 || paragraph.Length > 100) return false;
            if (paragraph.IndexOfAny(new[] { '.', '!', '?', '؟', '،', '؛', ':' }) >= 0) return false;
            if (RepeatedConjunction.IsMatch(paragraph)) return false;

            MatchCollection words = Words.Matches(paragraph);
            if (words.Count < 3 || words.Count > 12) return false;

            // A short, verbless final paragraph is more likely to be a heading or caption
            // than a sentence. Avoid asking users to add a full stop to titles.
            string[] finiteVerbMarkers = { "است", "هست", "بود", "بودند", "شد", "شده", "شدند", "شود", "شوند", "باشد", "باشند", "دارم", "داری", "دارد", "دارند", "کرد", "کردند", "می‌شود", "می‌شوند", "می‌باشد" };
            foreach (Match word in words)
                if (Array.IndexOf(finiteVerbMarkers, word.Value) >= 0) return false;
            return true;
        }

        private static bool IsTerminator(char c) { return c == '.' || c == '!' || c == '?' || c == '؟'; }
        private static bool IsClosing(char c) { return ")]}»”’\"'".IndexOf(c) >= 0; }
        private static bool HasPersianText(string text)
        {
            for (int i = 0; i < text.Length; i++)
                if (PersianCharacterUtility.IsPersianLetter(text[i])) return true;
            return false;
        }
    }
}