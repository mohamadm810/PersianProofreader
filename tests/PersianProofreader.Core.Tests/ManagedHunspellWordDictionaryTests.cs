using System;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public sealed class ManagedHunspellWordDictionaryTests
    {
        [TestMethod]
        public void NativeHunspellSuggestionsAreBoundedAndDictionaryValidated()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "PersianProofreader-Hunspell-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string affixPath = Path.Combine(directory, "fa.aff");
                string dictionaryPath = Path.Combine(directory, "fa.dic");
                File.WriteAllText(affixPath, "SET UTF-8\nFLAG long\n", new UTF8Encoding(false));
                File.WriteAllText(dictionaryPath,
                    "4\nکتاب\nخانه\nمدرسه\nدانشگاه\n",
                    new UTF8Encoding(false));

                var dictionary = ManagedHunspellWordDictionary.Load(dictionaryPath, affixPath);
                var suggestions = new ManagedHunspellSuggestionService(dictionary).Suggest("کتابخ", 3);

                Assert.IsTrue(suggestions.Count <= 3);
                Assert.IsTrue(suggestions.Contains("کتاب"));
                Assert.IsTrue(suggestions.All(dictionary.Contains));
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { /* Do not hide a primary assertion or parser failure. */ }
            }
        }
        [TestMethod]
        public void SupplementalFrequencyLexiconAddsValidWordsAndRetainsFrequencyEvidence()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "PersianProofreader-Hunspell-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string affixPath = Path.Combine(directory, "fa.aff");
                string dictionaryPath = Path.Combine(directory, "fa.dic");
                string supplementalPath = Path.Combine(directory, "hazm.tsv");
                File.WriteAllText(affixPath, "SET UTF-8\nFLAG long\n", new UTF8Encoding(false));
                File.WriteAllText(dictionaryPath, "1\nکتاب\n", new UTF8Encoding(false));
                File.WriteAllText(supplementalPath, "آبخوان\t9242\tN\n", new UTF8Encoding(false));

                var dictionary = ManagedHunspellWordDictionary.Load(
                    dictionaryPath, affixPath, supplementalPath);

                Assert.IsTrue(dictionary.Contains("آبخوان"));
                Assert.AreEqual(9242, dictionary.GetFrequency("آبخوان"));
                Assert.IsTrue(dictionary.Count >= 2);
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { /* Do not hide a primary assertion or parser failure. */ }
            }
        }

        [TestMethod]
        public void SupplementalFrequencyLexiconRejectsNonWordsAndMalformedJoiners()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "PersianProofreader-Hunspell-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string affixPath = Path.Combine(directory, "fa.aff");
                string dictionaryPath = Path.Combine(directory, "fa.dic");
                string supplementalPath = Path.Combine(directory, "hazm.tsv");
                File.WriteAllText(affixPath, "SET UTF-8\nFLAG long\n", new UTF8Encoding(false));
                File.WriteAllText(dictionaryPath, "1\nکتاب\n", new UTF8Encoding(false));
                File.WriteAllText(supplementalPath,
                    "کتابخانه\t100\tN\n" +
                    "کتاب‌خانه\t200\tN\n" +
                    "123\t300\tNUM\n" +
                    "latin\t400\tX\n" +
                    "فارسی!\t500\tX\n" +
                    "الف ب\t600\tX\n" +
                    "‌کتاب\t700\tX\n" +
                    "کتاب‌\t800\tX\n" +
                    "کتاب‌‌خانه\t900\tX\n",
                    new UTF8Encoding(false));

                var dictionary = ManagedHunspellWordDictionary.Load(
                    dictionaryPath, affixPath, supplementalPath);

                Assert.IsTrue(dictionary.Contains("کتابخانه"));
                Assert.IsTrue(dictionary.Contains("کتاب‌خانه"));
                Assert.AreEqual(100, dictionary.GetFrequency("کتابخانه"));
                Assert.AreEqual(200, dictionary.GetFrequency("کتاب‌خانه"));
                string[] roots = dictionary.Words.ToArray();
                Assert.IsFalse(roots.Contains("123"));
                Assert.IsFalse(roots.Contains("latin"));
                Assert.IsFalse(roots.Contains("فارسی!"));
                Assert.IsFalse(roots.Contains("الف ب"));
                Assert.IsFalse(roots.Contains("‌کتاب"));
                Assert.IsFalse(roots.Contains("کتاب‌"));
                Assert.IsFalse(roots.Contains("کتاب‌‌خانه"));
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { /* Do not hide a primary assertion or parser failure. */ }
            }
        }

        [TestMethod]
        public void RealLilakAndHazmDictionariesLoadTogetherAndRecognizeCommonForms()
        {
            string data = Path.Combine(AppContext.BaseDirectory, "data");
            string dictionaryPath = Path.Combine(data, "fa-IR.dic");
            string affixPath = Path.Combine(data, "fa-IR.aff");
            string supplementalPath = Path.Combine(data, "upstream", "hazm", "words-frequency.txt");

            Assert.IsTrue(File.Exists(dictionaryPath));
            Assert.IsTrue(File.Exists(affixPath));
            Assert.IsTrue(File.Exists(supplementalPath));

            var dictionary = ManagedHunspellWordDictionary.Load(
                dictionaryPath, affixPath, supplementalPath);

            Assert.IsTrue(dictionary.Count > 25000);
            Assert.IsTrue(dictionary.Contains("کتاب"));
            Assert.IsTrue(dictionary.Contains("کتاب‌ها"));
            Assert.IsTrue(dictionary.Contains("آبخوان"));
            Assert.IsTrue(dictionary.GetFrequency("آبخوان") > 0);
            Assert.IsTrue(dictionary.Contains("خواستم"));
            Assert.IsTrue(dictionary.Contains("توانم"));
            Assert.IsFalse(dictionary.Contains("میخواستم"));
            Assert.IsTrue(dictionary.Contains("میدان"));
            Assert.IsFalse(dictionary.Contains("ژقپثصز"));
        }

    }
}