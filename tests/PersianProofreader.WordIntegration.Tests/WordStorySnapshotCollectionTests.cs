using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.WordIntegration;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class WordStorySnapshotCollectionTests
    {
        [TestMethod]
        public void CollectionKeepsOffsetsAndIdentitySeparateAcrossStories()
        {
            var main = new WordStoryTextSnapshot(1, 1, new WordTextSnapshot("متن یکسان", 0));
            var header = new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("متن یکسان", 500));
            var footer = new WordStoryTextSnapshot(8, 2, new WordTextSnapshot("پابرگ", 900));
            var collection = new WordStorySnapshotCollection(new[] { main, header, footer });

            WordStoryTextSnapshot found;
            Assert.IsTrue(collection.TryGet(7, 1, out found));
            Assert.AreSame(header, found);
            Assert.AreEqual(500, found.TextSnapshot.WordStart);
            Assert.IsFalse(collection.TryGet(7, 2, out found));
            Assert.AreEqual(3, collection.Stories.Count);
        }

        [TestMethod]
        public void CollectionRejectsDuplicateStoryIdentity()
        {
            var first = new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("header", 10));
            var duplicate = new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("other", 20));
            Assert.ThrowsException<ArgumentException>(() =>
                new WordStorySnapshotCollection(new[] { first, duplicate }));
        }

        [TestMethod]
        public void CollectionRejectsNullInputAndNullEntries()
        {
            Assert.ThrowsException<ArgumentNullException>(() =>
                new WordStorySnapshotCollection(null));
            Assert.ThrowsException<ArgumentException>(() =>
                new WordStorySnapshotCollection(new WordStoryTextSnapshot[] { null }));
        }

        [TestMethod]
        public void StorySnapshotRequiresPositiveIdentityAndTextSnapshot()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                new WordStoryTextSnapshot(0, 1, new WordTextSnapshot("x", 0)));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                new WordStoryTextSnapshot(1, 0, new WordTextSnapshot("x", 0)));
            Assert.ThrowsException<ArgumentNullException>(() =>
                new WordStoryTextSnapshot(1, 1, null));
        }

        [TestMethod]
        public void CollectionDoesNotExposeMutableInputArray()
        {
            var original = new[]
            {
                new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("header", 10))
            };
            var collection = new WordStorySnapshotCollection(original);
            original[0] = new WordStoryTextSnapshot(8, 1, new WordTextSnapshot("footer", 20));

            WordStoryTextSnapshot found;
            Assert.IsTrue(collection.TryGet(7, 1, out found));
            Assert.AreEqual("header", found.TextSnapshot.Text);
        }

        [TestMethod]
        public async System.Threading.Tasks.Task CoordinatorAnalyzesStoriesIndependentlyAndPreservesIdentity()
        {
            var main = new WordStoryTextSnapshot(1, 1, new WordTextSnapshot("متن اصلی", 0));
            var header = new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("متن سربرگ", 400));
            var footer = new WordStoryTextSnapshot(10, 2, new WordTextSnapshot("متن پابرگ", 800));
            var collection = new WordStorySnapshotCollection(new[] { main, header, footer });
            var bridge = new WordDocumentBridge(
                new PersianProofreader.Core.Analysis.AnalysisEngine(
                    new PersianProofreader.Core.Analysis.ITextAnalyzer[0]));

            var results = await WordStoryAnalysisCoordinator.AnalyzeAsync(collection, bridge,
                new PersianProofreader.Core.Analysis.AnalysisOptions(),
                System.Threading.CancellationToken.None);

            Assert.AreEqual(3, results.Count);
            Assert.AreEqual(1, results[0].StoryType);
            Assert.AreEqual(7, results[1].StoryType);
            Assert.AreEqual(1, results[1].StoryIndex);
            Assert.AreEqual(10, results[2].StoryType);
            Assert.AreEqual(2, results[2].StoryIndex);
            Assert.AreEqual("متن سربرگ", results[1].Analysis.OriginalText);
            Assert.AreEqual(400, results[1].Snapshot.WordStart);
        }

        [TestMethod]
        public async System.Threading.Tasks.Task CoordinatorReportsProgressPerStory()
        {
            var collection = new WordStorySnapshotCollection(new[]
            {
                new WordStoryTextSnapshot(1, 1, new WordTextSnapshot("main", 0)),
                new WordStoryTextSnapshot(7, 1, new WordTextSnapshot("header", 100))
            });
            var bridge = new WordDocumentBridge(
                new PersianProofreader.Core.Analysis.AnalysisEngine(
                    new PersianProofreader.Core.Analysis.ITextAnalyzer[0]));
            var progress = new System.Collections.Generic.List<WordStoryAnalysisProgress>();
            var reporter = new InlineStoryProgress(progress);

            await WordStoryAnalysisCoordinator.AnalyzeAsync(collection, bridge,
                new PersianProofreader.Core.Analysis.AnalysisOptions(),
                System.Threading.CancellationToken.None, reporter);

            Assert.AreEqual(4, progress.Count);
            Assert.AreEqual(0, progress[0].CompletedStories);
            Assert.AreEqual(50, progress[1].PercentComplete);
            Assert.AreEqual(100, progress[3].PercentComplete);
        }

        private sealed class InlineStoryProgress : IProgress<WordStoryAnalysisProgress>
        {
            private readonly System.Collections.Generic.IList<WordStoryAnalysisProgress> _items;
            public InlineStoryProgress(System.Collections.Generic.IList<WordStoryAnalysisProgress> items)
            { _items = items; }
            public void Report(WordStoryAnalysisProgress value) { _items.Add(value); }
        }
    }
}
