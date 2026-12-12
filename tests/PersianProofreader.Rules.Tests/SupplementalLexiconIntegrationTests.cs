using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class SupplementalLexiconIntegrationTests
    {
        [TestMethod]
        public void SpellAnalyzerAcceptsHazmWordsWithoutSuppressingUnknownTokens()
        {
            string data = Path.Combine(System.AppContext.BaseDirectory, "data");
            var dictionary = ManagedHunspellWordDictionary.Load(
                Path.Combine(data, "fa-IR.dic"),
                Path.Combine(data, "fa-IR.aff"),
                Path.Combine(data, "upstream", "hazm", "words-frequency.txt"));
            var analyzer = new SpellAnalyzer(dictionary, new PersonalVocabulary(),
                new ManagedHunspellSuggestionService(dictionary));

            var issues = analyzer.Analyze("آبخوان میترا میدان کتاب‌ها ژقپثصز").ToArray();

            Assert.AreEqual(1, issues.Length);
            Assert.AreEqual("ژقپثصز", issues[0].OriginalText);
            Assert.IsTrue(issues[0].IsValidFor("آبخوان میترا میدان کتاب‌ها ژقپثصز"));

            var typo = analyzer.Analyze("آبخوانن").Single();
            Assert.IsTrue(typo.Suggestions.Any(x => x.Replacement == "آبخوان"));
        }
    }
}