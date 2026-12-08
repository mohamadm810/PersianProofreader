using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Analysis
{
    public sealed class AnalysisEngine
    {
        private readonly IList<ITextAnalyzer> _analyzers;
        private readonly IPersianTextNormalizer _normalizer;
        private readonly IPersianTokenizer _tokenizer;

        public AnalysisEngine(IEnumerable<ITextAnalyzer> analyzers)
            : this(analyzers, new DefaultPersianTextNormalizer(), new DefaultPersianTokenizer()) { }

        public AnalysisEngine(IEnumerable<ITextAnalyzer> analyzers,
            IPersianTextNormalizer normalizer, IPersianTokenizer tokenizer)
        {
            if (analyzers == null) throw new ArgumentNullException(nameof(analyzers));
            _analyzers = analyzers.ToList();
            if (_analyzers.Any(a => a == null))
                throw new ArgumentException("Analyzer collection cannot contain null.", nameof(analyzers));
            var analyzerIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ITextAnalyzer analyzer in _analyzers)
            {
                string analyzerId = analyzer.AnalyzerId;
                if (string.IsNullOrWhiteSpace(analyzerId))
                    throw new ArgumentException("Every analyzer must have a non-empty AnalyzerId.", nameof(analyzers));
                if (!analyzerIds.Add(analyzerId))
                    throw new ArgumentException("AnalyzerId values must be unique: " + analyzerId, nameof(analyzers));
                if (!Enum.IsDefined(typeof(IssueCategory), analyzer.Category))
                    throw new ArgumentException("Analyzer '" + analyzerId + "' has an invalid category.", nameof(analyzers));
            }
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
            _tokenizer = tokenizer ?? throw new ArgumentNullException(nameof(tokenizer));
        }


        public AnalysisResult Analyze(string text, AnalysisOptions options,
            CancellationToken cancellationToken, IProgress<AnalysisProgress> progress = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            options = (options ?? new AnalysisOptions()).Copy();
            options.Validate();

            var stopwatch = Stopwatch.StartNew();
            var results = new List<TextIssue>();
            var errors = new List<string>();
            var seenIssueIds = new HashSet<string>(StringComparer.Ordinal);
            bool cancelled = false;
            if (cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();
                progress?.Report(new AnalysisProgress("Cancelled", string.Empty, 0, _analyzers.Count, 0));
                return new AnalysisResult(text, results, stopwatch.Elapsed, true, errors);
            }

            NormalizedText normalized = _normalizer.Normalize(text);
            if (cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();
                progress?.Report(new AnalysisProgress("Cancelled", string.Empty, 0, _analyzers.Count, 0));
                return new AnalysisResult(text, results, stopwatch.Elapsed, true, errors);
            }

            var tokens = _tokenizer.Tokenize(text);
            if (cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();
                progress?.Report(new AnalysisProgress("Cancelled", string.Empty, 0, _analyzers.Count, 0));
                return new AnalysisResult(text, results, stopwatch.Elapsed, true, errors);
            }
            var context = new TextAnalysisContext(text, normalized, tokens, options);

            for (int analyzerIndex = 0; analyzerIndex < _analyzers.Count; analyzerIndex++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                ITextAnalyzer analyzer = _analyzers[analyzerIndex];
                if (!options.IsCategoryEnabled(analyzer.Category) || !options.IsRuleEnabled(analyzer.AnalyzerId))
                {
                    progress?.Report(new AnalysisProgress("AnalyzerSkipped", analyzer.AnalyzerId,
                        analyzerIndex + 1, _analyzers.Count, results.Count));
                    if (cancellationToken.IsCancellationRequested)
                    {
                        cancelled = true;
                        break;
                    }
                    continue;
                }
                progress?.Report(new AnalysisProgress("Analyzing", analyzer.AnalyzerId,
                    analyzerIndex, _analyzers.Count, results.Count));
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                try
                {
                    IEnumerable<TextIssue> issues = analyzer.Analyze(context, cancellationToken);
                    if (issues == null)
                        throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned a null issue collection.");

                    foreach (TextIssue analyzerIssue in issues)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            cancelled = true;
                            break;
                        }
                        if (analyzerIssue == null)
                            throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned a null issue.");
                        TextIssue issue = CloneIssue(analyzerIssue);
                        if (!issue.IsValidFor(text))
                            throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned an issue with an invalid source range or OriginalText.");
                        if (string.IsNullOrWhiteSpace(issue.RuleId))
                            throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned an issue without a RuleId.");
                        if (!Enum.IsDefined(typeof(IssueCategory), issue.Category) ||
                            !Enum.IsDefined(typeof(IssueSeverity), issue.Severity) ||
                            !Enum.IsDefined(typeof(IssueConfidence), issue.Confidence))
                            throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned an issue with invalid classification metadata.");
                        if (issue.Category != analyzer.Category)
                            throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned an issue outside its declared category.");
                        if (issue.Suggestions == null) issue.Suggestions = new CorrectionSuggestion[0];
                        foreach (CorrectionSuggestion suggestion in issue.Suggestions)
                        {
                            if (suggestion == null || suggestion.Replacement == null ||
                                double.IsNaN(suggestion.Score) || double.IsInfinity(suggestion.Score) ||
                                suggestion.Score < 0.0 || suggestion.Score > 1.0)
                                throw new InvalidOperationException("Analyzer '" + analyzer.AnalyzerId + "' returned an invalid correction suggestion.");
                        }
                        if (!options.IsRuleEnabled(issue.RuleId) || !options.IsCategoryEnabled(issue.Category)) continue;
                        if (issue.Confidence < options.MinimumConfidence) continue;
                        if (!options.IncludeInformational && issue.Severity == IssueSeverity.Information) continue;
                        if (string.IsNullOrEmpty(issue.Id) || string.Equals(issue.Id, issue.RuleId, StringComparison.Ordinal))
                            issue.Id = TextIssueFactory.CreateStableId(text, issue.RuleId, issue.StartOffset, issue.Length);

                        int beforeStart = Math.Max(0, issue.StartOffset - options.ContextLength);
                        int issueEnd = issue.StartOffset + issue.Length;
                        int afterEnd = Math.Min(text.Length, issueEnd + options.ContextLength);
                        issue.ContextBefore = text.Substring(beforeStart, issue.StartOffset - beforeStart);
                        issue.ContextAfter = text.Substring(issueEnd, afterEnd - issueEnd);

                        if (issue.Suggestions != null && issue.Suggestions.Length > options.MaxSuggestionsPerIssue)
                            issue.Suggestions = issue.Suggestions.Take(options.MaxSuggestionsPerIssue).ToArray();
                        string issueIdentity = TextIssueFactory.CreateStableId(text, issue.RuleId,
                            issue.StartOffset, issue.Length);
                        if (!seenIssueIds.Add(issueIdentity)) continue;
                        results.Add(issue);
                        if (results.Count >= options.MaximumIssues) break;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                }
                catch (Exception ex)
                {
                    if (!options.ContinueOnAnalyzerError) throw;
                    errors.Add(analyzer.AnalyzerId + ": " + ex.GetType().Name);
                }

                if (cancellationToken.IsCancellationRequested) cancelled = true;
                if (cancelled || results.Count >= options.MaximumIssues) break;
                progress?.Report(new AnalysisProgress("AnalyzerCompleted", analyzer.AnalyzerId,
                    analyzerIndex + 1, _analyzers.Count, results.Count));
                if (cancellationToken.IsCancellationRequested) cancelled = true;
            }

            if (cancellationToken.IsCancellationRequested) cancelled = true;
            stopwatch.Stop();
            var ordered = results
                .GroupBy(x => TextIssueFactory.CreateStableId(text, x.RuleId, x.StartOffset, x.Length), StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(x => x.StartOffset)
                .ThenBy(x => x.Length)
                .ThenBy(x => x.RuleId, StringComparer.Ordinal)
                .ToList();
            progress?.Report(new AnalysisProgress(cancelled ? "Cancelled" : "Completed",
                string.Empty, _analyzers.Count, _analyzers.Count, ordered.Count));
            return new AnalysisResult(text, ordered, stopwatch.Elapsed, cancelled, errors);
        }

        private static TextIssue CloneIssue(TextIssue source)
        {
            return new TextIssue
            {
                Id = source.Id,
                RuleId = source.RuleId,
                Category = source.Category,
                Severity = source.Severity,
                Confidence = source.Confidence,
                StartOffset = source.StartOffset,
                Length = source.Length,
                OriginalText = source.OriginalText,
                Message = source.Message,
                Explanation = source.Explanation,
                Suggestions = source.Suggestions == null ? null : source.Suggestions
                    .Select(item => item == null ? null : new CorrectionSuggestion
                    {
                        Replacement = item.Replacement,
                        Description = item.Description,
                        Score = item.Score
                    }).ToArray(),
                ContextBefore = source.ContextBefore,
                ContextAfter = source.ContextAfter,
                CanAutoReplace = source.CanAutoReplace
            };
        }

        public IReadOnlyList<TextIssue> Analyze(string text)
        {
            return Analyze(text, new AnalysisOptions(), CancellationToken.None).Issues;
        }

    }
}