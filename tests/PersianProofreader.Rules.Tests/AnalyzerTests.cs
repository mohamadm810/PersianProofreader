using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public class AnalyzerTests
    {
        [TestMethod]
        public void RepeatedSpacesAreReportedAtExactOffset()
        {
            var issue = new WhitespaceAnalyzer().Analyze("الف  ب").Single();
            Assert.AreEqual(3, issue.StartOffset);
            Assert.AreEqual("  ", issue.OriginalText);
            Assert.AreEqual(" ", issue.Suggestions[0].Replacement);
        }

        [TestMethod]
        public void ArabicYehIsReportedWithoutChangingSource()
        {
            const string source = "علي";
            var issue = new ArabicCharacterAnalyzer().Analyze(source).Single();
            Assert.AreEqual(2, issue.StartOffset);
            Assert.AreEqual(source, "علي");
            Assert.AreEqual("\u06CC", issue.Suggestions[0].Replacement);
        }
    }
}