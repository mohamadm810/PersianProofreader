using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Advanced;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class AdvancedWorkflowTests
    {
        private string TempFile() { return Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".dat"); }

        [TestMethod]
        public void LearningStorePersistsFeedbackWithoutStoringDocumentText()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.Record("SPELL", "واژه پیشنهادی", UserDecision.Rejected);
                store.Record("STYLE", "می باشد", UserDecision.Edited, "است");
                Assert.IsTrue(store.GetPriorityMultiplier("SPELL", "واژه پیشنهادی") < 1.0);
                Assert.AreEqual("است", store.GetPreferredReplacement("STYLE", "می باشد"));
                string raw = File.ReadAllText(path);
                Assert.IsFalse(raw.Contains("متن محرمانه سند"));
                var reloaded = new LocalLearningStore(path);
                Assert.IsTrue(reloaded.GetPriorityMultiplier("SPELL", "واژه پیشنهادی") < 1.0);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void LearningStoreRejectsLongOrMultilineEditedReplacement()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                Assert.ThrowsException<ArgumentException>(() =>
                    store.Record("STYLE", "عبارت", UserDecision.Edited, new string('x', 257)));
                Assert.ThrowsException<ArgumentException>(() =>
                    store.Record("STYLE", "عبارت", UserDecision.Edited, "خط اول\nخط دوم"));
                Assert.IsFalse(File.Exists(path));
                Assert.AreEqual(1.0, store.GetPriorityMultiplier("STYLE", "عبارت"), 0.000001);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void LearningStoreRecordsBatchInOneOperationAndReloadsAllFeedback()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.RecordMany(new[]
                {
                    Tuple.Create("SPELL", "واژه اول", UserDecision.Accepted),
                    Tuple.Create("SPELL", "واژه دوم", UserDecision.Rejected),
                    Tuple.Create("STYLE", "عبارت سوم", UserDecision.Accepted)
                });

                var reloaded = new LocalLearningStore(path);
                Assert.IsTrue(reloaded.GetPriorityMultiplier("SPELL", "واژه اول") > 1.0);
                Assert.IsTrue(reloaded.GetPriorityMultiplier("SPELL", "واژه دوم") < 1.0);
                Assert.IsTrue(reloaded.GetPriorityMultiplier("STYLE", "عبارت سوم") > 1.0);
                Assert.AreEqual(3, File.ReadAllLines(path).Length);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void LearningStoreRollsBackInMemoryBatchWhenPersistenceFails()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string path = Path.Combine(root, "profile.dat");
            try
            {
                Directory.CreateDirectory(root);
                var store = new LocalLearningStore(path);
                store.Record("SPELL", "بازخورد قبلی", UserDecision.Accepted);
                Directory.CreateDirectory(path + ".tmp");

                Exception persistenceError = null;
                try
                {
                    store.RecordMany(new[]
                    {
                        Tuple.Create("SPELL", "بازخورد ناموفق", UserDecision.Accepted),
                        Tuple.Create("STYLE", "بازخورد دوم ناموفق", UserDecision.Rejected)
                    });
                }
                catch (Exception ex) { persistenceError = ex; }
                Assert.IsNotNull(persistenceError, "The forced profile write must fail.");

                Assert.IsTrue(store.GetPriorityMultiplier("SPELL", "بازخورد قبلی") > 1.0);
                Assert.AreEqual(1.0, store.GetPriorityMultiplier("SPELL", "بازخورد ناموفق"), 0.000001);
                Assert.AreEqual(1, File.ReadAllLines(path).Length);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void LearningStoreRejectsInvalidBatchWithoutPersistingPartialFeedback()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                Assert.ThrowsException<ArgumentException>(() => store.RecordMany(new[]
                {
                    Tuple.Create("SPELL", "واژه معتبر", UserDecision.Accepted),
                    Tuple.Create("", "واژه نامعتبر", UserDecision.Rejected)
                }));
                Assert.IsFalse(File.Exists(path));
                Assert.AreEqual(1.0, store.GetPriorityMultiplier("SPELL", "واژه معتبر"), 0.0001);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void SuggestionLearningRankerPrioritizesAcceptedAndDemotesRejectedSuggestions()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.Record("SPELL", "پیشنهاد اول", UserDecision.Rejected);
                store.Record("SPELL", "پیشنهاد دوم", UserDecision.Accepted);
                var issue = new TextIssue
                {
                    RuleId = "SPELL",
                    Suggestions = new[]
                    {
                        new CorrectionSuggestion { Replacement = "پیشنهاد اول", Score = 1.0 },
                        new CorrectionSuggestion { Replacement = "پیشنهاد دوم", Score = 1.0 }
                    }
                };

                SuggestionLearningRanker.Apply(new[] { issue }, store);

                Assert.AreEqual("پیشنهاد دوم", issue.Suggestions[0].Replacement);
                Assert.AreEqual("پیشنهاد اول", issue.Suggestions[1].Replacement);
                Assert.IsTrue(issue.Suggestions[0].Score > issue.Suggestions[1].Score);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void LearningStoreClearRemovesPersistedAndInMemoryFeedback()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.Record("SPELL", "پیشنهاد پذیرفته", UserDecision.Accepted);
                store.Record("SPELL", "پیشنهاد ردشده", UserDecision.Rejected);
                Assert.IsTrue(File.Exists(path));

                store.Clear();

                Assert.AreEqual(1.0, store.GetPriorityMultiplier("SPELL", "پیشنهاد پذیرفته"), 0.000001);
                Assert.AreEqual(1.0, store.GetPriorityMultiplier("SPELL", "پیشنهاد ردشده"), 0.000001);
                Assert.AreEqual(0, File.ReadAllLines(path).Length);
                var reloaded = new LocalLearningStore(path);
                Assert.AreEqual(1.0, reloaded.GetPriorityMultiplier("SPELL", "پیشنهاد پذیرفته"), 0.000001);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void SuggestionLearningRankerPromotesPreferredManualEditOnlyWhenAnalyzerOffersIt()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.Record("STYLE", "می باشد", UserDecision.Edited, "است");
                var issue = new TextIssue
                {
                    RuleId = "STYLE",
                    OriginalText = "می باشد",
                    Suggestions = new[]
                    {
                        new CorrectionSuggestion { Replacement = "می‌باشد", Score = 1.0 },
                        new CorrectionSuggestion { Replacement = "است", Score = 0.8 }
                    }
                };

                SuggestionLearningRanker.Apply(new[] { issue }, store);

                Assert.AreEqual("است", issue.Suggestions[0].Replacement);
                Assert.AreEqual(2, issue.Suggestions.Length);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void SuggestionLearningRankerDoesNotInjectUnvalidatedManualEdit()
        {
            string path = TempFile();
            try
            {
                var store = new LocalLearningStore(path);
                store.Record("STYLE", "می باشد", UserDecision.Edited, "یک عبارت کاملاً تازه");
                var issue = new TextIssue
                {
                    RuleId = "STYLE",
                    OriginalText = "می باشد",
                    Suggestions = new[]
                    {
                        new CorrectionSuggestion { Replacement = "می‌باشد", Score = 1.0 },
                        new CorrectionSuggestion { Replacement = "است", Score = 0.8 }
                    }
                };

                SuggestionLearningRanker.Apply(new[] { issue }, store);

                Assert.AreEqual(2, issue.Suggestions.Length);
                Assert.IsFalse(issue.Suggestions.Any(x => x.Replacement == "یک عبارت کاملاً تازه"));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void TerminologyDictionaryFindsWholeTermsAndPersists()
        {
            string path = TempFile();
            try
            {
                var dict = new TerminologyDictionary(path);
                dict.AddOrUpdate(new TerminologyEntry { Source="machine learning", Preferred="یادگیری ماشین", Domain="فنی" });
                var matches = dict.FindMatches("machine learning is useful; machine-learning differs.");
                Assert.AreEqual(1, matches.Count);
                Assert.AreEqual("یادگیری ماشین", matches[0].Entry.Preferred);
                Assert.AreEqual(1, new TerminologyDictionary(path).Entries.Count);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void TerminologyDictionaryNormalizesEntriesAndPrefersLongestNonOverlappingMatch()
        {
            string path = TempFile();
            try
            {
                var dict = new TerminologyDictionary(path);
                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "  machine  ", Preferred = "  دستگاه  ", Domain = " فنی "
                });
                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "machine learning", Preferred = "یادگیری ماشین", Domain = "فنی"
                });

                var matches = dict.FindMatches("machine learning و machine.");
                Assert.AreEqual(2, matches.Count);
                Assert.AreEqual("machine learning", matches[0].Entry.Source);
                Assert.AreEqual("یادگیری ماشین", matches[0].Entry.Preferred);
                Assert.AreEqual("machine", matches[1].Entry.Source);
                Assert.AreEqual("فنی", matches[0].Entry.Domain);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void TerminologyDictionaryHonorsCaseSensitivityAndRejectsInvalidEntries()
        {
            string path = TempFile();
            try
            {
                var dict = new TerminologyDictionary(path);
                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "رابط برنامه‌نویسی", CaseSensitive = true
                });
                Assert.AreEqual(1, dict.FindMatches("API و api").Count);
                Assert.ThrowsException<ArgumentException>(() => dict.AddOrUpdate(
                    new TerminologyEntry { Source = " same ", Preferred = "same" }));
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => dict.AddOrUpdate(
                    new TerminologyEntry { Source = "x", Preferred = "y", Kind = (TerminologyKind)99 }));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void TerminologyDictionaryCanChangeSensitivityWithoutCreatingDuplicates()
        {
            string path = TempFile();
            try
            {
                var dict = new TerminologyDictionary(path);
                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "رابط برنامه‌نویسی", CaseSensitive = true
                });
                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "واسط برنامه‌نویسی", CaseSensitive = false
                });

                Assert.AreEqual(1, dict.Entries.Count);
                Assert.AreEqual("واسط برنامه‌نویسی", dict.Entries[0].Preferred);
                Assert.AreEqual(2, dict.FindMatches("API و api").Count);

                dict.AddOrUpdate(new TerminologyEntry
                {
                    Source = "api", Preferred = "ای‌پی‌آی", CaseSensitive = true
                });
                Assert.AreEqual(2, dict.Entries.Count);
                var matches = dict.FindMatches("API و api");
                Assert.AreEqual(2, matches.Count);
                Assert.AreEqual("واسط برنامه‌نویسی", matches[0].Entry.Preferred);
                Assert.AreEqual("ای‌پی‌آی", matches[1].Entry.Preferred);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void TerminologyDictionaryDoesNotPublishEntryWhenPersistenceFails()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string path = Path.Combine(root, "terms.dat");
            try
            {
                Directory.CreateDirectory(root);
                var dict = new TerminologyDictionary(path);
                dict.AddOrUpdate(new TerminologyEntry { Source = "old", Preferred = "قدیمی" });
                Directory.CreateDirectory(path + ".tmp");

                Assert.ThrowsException<UnauthorizedAccessException>(() => dict.AddOrUpdate(
                    new TerminologyEntry { Source = "new", Preferred = "جدید" }));
                Assert.AreEqual(1, dict.Entries.Count);
                Assert.AreEqual("old", dict.Entries[0].Source);
                Assert.AreEqual(1, new TerminologyDictionary(path).Entries.Count);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void DigitConversionUsesPersianContextAndPreservesLatinIdentifiers()
        {
            Assert.AreEqual("سال ۱۴۰۰", PersianDigitConverter.ConvertInPersianContext("سال 1400"));
            Assert.AreEqual("Word 2021 و ISO 17025", PersianDigitConverter.ConvertInPersianContext("Word 2021 و ISO 17025"));
            Assert.AreEqual("نسخه ۲ و Word 2021", PersianDigitConverter.ConvertInPersianContext("نسخه 2 و Word 2021"));
            Assert.AreEqual("64-bit", PersianDigitConverter.ConvertInPersianContext("64-bit"));
            Assert.AreEqual("", PersianDigitConverter.ConvertInPersianContext(""));
        }

        [TestMethod]
        public void PersianDateConversionRequiresFullDateAndRoundTrips()
        {
            DateTime gregorian = new DateTime(2021, 3, 21);
            string persian = PersianDateConverter.ToPersianDate(gregorian);
            Assert.AreEqual("1400/01/01", persian);
            Assert.AreEqual(gregorian, PersianDateConverter.ToGregorian(1400, 1, 1));
        }

        [TestMethod]
        public void SimilarityComparesWordShinglesAndHandlesEmptyInputs()
        {
            var same = DocumentSimilarity.Compare("این یک متن آزمایشی برای بررسی است", "این یک متن آزمایشی برای بررسی است");
            var different = DocumentSimilarity.Compare("قرارداد حقوقی طرفین", "آزمایش شیمی نفت");
            Assert.AreEqual(1.0, same.Score, 0.0001);
            Assert.IsTrue(different.Score < same.Score);
            Assert.AreEqual(1.0, DocumentSimilarity.Compare("", "").Score, 0.0001);
        }

        [TestMethod]
        public void BatchProcessorContinuesAfterDocumentErrorAndHonorsCancellation()
        {
            var docs = new[] {
                new BatchTextDocument { Name="a.txt", Text="ok" },
                new BatchTextDocument { Name="b.txt", Text="bad" },
                new BatchTextDocument { Name="c.txt", Text="later" }
            };
            var result = BatchTextProcessor.Process(docs, text => {
                if (text == "bad") throw new InvalidOperationException();
                return text.Length;
            }, CancellationToken.None);
            Assert.AreEqual(3, result.Count);
            Assert.IsFalse(result[1].Succeeded);
            Assert.AreEqual(5, result[2].Result);
            using (var source = new CancellationTokenSource()) {
                source.Cancel();
                Assert.AreEqual(0, BatchTextProcessor.Process(docs, x => x, source.Token).Count);
            }
        }

        [TestMethod]
        public void BatchProcessorPropagatesCancellationRaisedDuringDocumentProcessing()
        {
            var docs = new[]
            {
                new BatchTextDocument { Name = "cancel.txt", Text = "cancel" },
                new BatchTextDocument { Name = "later.txt", Text = "later" }
            };
            using (var source = new CancellationTokenSource())
            {
                Assert.ThrowsException<OperationCanceledException>(() =>
                    BatchTextProcessor.Process(docs, text =>
                    {
                        source.Cancel();
                        source.Token.ThrowIfCancellationRequested();
                        return text;
                    }, source.Token));
            }
        }

        [TestMethod]
        public void IncrementalPlannerExpandsAndMergesDirtyRangesToParagraphs()
        {
            string text = "paragraph one\r\nparagraph two\nparagraph three";
            var plan = IncrementalAnalysisPlanner.Build(text, new[] {
                new TextRange { Start = 2, Length = 2 },
                new TextRange { Start = 8, Length = 3 },
                new TextRange { Start = 30, Length = 2 }
            }, 0.9);
            Assert.IsFalse(plan.RequiresFullScan);
            Assert.AreEqual(2, plan.Ranges.Count);
            Assert.AreEqual("paragraph one\r\n", text.Substring(plan.Ranges[0].Start, plan.Ranges[0].Length));
            Assert.AreEqual("paragraph three", text.Substring(plan.Ranges[1].Start, plan.Ranges[1].Length));
        }

        [TestMethod]
        public void IncrementalPlannerIncludesFollowingParagraphWhenLineBreakChanges()
        {
            string text = "one\r\ntwo\r\nthree";
            var plan = IncrementalAnalysisPlanner.Build(text,
                new[] { new TextRange { Start = 3, Length = 2 } }, 0.9);

            Assert.IsFalse(plan.RequiresFullScan);
            Assert.AreEqual(1, plan.Ranges.Count);
            Assert.AreEqual("one\r\ntwo\r\n", text.Substring(
                plan.Ranges[0].Start, plan.Ranges[0].Length));
        }

        [TestMethod]
        public void IncrementalPlannerFallsBackForLargeCoverageAndRejectsStaleOffsets()
        {
            string text = "one\ntwo\nthree";
            var plan = IncrementalAnalysisPlanner.Build(text,
                new[] { new TextRange { Start = 0, Length = text.Length } }, 0.5);
            Assert.IsTrue(plan.RequiresFullScan);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                IncrementalAnalysisPlanner.Build(text, new[] { new TextRange { Start = 0, Length = text.Length + 1 } }));
        }

        [TestMethod]
        public void TextChangeDetectorFindsMinimalInsertedDeletedAndReplacedSpans()
        {
            var inserted = TextChangeDetector.Detect("alpha beta", "alpha new beta");
            Assert.IsTrue(inserted.HasChanges);
            Assert.AreEqual(6, inserted.NewStart);
            Assert.AreEqual(4, inserted.NewLength);
            Assert.AreEqual(0, inserted.OldLength);

            var deleted = TextChangeDetector.Detect("alpha new beta", "alpha beta");
            Assert.AreEqual(6, deleted.OldStart);
            Assert.AreEqual(4, deleted.OldLength);
            Assert.AreEqual(0, deleted.NewLength);

            var replaced = TextChangeDetector.Detect("prefix old suffix", "prefix new suffix");
            Assert.AreEqual("old", "prefix old suffix".Substring(replaced.OldStart, replaced.OldLength));
            Assert.AreEqual("new", "prefix new suffix".Substring(replaced.NewStart, replaced.NewLength));
        }

        [TestMethod]
        public void TextChangeDetectorHandlesNoChangeAndDoesNotSplitSurrogatePairs()
        {
            var unchanged = TextChangeDetector.Detect("متن 😀 آزمایشی", "متن 😀 آزمایشی");
            Assert.IsFalse(unchanged.HasChanges);
            Assert.AreEqual(0, unchanged.OldLength);
            Assert.AreEqual(0, unchanged.NewLength);

            string oldText = "A😀B";
            string newText = "A😃B";
            var change = TextChangeDetector.Detect(oldText, newText);
            Assert.IsTrue(change.HasChanges);
            Assert.AreEqual("😀", oldText.Substring(change.OldStart, change.OldLength));
            Assert.AreEqual("😃", newText.Substring(change.NewStart, change.NewLength));
        }

        [TestMethod]
        public void TextChangeDetectorDoesNotDropFinalSupplementaryCharacterChangesWithSharedLowSurrogate()
        {
            // U+10000 and U+10400 have different high surrogates but share U+DC00.
            string oldText = "A𐀀";
            string newText = "A𐐀";
            var change = TextChangeDetector.Detect(oldText, newText);

            Assert.IsTrue(change.HasChanges);
            Assert.AreEqual(1, change.OldStart);
            Assert.AreEqual(2, change.OldLength);
            Assert.AreEqual(1, change.NewStart);
            Assert.AreEqual(2, change.NewLength);
            Assert.AreEqual("𐀀", oldText.Substring(change.OldStart, change.OldLength));
            Assert.AreEqual("𐐀", newText.Substring(change.NewStart, change.NewLength));
        }

        [TestMethod]
        public void TerminologyDictionaryRemovesOnlyTheMatchingSourceAndDomain()
        {
            string path = TempFile();
            try
            {
                var dictionary = new TerminologyDictionary(path);
                dictionary.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "رابط برنامه‌نویسی", Domain = "فنی"
                });
                dictionary.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "شاخص عملکرد", Domain = "مدیریت"
                });

                Assert.IsFalse(dictionary.Remove("API", "نامرتبط"));
                Assert.IsTrue(dictionary.Remove("API", "فنی"));
                Assert.AreEqual(1, dictionary.Entries.Count);
                Assert.AreEqual("مدیریت", dictionary.Entries[0].Domain);
                Assert.AreEqual(1, new TerminologyDictionary(path).Entries.Count);
                Assert.IsTrue(dictionary.Remove("API", "مدیریت"));
                Assert.AreEqual(0, new TerminologyDictionary(path).Entries.Count);
                Assert.IsFalse(dictionary.Remove("API", "مدیریت"));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
        }

        [TestMethod]
        public void TerminologyDictionaryDoesNotPublishRemovalWhenPersistenceFails()
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string path = Path.Combine(root, "terms.dat");
            try
            {
                Directory.CreateDirectory(root);
                var dictionary = new TerminologyDictionary(path);
                dictionary.AddOrUpdate(new TerminologyEntry
                {
                    Source = "API", Preferred = "رابط برنامه‌نویسی", Domain = "فنی"
                });
                Directory.CreateDirectory(path + ".tmp");

                Assert.ThrowsException<UnauthorizedAccessException>(() =>
                    dictionary.Remove("API", "فنی"));
                Assert.AreEqual(1, dictionary.Entries.Count);
                Assert.AreEqual("API", dictionary.Entries[0].Source);
                Assert.AreEqual(1, new TerminologyDictionary(path).Entries.Count);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void DocxTextExtractorReadsBodyParagraphsTablesTabsAndLineBreaksOffline()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".docx");
            try
            {
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                using (var archive = new ZipArchive(file, ZipArchiveMode.Create, false))
                using (var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open(), new UTF8Encoding(false)))
                {
                    writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                        "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>" +
                        "<w:p><w:r><w:t>سلام</w:t></w:r><w:r><w:tab/></w:r><w:r><w:t>دنیا</w:t><w:br/><w:t>خط دوم</w:t></w:r></w:p>" +
                        "<w:tbl><w:tr><w:tc><w:p><w:r><w:t>خانه جدول</w:t></w:r></w:p></w:tc></w:tr></w:tbl>" +
                        "</w:body></w:document>");
                }

                string text = DocxTextExtractor.Read(path);
                StringAssert.Contains(text, "سلام\tدنیا\nخط دوم");
                StringAssert.Contains(text, "خانه جدول");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void BatchFolderReaderIncludesDocxAlongsideTextAndMarkdown()
        {
            string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string nested = Path.Combine(folder, "زیرپوشه");
            string deepNested = Path.Combine(nested, "سطح-دوم", "سطح-سوم");
            Directory.CreateDirectory(deepNested);
            string docx = Path.Combine(folder, "گزارش.docx");
            try
            {
                File.WriteAllText(Path.Combine(folder, "one.txt"), "متن اول", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(folder, "two.md"), "متن دوم", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(nested, "one.txt"), "متن زیرپوشه", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(deepNested, "deep.md"), "متن چندلایه", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(folder, "ignore.pdf"), "not a supported text input", new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(folder, "broken.docx"), "not a DOCX package", new UTF8Encoding(false));
                using (var file = new FileStream(docx, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                using (var archive = new ZipArchive(file, ZipArchiveMode.Create, false))
                using (var writer = new StreamWriter(archive.CreateEntry("word/document.xml").Open(), new UTF8Encoding(false)))
                    writer.Write("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body><w:p><w:r><w:t>متن Word</w:t></w:r></w:p></w:body></w:document>");

                var documents = BatchTextProcessor.ReadTextFolder(folder);
                Assert.AreEqual(6, documents.Count);
                Assert.IsTrue(documents.Any(x => x.Name == "گزارش.docx" && x.Text.Contains("متن Word")));
                Assert.IsTrue(documents.Any(x => x.Name == Path.Combine("زیرپوشه", "one.txt") && x.Text == "متن زیرپوشه"));
                Assert.IsTrue(documents.Any(x => x.Name == Path.Combine("زیرپوشه", "سطح-دوم", "سطح-سوم", "deep.md") && x.Text == "متن چندلایه"));
                var results = BatchTextProcessor.Process(documents, text => text, CancellationToken.None);
                Assert.AreEqual(6, results.Count);
                Assert.AreEqual(5, results.Count(x => x.Succeeded));
                Assert.IsFalse(results.Single(x => x.Name == "broken.docx").Succeeded);
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        [TestMethod]
        public void DocxTextExtractorRejectsInvalidPackagesAndUnsupportedExtensions()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".docx");
            try
            {
                File.WriteAllText(path, "not a zip archive");
                Assert.ThrowsException<InvalidDataException>(() => DocxTextExtractor.Read(path));
                Assert.ThrowsException<NotSupportedException>(() => DocxTextExtractor.ReadTextFile("sample.pdf"));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void AcademicStyleAdvisorPreservesQuotedAndUnterminatedCitations()
        {
            const string text = "«این روش می باشد» و این روش می باشد. \"در حال حاضر\" و «انجام پذیرفت";
            var suggestions = AcademicStyleAdvisor.Analyze(text);
            Assert.AreEqual(1, suggestions.Count);
            Assert.AreEqual(text.IndexOf("می باشد", text.IndexOf(" و این", StringComparison.Ordinal), StringComparison.Ordinal), suggestions[0].Start);
            Assert.AreEqual("می باشد", suggestions[0].Original);
        }

        [TestMethod]
        public void AcademicStyleAdvisorProtectsNestedQuotes()
        {
            const string text = "«نقل “در حال حاضر” و می باشد»؛ در حال حاضر";
            var suggestions = AcademicStyleAdvisor.Analyze(text);
            Assert.AreEqual(1, suggestions.Count);
            Assert.AreEqual(text.LastIndexOf("در حال حاضر", StringComparison.Ordinal), suggestions[0].Start);
        }

        [TestMethod]
        public void AcademicStyleAdvisorOffersReviewableConservativeChanges()
        {
            var suggestions = AcademicStyleAdvisor.Analyze("این روش مناسب می باشد و نتیجه به عمل می‌آید.");
            Assert.IsTrue(suggestions.Any(x => x.Original == "می باشد" && x.Replacement == "است"));
            Assert.IsTrue(suggestions.All(x => x.RequiresHumanReview));
        }

        [TestMethod]
        public void AcademicStyleAdvisorDoesNotMatchPhrasesInsideLargerWords()
        {
            var suggestions = AcademicStyleAdvisor.Analyze("این متن نمی باشد و عبارت می باشد جداگانه آمده است.");
            Assert.AreEqual(1, suggestions.Count);
            Assert.AreEqual("می باشد", suggestions[0].Original);
            Assert.AreEqual("است", suggestions[0].Replacement);
            Assert.AreEqual("عبارت می باشد جداگانه آمده است.".IndexOf("می باشد", StringComparison.Ordinal) +
                "این متن نمی باشد و عبارت می باشد جداگانه آمده است.".IndexOf("عبارت", StringComparison.Ordinal),
                suggestions[0].Start);
        }

        [TestMethod]
        public void AcademicStyleAdvisorProvidesDistinctFormalAndFluentProfiles()
        {
            var formal = AcademicStyleAdvisor.Analyze("میخوام این کار واسه فردا انجام بشه.", "رسمی");
            Assert.IsTrue(formal.Any(x => x.Original == "میخوام" && x.Replacement == "می‌خواهم"));
            Assert.IsTrue(formal.Any(x => x.Original == "واسه" && x.Replacement == "برای"));
            Assert.IsTrue(formal.All(x => x.Style == "رسمی" && x.RequiresHumanReview));

            var fluent = AcademicStyleAdvisor.Analyze("لازم به ذکر است که این روش به این دلیل که ساده است.", "روان");
            Assert.IsTrue(fluent.Any(x => x.Original == "لازم به ذکر است که"));
            Assert.IsTrue(fluent.Any(x => x.Original == "به این دلیل که" && x.Replacement == "چون"));
            Assert.IsTrue(fluent.All(x => x.Style == "روان" && x.RequiresHumanReview));

            Assert.ThrowsException<ArgumentException>(() => AcademicStyleAdvisor.Analyze("متن", "تبلیغاتی"));
        }

        [TestMethod]
        public void AcademicStyleAdvisorSuggestsDirectAcademicPhrasingAndKeepsExactOffsets()
        {
            const string text = "نمونه مورد بررسی قرار گرفت و آزمایش در حال حاضر انجام پذیرفت.";
            var suggestions = AcademicStyleAdvisor.Analyze(text);

            var reviewed = suggestions.Single(x => x.Original == "مورد بررسی قرار گرفت");
            Assert.AreEqual("بررسی شد", reviewed.Replacement);
            Assert.AreEqual(text.IndexOf("مورد بررسی قرار گرفت", StringComparison.Ordinal), reviewed.Start);
            Assert.AreEqual("مورد بررسی قرار گرفت", text.Substring(reviewed.Start, reviewed.Length));
            Assert.IsTrue(reviewed.RequiresHumanReview);

            Assert.IsTrue(suggestions.Any(x => x.Original == "در حال حاضر" && x.Replacement == "اکنون"));
            Assert.IsTrue(suggestions.Any(x => x.Original == "انجام پذیرفت" && x.Replacement == "انجام شد"));
            Assert.IsTrue(suggestions.All(x => x.RequiresHumanReview));
        }
        [TestMethod]
        public void AcademicStyleAdvisorSuggestsFuturePassiveWithoutChangingTense()
        {
            const string text = "نمونه مورد بررسی قرار خواهد گرفت و روش مورد استفاده قرار می‌گیرد.";
            var suggestions = AcademicStyleAdvisor.Analyze(text);
            var future = suggestions.Single(x => x.Original == "مورد بررسی قرار خواهد گرفت");
            Assert.AreEqual("بررسی خواهد شد", future.Replacement);
            Assert.AreEqual(future.Original, text.Substring(future.Start, future.Length));
            Assert.IsTrue(future.RequiresHumanReview);
            Assert.IsTrue(suggestions.Any(x => x.Original == "مورد استفاده قرار می‌گیرد" && x.Replacement == "استفاده می‌شود"));
        }

        [TestMethod]
        public void DocumentQualityReportCalculatesPersianTextDistributionsAndRepeatedPhrases()
        {
            const string text = "این متن است. این متن است!\nواژه واژه.";
            var issues = new[]
            {
                new TextIssue { RuleId = "A", Confidence = IssueConfidence.CertainError },
                new TextIssue { RuleId = "B", Confidence = IssueConfidence.ProbableError },
                new TextIssue { RuleId = "C", Confidence = IssueConfidence.Suspicious },
                new TextIssue { RuleId = "D", Confidence = IssueConfidence.StyleSuggestion }
            };

            DocumentQualityReport report = DocumentQualityReport.Analyze(text, issues);

            Assert.AreEqual(8, report.WordCount);
            Assert.AreEqual(3, report.SentenceCount);
            Assert.AreEqual(2, report.ParagraphCount);
            Assert.AreEqual(1, report.RepeatedWordCount);
            Assert.AreEqual(2, report.RepeatedPhraseCount);
            Assert.AreEqual(3, report.SentenceLengthDistribution["۱ تا ۱۰ واژه"]);
            Assert.AreEqual(2, report.ParagraphLengthDistribution["۱ تا ۵۰ واژه"]);
            Assert.AreEqual(1, report.CertainIssueCount);
            Assert.AreEqual(1, report.ProbableIssueCount);
            Assert.AreEqual(1, report.SuspiciousIssueCount);
            Assert.AreEqual(1, report.StyleSuggestionCount);
            StringAssert.Contains(report.ToPersianText("نمونه"), "نمرهٔ خواناییِ اعتبارسنجی‌شده");
            StringAssert.Contains(report.ToPersianText(), "۱ تا ۵۰ واژه: ۲");
        }

        [TestMethod]
        public void DocumentQualityReportCountsPersianHalfSpaceCompoundsAsSingleWordsAndUsesPersianDigits()
        {
            DocumentQualityReport report = DocumentQualityReport.Analyze("می‌روم و کتاب‌خانهٔ بزرگ است.");

            Assert.AreEqual(5, report.WordCount);
            StringAssert.Contains(report.ToPersianText(), "واژه: ۵");
            StringAssert.Contains(report.ToPersianText(), "جمله: ۱");
        }

        [TestMethod]
        public void DocumentQualityReportHandlesEmptyTextWithoutInventingReadabilityScore()
        {
            DocumentQualityReport report = DocumentQualityReport.Analyze(string.Empty);

            Assert.AreEqual(0, report.WordCount);
            Assert.AreEqual(0, report.SentenceCount);
            Assert.AreEqual(0, report.ParagraphCount);
            Assert.AreEqual(0, report.AverageSentenceWords);
            Assert.AreEqual(0, report.MedianSentenceWords);
            StringAssert.Contains(report.ToPersianText(), "نمرهٔ خواناییِ اعتبارسنجی‌شده");
        }


        [TestMethod]
        public void StylePreviewPreservesSourceAndQuotedText()
        {
            const string text = "این متن می باشد و «می باشد» نقل قول است.";
            var suggestions = AcademicStyleAdvisor.Analyze(text);
            Assert.AreEqual("این متن است و «می باشد» نقل قول است.", AcademicStyleAdvisor.BuildPreview(text, suggestions));
            Assert.AreEqual(text, AcademicStyleAdvisor.BuildPreview(text, new StyleRewriteSuggestion[0]));
        }

        [TestMethod]
        public void StylePreviewRejectsStaleAndOverlappingSuggestions()
        {
            const string text = "این متن می باشد.";
            var suggestions = AcademicStyleAdvisor.Analyze(text);
            Assert.AreEqual(1, suggestions.Count);
            Assert.ThrowsException<ArgumentException>(() => AcademicStyleAdvisor.BuildPreview("متن دیگر", suggestions));
            Assert.ThrowsException<ArgumentException>(() => AcademicStyleAdvisor.BuildPreview(text, suggestions.Concat(suggestions)));
            Assert.ThrowsException<ArgumentException>(() => AcademicStyleAdvisor.BuildPreview(text, new StyleRewriteSuggestion[] { null }));
            Assert.ThrowsException<ArgumentNullException>(() => AcademicStyleAdvisor.BuildPreview(text, null));
        }
    }
}