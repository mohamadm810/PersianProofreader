using System;
using System.IO;
using System.Reflection;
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
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            Assert.IsTrue(adapter.Count > 10000, "The original Virastyar dictionary should load a substantial lexicon.");
            Assert.IsTrue(adapter.Contains("کتاب"));
            Assert.IsTrue(adapter.Contains("خانه"));
        }



        [TestMethod]
        public void AnalyzerFactoryWiresOriginalVirastyarAsLiveFallbackForSpelling()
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

        [TestMethod]
        public void PrefersStableInstallDataWhenVstoAssemblyMayBeShadowLoaded()
        {
            string root = Path.Combine(Path.GetTempPath(), "VirastyarPath-" + Guid.NewGuid().ToString("N"));
            string install = Path.Combine(root, "install");
            string assembly = Path.Combine(root, "shadow-cache");
            string installedData = Path.Combine(install, "data", "upstream", "virastyar");
            string bundledData = Path.Combine(assembly, "data", "upstream", "virastyar");
            try
            {
                Directory.CreateDirectory(installedData);
                Directory.CreateDirectory(bundledData);
                File.WriteAllText(Path.Combine(installedData, "Dic.dat"), "installed");
                File.WriteAllText(Path.Combine(installedData, "Stem.dat"), "installed");
                File.WriteAllText(Path.Combine(bundledData, "Dic.dat"), "shadow");
                File.WriteAllText(Path.Combine(bundledData, "Stem.dat"), "shadow");

                Assert.AreEqual(installedData,
                    VirastyarSpellCheckerAdapter.ResolveDataDirectory(assembly, install));

                File.Delete(Path.Combine(installedData, "Dic.dat"));
                File.Delete(Path.Combine(installedData, "Stem.dat"));
                Assert.AreEqual(bundledData,
                    VirastyarSpellCheckerAdapter.ResolveDataDirectory(assembly, install));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void MissingOriginalEngineDataFailsExplicitlyInsteadOfSilentlyDowngrading()
        {
            string missingDictionary = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "Dic.dat");
            string missingStems = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "Stem.dat");

            Assert.ThrowsException<FileNotFoundException>(() =>
                new VirastyarSpellCheckerAdapter(missingDictionary, missingStems));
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
