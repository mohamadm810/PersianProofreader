using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class VirastyarCharacterIntegrationTests
    {
        private readonly ArabicCharacterAnalyzer _analyzer = new ArabicCharacterAnalyzer();

        [TestMethod]
        public void UsesUpstreamMapForArabicKafYehAndArabicPresentationForms()
        {
            const string source = "ك ي ﺍ";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.IsTrue(issues.Any(x => x.OriginalText == "ك" && x.Suggestions.Any(s => s.Replacement == "ک")));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "ي" && x.Suggestions.Any(s => s.Replacement == "ی")));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "ﺍ" && x.Suggestions.Any(s => s.Replacement == "ا")));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.Single(x => x.OriginalText == "ك").CanAutoReplace);
            Assert.IsTrue(issues.Single(x => x.OriginalText == "ي").CanAutoReplace);
            Assert.IsFalse(issues.Single(x => x.OriginalText == "ﺍ").CanAutoReplace,
                "Presentation-form compatibility suggestions must remain review-only.");
        }

        [TestMethod]
        public void BomRemainsAnInvisibleControlInsteadOfBeingTreatedAsPresentationForm()
        {
            const string source = "متن\uFEFF";
            var issue = _analyzer.Analyze(source).Single();

            Assert.AreEqual("CHAR-INVISIBLE", issue.RuleId);
            Assert.AreEqual("\uFEFF", issue.OriginalText);
            Assert.IsFalse(issue.CanAutoReplace);
        }

        [TestMethod]
        public void UsesUpstreamMapForAdditionalArabicKafAndYehForms()
        {
            const string source = "\u06AA \uFEDA \uFEF1";
            var issues = _analyzer.Analyze(source).OrderBy(x => x.StartOffset).ToArray();

            Assert.AreEqual(3, issues.Length);
            CollectionAssert.AreEqual(new[] { "\u06AA", "\uFEDA", "\uFEF1" },
                issues.Select(x => x.OriginalText).ToArray());
            CollectionAssert.AreEqual(new[] { "ک", "ک", "ی" },
                issues.Select(x => x.Suggestions.Single().Replacement).ToArray());
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void ReplacesLegacyAlternativeHalfSpacesButDoesNotRewriteStandardZwnj()
        {
            const string source = "می​روم و می‌روم";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.AreEqual(1, issues.Count(x => x.OriginalText == "​" &&
                x.Suggestions.Any(s => s.Replacement == "‌")));
            Assert.IsFalse(issues.Any(x => x.OriginalText == "‌"));
        }

        [TestMethod]
        public void ArabicDigitsRemainOwnedByNumberStyleAnalyzer()
        {
            const string source = "سال ١٤٠٥";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
            var numberIssues = new NumberStyleAnalyzer().Analyze(source).ToArray();
            Assert.IsTrue(numberIssues.Any(x => x.RuleId == "NUM-ARABIC-DIGITS-IN-PERSIAN"));
        }

        [TestMethod]
        public void DoesNotFlagAlreadyStandardPersianText()
        {
            const string source = "این یک متن فارسی با ک و ی و نیم‌فاصله است.";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }
    }
}
