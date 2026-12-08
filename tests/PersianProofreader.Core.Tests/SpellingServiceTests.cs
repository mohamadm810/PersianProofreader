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