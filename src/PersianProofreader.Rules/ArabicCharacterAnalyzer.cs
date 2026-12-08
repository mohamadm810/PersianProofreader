using System.Collections.Generic;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    public sealed class ArabicCharacterAnalyzer : ITextAnalyzer
    {
        public string RuleId { get { return "FA.CHAR.ARABIC_FORMS"; } }

        public IEnumerable<TextIssue> Analyze(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                string suggestion = null;
                if (text[i] == '\u064A') suggestion = "\u06CC"; // Arabic Yeh -> Persian Yeh
                else if (text[i] == '\u0643') suggestion = "\u06A9"; // Arabic Kaf -> Persian Kaf
                if (suggestion == null) continue;

                yield return new TextIssue {
                    RuleId = RuleId, Category = IssueCategory.Orthography, Severity = IssueSeverity.Warning,
                    StartOffset = i, Length = 1, OriginalText = text.Substring(i, 1),
                    Message = "نویسه عربی در متن فارسی", Explanation = "در متن فارسی معمولاً شکل فارسی این نویسه به‌کار می‌رود.",
                    Suggestions = new[] { new CorrectionSuggestion { Replacement = suggestion, Description = "جایگزینی با نویسه فارسی", Score = 1.0 } }, CanAutoReplace = true
                };
            }
        }
    }
}
