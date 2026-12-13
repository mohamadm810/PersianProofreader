using System;
using System.Linq;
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
            Assert.IsTrue(Environment.Is64BitProcess, "The original Virastyar engine must load in the 64-bit process used by Word 2021.");
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            Assert.IsTrue(adapter.Count > 10000, "The original Virastyar dictionary should load a substantial lexicon.");
            Assert.IsTrue(adapter.Contains("کتاب"));
            Assert.IsTrue(adapter.Contains("خانه"));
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
