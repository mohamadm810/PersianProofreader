using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class UpstreamPersianLexiconAnalyzerTests
    {
        private readonly UpstreamPersianLexiconAnalyzer _analyzer =
            new UpstreamPersianLexiconAnalyzer();

        [TestMethod]
        public void PortsHighConfidenceCommonTyposFromPersianTypoFixer()
        {
            const string source = "هوله سانیه راجب آزوقه عملت غیمه";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.AreEqual(6, issues.Length);
            Assert.AreEqual("حوله", issues.Single(x => x.OriginalText == "هوله").Suggestions.Single().Replacement);
            Assert.AreEqual("ثانیه", issues.Single(x => x.OriginalText == "سانیه").Suggestions.Single().Replacement);
            Assert.AreEqual("راجع", issues.Single(x => x.OriginalText == "راجب").Suggestions.Single().Replacement);
            Assert.AreEqual("املت", issues.Single(x => x.OriginalText == "عملت").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void PortsInflectedHamzaAndStemVariantsWithoutReplacingTheWholeWord()
        {
            const string source = "تاثیرات و تاسیسات و بنیانگزاران";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.AreEqual("تأثیرات", issues.Single(x => x.OriginalText == "تاثیر").Suggestions.Single().Replacement);
            Assert.AreEqual("تأسیسات", issues.Single(x => x.OriginalText == "تاسیس").Suggestions.Single().Replacement);
            Assert.AreEqual("بنیانگذاران", issues.Single(x => x.OriginalText == "بنیانگزار").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void CompoundSuggestionsAreExplicitlyStylisticAndNeverAutoApplied()
        {
            const string source = "این خوش حال کننده و به عنوان نمونه است.";
            var issues = _analyzer.Analyze(source).ToArray();

            var compound = issues.Single(x => x.OriginalText == "خوش حال");
            Assert.AreEqual("خوشحال", compound.Suggestions.Single().Replacement);
            Assert.AreEqual(IssueConfidence.StyleSuggestion, compound.Confidence);
            Assert.IsFalse(compound.CanAutoReplace);
            Assert.IsTrue(compound.IsValidFor(source));
        }

        [TestMethod]
        public void DoesNotFlagAlreadyCorrectCommonForms()
        {
            const string source = "حوله ثانیه راجع آذوقه املت قیمه خوشحال";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }
    }
}