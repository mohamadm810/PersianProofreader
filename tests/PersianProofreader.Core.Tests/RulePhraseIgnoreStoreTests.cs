using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public sealed class RulePhraseIgnoreStoreTests
    {
        private static string NewPath()
        {
            return Path.Combine(Path.GetTempPath(),
                "Nev​​isa-RulePhraseIgnore-" + Guid.NewGuid().ToString("N") + ".tsv");
        }

        private static void Cleanup(string path)
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }

        [TestMethod]
        public void ExplicitRuleAndExactPhraseChoiceSurvivesReload()
        {
            string path = NewPath();
            const string rule = "ZWNJ-MISSING-PLURAL-HAYE";
            const string phrase = "نسبتهای مختلف";
            try
            {
                RulePhraseIgnoreStore store = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(store.Add(rule, phrase));
                store.Save();

                RulePhraseIgnoreStore reloaded = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(reloaded.Contains(rule, phrase));
                Assert.IsFalse(reloaded.Contains(rule, "نسبت های مختلف"));
                Assert.IsFalse(reloaded.Contains("PUNCTUATION", phrase));
            }
            finally { Cleanup(path); }
        }

        [TestMethod]
        public void StoreDoesNotPersistDocumentNameOrRawPhraseText()
        {
            string path = NewPath();
            const string phrase = "عبارت محرمانه در سند";
            try
            {
                RulePhraseIgnoreStore store = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(store.Add("RULE-EXAMPLE", phrase));
                store.Save();

                string persisted = File.ReadAllText(path);
                Assert.IsFalse(persisted.Contains(phrase));
                Assert.IsFalse(persisted.Contains("Thesis.docx"));
                Assert.IsTrue(RulePhraseIgnoreStore.Load(path).Contains("RULE-EXAMPLE", phrase));
            }
            finally { Cleanup(path); }
        }

        [TestMethod]
        public void MalformedRowsAreIgnoredWithoutDiscardingValidChoices()
        {
            string path = NewPath();
            try
            {
                RulePhraseIgnoreStore seed = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(seed.Add("RULE-A", "عبارت الف"));
                seed.Save();
                File.AppendAllLines(path, new[] { "broken-row", "%%%\t!!!", "\t" });

                RulePhraseIgnoreStore loaded = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(loaded.Contains("RULE-A", "عبارت الف"));
                Assert.IsFalse(loaded.Contains("RULE-B", "عبارت ب"));
                loaded.Save();

                string[] lines = File.ReadAllLines(path);
                Assert.AreEqual(2, lines.Length);
                Assert.AreEqual("# NEVISA_RULE_PHRASE_IGNORE_V1", lines[0]);
            }
            finally { Cleanup(path); }
        }

        [TestMethod]
        public void DuplicateAddsAreIdempotentAndCanBeRolledBack()
        {
            string path = NewPath();
            try
            {
                RulePhraseIgnoreStore store = RulePhraseIgnoreStore.Load(path);
                Assert.IsTrue(store.Add("RULE-A", "عبارت"));
                Assert.IsFalse(store.Add("RULE-A", "عبارت"));
                Assert.IsTrue(store.Remove("RULE-A", "عبارت"));
                Assert.IsFalse(store.Contains("RULE-A", "عبارت"));
            }
            finally { Cleanup(path); }
        }
    }
}