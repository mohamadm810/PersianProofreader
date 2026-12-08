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
        public void ArabicCharacterAnalyzerUsesDistinctRuleIds()
        {
            const string source = "\\u064A \\u0643 \\u0649 \\u0640 \\u064E \\u200B";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();
            CollectionAssert.AreEquivalent(
                new[] { "CHAR-ARABIC-YEH", "CHAR-ARABIC-KAF", "CHAR-ALEF-MAKSURA",
                    "CHAR-TATWEEL", "CHAR-DIACRITIC", "CHAR-INVISIBLE" },
                issues.Select(x => x.RuleId).ToArray());
            Assert.IsTrue(issues.All(x => x.Category == PersianProofreader.Core.Analysis.IssueCategory.Character));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void MissingSpaceAfterPersianPunctuationIsInsertionIssue()
        {
            const string source = "سلام،دنیا";
            var issue = new WhitespaceAnalyzer().Analyze(source)
                .Single(x => x.RuleId == "SPACE-AFTER-PUNCTUATION");
            Assert.AreEqual(5, issue.StartOffset);
            Assert.AreEqual(0, issue.Length);
            Assert.AreEqual(string.Empty, issue.OriginalText);
            Assert.AreEqual(" ", issue.Suggestions[0].Replacement);
            Assert.IsTrue(issue.IsValidFor(source));
        }

        [TestMethod]
        public void BracketSpacingAndTrailingWhitespaceAreReported()
        {
            const string source = "( متن )\\nپایان  \\n";
            var issues = new WhitespaceAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-AFTER-OPENING-BRACKET"));
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-BEFORE-CLOSING-BRACKET"));
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-TRAILING-LINE"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void WhitespaceAnalyzerProtectsUrlsAndEmails()
        {
            const string source = "متن https://example.com/a,b و test@example.com";
            var issues = new WhitespaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "SPACE-AFTER-PUNCTUATION" &&
                x.StartOffset == source.IndexOf(",b", System.StringComparison.Ordinal) + 1));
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