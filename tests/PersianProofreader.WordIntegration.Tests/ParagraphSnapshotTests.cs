using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.WordIntegration;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class ParagraphSnapshotTests
    {
        [TestMethod]
        public void UsesCapturedParagraphCoordinates()
        {
            var snapshot = new WordTextSnapshot("abcd", 0, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 4, WordStart = 12, WordEnd = 16 }
            });
            var issue = new TextIssue { StartOffset = 1, Length = 2, OriginalText = "bc" };
            Assert.AreEqual(13, snapshot.GetAbsoluteStart(issue));
            Assert.AreEqual(15, snapshot.GetAbsoluteEnd(issue));
        }

        [TestMethod]
        public void MissingMappingCannotBeApplied()
        {
            var snapshot = new WordTextSnapshot("abcd", 0, new WordParagraphSegment[0]);
            var issue = new TextIssue { StartOffset = 1, Length = 2, OriginalText = "bc" };
            Assert.ThrowsException<InvalidOperationException>(() => snapshot.GetAbsoluteStart(issue));
        }
    }
}
