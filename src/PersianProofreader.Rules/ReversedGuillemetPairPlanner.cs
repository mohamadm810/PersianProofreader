using System;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Finds complete reversed Persian guillemet pairs. A pair is batch-safe only
    /// when both character-level issues are present and both exact offsets validate.
    /// </summary>
    public static class ReversedGuillemetPairPlanner
    {
        public static IReadOnlyList<Tuple<int, int>> FindCompletePairs(
            string text, IEnumerable<TextIssue> issues)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (issues == null) throw new ArgumentNullException(nameof(issues));

            TextIssue[] valid = issues.Where(issue => issue != null &&
                issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                issue.CanAutoReplace && issue.HasSuggestions && issue.IsValidFor(text)).ToArray();
            var pairs = new List<Tuple<int, int>>();

            foreach (TextIssue issue in valid)
            {
                int opening;
                int closing;
                if (!TryFindPair(text, issue.StartOffset, out opening, out closing)) continue;
                if (pairs.Any(pair => pair.Item1 == opening && pair.Item2 == closing)) continue;

                bool hasOpening = valid.Any(candidate => candidate.StartOffset == opening &&
                    candidate.Length == 1 && candidate.OriginalText == "»" &&
                    candidate.Suggestions.Any(suggestion => suggestion.Replacement == "«"));
                bool hasClosing = valid.Any(candidate => candidate.StartOffset == closing &&
                    candidate.Length == 1 && candidate.OriginalText == "«" &&
                    candidate.Suggestions.Any(suggestion => suggestion.Replacement == "»"));

                if (hasOpening && hasClosing)
                    pairs.Add(Tuple.Create(opening, closing));
            }

            return pairs.OrderBy(pair => pair.Item1).ToArray();
        }

        public static bool TryFindPair(string text, int selectedOffset,
            out int openingIndex, out int closingIndex)
        {
            openingIndex = -1;
            closingIndex = -1;
            if (string.IsNullOrEmpty(text) || selectedOffset < 0 || selectedOffset >= text.Length)
                return false;

            var unmatchedOpeners = new Stack<int>();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '»')
                {
                    if (unmatchedOpeners.Count > 0 && text[unmatchedOpeners.Peek()] == '«')
                        unmatchedOpeners.Pop();
                    else
                        unmatchedOpeners.Push(i);
                }
                else if (text[i] == '«')
                {
                    if (unmatchedOpeners.Count > 0 && text[unmatchedOpeners.Peek()] == '»')
                    {
                        int candidate = unmatchedOpeners.Pop();
                        if (candidate == selectedOffset || i == selectedOffset)
                        {
                            openingIndex = candidate;
                            closingIndex = i;
                            return true;
                        }
                    }
                    else
                    {
                        // A second « is a nested opening quote, not a reason to
                        // discard the outer opening quote. Keeping both positions
                        // on the stack lets a later » close the nearest « correctly.
                        unmatchedOpeners.Push(i);
                    }
                }
            }

            return false;
        }
    }
}