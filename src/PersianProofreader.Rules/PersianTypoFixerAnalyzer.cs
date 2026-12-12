using System;
using System.Collections.Generic;
using System.Linq;
using DiffPlex;
using DiffPlex.Model;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Adapts the original Persian Typo Fixer engine to Word's review-only issue model.
    /// The upstream engine proposes text; it never mutates the Word document.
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

            DiffResult diff = new Differ().CreateWordDiffs(text, corrected, false, new[] { ' ', '\\t', '\\r', '\\n', '،', '؛', '؟', ',', '.', '!', '?', ':', ';', '(', ')', '[', ']', '{', '}', '«', '»', '\\"', '\\'' });
            var issues = new List<TextIssue>();
            foreach (DiffBlock block in diff.DiffBlocks.OrderBy(x => x.DeleteStartA))
            {
                if (block.DeleteStartA < 0 || block.DeleteCountA < 0 ||
                    block.DeleteStartA > diff.PiecesOld.Count - block.DeleteCountA ||
                    block.InsertStartB < 0 || block.InsertCountB < 0 ||
                    block.InsertStartB > diff.PiecesNew.Count - block.InsertCountB)
                    continue;

                int sourceOffset = diff.PiecesOld.Take(block.DeleteStartA).Sum(piece => piece.Length);
                string original = string.Concat(diff.PiecesOld.Skip(block.DeleteStartA).Take(block.DeleteCountA));
                string replacement = string.Concat(diff.PiecesNew.Skip(block.InsertStartB).Take(block.InsertCountB));
                if (string.Equals(original, replacement, StringComparison.Ordinal))
                    continue;

                // ZWNJ/space-only edits are already covered by the dedicated half-space
                // and whitespace analyzers; do not create a duplicate low-level finding.
                if (IsOnlySpacingControl(original) && IsOnlySpacingControl(replacement))
                    continue;

                issues.Add(TextIssueFactory.Create(
                    text,
                    "PTF." + AnalyzerId,
                    IssueCategory.Orthography,
                    IssueSeverity.Warning,
                    IssueConfidence.ProbableError,
                    sourceOffset,
                    original.Length,
                    "پیشنهاد بر پایه موتور Persian Typo Fixer",
                    "این پیشنهاد از موتور متن‌باز Persian Typo Fixer گرفته شده است. پیش از اعمال، معنی و بافت جمله را بررسی کنید.",
                    new[]
                    {
                        new CorrectionSuggestion
                        {
                            Replacement = replacement,
                            Description = "پیشنهاد موتور Persian Typo Fixer",
                            Score = 0.90
                        }
                    },
                    false));
            }
            return issues;
        }

        private static bool IsOnlySpacingControl(string value)
        {
            if (string.IsNullOrEmpty(value)) return true;
            foreach (char c in value)
                if (!char.IsWhiteSpace(c) && c != '\u200C' && c != '\u200B')
                    return false;
            return true;
        }
    }
}
