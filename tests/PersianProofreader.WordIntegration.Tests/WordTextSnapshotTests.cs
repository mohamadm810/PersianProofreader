using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Advanced;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.WordIntegration;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class WordTextSnapshotTests
    {
        [TestMethod]
        public void SnapshotMapsUtf16IssueOffsetsToAbsoluteWordPositions()
        {
            var snapshot = new WordTextSnapshot("الف😀 کتاب", 125);
            var issue = new TextIssue
            {
                RuleId = "TEST",
                Category = IssueCategory.Spelling,
                Severity = IssueSeverity.Warning,
                Confidence = IssueConfidence.ProbableError,
                StartOffset = 6,
                Length = 4,
                OriginalText = "کتاب"
            };

            Assert.AreEqual(131, snapshot.GetAbsoluteStart(issue));
            Assert.AreEqual(135, snapshot.GetAbsoluteEnd(issue));
            Assert.AreEqual(135, snapshot.WordEnd);
        }

        [TestMethod]
        public async Task WordSnapshotAnalysisRunsWithoutWordComObjects()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[0]);
            var bridge = new WordDocumentBridge(engine);
            var snapshot = new WordTextSnapshot("متن نمونه", 40);

            AnalysisResult result = await bridge.AnalyzeAsync(snapshot, new AnalysisOptions(),
                CancellationToken.None);

            Assert.AreEqual("متن نمونه", result.OriginalText);
            Assert.AreEqual(0, result.Issues.Count);
            Assert.IsFalse(result.IsCancelled);
        }

        [TestMethod]
        public async Task WordBridgeReportsAnalyzerProgressToTheCaller()
        {
            var bridge = new WordDocumentBridge(
                new AnalysisEngine(new ITextAnalyzer[] { new MarkerAnalyzer() }));
            var progress = new RecordingProgress();
            await bridge.AnalyzeAsync(new WordTextSnapshot("bad word", 0),
                new AnalysisOptions(), CancellationToken.None, progress);

            Assert.IsNotNull(progress.Last);
            Assert.AreEqual("Completed", progress.Last.Stage);
            Assert.AreEqual(100, progress.Last.PercentComplete);
            Assert.AreEqual(1, progress.Last.TotalAnalyzers);
        }

        private sealed class RecordingProgress : IProgress<AnalysisProgress>
        {
            public AnalysisProgress Last { get; private set; }
            public void Report(AnalysisProgress value) { Last = value; }
        }

        [TestMethod]
        public async Task SelectedSnapshotKeepsItsDocumentOrigin()
        {
            var bridge = new WordDocumentBridge(
                new AnalysisEngine(new ITextAnalyzer[] { new MarkerAnalyzer() }));
            var selected = new WordTextSnapshot("bad word", 125);
            AnalysisResult result = await bridge.AnalyzeAsync(selected, new AnalysisOptions(),
                CancellationToken.None);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(0, result.Issues[0].StartOffset);
            Assert.AreEqual(125, selected.GetAbsoluteStart(result.Issues[0]));
            Assert.AreEqual(128, selected.GetAbsoluteEnd(result.Issues[0]));
        }

        [TestMethod]
        public async Task IncrementalBridgeAnalyzesOnlyDirtyParagraphAndRemapsAbsoluteOffsets()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[] { new MarkerAnalyzer() });
            var bridge = new WordDocumentBridge(engine);
            string text = "first paragraph\r\nbad word\r\nlast paragraph";
            var snapshot = new WordTextSnapshot(text, 100);

            AnalysisResult result = await bridge.AnalyzeRangesAsync(snapshot,
                new[] { new TextRange { Start = 18, Length = 1 } },
                new AnalysisOptions { ContextLength = 8 }, CancellationToken.None);

            Assert.AreEqual(text, result.OriginalText);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(17, result.Issues[0].StartOffset);
            Assert.AreEqual("bad", result.Issues[0].OriginalText);
            Assert.IsTrue(result.Issues[0].IsValidFor(text));
            Assert.AreEqual("agraph\r\n", result.Issues[0].ContextBefore);
        }

        [TestMethod]
        public async Task ChangedParagraphAnalysisUsesSnapshotDiffAndIgnoresUnchangedParagraphs()
        {
            var bridge = new WordDocumentBridge(
                new AnalysisEngine(new ITextAnalyzer[] { new MarkerAnalyzer() }));
            var previous = new WordTextSnapshot("first paragraph\r\nok word\r\nlast paragraph", 0);
            var current = new WordTextSnapshot("first paragraph\r\nbad word\r\nlast paragraph", 0);

            AnalysisResult result = await bridge.AnalyzeChangedParagraphsAsync(previous, current,
                new AnalysisOptions(), CancellationToken.None);

            Assert.AreEqual(current.Text, result.OriginalText);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(17, result.Issues[0].StartOffset);
            Assert.AreEqual("bad", result.Issues[0].OriginalText);
        }

        [TestMethod]
        public void IncrementalIssueMergerPreservesUnaffectedIssuesAndShiftsFollowingOffsets()
        {
            string oldText = "bad first\r\nok\r\nbad last";
            string newText = "bad first\r\nbad\r\nbad last";
            var oldSnapshot = new WordTextSnapshot(oldText, 0);
            var newSnapshot = new WordTextSnapshot(newText, 0);

            TextIssue first = TextIssueFactory.Create(oldText, "TEST", IssueCategory.Spelling,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 0, 3, "marker", "test");
            TextIssue last = TextIssueFactory.Create(oldText, "TEST", IssueCategory.Spelling,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 15, 3, "marker", "test");
            TextIssue changed = TextIssueFactory.Create(newText, "TEST", IssueCategory.Spelling,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 11, 3, "marker", "test");

            IReadOnlyList<TextIssue> merged = IncrementalIssueMerger.Merge(oldSnapshot,
                newSnapshot, new[] { first, last }, new[] { changed });

            Assert.AreEqual(3, merged.Count);
            Assert.AreEqual(0, merged[0].StartOffset);
            Assert.AreEqual(11, merged[1].StartOffset);
            Assert.AreEqual(16, merged[2].StartOffset);
            Assert.IsTrue(merged.All(x => x.IsValidFor(newText)));
        }

        [TestMethod]
        public void IncrementalIssueMergerInvalidatesZeroLengthFindingAtEditedEof()
        {
            string oldText = "این پاراگراف نخست برای حفظ زمینه است.\r\nاین پاراگراف دوم نیز برای آزمون است.\r\nمتن فارسی بدون نشانه";
            string newText = oldText + ".";
            var oldSnapshot = new WordTextSnapshot(oldText, 0);
            var newSnapshot = new WordTextSnapshot(newText, 0);
            TextIssue missingTerminator = TextIssueFactory.Create(oldText,
                "STRUCT-MISSING-SENTENCE-END", IssueCategory.SuspiciousStructure,
                IssueSeverity.Warning, IssueConfidence.ProbableError,
                oldText.Length, 0, "نشانهٔ پایان جمله لازم است", "test");

            IReadOnlyList<TextIssue> merged = IncrementalIssueMerger.Merge(oldSnapshot,
                newSnapshot, new[] { missingTerminator }, new TextIssue[0]);

            Assert.AreEqual(0, merged.Count,
                "Appending a sentence terminator must invalidate the old zero-width EOF finding.");
        }

        [TestMethod]
        public async Task IncrementalBridgeReanalyzesBothParagraphsWhenLineBreakIsInserted()
        {
            var bridge = new WordDocumentBridge(
                new AnalysisEngine(new ITextAnalyzer[] { new MarkerAnalyzer() }));
            var previous = new WordTextSnapshot("okbad", 0);
            var current = new WordTextSnapshot("ok\r\nbad", 0);

            AnalysisResult result = await bridge.AnalyzeChangedParagraphsAsync(previous, current,
                new AnalysisOptions(), CancellationToken.None);

            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual(4, result.Issues[0].StartOffset);
            Assert.AreEqual("bad", result.Issues[0].OriginalText);
        }

        [TestMethod]
        public void IncrementalIssueMergerDropsOldFindingsWhenParagraphsAreJoinedOrSplit()
        {
            string joinedOldText = "ok\r\nbad";
            string joinedNewText = "okbad";
            var oldJoined = new WordTextSnapshot(joinedOldText, 0);
            var newJoined = new WordTextSnapshot(joinedNewText, 0);
            TextIssue oldSecondParagraphIssue = TextIssueFactory.Create(joinedOldText, "TEST",
                IssueCategory.Spelling, IssueSeverity.Warning, IssueConfidence.ProbableError,
                4, 3, "marker", "test");

            IReadOnlyList<TextIssue> afterJoin = IncrementalIssueMerger.Merge(oldJoined,
                newJoined, new[] { oldSecondParagraphIssue }, new TextIssue[0]);
            Assert.AreEqual(0, afterJoin.Count);

            string splitOldText = "okbad";
            string splitNewText = "ok\r\nbad";
            var oldSplit = new WordTextSnapshot(splitOldText, 0);
            var newSplit = new WordTextSnapshot(splitNewText, 0);
            TextIssue oldSameParagraphIssue = TextIssueFactory.Create(splitOldText, "TEST",
                IssueCategory.Spelling, IssueSeverity.Warning, IssueConfidence.ProbableError,
                2, 3, "marker", "test");

            IReadOnlyList<TextIssue> afterSplit = IncrementalIssueMerger.Merge(oldSplit,
                newSplit, new[] { oldSameParagraphIssue }, new TextIssue[0]);
            Assert.AreEqual(0, afterSplit.Count);
        }

        private sealed class MarkerAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST_MARKER"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }

            public override IEnumerable<TextIssue> Analyze(string text)
            {
                int index = text.IndexOf("bad", System.StringComparison.Ordinal);
                if (index >= 0)
                    yield return TextIssueFactory.Create(text, AnalyzerId, Category,
                        IssueSeverity.Warning, IssueConfidence.ProbableError,
                        index, 3, "marker", "test marker");
            }
        }

        [TestMethod]
        public void SnapshotRejectsIssuesWhoseSourceTextDoesNotMatch()
        {
            var snapshot = new WordTextSnapshot("متن اصلی", 10);
            var issue = new TextIssue
            {
                RuleId = "TEST",
                Category = IssueCategory.Spelling,
                Severity = IssueSeverity.Warning,
                Confidence = IssueConfidence.ProbableError,
                StartOffset = 0,
                Length = 3,
                OriginalText = "متن اشتباه"
            };

            Assert.ThrowsException<ArgumentException>(() => snapshot.GetAbsoluteStart(issue));
            Assert.ThrowsException<ArgumentException>(() => snapshot.GetAbsoluteEnd(issue));
        }

        [TestMethod]
        public void SnapshotRejectsNegativeWordPositionsAndIntegerOverflow()
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => new WordTextSnapshot("متن", -1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => new WordTextSnapshot("x", int.MaxValue));
        }

        [TestMethod]
        public void SnapshotRejectsNullText()
        {
            Assert.ThrowsException<ArgumentNullException>(
                () => new WordTextSnapshot(null, 0));
        }

        [TestMethod]
        public void SnapshotMapsEmptyIssueAtEndBoundaryWithoutChangingOffsets()
        {
            var snapshot = new WordTextSnapshot("متن", 20);
            var issue = new TextIssue
            {
                RuleId = "BOUNDARY",
                Category = IssueCategory.Whitespace,
                Severity = IssueSeverity.Information,
                Confidence = IssueConfidence.Suspicious,
                StartOffset = 3,
                Length = 0,
                OriginalText = string.Empty
            };

            Assert.AreEqual(23, snapshot.GetAbsoluteStart(issue));
            Assert.AreEqual(23, snapshot.GetAbsoluteEnd(issue));
            Assert.AreEqual(23, snapshot.WordEnd);
        }

        [TestMethod]
        public void SnapshotRejectsNegativeAndOutOfRangeIssueOffsets()
        {
            var snapshot = new WordTextSnapshot("متن", 7);
            var negative = new TextIssue
            {
                RuleId = "NEGATIVE",
                StartOffset = -1,
                Length = 1,
                OriginalText = "م"
            };
            var beyondEnd = new TextIssue
            {
                RuleId = "BEYOND",
                StartOffset = 3,
                Length = 1,
                OriginalText = "x"
            };

            Assert.ThrowsException<ArgumentException>(() => snapshot.GetAbsoluteStart(negative));
            Assert.ThrowsException<ArgumentException>(() => snapshot.GetAbsoluteEnd(beyondEnd));
        }
        [TestMethod]
        public async Task LargePageSnapshotsAreAnalyzedWithoutTruncation()
        {
            var bridge = new WordDocumentBridge(new AnalysisEngine(new ITextAnalyzer[0]));
            foreach (int targetLength in new[] { 100000, 500000 })
            {
                const string unit = "واژه نمونه. ";
                string text = string.Concat(Enumerable.Repeat(unit, targetLength / unit.Length)) +
                    new string('ا', targetLength % unit.Length);
                var snapshot = new WordTextSnapshot(text, 500);

                AnalysisResult result = await bridge.AnalyzeAsync(snapshot,
                    new AnalysisOptions(), CancellationToken.None);

                Assert.IsFalse(result.IsCancelled);
                Assert.AreEqual(text.Length, result.OriginalText.Length);
                Assert.AreEqual(text, result.OriginalText);
                Assert.AreEqual(0, result.Issues.Count);
            }
        }

    }
}
