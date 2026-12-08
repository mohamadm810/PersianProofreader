using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.WordIntegration;
using System.Threading;
using System.Threading.Tasks;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class WordTextSnapshotTests
    {
        [TestMethod]
        public void SnapshotMapsUtf16IssueOffsetsToAbsoluteWordPositions()
        {
            var snapshot = new WordTextSnapshot("الف😀 کتاب", 125);
            var issue = new TextIssue
            {
                RuleId = "TEST",
                Category = IssueCategory.Spelling,
                Severity = IssueSeverity.Warning,
                Confidence = IssueConfidence.ProbableError,
                StartOffset = 6,
                Length = 4,
                OriginalText = "کتاب"
            };

            Assert.AreEqual(131, snapshot.GetAbsoluteStart(issue));
            Assert.AreEqual(135, snapshot.GetAbsoluteEnd(issue));
            Assert.AreEqual(135, snapshot.WordEnd);
        }

        [TestMethod]
        public async Task WordSnapshotAnalysisRunsWithoutWordComObjects()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[0]);
            var bridge = new WordDocumentBridge(engine);
            var snapshot = new WordTextSnapshot("متن نمونه", 40);

            AnalysisResult result = await bridge.AnalyzeAsync(snapshot, new AnalysisOptions(),
                CancellationToken.None);

            Assert.AreEqual("متن نمونه", result.OriginalText);
            Assert.AreEqual(0, result.Issues.Count);
            Assert.IsFalse(result.IsCancelled);
        }

        [TestMethod]
        public void SnapshotRejectsIssuesWhoseSourceTextDoesNotMatch()
        {
            var snapshot = new WordTextSnapshot("متن اصلی", 10);
            var issue = new TextIssue
            {
                RuleId = "TEST",
                Category = IssueCategory.Spelling,
                Severity = IssueSeverity.Warning,
                Confidence = IssueConfidence.ProbableError,
                StartOffset = 0,
                Length = 3,
                OriginalText = "متن اشتباه"
            };

            Assert.ThrowsException<System.ArgumentException>(() => snapshot.GetAbsoluteStart(issue));
            Assert.ThrowsException<System.ArgumentException>(() => snapshot.GetAbsoluteEnd(issue));
        }
    }
}
