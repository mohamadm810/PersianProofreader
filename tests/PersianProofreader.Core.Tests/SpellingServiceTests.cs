using System.Collections.Generic;
using System.IO;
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
        public void DictionaryWordIndexRejectsEntriesThatNormalizeToEmpty()
        {
            var dictionary = new DictionaryWordIndex(new[] { "\\u064e", "\\u0640" });

            Assert.AreEqual(0, dictionary.Count);
            Assert.AreEqual(0, dictionary.Words.Count());
            Assert.IsFalse(dictionary.Contains("\\u064e"));
        }

        [TestMethod]
        public void DictionaryCommentsDoNotMakeAnEmptyDictionaryNonEmpty()
        {
            var dictionary = new DictionaryWordIndex(new[] { "# comment", "   ", "" });
            Assert.AreEqual(0, dictionary.Count);
            Assert.IsFalse(dictionary.Contains("comment"));
        }

        [TestMethod]
        public void PersonalVocabularyNormalizesPersianVariantsAndSupportsAddRemove()
        {
            var vocabulary = new PersonalVocabulary(new[] { "كتاب", "علي" });

            Assert.IsTrue(vocabulary.Contains("کتاب"));
            Assert.IsTrue(vocabulary.Contains("علی"));
            Assert.IsFalse(vocabulary.Add("کتاب"));
            Assert.IsTrue(vocabulary.Add("پژوهش"));
            Assert.IsTrue(vocabulary.Remove("پژوهش"));
            Assert.IsFalse(vocabulary.Contains("پژوهش"));
        }

        [TestMethod]
        public void PersonalVocabularyRejectsEntriesThatNormalizeToEmpty()
        {
            var vocabulary = new PersonalVocabulary(new[] { "\u064e", "\u0640" });

            Assert.AreEqual(0, vocabulary.GetWords().Count);
            Assert.IsFalse(vocabulary.Add("\u064e"));
            Assert.IsFalse(vocabulary.Add("\u0640"));
            Assert.IsFalse(vocabulary.Contains("\u064e"));
            Assert.IsFalse(vocabulary.Remove("\u0640"));
            Assert.AreEqual(0, vocabulary.GetWords().Count);
        }

        [TestMethod]
        public void PersonalVocabularySaveAndLoadRoundTripAndOverwriteSafely()
        {
            string path = Path.Combine(Path.GetTempPath(), "pp-vocabulary-" + System.Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                var vocabulary = new PersonalVocabulary(new[] { "كتاب", "علي" });
                vocabulary.Save(path);
                vocabulary.Add("پژوهش");
                vocabulary.Save(path);

                PersonalVocabulary loaded = PersonalVocabulary.Load(path);
                Assert.IsTrue(loaded.Contains("کتاب"));
                Assert.IsTrue(loaded.Contains("علی"));
                Assert.IsTrue(loaded.Contains("پژوهش"));
                Assert.IsFalse(File.Exists(path + ".tmp"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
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
        public void SuggestionServiceFindsTranspositionsAndBoundedTwoEditCandidates()
        {
            var dictionary = new DictionaryWordIndex(new[]
            {
                "کتاب", "کتبا", "abcdefgh", "abXYefgh", "zzzzzzzz"
            });
            var service = new DictionarySpellingSuggestionService(dictionary);

            Assert.IsTrue(service.Suggest("کتبا", 5).Contains("کتاب"),
                "A one-edit transposition must survive the Levenshtein-index prefilter.");
            var twoEditSuggestions = service.Suggest("abcdefgh", 5);
            Assert.IsTrue(twoEditSuggestions.Contains("abXYefgh"));
            Assert.IsFalse(twoEditSuggestions.Contains("zzzzzzzz"));
        }

        [TestMethod]
        public void IndexedSuggestionSearchMatchesBruteForceForSmallExhaustiveDictionary()
        {
            const string alphabet = "abcd";
            var words = new List<string>();
            for (int length = 2; length <= 4; length++)
            {
                int count = 1 << (2 * length);
                for (int code = 0; code < count; code++)
                {
                    int remaining = code;
                    char[] characters = new char[length];
                    for (int position = length - 1; position >= 0; position--)
                    {
                        characters[position] = alphabet[remaining % alphabet.Length];
                        remaining /= alphabet.Length;
                    }
                    words.Add(new string(characters));
                }
            }

            var service = new DictionarySpellingSuggestionService(new DictionaryWordIndex(words));
            foreach (string query in words.Concat(new[] { "abcde", "badc", "dcba" }).Distinct())
            {
                int maximumDistance = query.Length <= 4 ? 1 : 2;
                string[] expected = words
                    .Select(candidate => new
                    {
                        Word = candidate,
                        Distance = DamerauLevenshtein.Distance(query, candidate)
                    })
                    .Where(item => item.Distance > 0 && item.Distance <= maximumDistance)
                    .OrderBy(item => item.Distance)
                    .ThenBy(item => item.Word, System.StringComparer.Ordinal)
                    .Take(20)
                    .Select(item => item.Word)
                    .ToArray();

                CollectionAssert.AreEqual(expected, service.Suggest(query, 20).ToArray(),
                    "Indexed candidates must match exhaustive Damerau-Levenshtein search for " + query);
            }
        }

        [TestMethod]
        public void SuggestionServiceSkipsUnreasonablyLongTokens()
        {
            var dictionary = new DictionaryWordIndex(new[] { new string('ا', 70) });
            var service = new DictionarySpellingSuggestionService(dictionary);
            Assert.AreEqual(0, service.Suggest(new string('ب', 70), 5).Count);
        }


        [TestMethod]
        public void ApplicationPathsPrefersCompleteLocalHunspellPair()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-paths-" + System.Guid.NewGuid().ToString("N"));
            string assembly = System.IO.Path.Combine(root, "assembly");
            string data = System.IO.Path.Combine(assembly, "data");
            System.IO.Directory.CreateDirectory(root);
            System.IO.Directory.CreateDirectory(data);
            try
            {
                string localDic = System.IO.Path.Combine(root, "fa-IR.dic");
                string localAff = System.IO.Path.Combine(root, "fa-IR.aff");
                System.IO.File.WriteAllText(localDic, "1\\nمحلی");
                System.IO.File.WriteAllText(localAff, "SET UTF-8");
                System.IO.File.WriteAllText(System.IO.Path.Combine(data, "fa-IR.dic"), "1\\nهمراه");
                System.IO.File.WriteAllText(System.IO.Path.Combine(data, "fa-IR.aff"), "SET UTF-8");

                Assert.AreEqual(localDic, ApplicationPaths.ResolveDictionaryPath(root, assembly));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void ApplicationPathsRejectsIncompleteLocalPairAndUsesBundledPair()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-paths-" + System.Guid.NewGuid().ToString("N"));
            string assembly = System.IO.Path.Combine(root, "assembly");
            string data = System.IO.Path.Combine(assembly, "data");
            System.IO.Directory.CreateDirectory(root);
            System.IO.Directory.CreateDirectory(data);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(root, "fa-IR.dic"), "1\\nمحلی");
                string bundledDic = System.IO.Path.Combine(data, "fa-IR.dic");
                System.IO.File.WriteAllText(bundledDic, "1\\nهمراه");
                System.IO.File.WriteAllText(System.IO.Path.Combine(data, "fa-IR.aff"), "SET UTF-8");

                Assert.AreEqual(bundledDic, ApplicationPaths.ResolveDictionaryPath(root, assembly));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void ApplicationPathsFindsDictionaryInStableVstoInstallDirectory()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-paths-" + System.Guid.NewGuid().ToString("N"));
            string assembly = System.IO.Path.Combine(root, "shadow-loaded-assembly");
            string install = System.IO.Path.Combine(root, "Programs", "PersianProofreader");
            string installData = System.IO.Path.Combine(install, "data");
            System.IO.Directory.CreateDirectory(assembly);
            System.IO.Directory.CreateDirectory(installData);
            try
            {
                string installedDic = System.IO.Path.Combine(installData, "fa-IR.dic");
                System.IO.File.WriteAllText(installedDic, "1\\nنصب‌شده");
                System.IO.File.WriteAllText(System.IO.Path.Combine(installData, "fa-IR.aff"), "SET UTF-8");

                Assert.AreEqual(installedDic,
                    ApplicationPaths.ResolveDictionaryPath(root, assembly, install));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void ApplicationPathsPreservesLegacyTextDictionaryOverride()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-paths-" + System.Guid.NewGuid().ToString("N"));
            string assembly = System.IO.Path.Combine(root, "assembly");
            string data = System.IO.Path.Combine(assembly, "data");
            System.IO.Directory.CreateDirectory(root);
            System.IO.Directory.CreateDirectory(data);
            try
            {
                string legacy = System.IO.Path.Combine(root, "persian-dictionary.txt");
                System.IO.File.WriteAllText(legacy, "واژه");
                System.IO.File.WriteAllText(System.IO.Path.Combine(data, "fa-IR.dic"), "1\\nهمراه");
                System.IO.File.WriteAllText(System.IO.Path.Combine(data, "fa-IR.aff"), "SET UTF-8");

                Assert.AreEqual(legacy, ApplicationPaths.ResolveDictionaryPath(root, assembly));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void HunspellLoaderStripsFlagsAndExcludesNonStandaloneEntries()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "persian-dictionary-" + System.Guid.NewGuid().ToString("N") + ".dic");
            try
            {
                System.IO.File.WriteAllLines(path, new[]
                {
                    "5", "کتاب/sd", "آزمایش", "ممنوع/AA", "بخش/OO", "علی/sa"
                });
                var dictionary = DictionaryWordIndex.LoadHunspell(path);
                Assert.AreEqual(3, dictionary.Count);
                Assert.IsTrue(dictionary.Contains("کتاب"));
                Assert.IsTrue(dictionary.Contains("آزمایش"));
                Assert.IsTrue(dictionary.Contains("علی"));
                Assert.IsFalse(dictionary.Contains("ممنوع"));
                Assert.IsFalse(dictionary.Contains("بخش"), "An ONLYINCOMPOUND root must not be accepted alone.");
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [TestMethod]
        public void HunspellLoaderRejectsMismatchedEntryCount()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "persian-dictionary-" + System.Guid.NewGuid().ToString("N") + ".dic");
            try
            {
                System.IO.File.WriteAllLines(path, new[] { "3", "کتاب", "خانه" });
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    DictionaryWordIndex.LoadHunspell(path));
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [TestMethod]
        public void HunspellDictionaryAppliesAffixesAndContinuationClasses()
        {
            string stem = "hunspell-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO", "NOSUGGEST !!",
                    "PFX pa N 1", "PFX pa 0 بی‌/FFUU .",
                    "SFX sd N 1", "SFX sd 0 ها/FFWW .",
                    "SFX st N 1", "SFX st 0 ترین/sg .",
                    "SFX sg N 1", "SFX sg 0 ‌ها/FFWW ."
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[]
                {
                    "6", "کتاب/sd", "نظیر/pa", "زیبا/st", "پایه/AAst", "بخش/OO", "ممنوع/!!sd"
                });

                var dictionary = HunspellWordDictionary.Load(dictionaryPath, affixPath);
                Assert.AreEqual(4, dictionary.Count, "Standalone entry filtering must exclude NEEDAFFIX and ONLYINCOMPOUND roots.");
                Assert.IsTrue(dictionary.Contains("کتابها"), "A direct suffix rule must be applied.");
                Assert.IsTrue(dictionary.Contains("بی‌نظیر"), "A prefix rule must be applied.");
                Assert.IsTrue(dictionary.Contains("زیباترین‌ها"), "A continuation class must permit a second suffix.");
                Assert.IsTrue(dictionary.Contains("پایهترین"), "NEEDAFFIX roots must be accepted only with an authorized affix.");
                Assert.IsFalse(dictionary.Contains("پایه"), "A NEEDAFFIX root must not be accepted alone.");
                Assert.IsFalse(dictionary.Contains("بخش"));
                Assert.IsTrue(dictionary.Contains("ممنوع"), "NOSUGGEST must not make a valid word unknown.");
                Assert.IsFalse(dictionary.Words.Contains("ممنوع"), "NOSUGGEST entries must be excluded from suggestions.");
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellLookupRetainsAffixRulesWithEmptySurfaceAdditions()
        {
            string stem = "hunspell-empty-add-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO",
                    "PFX pa N 1", "PFX pa foo 0 .",
                    "SFX sd N 1", "SFX sd bar 0 ."
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[]
                {
                    "2", "fooکتاب/pa", "خانهbar/sd"
                });

                var dictionary = HunspellWordDictionary.Load(dictionaryPath, affixPath);
                Assert.IsTrue(dictionary.Contains("کتاب"),
                    "A prefix rule with an empty surface addition must remain eligible.");
                Assert.IsTrue(dictionary.Contains("خانه"),
                    "A suffix rule with an empty surface addition must remain eligible.");
                Assert.IsFalse(dictionary.Contains("میز"));
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellDuplicateEntriesKeepAffixFlagsScopedToEachEntry()
        {
            string stem = "hunspell-duplicates-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO",
                    "SFX sd N 1", "SFX sd 0 ها ."
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[]
                {
                    "4", "کتاب/OO", "کتاب/sd", "خانه/OOsd", "خانه"
                });

                var dictionary = HunspellWordDictionary.Load(dictionaryPath, affixPath);
                Assert.IsTrue(dictionary.Contains("کتابها"),
                    "A valid standalone duplicate must retain its own suffix flag.");
                Assert.IsFalse(dictionary.Contains("خانهها"),
                    "A suffix flag on an ONLYINCOMPOUND homograph must not apply to a separate unflagged entry.");
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellAffixConditionsAreAppliedToTheCorrectStemBoundary()
        {
            string stem = "hunspell-boundary-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO",
                    "PFX pa N 1", "PFX pa 0 بی‌ [ک]",
                    "SFX sd N 1", "SFX sd 0 ها [ب]"
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[]
                {
                    "3", "کتاب/pa", "کتاب/sd", "خانه/sd"
                });

                var dictionary = HunspellWordDictionary.Load(dictionaryPath, affixPath);
                Assert.IsTrue(dictionary.Contains("بی‌کتاب"));
                Assert.IsFalse(dictionary.Contains("بی‌خانه"));
                Assert.IsTrue(dictionary.Contains("کتابها"));
                Assert.IsFalse(dictionary.Contains("خانهها"));
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellLoaderRejectsMalformedAffixConditionAtLoadTime()
        {
            string stem = "hunspell-condition-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO",
                    "SFX sd N 1", "SFX sd 0 ها ["
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[] { "1", "کتاب/sd" });
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    HunspellWordDictionary.Load(dictionaryPath, affixPath));
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellLoaderRejectsUnsupportedCrossProductAffixes()
        {
            string stem = "hunspell-cross-" + System.Guid.NewGuid().ToString("N");
            string dictionaryPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".dic");
            string affixPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), stem + ".aff");
            try
            {
                System.IO.File.WriteAllLines(affixPath, new[]
                {
                    "SET UTF-8", "FLAG long", "NEEDAFFIX AA", "ONLYINCOMPOUND OO",
                    "PFX pa Y 1", "PFX pa 0 بی‌/FFUU ."
                });
                System.IO.File.WriteAllLines(dictionaryPath, new[] { "1", "نظیر/pa" });
                Assert.ThrowsException<System.NotSupportedException>(() =>
                    HunspellWordDictionary.Load(dictionaryPath, affixPath));
            }
            finally
            {
                if (System.IO.File.Exists(dictionaryPath)) System.IO.File.Delete(dictionaryPath);
                if (System.IO.File.Exists(affixPath)) System.IO.File.Delete(affixPath);
            }
        }

        [TestMethod]
        public void HunspellLoaderRejectsMalformedLongFlags()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "persian-dictionary-" + System.Guid.NewGuid().ToString("N") + ".dic");
            try
            {
                System.IO.File.WriteAllLines(path, new[] { "1", "کتاب/s" });
                Assert.ThrowsException<System.IO.InvalidDataException>(() =>
                    DictionaryWordIndex.LoadHunspell(path));
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [TestMethod]
        public void PersonalVocabularySaveLoadRoundTripsNormalizedWords()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "personal-vocabulary-" + System.Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                var vocabulary = new PersonalVocabulary();
                Assert.IsTrue(vocabulary.Add("علي"));
                vocabulary.Save(path);
                var loaded = PersonalVocabulary.Load(path);
                Assert.IsTrue(loaded.Contains("علی"));
                Assert.AreEqual(1, loaded.GetWords().Count);
            }
            finally
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [TestMethod]
        public void PersonalVocabularySupportsConcurrentReadsAndWrites()
        {
            var vocabulary = new PersonalVocabulary();
            System.Threading.Tasks.Parallel.For(0, 500, i =>
            {
                string word = "واژه" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                vocabulary.Add(word);
                vocabulary.Contains(word);
                vocabulary.GetWords();
            });
            Assert.AreEqual(500, vocabulary.GetWords().Count);
        }

        [TestMethod]
        public void LocalLegacyDictionaryRemainsAnOverrideWhenBundledHunspellExists()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "persian-dictionary-path-" + System.Guid.NewGuid().ToString("N"));
            string assembly = System.IO.Path.Combine(root, "assembly");
            string localData = System.IO.Path.Combine(root, "data");
            string bundledData = System.IO.Path.Combine(assembly, "data");
            System.IO.Directory.CreateDirectory(localData);
            System.IO.Directory.CreateDirectory(bundledData);
            try
            {
                string legacy = System.IO.Path.Combine(localData, "persian-dictionary.txt");
                string localHunspell = System.IO.Path.Combine(localData, "fa-IR.dic");
                string localAffix = System.IO.Path.Combine(localData, "fa-IR.aff");
                System.IO.File.WriteAllText(legacy, "واژه");
                System.IO.File.WriteAllText(System.IO.Path.Combine(bundledData, "fa-IR.dic"), "1\nکتاب");
                System.IO.File.WriteAllText(System.IO.Path.Combine(bundledData, "fa-IR.aff"), "FLAG long");

                Assert.AreEqual(legacy,
                    ApplicationPaths.ResolveDictionaryPath(localData, assembly));

                System.IO.File.WriteAllText(localHunspell, "1\nخانه");
                Assert.AreEqual(legacy,
                    ApplicationPaths.ResolveDictionaryPath(localData, assembly),
                    "An incomplete local Hunspell pair must not hide a valid legacy override.");

                System.IO.File.WriteAllText(localAffix, "FLAG long");
                Assert.AreEqual(localHunspell,
                    ApplicationPaths.ResolveDictionaryPath(localData, assembly));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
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