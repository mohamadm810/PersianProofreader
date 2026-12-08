using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class AnalysisEngineTests
    {
        private sealed class FixedAnalyzer : ITextAnalyzer
        {
            public string RuleId { get { return "TEST"; } }
            public System.Collections.Generic.IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = "TEST", StartOffset = 1, Length = 1, OriginalText = text.Substring(1, 1) };
            }
        }

        [TestMethod]
        public void EngineReturnsOnlyValidIssues()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            Assert.AreEqual(1, engine.Analyze("abc").Count);
        }

        [TestMethod]
        public void IssueRejectsStaleText()
        {
            var issue = new TextIssue { StartOffset = 0, Length = 1, OriginalText = "x" };
            Assert.IsFalse(issue.IsValidFor("y"));
        }

        [TestMethod]
        public void NullTextIsRejected()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[0]);
            Assert.ThrowsException<ArgumentNullException>(() => engine.Analyze(null));
        }
    }
}
