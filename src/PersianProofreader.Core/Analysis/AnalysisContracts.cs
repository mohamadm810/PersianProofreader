using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Analysis
{
    public sealed class AnalysisOptions
    {
        public int MaximumIssues { get; set; } = int.MaxValue;
        public int ContextLength { get; set; } = 40;
        public int MaxSuggestionsPerIssue { get; set; } = 5;
        public IssueConfidence MinimumConfidence { get; set; } = IssueConfidence.Suspicious;
        public bool IncludeInformational { get; set; } = true;
        public bool ContinueOnAnalyzerError { get; set; } = false;
        public ISet<string> DisabledRuleIds { get; } = new HashSet<string>(StringComparer.Ordinal);
        public ISet<IssueCategory> DisabledCategories { get; } = new HashSet<IssueCategory>();

        public bool IsRuleEnabled(string ruleId)
        {
            return !string.IsNullOrWhiteSpace(ruleId) && !DisabledRuleIds.Contains(ruleId);
        }

        public bool IsCategoryEnabled(IssueCategory category)
        {
            return !DisabledCategories.Contains(category);
        }

        internal AnalysisOptions Copy()
        {
            var copy = new AnalysisOptions
            {
                MaximumIssues = MaximumIssues,
                ContextLength = ContextLength,
                MaxSuggestionsPerIssue = MaxSuggestionsPerIssue,
                MinimumConfidence = MinimumConfidence,
                IncludeInformational = IncludeInformational,
                ContinueOnAnalyzerError = ContinueOnAnalyzerError
            };
            foreach (string ruleId in DisabledRuleIds) copy.DisabledRuleIds.Add(ruleId);
            foreach (IssueCategory category in DisabledCategories) copy.DisabledCategories.Add(category);
            return copy;
        }

        public void Validate()
        {
            if (MaximumIssues < 1) throw new ArgumentOutOfRangeException(nameof(MaximumIssues));
            if (ContextLength < 0 || ContextLength > 1000) throw new ArgumentOutOfRangeException(nameof(ContextLength));
            if (MaxSuggestionsPerIssue < 0 || MaxSuggestionsPerIssue > 100) throw new ArgumentOutOfRangeException(nameof(MaxSuggestionsPerIssue));
            if (!Enum.IsDefined(typeof(IssueConfidence), MinimumConfidence))
                throw new ArgumentOutOfRangeException(nameof(MinimumConfidence));
            foreach (string ruleId in DisabledRuleIds)
                if (string.IsNullOrWhiteSpace(ruleId))
                    throw new ArgumentException("Disabled rule IDs cannot be null, empty, or whitespace.", nameof(DisabledRuleIds));
            foreach (IssueCategory category in DisabledCategories)
                if (!Enum.IsDefined(typeof(IssueCategory), category))
                    throw new ArgumentOutOfRangeException(nameof(DisabledCategories),
                        "Disabled categories must contain defined IssueCategory values.");
        }
    }

    public sealed class AnalysisProgress
    {
        public string Stage { get; private set; }
        public string CurrentAnalyzerRuleId { get; private set; }
        public string CurrentAnalyzerId { get { return CurrentAnalyzerRuleId; } }
        public int CompletedAnalyzers { get; private set; }
        public int TotalAnalyzers { get; private set; }
        public int IssuesFound { get; private set; }
        public int PercentComplete { get; private set; }
        public int Current { get { return CompletedAnalyzers; } }
        public int Total { get { return TotalAnalyzers; } }
        public int Percent { get { return PercentComplete; } }

        public AnalysisProgress(string stage, string currentAnalyzerRuleId, int completedAnalyzers,
            int totalAnalyzers, int issuesFound)
        {
            Stage = stage ?? string.Empty;
            CurrentAnalyzerRuleId = currentAnalyzerRuleId ?? string.Empty;
            CompletedAnalyzers = completedAnalyzers;
            TotalAnalyzers = totalAnalyzers;
            IssuesFound = issuesFound;
            PercentComplete = totalAnalyzers <= 0 ? 100 :
                Math.Max(0, Math.Min(100, completedAnalyzers * 100 / totalAnalyzers));
        }
    }

    public sealed class AnalysisResult
    {
        public string OriginalText { get; private set; }
        public IReadOnlyList<TextIssue> Issues { get; private set; }
        public TimeSpan Elapsed { get; private set; }
        public double ElapsedMilliseconds { get { return Elapsed.TotalMilliseconds; } }
        public bool IsCancelled { get; private set; }
        public IReadOnlyList<string> AnalyzerErrors { get; private set; }

        public AnalysisResult(string originalText, IEnumerable<TextIssue> issues, TimeSpan elapsed,
            bool isCancelled, IEnumerable<string> analyzerErrors = null)
        {
            OriginalText = originalText ?? throw new ArgumentNullException(nameof(originalText));
            Issues = new ReadOnlyCollection<TextIssue>(new List<TextIssue>(issues ?? throw new ArgumentNullException(nameof(issues))));
            Elapsed = elapsed;
            IsCancelled = isCancelled;
            AnalyzerErrors = new ReadOnlyCollection<string>(new List<string>(analyzerErrors ?? new string[0]));
        }
    }

    public sealed class TextAnalysisContext
    {
        public string OriginalText { get; private set; }
        public NormalizedText NormalizedText { get; private set; }
        public IReadOnlyList<PersianToken> Tokens { get; private set; }
        private readonly AnalysisOptions _options;
        public AnalysisOptions Options { get { return _options.Copy(); } }

        public TextAnalysisContext(string originalText, NormalizedText normalizedText,
            IReadOnlyList<PersianToken> tokens, AnalysisOptions options)
        {
            OriginalText = originalText ?? throw new ArgumentNullException(nameof(originalText));
            NormalizedText = normalizedText ?? throw new ArgumentNullException(nameof(normalizedText));
            if (!string.Equals(OriginalText, NormalizedText.OriginalText, StringComparison.Ordinal))
                throw new ArgumentException("Normalized text must have the same original source.", nameof(normalizedText));
            if (tokens == null) throw new ArgumentNullException(nameof(tokens));
            var tokenSnapshot = new List<PersianToken>(tokens.Count);
            int expectedOffset = 0;
            for (int i = 0; i < tokens.Count; i++)
            {
                PersianToken token = tokens[i];
                if (token == null) throw new ArgumentException("Token collection cannot contain null.", nameof(tokens));
                if (!Enum.IsDefined(typeof(PersianTokenType), token.Type) ||
                    token.Value == null || token.Length <= 0 ||
                    token.StartOffset != expectedOffset ||
                    token.StartOffset > OriginalText.Length - token.Length ||
                    token.Value.Length != token.Length ||
                    !string.Equals(OriginalText.Substring(token.StartOffset, token.Length),
                        token.Value, StringComparison.Ordinal))
                    throw new ArgumentException("Tokens must provide valid, contiguous ranges over the original text.", nameof(tokens));

                tokenSnapshot.Add(token);
                expectedOffset = token.EndOffset;
            }
            if (expectedOffset != OriginalText.Length)
                throw new ArgumentException("Token collection must cover the complete original text.", nameof(tokens));
            Tokens = new ReadOnlyCollection<PersianToken>(tokenSnapshot);
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Copy();
        }
    }

}