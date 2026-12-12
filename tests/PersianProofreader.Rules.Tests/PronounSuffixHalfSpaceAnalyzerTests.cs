using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class PronounSuffixHalfSpaceAnalyzerTests
    {
        [TestMethod]
        public void SuggestsZwnjForPronounSuffixesOnlyAfterKnownHehEndingStems()
        {
            var dictionary = new DictionaryWordIndex(new[] { "خانه", "نوشته", "بنده" });
            var analyzer = new PronounSuffixHalfSpaceAnalyzer(dictionary);
            const string source = "خانهام و خانه ام و نوشتهات و نوشته اش و خانه‌ام";
            var issues = analyzer.Analyze(source).ToArray();

            Assert.AreEqual(4, issues.Length);
            Assert.AreEqual(issues.Length, issues.Select(x => x.RuleId).Distinct().Count());
            Assert.AreEqual("خانه‌ام",
                issues.Single(x => x.OriginalText == "خانهام").Suggestions.Single().Replacement);
            Assert.AreEqual("خانه‌ام",
                issues.Single(x => x.OriginalText == "خانه ام").Suggestions.Single().Replacement);
            Assert.AreEqual("نوشته‌ات",
                issues.Single(x => x.OriginalText == "نوشتهات").Suggestions.Single().Replacement);
            Assert.AreEqual("نوشته‌اش",
                issues.Single(x => x.OriginalText == "نوشته اش").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void DoesNotSuggestForUnknownStemsOrAlreadyCorrectHalfSpaces()
        {
            var dictionary = new DictionaryWordIndex(new[] { "خانه" });
            var analyzer = new PronounSuffixHalfSpaceAnalyzer(dictionary);
            Assert.AreEqual(0, analyzer.Analyze("خانه‌ام خانه‌ات خانه‌اش نامعلومام").Count());
        }
    }
}