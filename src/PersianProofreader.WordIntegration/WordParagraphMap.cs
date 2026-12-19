using System;
using System.Collections.Generic;

namespace PersianProofreader.WordIntegration
{
    // A segment describes the text returned by one Word paragraph and its actual
    // Word coordinates. Text offsets are not assumed to be Word coordinates.
    public sealed class WordParagraphSegment
    {
        public int TextStart { get; set; }
        public int TextLength { get; set; }
        public int WordStart { get; set; }
        public int WordEnd { get; set; }
    }

    public static class WordParagraphMap
    {
        // Only map within a single paragraph whose Word span is demonstrably
        // linear. Nonlinear or cross-paragraph ranges must not be edited.
        public static bool TryMap(IReadOnlyList<WordParagraphSegment> segments,
            int start, int length, out int wordStart, out int wordEnd)
        {
            wordStart = wordEnd = 0;
            if (segments == null || start < 0 || length < 0) return false;
            if ((long)start + length > int.MaxValue) return false;
            long end = (long)start + length;
            foreach (var s in segments)
            {
                if (s == null || s.TextStart < 0 || s.TextLength < 0 ||
                    s.WordStart < 0 || s.WordEnd < s.WordStart) continue;
                long segmentEnd = (long)s.TextStart + s.TextLength;
                if (start < s.TextStart || end > segmentEnd) continue;
                if ((long)s.WordEnd - s.WordStart != s.TextLength) continue;
                // At a boundary prefer the following paragraph for insertion,
                // but allow an insertion at the end of the final paragraph.
                if (length == 0 && start == segmentEnd)
                {
                    bool hasFollowing = false;
                    foreach (var next in segments)
                        if (next != null && next.TextStart == start && next.TextLength > 0)
                        { hasFollowing = true; break; }
                    if (hasFollowing) continue;
                }
                long a = (long)s.WordStart + start - s.TextStart;
                long b = a + length;
                if (a < 0 || b > int.MaxValue) return false;
                wordStart = (int)a;
                wordEnd = (int)b;
                return true;
            }
            return false;
        }
    }
}
