using System;
using System.Collections.Generic;
using System.Linq;

namespace PersianProofreader.Core.Analysis
{
    public sealed class AnalysisEngine
    {
        private readonly IList<ITextAnalyzer> _analyzers;

        public AnalysisEngine(IEnumerable<ITextAnalyzer> analyzers)
        {
            if (analyzers == null) throw new ArgumentNullException(nameof(analyzers));
            _analyzers = analyzers.ToList();
            if (_analyzers.Any(a => a == null))
                throw new ArgumentException("Analyzer collection cannot contain null.", nameof(analyzers));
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