using System;
using System.Collections.Generic;
using System.Linq;

namespace PersianProofreader.Core.Advanced
{
    public sealed class TextRange
    {
        public int Start { get; set; }
        public int Length { get; set; }
        public int End { get { return checked(Start + Length); } }
    }

    public sealed class IncrementalAnalysisPlan
    {
        public bool RequiresFullScan { get; set; }
        public IReadOnlyList<TextRange> Ranges { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>
    /// Pure text-only planner for incremental analysis. It deliberately has no Word/COM
    /// dependency; the Word adapter must capture immutable text on the STA thread first.
    /// Returned ranges cover complete paragraphs and are merged before worker analysis.
    /// </summary>
    public static class IncrementalAnalysisPlanner
    {
        public static IncrementalAnalysisPlan Build(string snapshot, IEnumerable<TextRange> dirtyRanges,
            double fullScanCoverageThreshold = 0.35, int maximumRanges = 24)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (dirtyRanges == null) throw new ArgumentNullException(nameof(dirtyRanges));
            if (double.IsNaN(fullScanCoverageThreshold) || fullScanCoverageThreshold <= 0 || fullScanCoverageThreshold > 1)
                throw new ArgumentOutOfRangeException(nameof(fullScanCoverageThreshold));
            if (maximumRanges < 1) throw new ArgumentOutOfRangeException(nameof(maximumRanges));

            var dirty = dirtyRanges.ToList();
            if (dirty.Count == 0)
                return new IncrementalAnalysisPlan { RequiresFullScan = false, Ranges = new TextRange[0], Reason = "No changed ranges." };

            var paragraphs = new List<TextRange>();
            foreach (var range in dirty)
            {
                if (range == null || range.Start < 0 || range.Length < 0 || range.Start > snapshot.Length ||
                    (long)range.Start + range.Length > snapshot.Length)
                    throw new ArgumentOutOfRangeException(nameof(dirtyRanges), "A dirty range is outside the captured snapshot.");

                int probeStart = range.Start;
                int probeEnd = range.Length == 0 ? range.Start : range.Start + range.Length - 1;
                if (range.Length > 0 && snapshot.Substring(range.Start, range.Length)
                    .IndexOfAny(new[] { '\\r', '\\n' }) >= 0)
                {
                    // A changed line break changes the paragraph boundary on both sides.
                    // Include the first following paragraph so its context-sensitive findings
                    // are recomputed instead of accidentally retained from the old snapshot.
                    probeEnd = range.Start + range.Length;
                    while (probeEnd < snapshot.Length &&
                        (snapshot[probeEnd] == '\\r' || snapshot[probeEnd] == '\\n'))
                        probeEnd++;
                }
                int start = FindParagraphStart(snapshot, probeStart);
                int end = FindParagraphEnd(snapshot, probeEnd);
                paragraphs.Add(new TextRange { Start = start, Length = end - start });
            }

            var merged = paragraphs.OrderBy(x => x.Start).ThenBy(x => x.Length)
                .Aggregate(new List<TextRange>(), (acc, current) =>
                {
                    if (acc.Count == 0 || current.Start > acc[acc.Count - 1].End)
                        acc.Add(new TextRange { Start = current.Start, Length = current.Length });
                    else
                    {
                        var last = acc[acc.Count - 1];
                        int end = Math.Max(last.End, current.End);
                        last.Length = end - last.Start;
                    }
                    return acc;
                });

            int covered = merged.Sum(x => x.Length);
            if (merged.Count > maximumRanges || (snapshot.Length > 0 &&
                (double)covered / snapshot.Length >= fullScanCoverageThreshold))
                return new IncrementalAnalysisPlan { RequiresFullScan = true, Ranges = new TextRange[0],
                    Reason = merged.Count > maximumRanges ? "Too many disjoint dirty paragraphs." : "Dirty paragraph coverage exceeds threshold." };

            return new IncrementalAnalysisPlan { RequiresFullScan = false,
                Ranges = merged.Select(x => new TextRange { Start = x.Start, Length = x.Length }).ToArray(),
                Reason = "Analyze changed paragraphs only." };
        }

        private static int FindParagraphStart(string text, int index)
        {
            int p = Math.Min(index, text.Length);
            while (p > 0 && text[p - 1] != '\r' && text[p - 1] != '\n') p--;
            return p;
        }

        private static int FindParagraphEnd(string text, int index)
        {
            int p = Math.Min(index, text.Length);
            while (p < text.Length && text[p] != '\r' && text[p] != '\n') p++;
            if (p < text.Length && text[p] == '\r') p++;
            if (p < text.Length && text[p] == '\n') p++;
            return p;
        }
    }
}
