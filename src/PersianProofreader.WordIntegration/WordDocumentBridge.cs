using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using PersianProofreader.Core.Advanced;
using System.Threading.Tasks;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Runs analysis against immutable Word text snapshots. This assembly has no Office
    /// COM dependency; the VSTO host owns all COM capture and live-range resolution.
    /// </summary>
    public sealed class WordDocumentBridge
    {
        private readonly AnalysisEngine _engine;

        public WordDocumentBridge(AnalysisEngine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        public AnalysisResult Analyze(WordTextSnapshot snapshot, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            return _engine.Analyze(snapshot.Text, options, cancellationToken);
        }

        /// <summary>
        /// Analyzes only dirty paragraph ranges from a full immutable document snapshot.
        /// Paragraph expansion/merging is performed by the pure planner; returned issue
        /// offsets and contexts are remapped to the full snapshot before returning.
        /// </summary>
        public Task<AnalysisResult> AnalyzeRangesAsync(WordTextSnapshot snapshot,
            IEnumerable<TextRange> dirtyRanges, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (dirtyRanges == null) throw new ArgumentNullException(nameof(dirtyRanges));
            TextRange[] requested = dirtyRanges.Select(x => x == null ? null :
                new TextRange { Start = x.Start, Length = x.Length }).ToArray();
            IncrementalAnalysisPlan plan = IncrementalAnalysisPlanner.Build(snapshot.Text, requested);

            return Task.Run(() =>
            {
                var timer = Stopwatch.StartNew();
                var issues = new List<TextIssue>();
                var errors = new List<string>();
                bool cancelled = false;
                IReadOnlyList<TextRange> ranges = plan.RequiresFullScan
                    ? new[] { new TextRange { Start = 0, Length = snapshot.Text.Length } }
                    : plan.Ranges;

                foreach (TextRange range in ranges)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        cancelled = true;
                        break;
                    }

                    string segment = snapshot.Text.Substring(range.Start, range.Length);
                    AnalysisResult segmentResult = _engine.Analyze(segment, options, cancellationToken);
                    errors.AddRange(segmentResult.AnalyzerErrors);
                    if (segmentResult.IsCancelled)
                    {
                        cancelled = true;
                        break;
                    }

                    foreach (TextIssue sourceIssue in segmentResult.Issues)
                    {
                        if (!sourceIssue.IsValidFor(segment))
                            continue;

                        int absoluteOffset = checked(range.Start + sourceIssue.StartOffset);
                        var issue = new TextIssue
                        {
                            Id = TextIssueFactory.CreateStableId(snapshot.Text, sourceIssue.RuleId,
                                absoluteOffset, sourceIssue.Length),
                            RuleId = sourceIssue.RuleId,
                            Category = sourceIssue.Category,
                            Severity = sourceIssue.Severity,
                            Confidence = sourceIssue.Confidence,
                            StartOffset = absoluteOffset,
                            Length = sourceIssue.Length,
                            OriginalText = sourceIssue.OriginalText,
                            Message = sourceIssue.Message,
                            Explanation = sourceIssue.Explanation,
                            Suggestions = sourceIssue.Suggestions,
                            CanAutoReplace = sourceIssue.CanAutoReplace
                        };
                        int beforeStart = Math.Max(0, absoluteOffset - (options ?? new AnalysisOptions()).ContextLength);
                        int issueEnd = absoluteOffset + issue.Length;
                        int afterEnd = Math.Min(snapshot.Text.Length,
                            issueEnd + (options ?? new AnalysisOptions()).ContextLength);
                        issue.ContextBefore = snapshot.Text.Substring(beforeStart, absoluteOffset - beforeStart);
                        issue.ContextAfter = snapshot.Text.Substring(issueEnd, afterEnd - issueEnd);
                        issues.Add(issue);
                    }
                }

                timer.Stop();
                return new AnalysisResult(snapshot.Text,
                    issues.OrderBy(x => x.StartOffset).ThenBy(x => x.RuleId, StringComparer.Ordinal),
                    timer.Elapsed, cancelled, errors);
            }, cancellationToken);
        }

        /// <summary>
        /// Runs analysis away from Word's STA thread. Only the immutable snapshot crosses
        /// the thread boundary; no Office COM object is captured or accessed by the task.
        /// </summary>
        public Task<AnalysisResult> AnalyzeAsync(WordTextSnapshot snapshot, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            return Task.Run(() => _engine.Analyze(snapshot.Text, options, cancellationToken));
        }
    }
}
