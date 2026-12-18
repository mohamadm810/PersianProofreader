using System;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Core.Analysis
{
    /// <summary>
    /// Removes spelling findings that are already accepted in the user's local
    /// personal vocabulary, without discarding unrelated findings or rescanning
    /// the document.
    /// </summary>
    public static class PersonalVocabularyIssueFilter
    {
        public static IReadOnlyList<TextIssue> RemoveKnownSpellingIssues(
            IEnumerable<TextIssue> issues, IPersonalVocabulary vocabulary)
        {
            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (vocabulary == null) throw new ArgumentNullException(nameof(vocabulary));

            // Null entries are not actionable findings and must not reach UI consumers.
            return issues.Where(issue => issue != null &&
                (issue.Category != IssueCategory.Spelling ||
                 !vocabulary.Contains(issue.OriginalText))).ToArray();
        }
    }
}