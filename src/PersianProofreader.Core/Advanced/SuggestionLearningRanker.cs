using System;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Core.Advanced
{
    /// <summary>
    /// Reorders suggestions using local user feedback. Feedback affects ranking only;
    /// it never changes issue detection, confidence, or automatic-replacement eligibility.
    /// </summary>
    public static class SuggestionLearningRanker
    {
        public static void Apply(IEnumerable<TextIssue> issues, LocalLearningStore store)
        {
            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (store == null) throw new ArgumentNullException(nameof(store));

            foreach (TextIssue issue in issues)
            {
                if (issue == null || issue.Suggestions == null || issue.Suggestions.Length < 2)
                    continue;

                var ranked = issue.Suggestions.Select((suggestion, index) => new
                {
                    Suggestion = suggestion,
                    OriginalIndex = index
                }).ToArray();

                foreach (var item in ranked)
                {
                    if (item.Suggestion == null || string.IsNullOrEmpty(item.Suggestion.Replacement))
                        continue;
                    item.Suggestion.Score *= store.GetPriorityMultiplier(
                        issue.RuleId, item.Suggestion.Replacement);
                }

                issue.Suggestions = ranked
                    .OrderByDescending(x => x.Suggestion == null ? double.MinValue : x.Suggestion.Score)
                    .ThenBy(x => x.OriginalIndex)
                    .Select(x => x.Suggestion)
                    .ToArray();
            }
        }
    }
}
