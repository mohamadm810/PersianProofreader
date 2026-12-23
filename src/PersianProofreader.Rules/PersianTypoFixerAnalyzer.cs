using System;
using System.Collections.Generic;
using System.Linq;
using DiffPlex;
using DiffPlex.Model;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Adapts the original Persian Typo Desktop engine to Word's review-only issue model.
    /// DiffPlex maps the upstream output back to complete source words/phrases; Word is never
    /// changed by this analyzer.
    /// </summary>
    public sealed class PersianTypoFixerAnalyzer : TextAnalyzerBase
    {
        private readonly PersianTypoFixerRuntime _runtime;

        public PersianTypoFixerAnalyzer() : this(new PersianTypoFixerRuntime()) { }

        internal PersianTypoFixerAnalyzer(PersianTypoFixerRuntime runtime)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
        }

        public override string AnalyzerId { get { return "Upstream.PersianTypoFixer"; } }
        public override IssueCategory Category { get { return IssueCategory.Orthography; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (text.Length == 0 || !text.Any(c => c >= '\u0600' && c <= '\u06FF'))
                return Enumerable.Empty<TextIssue>();

            string corrected = _runtime.FixText(text);
            if (string.Equals(text, corrected, StringComparison.Ordinal))
                return Enumerable.Empty<TextIssue>();

            DiffResult diff = new Differ().CreateCharacterDiffs(text, corrected, false);
            var spans = new List<ChangedSpan>();
            foreach (DiffBlock block in diff.DiffBlocks.OrderBy(x => x.DeleteStartA))
            {
                int sourceStart = block.DeleteStartA;
                int sourceEnd = sourceStart + block.DeleteCountA;
                int targetStart = block.InsertStartB;
                int targetEnd = targetStart + block.InsertCountB;

                if (sourceStart < 0 || sourceEnd > text.Length ||
                    targetStart < 0 || targetEnd > corrected.Length)
                    continue;

                ExpandToPersianWord(text, ref sourceStart, ref sourceEnd);
                ExpandToPersianWord(corrected, ref targetStart, ref targetEnd);

                if (spans.Count > 0)
                {
                    ChangedSpan previous = spans[spans.Count - 1];
                    if (sourceStart <= previous.SourceEnd || targetStart <= previous.TargetEnd)
                    {
                        previous.SourceStart = Math.Min(previous.SourceStart, sourceStart);
                        previous.SourceEnd = Math.Max(previous.SourceEnd, sourceEnd);
                        previous.TargetStart = Math.Min(previous.TargetStart, targetStart);
                        previous.TargetEnd = Math.Max(previous.TargetEnd, targetEnd);
                        continue;
                    }
                }

                spans.Add(new ChangedSpan(sourceStart, sourceEnd, targetStart, targetEnd));
            }

            var issues = new List<TextIssue>();
            foreach (ChangedSpan span in spans)
            {
                string original = text.Substring(span.SourceStart, span.SourceEnd - span.SourceStart);
                string replacement = corrected.Substring(span.TargetStart, span.TargetEnd - span.TargetStart);
                if (string.Equals(original, replacement, StringComparison.Ordinal))
                    continue;

                // Number style is handled by NumberStyleAnalyzer only. Never let the
                // upstream engine reverse an already-Persian digit or alter an identifier.
                if (ContainsDigit(original) || ContainsDigit(replacement)) continue;

                if (IsOnlySpacingControl(original) && IsOnlySpacingControl(replacement))
                    continue;

                issues.Add(TextIssueFactory.Create(
                    text,
                    "PTF." + AnalyzerId,
                    IssueCategory.Orthography,
                    IssueSeverity.Warning,
                    IssueConfidence.ProbableError,
                    span.SourceStart,
                    original.Length,
                    "پیشنهاد بر پایه موتور Persian Typo Desktop",
                    "این پیشنهاد از موتور متن‌باز Persian Typo Desktop گرفته شده است؛ داده‌های واژگانی آن از Persian Typo Fixer نیز بهره می‌برند. پیش از اعمال، معنی و بافت جمله را بررسی کنید.",
                    new[]
                    {
                        new CorrectionSuggestion
                        {
                            Replacement = replacement,
                            Description = "پیشنهاد موتور Persian Typo Desktop",
                            Score = 0.90
                        }
                    },
                    false));
            }
            return issues;
        }

        private static void ExpandToPersianWord(string value, ref int start, ref int end)
        {
            while (start > 0 && IsPersianWordCharacter(value[start - 1]))
                start--;
            while (end < value.Length && IsPersianWordCharacter(value[end]))
                end++;
        }

        private static bool IsPersianWordCharacter(char value)
        {
            return char.IsLetter(value) && value >= '\u0600' && value <= '\u06FF' || value == '\u200C';
        }

        private static bool ContainsDigit(string value)
        {
            return value != null && value.Any(char.IsDigit);
        }

        private static bool IsOnlySpacingControl(string value)
        {
            if (string.IsNullOrEmpty(value)) return true;
            foreach (char c in value)
                if (!char.IsWhiteSpace(c) && c != '\u200C' && c != '\u200B')
                    return false;
            return true;
        }

        private sealed class ChangedSpan
        {
            public ChangedSpan(int sourceStart, int sourceEnd, int targetStart, int targetEnd)
            {
                SourceStart = sourceStart;
                SourceEnd = sourceEnd;
                TargetStart = targetStart;
                TargetEnd = targetEnd;
            }

            public int SourceStart;
            public int SourceEnd;
            public int TargetStart;
            public int TargetEnd;
        }
    }
}
