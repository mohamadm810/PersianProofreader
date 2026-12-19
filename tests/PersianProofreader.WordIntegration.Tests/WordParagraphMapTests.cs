using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.WordIntegration;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class WordParagraphMapTests
    {
        private static WordParagraphSegment[] Segments()
        {
            return new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 4, WordStart = 10, WordEnd = 14 },
                new WordParagraphSegment { TextStart = 4, TextLength = 3, WordStart = 20, WordEnd = 23 }
            };
        }

        [TestMethod]
        public void MapsUsingParagraphOrigin()
        {
            int start, end;
            Assert.IsTrue(WordParagraphMap.TryMap(Segments(), 5, 2, out start, out end));
            Assert.AreEqual(21, start);
            Assert.AreEqual(23, end);
        }

        [TestMethod]
        public void RejectsCrossParagraphAndNonlinearRanges()
        {
            int start, end;
            Assert.IsFalse(WordParagraphMap.TryMap(Segments(), 3, 2, out start, out end));
            var segments = Segments();
            segments[0].WordEnd++;
            Assert.IsFalse(WordParagraphMap.TryMap(segments, 0, 1, out start, out end));
        }

        [TestMethod]
        public void InsertionAtBoundaryUsesFollowingParagraph()
        {
            int start, end;
            Assert.IsTrue(WordParagraphMap.TryMap(Segments(), 4, 0, out start, out end));
            Assert.AreEqual(20, start);
            Assert.AreEqual(20, end);
        }

        [TestMethod]
        public void InsertionAtEndOfDocumentIsMapped()
        {
            int start, end;
            Assert.IsTrue(WordParagraphMap.TryMap(Segments(), 7, 0, out start, out end));
            Assert.AreEqual(23, start);
            Assert.AreEqual(23, end);
        }

        [TestMethod]
        public void OverflowingTextRangeIsRejected()
        {
            int start, end;
            Assert.IsFalse(WordParagraphMap.TryMap(Segments(), int.MaxValue, 1, out start, out end));
            Assert.IsFalse(WordParagraphMap.TryMap(Segments(), -1, 1, out start, out end));
        }

        [TestMethod]
        public void InsertionBeyondDocumentIsRejected()
        {
            int start, end;
            Assert.IsFalse(WordParagraphMap.TryMap(Segments(), 8, 0, out start, out end));
        }
    }
}
