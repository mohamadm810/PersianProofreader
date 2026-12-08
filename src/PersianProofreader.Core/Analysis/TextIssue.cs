using System;

namespace PersianProofreader.Core.Analysis
{
    public enum IssueSeverity { Information = 0, Warning = 1, Error = 2 }
    public enum IssueCategory
    {
        Spelling, HalfSpace, Whitespace, Character, Punctuation,
        Repetition, NumberStyle, Grammar, WritingStyle, SuspiciousStructure,
        Orthography, Typography, Spacing, Style
    }
    public enum IssueConfidence { Suspicious = 0, StyleSuggestion = 1, ProbableError = 2, CertainError = 3 }

    public sealed class CorrectionSuggestion
    {
        public string Replacement { get; set; }
        public string Description { get; set; }
        public double Score { get; set; }
    }

    public sealed class TextIssue
    {
        public string Id { get; set; }
        public string RuleId { get; set; }
        public IssueCategory Category { get; set; }
        public IssueSeverity Severity { get; set; }
        public IssueConfidence Confidence { get; set; }
        public int StartOffset { get; set; }
        public int Length { get; set; }
        public string OriginalText { get; set; }
        public string Message { get; set; }
        public string Explanation { get; set; }
        public CorrectionSuggestion[] Suggestions { get; set; } = new CorrectionSuggestion[0];
        public string ContextBefore { get; set; }
        public string ContextAfter { get; set; }
        public bool CanAutoReplace { get; set; }
        public bool HasSuggestions { get { return Suggestions != null && Suggestions.Length > 0; } }

        public bool IsValidFor(string source)
        {
            if (source == null || OriginalText == null || StartOffset < 0 || Length < 0 || StartOffset > source.Length - Length)
                return false;
            return string.Equals(source.Substring(StartOffset, Length), OriginalText, StringComparison.Ordinal);
        }
    }
}