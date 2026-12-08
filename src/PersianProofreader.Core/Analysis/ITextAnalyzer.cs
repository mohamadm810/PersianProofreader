using System.Collections.Generic;
using System.Threading;

namespace PersianProofreader.Core.Analysis
{
    public interface ITextAnalyzer
    {
        string AnalyzerId { get; }
        IssueCategory Category { get; }
        string RuleId { get; }
        IEnumerable<TextIssue> Analyze(string text);
        IEnumerable<TextIssue> Analyze(TextAnalysisContext context, CancellationToken cancellationToken);
    }

    public abstract class TextAnalyzerBase : ITextAnalyzer
    {
        public abstract string AnalyzerId { get; }
        public abstract IssueCategory Category { get; }
        public string RuleId { get { return AnalyzerId; } }

        public abstract IEnumerable<TextIssue> Analyze(string text);

        public virtual IEnumerable<TextIssue> Analyze(TextAnalysisContext context, CancellationToken cancellationToken)
        {
            if (context == null) throw new System.ArgumentNullException(nameof(context));
            if (cancellationToken.IsCancellationRequested) yield break;

            foreach (TextIssue issue in Analyze(context.OriginalText))
            {
                if (cancellationToken.IsCancellationRequested) yield break;
                yield return issue;
            }
        }
    }
}