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
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
            _tokenizer = tokenizer ?? throw new ArgumentNullException(nameof(tokenizer));
        }


        public AnalysisResult Analyze(string text, AnalysisOptions options,
            CancellationToken cancellationToken, IProgress<AnalysisProgress> progress = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            options = options ?? new AnalysisOptions();
            options.Validate();

            var stopwatch = Stopwatch.StartNew();
            var results = new List<TextIssue>();
            var errors = new List<string>();
            bool cancelled = false;
            NormalizedText normalized = _normalizer.Normalize(text);
            var context = new TextAnalysisContext(text, normalized, _tokenizer.Tokenize(text), options);

            for (int analyzerIndex = 0; analyzerIndex < _analyzers.Count; analyzerIndex++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    cancelled = true;
                    break;
                }

                ITextAnalyzer analyzer = _analyzers[analyzerIndex];
                progress?.Report(new AnalysisProgress("Analyzing", analyzer.RuleId,
                    analyzerIndex, _analyzers.Count, results.Count));

                try
                {
                    IEnumerable<TextIssue> issues = analyzer is IContextualTextAnalyzer contextual
                        ? contextual.Analyze(context, cancellationToken)
                        : analyzer.Analyze(text);
                    if (issues == null)
                        throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned a null issue collection.");

                    foreach (TextIssue issue in issues)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            cancelled = true;
                            break;
                        }
                        if (issue == null)
                            throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned a null issue.");
                        if (!issue.IsValidFor(text))
                            throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned an issue with an invalid source range or OriginalText.");
                        if (!options.IncludeInformational && issue.Severity == IssueSeverity.Information) continue;

                        if (issue.ContextBefore == null || issue.ContextAfter == null)
                        {
                            int beforeStart = Math.Max(0, issue.StartOffset - options.ContextLength);
                            int afterEnd = Math.Min(text.Length, issue.StartOffset + issue.Length + options.ContextLength);
                            if (issue.ContextBefore == null)
                                issue.ContextBefore = text.Substring(beforeStart, issue.StartOffset - beforeStart);
                            if (issue.ContextAfter == null)
                                issue.ContextAfter = text.Substring(issue.StartOffset + issue.Length,
                                    afterEnd - (issue.StartOffset + issue.Length));
                        }

                        results.Add(issue);
                        if (results.Count >= options.MaximumIssues) break;
                    }
                }
                catch (Exception ex)
                {
                    if (!options.ContinueOnAnalyzerError) throw;
                    errors.Add(analyzer.RuleId + ": " + ex.GetType().Name);
                }

                if (cancelled || results.Count >= options.MaximumIssues) break;
                progress?.Report(new AnalysisProgress("AnalyzerCompleted", analyzer.RuleId,
                    analyzerIndex + 1, _analyzers.Count, results.Count));
            }

            stopwatch.Stop();
            var ordered = results.OrderBy(x => x.StartOffset)
                .ThenBy(x => x.Length)
                .ThenBy(x => x.RuleId, StringComparer.Ordinal)
                .ToList();
            progress?.Report(new AnalysisProgress(cancelled ? "Cancelled" : "Completed",
                string.Empty, _analyzers.Count, _analyzers.Count, ordered.Count));
            return new AnalysisResult(text, ordered, stopwatch.Elapsed, cancelled, errors);
        }

        public IReadOnlyList<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var results = new List<TextIssue>();
            foreach (var analyzer in _analyzers)
            {
                var issues = analyzer.Analyze(text);
                if (issues == null)
                    throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned a null issue collection.");
                foreach (var issue in issues)
                {
                    if (issue == null)
                        throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned a null issue.");
                    if (!issue.IsValidFor(text))
                        throw new InvalidOperationException("Analyzer '" + analyzer.RuleId + "' returned an issue with an invalid source range or OriginalText.");
                    results.Add(issue);
                }
            }

            return results.OrderBy(x => x.StartOffset)
                          .ThenBy(x => x.Length)
                          .ThenBy(x => x.RuleId, StringComparer.Ordinal)
                          .ToList()
                          .AsReadOnly();
        }
    }
}