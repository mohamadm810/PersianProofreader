using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public class SemanticAmbiguityAnalyzerTests
    {
        [TestMethod]
        public void AmbiguousBazarFormsAreReviewOnlyAndNeverAutoApplied()
        {
            const string source = "بزارم اینجا؛ بزاریم کار را؛ بزارید برود؛ بزار.";
            var issues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(4, issues.Length);
            Assert.IsTrue(issues.All(x => x.Severity == IssueSeverity.Information));
            Assert.IsTrue(issues.All(x => x.Confidence == IssueConfidence.Suspicious));
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "بزارم" && x.Suggestions.Single().Replacement == "بذارم"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void SemanticPairsUseExactPhraseContextAndPreserveOffsets()
        {
            const string source = "حیات خلوت و هول محور و حل دادن و غریب‌الوقوع";
            var issues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(4, issues.Length);
            Assert.IsTrue(issues.Any(x => x.OriginalText == "حیات خلوت" && x.Suggestions[0].Replacement == "حیاط خلوت"));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "هول محور" && x.Suggestions[0].Replacement == "حول محور"));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "حل دادن" && x.Suggestions[0].Replacement == "هل دادن"));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "غریب‌الوقوع" && x.Suggestions[0].Replacement == "قریب‌الوقوع"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace));
        }

        [TestMethod]
        public void CorrectSemanticFormsAreNotReported()
        {
            const string source = "بذارم، حیاط خلوت، نمازگزار، خدمتگزار، هول شدم، حول محور، هل دادن، قریب‌الوقوع، خواستگار";
            Assert.AreEqual(0, new SemanticAmbiguityAnalyzer().Analyze(source).Count());
        }

        [TestMethod]
        public void BoundedWordMatchesDoNotFireInsideLongerWords()
        {
            const string source = "میزان، میدان، حیات‌بخش، خدمتگذارانه";
            var issues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText == "بزار" || x.OriginalText == "حیات" ||
                x.OriginalText == "خدمتگذار"));
        }

        [TestMethod]
        public void SemanticRulesRespectMixedTokenBoundariesAndPersianPunctuation()
        {
            const string embedded = "WordبزارWord 123بزار ۴بزار _بزار_ بزار_ _بزار";
            Assert.AreEqual(0, new SemanticAmbiguityAnalyzer().Analyze(embedded).Count(),
                "Semantic warnings must not match inside identifiers or numeric tokens.");

            const string separated = "Word، بزار، Word";
            var issue = new SemanticAmbiguityAnalyzer().Analyze(separated).Single();
            Assert.AreEqual("بزار", issue.OriginalText);
            Assert.AreEqual(separated.IndexOf("بزار", System.StringComparison.Ordinal), issue.StartOffset);
            Assert.IsTrue(issue.IsValidFor(separated));
        }

        [TestMethod]
        public void StandaloneHayatIsOnlyAWarning()
        {
            const string source = "حیات ارزشمند است.";
            var issue = new SemanticAmbiguityAnalyzer().Analyze(source).Single();
            Assert.AreEqual("حیات", issue.OriginalText);
            Assert.AreEqual("حیاط؟", issue.Suggestions.Single().Replacement);
            Assert.IsFalse(issue.CanAutoReplace);
        }
        [TestMethod]
        public void SemanticAnalyzerCoversGozarAndNearHomophoneFamiliesAsReviewOnly()
        {
            const string source = "نمازگذار نمازگذاران خدمتگذار خوابگذار سپاسگذار شکرگذار حول شدم حول شد حول شده می‌خاست خاستگار حیات خانه";
            var issues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(12, issues.Length);
            Assert.AreEqual("نمازگزار", issues.Single(x => x.OriginalText == "نمازگذار").Suggestions.Single().Replacement);
            Assert.AreEqual("خدمتگزار", issues.Single(x => x.OriginalText == "خدمتگذار").Suggestions.Single().Replacement);
            Assert.AreEqual("هول شدم", issues.Single(x => x.OriginalText == "حول شدم").Suggestions.Single().Replacement);
            Assert.AreEqual("هول شد", issues.Single(x => x.OriginalText == "حول شد").Suggestions.Single().Replacement);
            Assert.AreEqual("هول شده", issues.Single(x => x.OriginalText == "حول شده").Suggestions.Single().Replacement);
            Assert.AreEqual("می‌خواست", issues.Single(x => x.OriginalText == "می‌خاست").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.Severity == IssueSeverity.Information &&
                x.Confidence == IssueConfidence.Suspicious && !x.CanAutoReplace));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

    }
}