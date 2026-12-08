using System;

namespace PersianProofreader.Core.Analysis
{
    public enum IssueSeverity { Info, Warning, Error }
    public enum IssueCategory { Orthography, Typography, Punctuation, Spacing, Style }

    public sealed class TextIssue
    {
        public string RuleId { get; set; }
        public IssueCategory Category { get; set; }
        public IssueSeverity Severity { get; set; }
        public int StartOffset { get; set; }
        public int Length { get; set; }
        public string OriginalText { get; set; }
        public string Message { get; set; }
        public string Explanation { get; set; }
        public string[] Suggestions { get; set; }
        public bool CanAutoReplace { get; set; }

        public bool IsValidFor(string source)
        {
            return source != null && StartOffset >= 0 && Length > 0 &&
                   StartOffset <= source.Length - Length &&
                   string.Equals(source.Substring(StartOffset, Length), OriginalText, StringComparison.Ordinal);
        }
    }
}
