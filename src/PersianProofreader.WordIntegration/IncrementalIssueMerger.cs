using System;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.Core.Advanced;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Carries forward findings outside changed paragraphs while remapping their offsets
    /// after an edit. Findings inside dirty paragraphs are replaced by the fresh analysis.
    /// </summary>
    public static class IncrementalIssueMerger
    {
        public static IReadOnlyList<TextIssue> Merge(WordTextSnapshot previousSnapshot,
            WordTextSnapshot currentSnapshot, IReadOnlyList<TextIssue> previousIssues,
            IReadOnlyList<TextIssue> changedIssues, int contextLength = 55)
        {
            if (previousSnapshot == null) throw new ArgumentNullException(nameof(previousSnapshot));
            if (currentSnapshot == null) throw new ArgumentNullException(nameof(currentSnapshot));
            if (contextLength < 0 || contextLength > 1000)
                throw new ArgumentOutOfRangeException(nameof(contextLength));

            TextChange change = TextChangeDetector.Detect(previousSnapshot.Text, currentSnapshot.Text);
            if (!change.HasChanges) return previousIssues ?? new TextIssue[0];

            var oldPlan = IncrementalAnalysisPlanner.Build(previousSnapshot.Text,
                new[] { new TextRange { Start = change.OldStart, Length = change.OldLength } });
            var newPlan = IncrementalAnalysisPlanner.Build(currentSnapshot.Text,
                new[] { new TextRange { Start = change.NewStart, Length = change.NewLength } });
            if (oldPlan.RequiresFullScan || newPlan.RequiresFullScan)
                return changedIssues ?? new TextIssue[0];

            var merged = new List<TextIssue>();
            foreach (TextIssue oldIssue in previousIssues ?? new TextIssue[0])
            {
                bool intersectsDirtyParagraph = oldPlan.Ranges.Any(range =>
                    Intersects(oldIssue, range));
                if (intersectsDirtyParagraph) continue;

                int mappedOffset = oldIssue.StartOffset;
                if (oldPlan.Ranges.Any(range => oldIssue.StartOffset >= range.End))
                    mappedOffset = checked(mappedOffset + change.NewLength - change.OldLength);

                if (mappedOffset < 0 || mappedOffset > currentSnapshot.Text.Length - oldIssue.Length ||
                    !string.Equals(currentSnapshot.Text.Substring(mappedOffset, oldIssue.Length),
                        oldIssue.OriginalText, StringComparison.Ordinal))
                    continue;

                merged.Add(TextIssueFactory.Create(currentSnapshot.Text, oldIssue.RuleId,
                    oldIssue.Category, oldIssue.Severity, oldIssue.Confidence,
                    mappedOffset, oldIssue.Length, oldIssue.Message, oldIssue.Explanation,
                    oldIssue.Suggestions, oldIssue.CanAutoReplace, contextLength));
            }

            merged.AddRange(changedIssues ?? new TextIssue[0]);
            return merged.GroupBy(x => x.Id, StringComparer.Ordinal).Select(x => x.First())
                .OrderBy(x => x.StartOffset).ThenBy(x => x.RuleId, StringComparer.Ordinal).ToArray();
        }

        private static bool Intersects(TextIssue issue, TextRange range)
        {
            // Zero-width findings at paragraph boundaries must be invalidated by edits there.
            if (issue.Length == 0)
                return issue.StartOffset >= range.Start && issue.StartOffset <= range.End;

            long issueEnd = (long)issue.StartOffset + issue.Length;
            return issue.StartOffset < range.End && issueEnd > range.Start;
        }
    }
}
