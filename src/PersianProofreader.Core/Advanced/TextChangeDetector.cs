using System;

namespace PersianProofreader.Core.Advanced
{
    /// <summary>
    /// Finds the smallest changed span between two immutable UTF-16 text snapshots.
    /// Offsets are compatible with .NET strings and Word Range character positions.
    /// </summary>
    public sealed class TextChange
    {
        public bool HasChanges { get; set; }
        public int OldStart { get; set; }
        public int OldLength { get; set; }
        public int NewStart { get; set; }
        public int NewLength { get; set; }
    }

    public static class TextChangeDetector
    {
        public static TextChange Detect(string previous, string current)
        {
            if (previous == null) throw new ArgumentNullException(nameof(previous));
            if (current == null) throw new ArgumentNullException(nameof(current));

            int prefix = 0;
            int commonLimit = Math.Min(previous.Length, current.Length);
            while (prefix < commonLimit && previous[prefix] == current[prefix]) prefix++;

            // Never return a boundary in the middle of a UTF-16 surrogate pair.
            if (prefix > 0 && prefix < previous.Length && char.IsLowSurrogate(previous[prefix]) &&
                char.IsHighSurrogate(previous[prefix - 1])) prefix--;
            if (prefix > 0 && prefix < current.Length && char.IsLowSurrogate(current[prefix]) &&
                char.IsHighSurrogate(current[prefix - 1])) prefix--;

            int oldEnd = previous.Length;
            int newEnd = current.Length;
            while (oldEnd > prefix && newEnd > prefix &&
                previous[oldEnd - 1] == current[newEnd - 1])
            {
                oldEnd--;
                newEnd--;
            }

            // A matching low surrogate may have been trimmed from the common suffix
            // while its preceding high surrogate differs. Include the whole pair in
            // the changed span; shrinking the end here would leave a split pair and
            // can incorrectly turn a real final-character edit into "no change".
            if (oldEnd < previous.Length && newEnd < current.Length &&
                oldEnd > prefix && newEnd > prefix &&
                char.IsLowSurrogate(previous[oldEnd]) &&
                char.IsHighSurrogate(previous[oldEnd - 1]) &&
                char.IsLowSurrogate(current[newEnd]) &&
                char.IsHighSurrogate(current[newEnd - 1]))
            {
                oldEnd++;
                newEnd++;
            }

            return new TextChange
            {
                HasChanges = prefix != oldEnd || prefix != newEnd,
                OldStart = prefix,
                OldLength = oldEnd - prefix,
                NewStart = prefix,
                NewLength = newEnd - prefix
            };
        }
    }
}