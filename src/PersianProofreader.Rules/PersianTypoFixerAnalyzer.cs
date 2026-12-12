using System;
using System.Collections.Generic;
using System.Linq;
using DiffPlex;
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
            if (text.Length == 0 || text.IndexOfAny(new[] { '\u0600', '\u0601', '\u0602', '\u0603',
                '\u0604', '\u0605', '\u0606', '\u0607', '\u0608', '\u0609', '\u060A',
                '\u060B', '\u060C', '\u060D', '\u060E', '\u060F', '\u0610', '\u0611',
                '\u0612', '\u0613', '\u0614', '\u0615', '\u0616', '\u0617', '\u0618',
                '\u0619', '\u061A', '\u061B', '\u061C', '\u061D', '\u061E', '\u061F',
                '\u0620', '\u0621', '\u0622', '\u0623', '\u0624', '\u0625', '\u0626',
                '\u0627', '\u0628', '\u0629', '\u062A', '\u062B', '\u062C', '\u062D',
                '\u062E', '\u062F', '\u0630', '\u0631', '\u0632', '\u0633', '\u0634',
                '\u0635', '\u0636', '\u0637', '\u0638', '\u0639', '\u063A', '\u063B',
                '\u063C', '\u063D', '\u063E', '\u063F', '\u0640', '\u0641', '\u0642',
                '\u0643', '\u0644', '\u0645', '\u0646', '\u0647', '\u0648', '\u0649',
                '\u064A', '\u067E', '\u0686', '\u0698', '\u06A9', '\u06AF', '\u06CC' }) < 0)
                return Enumerable.Empty<TextIssue>();

            string corrected = _runtime.FixText(text);
            if (string.Equals(text, corrected, StringComparison.Ordinal))
                return Enumerable.Empty<TextIssue>();

            DiffResult diff = new Differ().CreateCharacterDiffs(text, corrected, false);
            var issues = new List<TextIssue>();
            foreach (DiffBlock block in diff.DiffBlocks.OrderBy(x => x.DeleteStartA))
            {
                if (block.DeleteStartA < 0 || block.DeleteCountA < 0 ||
                    block.DeleteStartA > text.Length - block.DeleteCountA ||
                    block.InsertStartB < 0 || block.InsertCountB < 0 ||
                    block.InsertStartB > corrected.Length - block.InsertCountB)
                    continue;

                string original = text.Substring(block.DeleteStartA, block.DeleteCountA);
                string replacement = corrected.Substring(block.InsertStartB, block.InsertCountB);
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
                    block.DeleteStartA,
                    block.DeleteCountA,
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
