using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class SentenceStructureAnalyzerTests
    {
        [DataTestMethod]
        [DataRow("\r")]
        [DataRow("\n")]
        [DataRow("\r\n")]
        [DataRow("\u000B")]
        [DataRow("\u000C")]
        public void ParagraphBoundaryPreventsTitleAndNextParagraphFromBeingMerged(string separator)
        {
            string firstParagraph = string.Join(" ", Enumerable.Repeat("واژه", 21));
            string secondParagraph = string.Join(" ", Enumerable.Repeat("عنوان", 21));
            string source = firstParagraph + separator + secondParagraph;

            var issues = new SentenceStructureAnalyzer().Analyze(source)
                .Where(x => x.RuleId == "STRUCT-LONG-SENTENCE").ToArray();

            Assert.AreEqual(0, issues.Length,
                "Two paragraphs below the 40-word threshold must not be merged into one long sentence.");
        }

        [DataTestMethod]
        [DataRow("\\r")]
        [DataRow("\\n")]
        [DataRow("\\r\\n")]
        public void ParagraphEndingCountsAsSentenceEnding(string separator)
        {
            const string paragraph = "این یک جمله فارسی بدون نشانه پایانی است";
            var issues = new SentenceStructureAnalyzer().Analyze(paragraph + separator);
            Assert.IsFalse(issues.Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
        }

        [TestMethod]
        public void LongSentenceWithinOneParagraphRemainsAnInformationOnlyNotice()
        {
            string source = string.Join(" ", Enumerable.Repeat("واژه", 41)) + ".";
            var issue = new SentenceStructureAnalyzer().Analyze(source)
                .Single(x => x.RuleId == "STRUCT-LONG-SENTENCE");

            Assert.AreEqual(source, issue.OriginalText);
            Assert.AreEqual(IssueSeverity.Information, issue.Severity);
            Assert.IsFalse(issue.CanAutoReplace);
        }
    }
}