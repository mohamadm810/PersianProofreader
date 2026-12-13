using System;
using System.IO;
using System.Linq;
using PersianProofreader.Core.Spelling;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class VirastyarSpellCheckerAdapterTests
    {
        [TestMethod]
        public void LoadsOriginalOfflineDictionaryAndRecognizesCommonPersianWords()
        {
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            Assert.IsTrue(adapter.Count > 10000, "The original Virastyar dictionary should load a substantial lexicon.");
            Assert.IsTrue(adapter.Contains("کتاب"));
            Assert.IsTrue(adapter.Contains("خانه"));
        }

        [TestMethod]
        public void OriginalEngineRecognizesAnUnseparatedVerbFormMissingFromHunspell()
        {
            string data = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            var hunspell = ManagedHunspellWordDictionary.Load(
                Path.Combine(data, "fa-IR.dic"),
                Path.Combine(data, "fa-IR.aff"),
                Path.Combine(data, "upstream", "hazm", "words-frequency.txt"));
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            Assert.IsFalse(hunspell.Contains("میخواستم"),
                "This regression word is intentionally absent from the primary Hunspell lexicon.");
            Assert.IsTrue(adapter.Contains("میخواستم"),
                "The morphology-aware Virastyar engine should recognize this common unseparated verb form.");
        }

        [TestMethod]
        public void OriginalEngineSuggestsCorrectionForCommonTransposition()
        {
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();
            var suggestions = adapter.Suggest("کتبا", 12);

            Assert.IsTrue(suggestions.Contains("کتاب"),
                "Virastyar should recover the transposed letters in this common Persian word.");
        }
    }
}
