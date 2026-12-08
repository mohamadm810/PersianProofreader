using System;
using System.Collections.Generic;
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
            public IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = "TEST", StartOffset = 1, Length = 1, OriginalText = text.Substring(1, 1) };
            }
        }

        private sealed class InvalidAnalyzer : ITextAnalyzer
        {
            public string RuleId { get { return "TEST-INVALID"; } }
            public IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = RuleId, StartOffset = 0, Length = 1, OriginalText = "not-the-source" };
            }
        }

        private sealed class InsertionAnalyzer : ITextAnalyzer
        {
            public string RuleId { get { return "TEST-INSERTION"; } }
            public IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = RuleId, StartOffset = 1, Length = 0, OriginalText = string.Empty };
            }
        }

        [TestMethod]
        public void EngineReturnsValidIssues()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            Assert.AreEqual(1, engine.Analyze("abc").Count);
        }

        [TestMethod]
        public void InvalidAnalyzerRangeFailsFast()
        {
            var engine = new AnalysisEngine(new[] { new InvalidAnalyzer() });
            Assert.ThrowsException<InvalidOperationException>(() => engine.Analyze("abc"));
        }

        [TestMethod]
        public void ZeroLengthInsertionIssueIsValid()
        {
            var engine = new AnalysisEngine(new[] { new InsertionAnalyzer() });
            var issue = engine.Analyze("abc")[0];
            Assert.AreEqual(1, issue.StartOffset);
            Assert.AreEqual(0, issue.Length);
            Assert.AreEqual(string.Empty, issue.OriginalText);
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