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
        /// Diffs two full-document snapshots and analyzes only the changed paragraph(s).
        /// The returned issues describe changed paragraphs only; callers retain prior
        /// findings outside those paragraphs and discard findings inside them.
        /// </summary>
        public Task<AnalysisResult> AnalyzeChangedParagraphsAsync(WordTextSnapshot previousSnapshot,
            WordTextSnapshot currentSnapshot, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (previousSnapshot == null) throw new ArgumentNullException(nameof(previousSnapshot));
            if (currentSnapshot == null) throw new ArgumentNullException(nameof(currentSnapshot));
            if (previousSnapshot.WordStart != currentSnapshot.WordStart)
                throw new ArgumentException("Snapshots must refer to the same Word range origin.", nameof(currentSnapshot));

            TextChange change = TextChangeDetector.Detect(previousSnapshot.Text, currentSnapshot.Text);
            if (!change.HasChanges)
                return Task.FromResult(new AnalysisResult(currentSnapshot.Text,
                    new TextIssue[0], TimeSpan.Zero, cancellationToken.IsCancellationRequested));

            var oldPlan = IncrementalAnalysisPlanner.Build(previousSnapshot.Text,
                new[] { new TextRange { Start = change.OldStart, Length = change.OldLength } });
            var newPlan = IncrementalAnalysisPlanner.Build(currentSnapshot.Text,
                new[] { new TextRange { Start = change.NewStart, Length = change.NewLength } });
            if (oldPlan.RequiresFullScan || newPlan.RequiresFullScan)
                return AnalyzeAsync(currentSnapshot, options, cancellationToken);

            return AnalyzeRangesAsync(currentSnapshot,
                new[] { new TextRange { Start = change.NewStart, Length = change.NewLength } },
                options, cancellationToken);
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
            // A full fallback must use the same paragraph isolation as a manual scan.
            if (plan.RequiresFullScan) return AnalyzeAsync(snapshot, options, cancellationToken);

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
                        if (issues.Count >= (options ?? new AnalysisOptions()).MaximumIssues) break;
                    }
                    if (issues.Count >= (options ?? new AnalysisOptions()).MaximumIssues) break;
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
            var paragraphs = snapshot.Paragraphs;
            if (paragraphs == null || paragraphs.Count == 0)
                return Task.Run(() => _engine.Analyze(snapshot.Text, options, cancellationToken));

            // Paragraphs are analyzed independently; all offsets are translated back
            // to the immutable snapshot. Never access Word COM from this worker.
            return Task.Run(() =>
            {
                var timer = Stopwatch.StartNew();
                var issues = new List<TextIssue>();
                var errors = new List<string>();
                bool cancelled = false;
                foreach (var paragraph in paragraphs)
                {
                    if (cancellationToken.IsCancellationRequested) { cancelled = true; break; }
                    if (paragraph.TextLength == 0) continue;
                    string segment = snapshot.Text.Substring(paragraph.TextStart, paragraph.TextLength);
                    var result = _engine.Analyze(segment, options, cancellationToken);
                    errors.AddRange(result.AnalyzerErrors);
                    if (result.IsCancelled) { cancelled = true; break; }
                    foreach (var source in result.Issues)
                    {
                        if (!source.IsValidFor(segment)) continue;
                        int offset = checked(paragraph.TextStart + source.StartOffset);
                        var issue = new TextIssue {
                            Id = TextIssueFactory.CreateStableId(snapshot.Text, source.RuleId, offset, source.Length),
                            RuleId = source.RuleId, Category = source.Category, Severity = source.Severity,
                            Confidence = source.Confidence, StartOffset = offset, Length = source.Length,
                            OriginalText = source.OriginalText, Message = source.Message, Explanation = source.Explanation,
                            Suggestions = source.Suggestions, CanAutoReplace = source.CanAutoReplace
                        };
                        int context = (options ?? new AnalysisOptions()).ContextLength;
                        int before = Math.Max(0, offset - context);
                        int end = checked(offset + issue.Length);
                        int after = Math.Min(snapshot.Text.Length, end + context);
                        issue.ContextBefore = snapshot.Text.Substring(before, offset - before);
                        issue.ContextAfter = snapshot.Text.Substring(end, after - end);
                        issues.Add(issue);
                        if (issues.Count >= (options ?? new AnalysisOptions()).MaximumIssues) break;
                    }
                    if (issues.Count >= (options ?? new AnalysisOptions()).MaximumIssues) break;
                }
                timer.Stop();
                return new AnalysisResult(snapshot.Text, issues, timer.Elapsed, cancelled, errors);
            }, cancellationToken);
        }
    }
}
