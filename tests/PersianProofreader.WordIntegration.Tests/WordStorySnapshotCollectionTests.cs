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
    }
}
