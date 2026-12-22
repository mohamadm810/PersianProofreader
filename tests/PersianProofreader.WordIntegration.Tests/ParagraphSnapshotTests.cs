using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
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

        [TestMethod]
        public async Task ParagraphAnalysisRemapsIssuesToFullSnapshot()
        {
            const string text = "ok\r\nbad";
            var snapshot = new WordTextSnapshot(text, 10, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 4, WordStart = 10, WordEnd = 14 },
                new WordParagraphSegment { TextStart = 4, TextLength = 3, WordStart = 20, WordEnd = 23 }
            });
            var bridge = new WordDocumentBridge(new AnalysisEngine(new ITextAnalyzer[] { new Marker() }));
            AnalysisResult result = await bridge.AnalyzeAsync(snapshot, new AnalysisOptions(), CancellationToken.None);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(4, result.Issues[0].StartOffset);
            Assert.AreEqual("bad", result.Issues[0].OriginalText);
            Assert.AreEqual(20, snapshot.GetAbsoluteStart(result.Issues[0]));
            Assert.AreEqual(23, snapshot.GetAbsoluteEnd(result.Issues[0]));
        }

        [TestMethod]
        public async Task MaximumIssueLimitAppliesAcrossAllCapturedParagraphs()
        {
            const string text = "bad\\r\\nbad\\r\\nbad";
            var snapshot = new WordTextSnapshot(text, 0, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 5, WordStart = 0, WordEnd = 5 },
                new WordParagraphSegment { TextStart = 5, TextLength = 5, WordStart = 6, WordEnd = 11 },
                new WordParagraphSegment { TextStart = 10, TextLength = 3, WordStart = 12, WordEnd = 15 }
            });
            var bridge = new WordDocumentBridge(new AnalysisEngine(new ITextAnalyzer[] { new Marker() }));
            AnalysisResult result = await bridge.AnalyzeAsync(snapshot,
                new AnalysisOptions { MaximumIssues = 2 }, CancellationToken.None);

            Assert.AreEqual(2, result.Issues.Count);
            Assert.AreEqual(0, result.Issues[0].StartOffset);
            Assert.AreEqual(5, result.Issues[1].StartOffset);
        }

        [TestMethod]
        public void RejectsOverlappingOrReversedWordCoordinates()
        {
            Assert.ThrowsException<ArgumentException>(() => new WordTextSnapshot("abcd", 0,
                new[] {
                    new WordParagraphSegment { TextStart = 0, TextLength = 2, WordStart = 10, WordEnd = 12 },
                    new WordParagraphSegment { TextStart = 2, TextLength = 2, WordStart = 11, WordEnd = 13 }
                }));
        }

        [TestMethod]
        public void WordEndUsesCapturedCoordinatesAcrossGaps()
        {
            var snapshot = new WordTextSnapshot("abcd", 10, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 2, WordStart = 10, WordEnd = 12 },
                new WordParagraphSegment { TextStart = 2, TextLength = 2, WordStart = 20, WordEnd = 22 }
            });
            Assert.AreEqual(22, snapshot.WordEnd);
            Assert.AreEqual(20, snapshot.GetAbsoluteStart(new TextIssue {
                StartOffset = 2, Length = 2, OriginalText = "cd"
            }));
        }

        [TestMethod]
        public async Task FullFallbackMatchesManualParagraphScan()
        {
            const string text = "bad\r\nbad";
            var snapshot = new WordTextSnapshot(text, 0, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 5, WordStart = 0, WordEnd = 5 },
                new WordParagraphSegment { TextStart = 5, TextLength = 3, WordStart = 8, WordEnd = 11 }
            });
            var bridge = new WordDocumentBridge(new AnalysisEngine(new ITextAnalyzer[] { new Marker() }));
            var manual = await bridge.AnalyzeAsync(snapshot, new AnalysisOptions(), CancellationToken.None);
            var fallback = await bridge.AnalyzeRangesAsync(snapshot,
                new[] { new PersianProofreader.Core.Advanced.TextRange { Start = 0, Length = text.Length } },
                new AnalysisOptions(), CancellationToken.None);
            Assert.AreEqual(2, manual.Issues.Count);
            Assert.AreEqual(manual.Issues.Count, fallback.Issues.Count);
            for (int i = 0; i < manual.Issues.Count; i++)
            {
                Assert.AreEqual(manual.Issues[i].StartOffset, fallback.Issues[i].StartOffset);
                Assert.AreEqual(manual.Issues[i].Id, fallback.Issues[i].Id);
            }
        }

        private sealed class Marker : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST_PARAGRAPH"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                int index = text.IndexOf("bad", StringComparison.Ordinal);
                if (index >= 0)
                    yield return TextIssueFactory.Create(text, AnalyzerId, Category,
                        IssueSeverity.Warning, IssueConfidence.ProbableError, index, 3, "marker", "test");
            }
        }

        [TestMethod]
        public void RejectsIncompleteOrOverlappingParagraphCoverage()
        {
            Assert.ThrowsException<ArgumentException>(() => new WordTextSnapshot("abcd", 0,
                new[] { new WordParagraphSegment { TextStart = 0, TextLength = 2, WordStart = 0, WordEnd = 2 } }));
            Assert.ThrowsException<ArgumentException>(() => new WordTextSnapshot("abcd", 0,
                new[] {
                    new WordParagraphSegment { TextStart = 0, TextLength = 2, WordStart = 0, WordEnd = 2 },
                    new WordParagraphSegment { TextStart = 1, TextLength = 2, WordStart = 2, WordEnd = 4 }
                }));
        }

        [TestMethod]
        public void ExposedCoordinatesCannotAlterSnapshot()
        {
            var snapshot = new WordTextSnapshot("abcd", 10, new[] {
                new WordParagraphSegment { TextStart = 0, TextLength = 4, WordStart = 10, WordEnd = 14 }
            });
            snapshot.Paragraphs[0].WordStart = 99;
            var issue = new TextIssue { StartOffset = 1, Length = 2, OriginalText = "bc" };
            Assert.AreEqual(11, snapshot.GetAbsoluteStart(issue));
            Assert.AreEqual(10, snapshot.Paragraphs[0].WordStart);
        }

        [TestMethod]
        public void CopiesInputParagraphCoordinates()
        {
            var segment = new WordParagraphSegment { TextStart = 0, TextLength = 4, WordStart = 10, WordEnd = 14 };
            var snapshot = new WordTextSnapshot("abcd", 10, new[] { segment });
            segment.WordStart = 99;
            var issue = new TextIssue { StartOffset = 1, Length = 2, OriginalText = "bc" };
            Assert.AreEqual(11, snapshot.GetAbsoluteStart(issue));
        }
    }
}
