using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public sealed class WordSnapshotVerifierTests
    {
        [TestMethod]
        public void UnchangedSnapshotDoesNotReadAnyLiveWordRange()
        {
            var snapshot = new WordTextSnapshot("first\r\nsecond\r\n", 50);
            int reads = 0;

            bool valid = WordSnapshotVerifier.VerifyChangedParagraphs(snapshot, snapshot,
                (start, end) => { reads++; return string.Empty; });

            Assert.IsTrue(valid);
            Assert.AreEqual(0, reads);
        }

        [TestMethod]
        public void VerifiesOnlyTheDirtyParagraphAndUsesAbsoluteWordPositions()
        {
            string previousText = "first paragraph\r\nok word\r\nlast paragraph";
            string currentText = "first paragraph\r\nbad word\r\nlast paragraph";
            var previous = new WordTextSnapshot(previousText, 100);
            var current = new WordTextSnapshot(currentText, 100);
            int expectedStart = currentText.IndexOf("bad", StringComparison.Ordinal);
            int expectedEnd = currentText.IndexOf("\r\n", expectedStart, StringComparison.Ordinal) + 2;
            int reads = 0;

            bool valid = WordSnapshotVerifier.VerifyChangedParagraphs(previous, current,
                (start, end) =>
                {
                    reads++;
                    Assert.AreEqual(100 + expectedStart, start);
                    Assert.AreEqual(100 + expectedEnd, end);
                    return currentText.Substring(start - current.WordStart, end - start);
                });

            Assert.IsTrue(valid);
            Assert.AreEqual(1, reads);
        }

        [TestMethod]
        public void RejectsDirtyParagraphThatChangedAgainDuringAnalysis()
        {
            var previous = new WordTextSnapshot("first\r\nok word\r\nlast", 0);
            var current = new WordTextSnapshot("first\r\nbad word\r\nlast", 0);

            bool valid = WordSnapshotVerifier.VerifyChangedParagraphs(previous, current,
                (start, end) => "newer text\r\n");

            Assert.IsFalse(valid);
        }

        [TestMethod]
        public void FallsBackToWholeSnapshotWhenDirtyParagraphCoverageIsHigh()
        {
            var previous = new WordTextSnapshot("one\r\ntwo", 50);
            var current = new WordTextSnapshot("one\r\nbad", 50);
            int reads = 0;

            bool valid = WordSnapshotVerifier.VerifyChangedParagraphs(previous, current,
                (start, end) =>
                {
                    reads++;
                    Assert.AreEqual(current.WordStart, start);
                    Assert.AreEqual(current.WordEnd, end);
                    return current.Text;
                });

            Assert.IsTrue(valid);
            Assert.AreEqual(1, reads);
        }

        [TestMethod]
        public void RejectsDifferentWordRangeOriginWithoutReadingText()
        {
            var previous = new WordTextSnapshot("old text", 10);
            var current = new WordTextSnapshot("new text", 11);
            int reads = 0;

            bool valid = WordSnapshotVerifier.VerifyChangedParagraphs(previous, current,
                (start, end) => { reads++; return current.Text; });

            Assert.IsFalse(valid);
            Assert.AreEqual(0, reads);
        }


        [TestMethod]
        public void ParagraphRangeMapsCaretPositionToTheCapturedParagraph()
        {
            var snapshot = new WordTextSnapshot("first\r\nsecond\r\nthird\r\n", 100);

            var range = WordParagraphChangeDetector.GetParagraphRange(snapshot, 108);

            Assert.IsNotNull(range);
            Assert.AreEqual(7, range.Start);
            Assert.AreEqual(8, range.Length);
            Assert.AreEqual("second\r\n", snapshot.Text.Substring(range.Start, range.Length));
        }

        [TestMethod]
        public void ParagraphRangeRejectsPositionsOutsideTheSnapshot()
        {
            var snapshot = new WordTextSnapshot("first\r\nsecond", 100);

            Assert.IsNull(WordParagraphChangeDetector.GetParagraphRange(snapshot, 99));
            Assert.IsNull(WordParagraphChangeDetector.GetParagraphRange(snapshot, 200));
        }


        [TestMethod]
        public void ParagraphChangeDetectorAcceptsUniqueShortParagraphs()
        {
            var snapshot = new WordTextSnapshot("a\r\nlonger paragraph\r\n", 50);

            Assert.IsTrue(WordParagraphChangeDetector.IsUnchanged(snapshot, 50, "a\r\n"));
        }

        [TestMethod]
        public void ParagraphChangeDetectorRecognizesAnUnambiguousUnchangedParagraph()
        {
            var snapshot = new WordTextSnapshot("first\r\nsecond\r\nthird\r\n", 100);

            Assert.IsTrue(WordParagraphChangeDetector.IsUnchanged(snapshot, 107, "second\r\n"));
        }

        [TestMethod]
        public void ParagraphChangeDetectorUsesAbsoluteOffsetEvenWhenTextRepeats()
        {
            var snapshot = new WordTextSnapshot("same\r\nsame\r\n", 100);

            Assert.IsTrue(WordParagraphChangeDetector.IsUnchanged(snapshot, 106, "same\r\n"));
            Assert.IsFalse(WordParagraphChangeDetector.IsUnchanged(snapshot, 107, "same\r\n"));
        }

        [TestMethod]
        public void ParagraphChangeDetectorRejectsChangedTextAndShiftedOffsets()
        {
            var snapshot = new WordTextSnapshot("first\r\nsecond\r\nthird\r\n", 100);

            Assert.IsFalse(WordParagraphChangeDetector.IsUnchanged(snapshot, 107, "changed\r\n"));
            Assert.IsFalse(WordParagraphChangeDetector.IsUnchanged(snapshot, 108, "second\r\n"));
        }
    }
}