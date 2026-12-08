using System.Collections.Generic;

namespace PersianProofreader.Core.Analysis
{
    public interface ITextAnalyzer
    {
        string RuleId { get; }
        IEnumerable<TextIssue> Analyze(string text);
    }
}
