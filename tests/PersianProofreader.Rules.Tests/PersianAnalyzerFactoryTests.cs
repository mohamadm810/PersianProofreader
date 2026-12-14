using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class PersianAnalyzerFactoryTests
    {
        [TestMethod]
        public void FactoryRegistersFullUpstreamTypoEngineInsteadOfLegacySubset()
        {
            var analyzers = PersianAnalyzerFactory.Create();

            Assert.IsTrue(analyzers.Any(analyzer => analyzer is PersianTypoFixerAnalyzer),
                "The full upstream review-only typo engine must be part of the production pipeline.");
            Assert.IsFalse(analyzers.Any(analyzer => analyzer is UpstreamPersianLexiconAnalyzer),
                "The old curated subset must not run beside the full engine and duplicate findings.");
        }

        [TestMethod]
        public void FactoryWiresOriginalVirastyarAsRequiredDictionaryAndSuggestionFallback()
        {
            var spellAnalyzer = PersianAnalyzerFactory.Create()
                .OfType<SpellAnalyzer>()
                .Single();
            var fallbackDictionary = typeof(SpellAnalyzer).GetField("_fallbackDictionary",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var fallbackSuggestions = typeof(SpellAnalyzer).GetField("_fallbackSuggestions",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(fallbackDictionary);
            Assert.IsNotNull(fallbackSuggestions);
            Assert.IsInstanceOfType(fallbackDictionary.GetValue(spellAnalyzer),
                typeof(VirastyarSpellCheckerAdapter));
            Assert.IsInstanceOfType(fallbackSuggestions.GetValue(spellAnalyzer),
                typeof(VirastyarSpellCheckerAdapter));
        }
    }
}
