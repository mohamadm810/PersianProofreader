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
        public void ManagedHunspellEngineSupportsAffixesAndCompoundRules()
        {
            string directory = Path.Combine(Path.GetTempPath(),
                "PersianProofreader-Hunspell-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string affixPath = Path.Combine(directory, "fa.aff");
                string dictionaryPath = Path.Combine(directory, "fa.dic");
                File.WriteAllText(affixPath,
                    "SET UTF-8\n" +
                    "FLAG long\n" +
                    "COMPOUNDMIN 1\n" +
                    "COMPOUNDRULE 1\n" +
                    "COMPOUNDRULE CC+CC\n" +
                    "SFX sa N 1\n" +
                    "SFX sa 0 ها .\n",
                    new UTF8Encoding(false));
                File.WriteAllText(dictionaryPath,
                    "3\nکتاب/saCC\nخانه/CC\nدانش/CC\n",
                    new UTF8Encoding(false));

                var dictionary = ManagedHunspellWordDictionary.Load(dictionaryPath, affixPath);

                Assert.IsTrue(dictionary.Contains("کتاب"));
                Assert.IsTrue(dictionary.Contains("کتابها"));
                Assert.IsTrue(dictionary.Contains("کتابخانه"));
                Assert.IsFalse(dictionary.Contains("قازقازقاز"));
                Assert.IsTrue(dictionary.Count >= 3);
            }
            finally
            {
                try { Directory.Delete(directory, true); }
                catch { /* Do not hide a primary assertion or parser failure. */ }
            }
        }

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
            Assert.IsFalse(dictionary.Contains("قازقازقاز"));
        }

    }
}