using System.Collections.Generic;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    public sealed class WhitespaceAnalyzer : ITextAnalyzer
    {
        private static readonly Regex RepeatedSpaces = new Regex(@" {2,}", RegexOptions.Compiled);
        public string RuleId { get { return "FA.SPACE.REPEATED"; } }

        public IEnumerable<TextIssue> Analyze(string text)
        {
            foreach (Match match in RepeatedSpaces.Matches(text))
                yield return new TextIssue {
                    RuleId = RuleId, Category = IssueCategory.Spacing, Severity = IssueSeverity.Warning,
                    StartOffset = match.Index, Length = match.Length, OriginalText = match.Value,
                    Message = "فاصله‌های متوالی", Explanation = "بین واژه‌ها معمولاً یک فاصله کافی است.",
                    Suggestions = new[] { new CorrectionSuggestion { Replacement = " ", Description = "تبدیل به یک فاصله", Score = 1.0 } }, CanAutoReplace = true
                };
        }
    }
}
