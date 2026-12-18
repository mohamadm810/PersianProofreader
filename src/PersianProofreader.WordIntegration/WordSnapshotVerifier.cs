using System;
using System.Linq;
using PersianProofreader.Core.Advanced;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Verifies only the paragraphs that an incremental analysis actually read.
    /// The planner's full-scan fallback is preserved when dirty paragraph coverage is high.
    /// The delegate is invoked on Word's STA thread and must return the live range text.
    /// </summary>
    public static class WordSnapshotVerifier
    {
        public static bool VerifyChangedParagraphs(WordTextSnapshot previousSnapshot,
            WordTextSnapshot currentSnapshot, Func<int, int, string> readRangeText)
        {
            if (previousSnapshot == null) throw new ArgumentNullException(nameof(previousSnapshot));
            if (currentSnapshot == null) throw new ArgumentNullException(nameof(currentSnapshot));
            if (readRangeText == null) throw new ArgumentNullException(nameof(readRangeText));

            if (previousSnapshot.WordStart != currentSnapshot.WordStart)
                return false;

            TextChange change = TextChangeDetector.Detect(previousSnapshot.Text, currentSnapshot.Text);
            if (!change.HasChanges) return true;

            IncrementalAnalysisPlan plan = IncrementalAnalysisPlanner.Build(currentSnapshot.Text,
                new[] { new TextRange { Start = change.NewStart, Length = change.NewLength } });

            if (plan.RequiresFullScan)
            {
                string liveText = readRangeText(currentSnapshot.WordStart, currentSnapshot.WordEnd) ?? string.Empty;
                return string.Equals(liveText, currentSnapshot.Text, StringComparison.Ordinal);
            }

            if (plan.Ranges != null)
            foreach (TextRange range in plan.Ranges)
            {
                int absoluteStart = checked(currentSnapshot.WordStart + range.Start);
                int absoluteEnd = checked(currentSnapshot.WordStart + range.End);
                string expected = currentSnapshot.Text.Substring(range.Start, range.Length);
                string actual = readRangeText(absoluteStart, absoluteEnd) ?? string.Empty;
                if (!string.Equals(actual, expected, StringComparison.Ordinal))
                    return false;
            }

            return true;
        }
    }

    /// <summary>
    /// Conservative caret-event probe. It returns true only when the current paragraph
    /// maps unambiguously to the same paragraph in the last immutable snapshot.
    /// Ambiguous/repeated paragraphs deliberately request a fresh snapshot.
    /// </summary>
    public static class WordParagraphChangeDetector
    {
        public static TextRange GetParagraphRange(WordTextSnapshot snapshot, int absolutePosition)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            int position = absolutePosition - snapshot.WordStart;
            if (position < 0 || position > snapshot.Text.Length) return null;

            int start = position;
            while (start > 0 && snapshot.Text[start - 1] != '\r' && snapshot.Text[start - 1] != '\n')
                start--;

            int end = position;
            while (end < snapshot.Text.Length && snapshot.Text[end] != '\r' && snapshot.Text[end] != '\n')
                end++;
            if (end < snapshot.Text.Length && snapshot.Text[end] == '\r') end++;
            if (end < snapshot.Text.Length && snapshot.Text[end] == '\n') end++;

            return new TextRange { Start = start, Length = end - start };
        }

        public static bool IsUnchanged(WordTextSnapshot snapshot, int absoluteParagraphStart,
            string currentParagraphText)
        {
            if (snapshot == null || string.IsNullOrEmpty(currentParagraphText))
                return false;

            int relativeStart = absoluteParagraphStart - snapshot.WordStart;
            if (relativeStart < 0 || relativeStart > snapshot.Text.Length - currentParagraphText.Length)
                return false;
            if (relativeStart > 0 && snapshot.Text[relativeStart - 1] != '\r' &&
                snapshot.Text[relativeStart - 1] != '\n')
                return false;
            if (!string.Equals(snapshot.Text.Substring(relativeStart, currentParagraphText.Length),
                currentParagraphText, StringComparison.Ordinal))
                return false;

            int searchStart = 0;
            while (searchStart <= snapshot.Text.Length - currentParagraphText.Length)
            {
                int match = snapshot.Text.IndexOf(currentParagraphText, searchStart, StringComparison.Ordinal);
                if (match < 0) break;
                bool paragraphBoundary = match == 0 || snapshot.Text[match - 1] == '\r' ||
                    snapshot.Text[match - 1] == '\n';
                if (paragraphBoundary && match != relativeStart)
                    return false;
                searchStart = match + Math.Max(1, currentParagraphText.Length);
            }

            return true;
        }
    }
}