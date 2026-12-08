using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class SpellingServiceTests
    {
        [TestMethod]
        public void DamerauLevenshteinSupportsUnrestrictedTransposition()
        {
            Assert.AreEqual(2, DamerauLevenshtein.Distance("CA", "ABC"));
            Assert.AreEqual(1, DamerauLevenshtein.Distance("کتاب", "کتبا"));
        }

        [TestMethod]
        public void DictionaryIndexNormalizesPersianCharacterVariants()
        {
            var dictionary = new DictionaryWordIndex(new[] { "علي", "كتاب" });
            Assert.IsTrue(dictionary.Contains("علی"));
            Assert.IsTrue(dictionary.Contains("کتاب"));
            Assert.AreEqual(2, dictionary.Count);
        }


        [TestMethod]
        public void DictionaryCommentsDoNotMakeAnEmptyDictionaryNonEmpty()
        {
            var dictionary = new DictionaryWordIndex(new[] { "# comment", "   ", "" });
            Assert.AreEqual(0, dictionary.Count);
            Assert.IsFalse(dictionary.Contains("comment"));
        }

        [TestMethod]
        public void SuggestionServiceReturnsBoundedDeterministicResults()
        {
            var dictionary = new DictionaryWordIndex(new[]
            {
                "کتاب", "کتبا", "کباب", "کتابا", "کتابب", "سلام", "کتاب"
            });
            var service = new DictionarySpellingSuggestionService(dictionary);
            var suggestions = service.Suggest("کتاب", 3);
            Assert.AreEqual(3, suggestions.Count);
            Assert.IsFalse(suggestions.Contains("کتاب"));
            Assert.IsTrue(suggestions.All(word => DamerauLevenshtein.Distance("کتاب", word) <= 1));
            CollectionAssert.AreEqual(
                suggestions.OrderBy(word => DamerauLevenshtein.Distance("کتاب", word))
                    .ThenBy(word => word, System.StringComparer.Ordinal).ToArray(),
                suggestions.ToArray());
        }

        [TestMethod]
        public void SuggestionServiceSkipsUnreasonablyLongTokens()
        {
            var dictionary = new DictionaryWordIndex(new[] { new string('ا', 70) });
            var service = new DictionarySpellingSuggestionService(dictionary);
            Assert.AreEqual(0, service.Suggest(new string('ب', 70), 5).Count);
        }

        [TestMethod]
        public void PersonalVocabularySupportsAddAndRemove()
        {
            var vocabulary = new PersonalVocabulary();
            Assert.IsTrue(vocabulary.Add("نام‌خاص"));
            Assert.IsTrue(vocabulary.Contains("نام‌خاص"));
            Assert.IsTrue(vocabulary.Remove("نام‌خاص"));
            Assert.IsFalse(vocabulary.Contains("نام‌خاص"));
        }
    }
}