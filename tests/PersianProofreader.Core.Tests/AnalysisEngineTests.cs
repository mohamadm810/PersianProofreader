using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Threading;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class AnalysisEngineTests
    {
        private sealed class FixedAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = "TEST", StartOffset = 1, Length = 1, OriginalText = text.Substring(1, 1) };
            }
        }

        private sealed class TrackingAnalyzer : TextAnalyzerBase
        {
            public int Calls { get; private set; }
            public override string AnalyzerId { get { return "TEST-TRACKING"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                Calls++;
                yield return new TextIssue
                {
                    RuleId = RuleId, StartOffset = 0, Length = 1,
                    OriginalText = text.Substring(0, 1)
                };
            }
        }

        private sealed class InvalidClassificationAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-INVALID-CLASSIFICATION"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue
                {
                    RuleId = RuleId, Category = (IssueCategory)999,
                    StartOffset = 0, Length = 1, OriginalText = text.Substring(0, 1)
                };
            }
        }

        private sealed class MismatchedCategoryAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-MISMATCHED-CATEGORY"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue
                {
                    RuleId = RuleId, Category = IssueCategory.Whitespace,
                    StartOffset = 0, Length = 1, OriginalText = text.Substring(0, 1)
                };
            }
        }

        private sealed class InvalidSuggestionAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-INVALID-SUGGESTION"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue
                {
                    RuleId = RuleId, StartOffset = 0, Length = 1,
                    OriginalText = text.Substring(0, 1),
                    Suggestions = new[] { (CorrectionSuggestion)null }
                };
            }
        }

        private sealed class ReusedIssueAnalyzer : TextAnalyzerBase
        {
            public TextIssue SharedIssue { get; private set; }
            public ReusedIssueAnalyzer()
            {
                SharedIssue = new TextIssue
                {
                    Id = RuleId, RuleId = RuleId, Category = IssueCategory.Spelling,
                    StartOffset = 1, Length = 1, OriginalText = "b",
                    ContextBefore = "analyzer-owned",
                    Suggestions = new[] { new CorrectionSuggestion { Replacement = "safe", Score = 1.0 } }
                };
            }
            public override string AnalyzerId { get { return "TEST-REUSED-ISSUE"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return SharedIssue;
            }
        }

        private sealed class InvalidAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-INVALID"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = RuleId, StartOffset = 0, Length = 1, OriginalText = "not-the-source" };
            }
        }


        private sealed class DuplicateAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-DUPLICATE"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                var issue = new TextIssue
                {
                    Id = string.Empty, RuleId = "TEST-DUPLICATE-RULE", StartOffset = 0, Length = 1,
                    OriginalText = text.Substring(0, 1)
                };
                yield return issue;
                yield return new TextIssue
                {
                    RuleId = "TEST-DUPLICATE-RULE", StartOffset = 0, Length = 1,
                    OriginalText = text.Substring(0, 1)
                };
            }
        }


        private sealed class SuggestionAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-SUGGESTIONS"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue
                {
                    RuleId = "TEST-SUGGESTIONS", StartOffset = 0, Length = 1,
                    OriginalText = text.Substring(0, 1),
                    Suggestions = new[]
                    {
                        new CorrectionSuggestion { Replacement = "a" },
                        new CorrectionSuggestion { Replacement = "b" },
                        new CorrectionSuggestion { Replacement = "c" },
                        new CorrectionSuggestion { Replacement = "d" },
                        new CorrectionSuggestion { Replacement = "e" },
                        new CorrectionSuggestion { Replacement = "f" }
                    }
                };
            }
        }

        private sealed class InsertionAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-INSERTION"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue { RuleId = RuleId, StartOffset = 1, Length = 0, OriginalText = string.Empty };
            }
        }


        [TestMethod]
        public void DetailedAnalysisAddsContextAndReportsProgress()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            var progress = new ProgressCollector();
            var result = engine.Analyze("abc", new AnalysisOptions { ContextLength = 1 },
                CancellationToken.None, progress);
            Assert.AreEqual(1, result.Issues.Count);
            Assert.AreEqual("a", result.Issues[0].ContextBefore);
            Assert.AreEqual("c", result.Issues[0].ContextAfter);
            Assert.IsFalse(result.IsCancelled);
            Assert.IsTrue(progress.Items.Count >= 2);
            Assert.AreEqual(100, progress.Items[progress.Items.Count - 1].PercentComplete);
        }

        [TestMethod]
        public void EngineSnapshotsCallerOptionsBeforeProgressCallbacks()
        {
            var options = new AnalysisOptions { IncludeInformational = true };
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            var result = engine.Analyze("abc", options, CancellationToken.None,
                new MutatingOptionsProgress(options));
            Assert.IsFalse(options.IncludeInformational);
            Assert.AreEqual(1, result.Issues.Count);
        }

        [TestMethod]
        public void DetailedAnalysisHonorsInformationFilterAndMaximumIssues()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            var filtered = engine.Analyze("abc", new AnalysisOptions { IncludeInformational = false },
                CancellationToken.None);
            Assert.AreEqual(0, filtered.Issues.Count);

            var limited = engine.Analyze("abc", new AnalysisOptions { MaximumIssues = 1 },
                CancellationToken.None);
            Assert.AreEqual(1, limited.Issues.Count);
        }

        [TestMethod]
        public void DetailedAnalysisHonorsCancellationBeforeStarting()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            var result = engine.Analyze("abc", new AnalysisOptions(), new CancellationToken(true));
            Assert.IsTrue(result.IsCancelled);
            Assert.AreEqual(0, result.Issues.Count);
        }



        private sealed class ThrowingCancellationAnalyzer : TextAnalyzerBase
        {
            private readonly CancellationTokenSource _source;
            public ThrowingCancellationAnalyzer(CancellationTokenSource source) { _source = source; }
            public override string AnalyzerId { get { return "TEST-CANCEL-THROW"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text) { yield break; }
            public override IEnumerable<TextIssue> Analyze(TextAnalysisContext context, CancellationToken cancellationToken)
            {
                _source.Cancel();
                throw new OperationCanceledException(cancellationToken);
            }
        }

        private sealed class CancellingProgress : IProgress<AnalysisProgress>
        {
            private readonly CancellationTokenSource _source;
            private readonly string _stage;
            public CancellingProgress(CancellationTokenSource source, string stage = "Analyzing")
            {
                _source = source;
                _stage = stage;
            }
            public void Report(AnalysisProgress value)
            {
                if (value.Stage == _stage) _source.Cancel();
            }
        }

        private sealed class ProgressCollector : IProgress<AnalysisProgress>
        {
            public readonly List<AnalysisProgress> Items = new List<AnalysisProgress>();
            public void Report(AnalysisProgress value) { Items.Add(value); }
        }

        private sealed class MutatingOptionsProgress : IProgress<AnalysisProgress>
        {
            private readonly AnalysisOptions _options;
            public MutatingOptionsProgress(AnalysisOptions options) { _options = options; }
            public void Report(AnalysisProgress value)
            {
                if (value.Stage == "Analyzing") _options.IncludeInformational = false;
            }
        }

        private sealed class CancellingNormalizer : IPersianTextNormalizer
        {
            private readonly CancellationTokenSource _source;
            public CancellingNormalizer(CancellationTokenSource source) { _source = source; }
            public NormalizedText Normalize(string text)
            {
                var result = new DefaultPersianTextNormalizer().Normalize(text);
                _source.Cancel();
                return result;
            }
        }

        private sealed class CancellingTokenizer : IPersianTokenizer
        {
            private readonly CancellationTokenSource _source;
            public CancellingTokenizer(CancellationTokenSource source) { _source = source; }
            public IReadOnlyList<PersianToken> Tokenize(string text)
            {
                var result = new DefaultPersianTokenizer().Tokenize(text);
                _source.Cancel();
                return result;
            }
        }


        [TestMethod]
        public void DetailedAnalysisHonorsCancellationDuringProgressCallback()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            using (var source = new CancellationTokenSource())
            {
                var result = engine.Analyze("abc", new AnalysisOptions(), source.Token,
                    new CancellingProgress(source));
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, result.Issues.Count);
            }
        }


        [TestMethod]
        public void CancellationFromAnalyzingProgressSkipsAnalyzerInvocation()
        {
            using (var source = new CancellationTokenSource())
            {
                var analyzer = new TrackingAnalyzer();
                var engine = new AnalysisEngine(new[] { analyzer });
                var result = engine.Analyze("abc", new AnalysisOptions(), source.Token,
                    new CancellingProgress(source));
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, analyzer.Calls);
                Assert.AreEqual(0, result.Issues.Count);
            }
        }

        [TestMethod]
        public void CancellationFromAnalyzerCompletedProgressIsReflectedInResult()
        {
            using (var source = new CancellationTokenSource())
            {
                var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
                var result = engine.Analyze("abc", new AnalysisOptions(), source.Token,
                    new CancellingProgress(source, "AnalyzerCompleted"));
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(1, result.Issues.Count);
            }
        }

        [TestMethod]
        public void CancellationFromAnalyzerSkippedProgressIsReflectedInResult()
        {
            using (var source = new CancellationTokenSource())
            {
                var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
                var result = engine.Analyze("abc",
                    new AnalysisOptions { DisabledCategories = { IssueCategory.Spelling } },
                    source.Token, new CancellingProgress(source, "AnalyzerSkipped"));
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, result.Issues.Count);
            }
        }

        [TestMethod]
        public void TokenDrivenOperationCanceledExceptionIsNotReportedAsAnalyzerError()
        {
            using (var source = new CancellationTokenSource())
            {
                var engine = new AnalysisEngine(new[] { new ThrowingCancellationAnalyzer(source) });
                var result = engine.Analyze("abc",
                    new AnalysisOptions { ContinueOnAnalyzerError = true }, source.Token);
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, result.AnalyzerErrors.Count);
            }
        }

        [TestMethod]
        public void EngineReturnsValidIssues()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            Assert.AreEqual(1, engine.Analyze("abc").Count);
        }

        [TestMethod]
        public void InvalidAnalyzerRangeFailsFast()
        {
            var engine = new AnalysisEngine(new[] { new InvalidAnalyzer() });
            Assert.ThrowsException<InvalidOperationException>(() => engine.Analyze("abc"));
        }

        [TestMethod]
        public void EngineClonesAnalyzerIssuesAndSuggestionPayloadsBeforeProcessing()
        {
            var analyzer = new ReusedIssueAnalyzer();
            var engine = new AnalysisEngine(new[] { analyzer });
            var result = engine.Analyze("abc", new AnalysisOptions { ContextLength = 1 },
                CancellationToken.None);
            TextIssue returned = result.Issues.Single();

            Assert.AreEqual("a", returned.ContextBefore);
            Assert.AreEqual("analyzer-owned", analyzer.SharedIssue.ContextBefore);
            Assert.AreEqual("TEST-REUSED-ISSUE", analyzer.SharedIssue.Id);
            analyzer.SharedIssue.Suggestions[0].Replacement = "mutated";
            Assert.AreEqual("safe", returned.Suggestions[0].Replacement);
        }

        [TestMethod]
        public void InvalidIssueClassificationFailsFast()
        {
            var engine = new AnalysisEngine(new[] { new InvalidClassificationAnalyzer() });
            Assert.ThrowsException<InvalidOperationException>(() => engine.Analyze("abc"));
        }

        [TestMethod]
        public void EngineRejectsIssueOutsideAnalyzerDeclaredCategory()
        {
            var engine = new AnalysisEngine(new[] { new MismatchedCategoryAnalyzer() });
            Assert.ThrowsException<InvalidOperationException>(() => engine.Analyze("abc"));
        }

        [TestMethod]
        public void EngineRejectsNullCorrectionSuggestion()
        {
            var engine = new AnalysisEngine(new[] { new InvalidSuggestionAnalyzer() });
            Assert.ThrowsException<InvalidOperationException>(() => engine.Analyze("abc"));
        }

        [TestMethod]
        public void EngineRebuildsIssueContextFromAuthoritativeSourceRange()
        {
            var engine = new AnalysisEngine(new[] { new SpoofedContextAnalyzer() });
            var issue = engine.Analyze("abcdef",
                new AnalysisOptions { ContextLength = 1 }, CancellationToken.None).Issues.Single();
            Assert.AreEqual("a", issue.ContextBefore);
            Assert.AreEqual("c", issue.ContextAfter);
        }

        private sealed class SpoofedContextAnalyzer : TextAnalyzerBase
        {
            public override string AnalyzerId { get { return "TEST-SPOOFED-CONTEXT"; } }
            public override IssueCategory Category { get { return IssueCategory.Spelling; } }
            public override IEnumerable<TextIssue> Analyze(string text)
            {
                yield return new TextIssue
                {
                    RuleId = RuleId, StartOffset = 1, Length = 1,
                    OriginalText = text.Substring(1, 1),
                    ContextBefore = "wrong", ContextAfter = "wrong"
                };
            }
        }

        [TestMethod]
        public void ZeroLengthInsertionIssueIsValid()
        {
            var engine = new AnalysisEngine(new[] { new InsertionAnalyzer() });
            var issue = engine.Analyze("abc")[0];
            Assert.AreEqual(1, issue.StartOffset);
            Assert.AreEqual(0, issue.Length);
            Assert.AreEqual(string.Empty, issue.OriginalText);
        }

        [TestMethod]
        public void IssueRejectsStaleText()
        {
            var issue = new TextIssue { StartOffset = 0, Length = 1, OriginalText = "x" };
            Assert.IsFalse(issue.IsValidFor("y"));
        }


        [TestMethod]
        public void IssueRequiresExplicitOriginalTextEvenForInsertion()
        {
            var issue = new TextIssue { StartOffset = 1, Length = 0, OriginalText = null };
            Assert.IsFalse(issue.IsValidFor("abc"));
        }


        [TestMethod]
        public void AnalysisOptionsCanDisableRulesAndCategories()
        {
            var options = new AnalysisOptions();
            Assert.IsTrue(options.IsRuleEnabled("TEST"));
            Assert.IsTrue(options.IsCategoryEnabled(IssueCategory.Spelling));
            options.DisabledRuleIds.Add("TEST");
            options.DisabledCategories.Add(IssueCategory.Spelling);
            Assert.IsFalse(options.IsRuleEnabled("TEST"));
            Assert.IsFalse(options.IsCategoryEnabled(IssueCategory.Spelling));
            Assert.AreEqual(5, options.MaxSuggestionsPerIssue);
        }

        [TestMethod]
        public void TextIssueFactoryCreatesExactStableRangeAndContext()
        {
            var issue = TextIssueFactory.Create("abcdef", "TEST-RULE", IssueCategory.Spelling,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 2, 2,
                "message", "explanation", contextLength: 2);
            var same = TextIssueFactory.Create("abcdef", "TEST-RULE", IssueCategory.Spelling,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 2, 2,
                "message", "explanation", contextLength: 2);
            Assert.AreEqual("cd", issue.OriginalText);
            Assert.AreEqual("ab", issue.ContextBefore);
            Assert.AreEqual("ef", issue.ContextAfter);
            Assert.AreEqual(issue.Id, same.Id);
            Assert.IsTrue(issue.IsValidFor("abcdef"));
        }

        [TestMethod]
        public void TextIssueFactorySupportsInsertionRanges()
        {
            var issue = TextIssueFactory.Create("abc", "TEST-INSERT", IssueCategory.Whitespace,
                IssueSeverity.Warning, IssueConfidence.ProbableError, 1, 0,
                "insert", "explanation");
            Assert.AreEqual(string.Empty, issue.OriginalText);
            Assert.AreEqual(1, issue.StartOffset);
            Assert.IsTrue(issue.IsValidFor("abc"));
        }



        [TestMethod]
        public void MaximumIssueLimitCountsUniqueIssuesOnly()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[]
            {
                new DuplicateAnalyzer(),
                new FixedAnalyzer()
            });
            var result = engine.Analyze("abc",
                new AnalysisOptions { MaximumIssues = 2 }, CancellationToken.None);
            Assert.AreEqual(2, result.Issues.Count);
            Assert.IsTrue(result.Issues.All(x => !string.IsNullOrEmpty(x.Id)));
        }

        [TestMethod]
        public void EngineDeduplicatesIssuesWithIdenticalRuleAndSourceRange()
        {
            var engine = new AnalysisEngine(new[] { new DuplicateAnalyzer() });
            Assert.AreEqual(1, engine.Analyze("abc").Count);
        }

        [TestMethod]
        public void EngineHonorsDisabledRulesAndMinimumConfidence()
        {
            var engine = new AnalysisEngine(new[] { new FixedAnalyzer() });
            var disabled = engine.Analyze("abc",
                new AnalysisOptions { DisabledRuleIds = { "TEST" } }, CancellationToken.None);
            Assert.AreEqual(0, disabled.Issues.Count);

            var categoryDisabled = engine.Analyze("abc",
                new AnalysisOptions { DisabledCategories = { IssueCategory.Spelling } }, CancellationToken.None);
            Assert.AreEqual(0, categoryDisabled.Issues.Count);

            var lowConfidence = engine.Analyze("abc",
                new AnalysisOptions { MinimumConfidence = IssueConfidence.CertainError }, CancellationToken.None);
            Assert.AreEqual(0, lowConfidence.Issues.Count);
        }


        [TestMethod]
        public void EngineLimitsSuggestionsPerIssue()
        {
            var engine = new AnalysisEngine(new[] { new SuggestionAnalyzer() });
            var result = engine.Analyze("abc", new AnalysisOptions { MaxSuggestionsPerIssue = 2 },
                CancellationToken.None);
            Assert.AreEqual(2, result.Issues[0].Suggestions.Length);
        }


        [TestMethod]
        public void AnalysisContextTakesImmutableSnapshotOfTokens()
        {
            var sourceTokens = new List<PersianToken>
            {
                new PersianToken(PersianTokenType.Word, "سلام", 0, 4)
            };
            var normalized = new DefaultPersianTextNormalizer().Normalize("سلام");
            var context = new TextAnalysisContext("سلام", normalized, sourceTokens, new AnalysisOptions());

            sourceTokens.Clear();
            Assert.AreEqual(1, context.Tokens.Count);
            Assert.ThrowsException<NotSupportedException>(() =>
                ((IList<PersianToken>)context.Tokens).Add(
                    new PersianToken(PersianTokenType.Word, "متن", 0, 3)));
        }

        [TestMethod]
        public void AnalysisContextSnapshotsOptionsAndReturnsDefensiveCopies()
        {
            var options = new AnalysisOptions { ContextLength = 1 };
            options.DisabledRuleIds.Add("ORIGINAL");
            var context = new TextAnalysisContext("abc",
                new DefaultPersianTextNormalizer().Normalize("abc"),
                new DefaultPersianTokenizer().Tokenize("abc"), options);

            options.ContextLength = 99;
            options.DisabledRuleIds.Add("LATE");
            var exposed = context.Options;
            exposed.ContextLength = 77;
            exposed.DisabledRuleIds.Add("EXTERNAL");

            var snapshot = context.Options;
            Assert.AreEqual(1, snapshot.ContextLength);
            Assert.IsFalse(snapshot.IsRuleEnabled("ORIGINAL"));
            Assert.IsTrue(snapshot.IsRuleEnabled("LATE"));
            Assert.IsTrue(snapshot.IsRuleEnabled("EXTERNAL"));
        }

        [TestMethod]
        public void AnalysisContextRejectsNormalizedTextFromDifferentSource()
        {
            var normalized = new DefaultPersianTextNormalizer().Normalize("متن دیگر");
            Assert.ThrowsException<ArgumentException>(() =>
                new TextAnalysisContext("متن", normalized,
                    new List<PersianToken>(), new AnalysisOptions()));
        }

        [TestMethod]
        public void AnalysisContextRejectsNullTokens()
        {
            var normalized = new DefaultPersianTextNormalizer().Normalize("متن");
            Assert.ThrowsException<ArgumentException>(() =>
                new TextAnalysisContext("متن", normalized,
                    new PersianToken[] { null }, new AnalysisOptions()));
        }

        [TestMethod]
        public void AnalysisContextRejectsTokenGapsAndOverlaps()
        {
            var normalized = new DefaultPersianTextNormalizer().Normalize("abc");
            Assert.ThrowsException<ArgumentException>(() =>
                new TextAnalysisContext("abc", normalized,
                    new[]
                    {
                        new PersianToken(PersianTokenType.Word, "a", 0, 1),
                        new PersianToken(PersianTokenType.Word, "c", 2, 1)
                    }, new AnalysisOptions()));
        }

        [TestMethod]
        public void AnalysisContextRejectsTokenTextThatDoesNotMatchSource()
        {
            var normalized = new DefaultPersianTextNormalizer().Normalize("abc");
            Assert.ThrowsException<ArgumentException>(() =>
                new TextAnalysisContext("abc", normalized,
                    new[] { new PersianToken(PersianTokenType.Word, "xyz", 0, 3) },
                    new AnalysisOptions()));
        }

        [TestMethod]
        public void AnalysisContextRejectsIncompleteTokenCoverage()
        {
            var normalized = new DefaultPersianTextNormalizer().Normalize("abc");
            Assert.ThrowsException<ArgumentException>(() =>
                new TextAnalysisContext("abc", normalized,
                    new[] { new PersianToken(PersianTokenType.Word, "ab", 0, 2) },
                    new AnalysisOptions()));
        }

        [TestMethod]
        public void EngineRejectsDuplicateAnalyzerIds()
        {
            Assert.ThrowsException<ArgumentException>(() =>
                new AnalysisEngine(new ITextAnalyzer[] { new FixedAnalyzer(), new FixedAnalyzer() }));
        }

        [TestMethod]
        public void CancellationDuringNormalizationStopsBeforeTokenization()
        {
            using (var source = new CancellationTokenSource())
            {
                var tokenizer = new TrackingTokenizer();
                var engine = new AnalysisEngine(new[] { new FixedAnalyzer() },
                    new CancellingNormalizer(source), tokenizer);
                var result = engine.Analyze("abc", new AnalysisOptions(), source.Token);
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, result.Issues.Count);
                Assert.IsFalse(tokenizer.WasCalled);
            }
        }

        [TestMethod]
        public void CancellationDuringTokenizationStopsBeforeAnalyzers()
        {
            using (var source = new CancellationTokenSource())
            {
                var engine = new AnalysisEngine(new[] { new FixedAnalyzer() },
                    new DefaultPersianTextNormalizer(), new CancellingTokenizer(source));
                var result = engine.Analyze("abc", new AnalysisOptions(), source.Token);
                Assert.IsTrue(result.IsCancelled);
                Assert.AreEqual(0, result.Issues.Count);
            }
        }

        private sealed class TrackingTokenizer : IPersianTokenizer
        {
            public bool WasCalled { get; private set; }
            public IReadOnlyList<PersianToken> Tokenize(string text)
            {
                WasCalled = true;
                return new DefaultPersianTokenizer().Tokenize(text);
            }
        }

        [TestMethod]
        public void AnalysisOptionsRejectInvalidDisabledRuleIds()
        {
            var options = new AnalysisOptions();
            options.DisabledRuleIds.Add(" ");
            Assert.ThrowsException<System.ArgumentException>(() => options.Validate());
        }

        [TestMethod]
        public void AnalysisOptionsRejectUndefinedDisabledCategories()
        {
            var options = new AnalysisOptions();
            options.DisabledCategories.Add((IssueCategory)999);
            Assert.ThrowsException<System.ArgumentOutOfRangeException>(() => options.Validate());
        }

        [TestMethod]
        public void AnalysisOptionsRejectInvalidConfidenceValues()
        {
            var options = new AnalysisOptions { MinimumConfidence = (IssueConfidence)999 };
            Assert.ThrowsException<System.ArgumentOutOfRangeException>(() => options.Validate());
        }

        [TestMethod]
        public void NullTextIsRejected()
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[0]);
            Assert.ThrowsException<ArgumentNullException>(() => engine.Analyze(null));
        }
    }
}