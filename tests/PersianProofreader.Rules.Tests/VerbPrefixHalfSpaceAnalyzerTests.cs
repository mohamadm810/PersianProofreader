using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class VerbPrefixHalfSpaceAnalyzerTests
    {
        [TestMethod]
        public void SuggestsMiAndNemiHalfSpacesOnlyWhenTheBaseFormIsInTheDictionary()
        {
            var dictionary = new DictionaryWordIndex(new[] { "خواستم", "روم" });
            var analyzer = new VerbPrefixHalfSpaceAnalyzer(dictionary, new PersianProofreader.Core.Text.DefaultPersianTextNormalizer(), word => word == "خواستم" || word == "روم");
            const string source = "میخواستم و می خواستم و نمیخواستم و نمی خواستم";
            var issues = analyzer.Analyze(source).ToArray();

            Assert.AreEqual(4, issues.Length);
            Assert.AreEqual(issues.Length, issues.Select(x => x.RuleId).Distinct().Count());
            Assert.AreEqual("می‌خواستم",
                issues.Single(x => x.OriginalText == "میخواستم").Suggestions.Single().Replacement);
            Assert.AreEqual("می‌خواستم",
                issues.Single(x => x.OriginalText == "می خواستم").Suggestions.Single().Replacement);
            Assert.AreEqual("نمی‌خواستم",
                issues.Single(x => x.OriginalText == "نمیخواستم").Suggestions.Single().Replacement);
            Assert.AreEqual("نمی‌خواستم",
                issues.Single(x => x.OriginalText == "نمی خواستم").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void KnownLexicalWordsAndTheirPartialExceptionPrefixesAreNotSplit()
        {
            var dictionary = new DictionaryWordIndex(new[]
            {
                "میدان", "میترا", "میهن", "میوه", "میز", "خواستم"
            });
            var analyzer = new VerbPrefixHalfSpaceAnalyzer(dictionary);
            var issues = analyzer.Analyze("میدان میترا میهن میوه میز مید می‌خواستم").ToArray();
            Assert.AreEqual(0, issues.Length);
        }

        [TestMethod]
        public void DoesNotGuessVerbalPrefixWhenBaseWordIsUnknown()
        {
            var analyzer = new VerbPrefixHalfSpaceAnalyzer(new DictionaryWordIndex(new[] { "میدان" }));
            Assert.AreEqual(0, analyzer.Analyze("میخواستم نمیخواستم").Count());
        }
        [TestMethod]
        public void RealLilakAndHazmLexiconsProtectNounsAndRecognizeVerbBases()
        {
            string data = System.IO.Path.Combine(System.AppContext.BaseDirectory, "data");
            var dictionary = ManagedHunspellWordDictionary.Load(
                System.IO.Path.Combine(data, "fa-IR.dic"),
                System.IO.Path.Combine(data, "fa-IR.aff"),
                System.IO.Path.Combine(data, "upstream", "hazm", "words-frequency.txt"));
            var analyzer = new VerbPrefixHalfSpaceAnalyzer(dictionary);
            const string source = "میخواستم و می خواستم و میروم و میدان و میترا و میهن و میوه و میز و میکروسکوپی و میانگین و میلیمتر و میکروب";
            var issues = analyzer.Analyze(source).ToArray();

            Assert.AreEqual(3, issues.Length, VirastyarVerbMorphologyAdapter.LastFailure ?? "The morphology engine loaded but did not recognize the expected inflected verb forms.");
            Assert.AreEqual("می‌خواستم",
                issues.Single(x => x.OriginalText == "میخواستم").Suggestions.Single().Replacement);
            Assert.AreEqual("می‌خواستم",
                issues.Single(x => x.OriginalText == "می خواستم").Suggestions.Single().Replacement);
            Assert.AreEqual("می‌روم",
                issues.Single(x => x.OriginalText == "میروم").Suggestions.Single().Replacement);
            Assert.IsFalse(issues.Any(x => x.OriginalText == "میکروسکوپی" ||
                x.OriginalText == "میانگین" || x.OriginalText == "میلیمتر" || x.OriginalText == "میکروب"));
            Assert.IsFalse(issues.Any(x => x.OriginalText == "میدان" ||
                x.OriginalText == "میترا" || x.OriginalText == "میهن" ||
                x.OriginalText == "میوه" || x.OriginalText == "میز"));
        }

    }
}