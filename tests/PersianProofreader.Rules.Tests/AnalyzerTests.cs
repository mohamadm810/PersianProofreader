using System.Linq;
using System.Collections.Generic;
using System.Threading;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public class AnalyzerTests
    {
        private sealed class ThrowingTokenizer : IPersianTokenizer
        {
            public IReadOnlyList<PersianToken> Tokenize(string originalText)
            {
                throw new System.InvalidOperationException("The context-based analyzer must reuse supplied tokens.");
            }
        }

        private sealed class CountingSuggestionService : PersianProofreader.Core.Spelling.ISpellingSuggestionService
        {
            public int CallCount { get; private set; }

            public IReadOnlyList<string> Suggest(string word, int maximumCount)
            {
                CallCount++;
                return new[] { "کتاب" };
            }
        }

        private sealed class StaticSuggestionService : PersianProofreader.Core.Spelling.ISpellingSuggestionService
        {
            private readonly string[] _suggestions;
            public StaticSuggestionService(params string[] suggestions) { _suggestions = suggestions; }
            public IReadOnlyList<string> Suggest(string word, int maximumCount)
            {
                return _suggestions.Take(maximumCount).ToArray();
            }
        }

        [TestMethod]
        public void OnlyCertainRuleFindingsAreEligibleForAutomaticReplacement()
        {
            var issues = new[]
            {
                new ArabicCharacterAnalyzer().Analyze("ي ک").ToArray(),
                new HalfSpaceAnalyzer().Analyze("کتاب‌‌ها").ToArray(),
                new WhitespaceAnalyzer().Analyze("الف  ب").ToArray(),
                new PunctuationAnalyzer().Analyze("متن? و »عبارت«").ToArray()
            }.SelectMany(items => items).ToArray();

            Assert.IsTrue(issues.Any(issue => issue.CanAutoReplace));
            Assert.IsTrue(issues.Where(issue => issue.CanAutoReplace).All(issue =>
                issue.Confidence == IssueConfidence.CertainError),
                "A probable, suspicious or stylistic finding must never enter bulk automatic correction.");
            Assert.IsFalse(issues.Any(issue => issue.Confidence == IssueConfidence.ProbableError &&
                issue.CanAutoReplace));
        }

        [TestMethod]
        public void RepeatedSpacesAreReportedAtExactOffset()
        {
            var issue = new WhitespaceAnalyzer().Analyze("الف  ب").Single();
            Assert.AreEqual(3, issue.StartOffset);
            Assert.AreEqual("  ", issue.OriginalText);
            Assert.AreEqual(" ", issue.Suggestions[0].Replacement);
            Assert.AreEqual(IssueConfidence.ProbableError, issue.Confidence);
            Assert.IsFalse(issue.CanAutoReplace,
                "Whitespace cleanup stays user-confirmed until the page/story context proves it is safe.");
        }



        [TestMethod]
        public void EngineCanDisableOneRuleWithinMultiRuleAnalyzer()
        {
            var engine = new PersianProofreader.Core.Analysis.AnalysisEngine(
                new PersianProofreader.Core.Analysis.ITextAnalyzer[] { new ArabicCharacterAnalyzer() });
            var result = engine.Analyze("ي ك",
                new PersianProofreader.Core.Analysis.AnalysisOptions
                {
                    DisabledRuleIds = { "CHAR-ARABIC-YEH" }
                }, System.Threading.CancellationToken.None);
            Assert.IsFalse(result.Issues.Any(x => x.RuleId == "CHAR-ARABIC-YEH"));
            Assert.IsTrue(result.Issues.Any(x => x.RuleId == "CHAR-ARABIC-KAF"));
        }

        [TestMethod]
        public void ArabicCharacterAnalyzerUsesDistinctRuleIds()
        {
            const string source = "\u064A \u0643 \u0649 \u0640 \u064E \u200B";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();
            CollectionAssert.AreEquivalent(
                new[] { "CHAR-ARABIC-YEH", "CHAR-ARABIC-KAF", "CHAR-ALEF-MAKSURA",
                    "CHAR-TATWEEL", "CHAR-DIACRITIC", "CHAR-INVISIBLE" },
                issues.Select(x => x.RuleId).ToArray());
            Assert.IsTrue(issues.All(x => x.Category == PersianProofreader.Core.Analysis.IssueCategory.Character));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.Where(x => x.RuleId == "CHAR-ARABIC-YEH" ||
                x.RuleId == "CHAR-ARABIC-KAF").All(x =>
                x.Severity == IssueSeverity.Warning && x.Confidence == IssueConfidence.CertainError &&
                x.CanAutoReplace));
            Assert.IsTrue(issues.Where(x => x.RuleId != "CHAR-ARABIC-YEH" &&
                x.RuleId != "CHAR-ARABIC-KAF").All(x =>
                x.Severity == IssueSeverity.Information && x.Confidence == IssueConfidence.Suspicious &&
                !x.CanAutoReplace));
        }

        [TestMethod]
        public void ArabicCharacterAnalyzerPreservesArabicLettersInsideExplicitQuotations()
        {
            const string source = "متن «علي كرم» و \"كلام عربي\"";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();

            Assert.IsFalse(issues.Any(issue => issue.RuleId == "CHAR-ARABIC-YEH" ||
                issue.RuleId == "CHAR-ARABIC-KAF"),
                "Quoted Arabic text must not be rewritten as Persian orthography.");
        }

        [TestMethod]
        public void MissingSpaceAfterPersianPunctuationIsInsertionIssue()
        {
            const string source = "سلام،دنیا";
            var issue = new WhitespaceAnalyzer().Analyze(source)
                .Single(x => x.RuleId == "SPACE-AFTER-PUNCTUATION");
            Assert.AreEqual(5, issue.StartOffset);
            Assert.AreEqual(0, issue.Length);
            Assert.AreEqual(string.Empty, issue.OriginalText);
            Assert.AreEqual(" ", issue.Suggestions[0].Replacement);
            Assert.IsTrue(issue.IsValidFor(source));
        }


        [TestMethod]
        public void WhitespaceAnalyzerDoesNotSplitDecimalNumbers()
        {
            const string source = "عدد 1,5 و مقدار 2.5";
            var issues = new WhitespaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "SPACE-AFTER-PUNCTUATION"));
        }

        [TestMethod]
        public void BracketSpacingAndTrailingWhitespaceAreReported()
        {
            const string source = "( متن )\nپایان  \n";
            var issues = new WhitespaceAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-AFTER-OPENING-BRACKET"));
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-BEFORE-CLOSING-BRACKET"));
            Assert.AreEqual(1, issues.Count(x => x.RuleId == "SPACE-TRAILING-LINE"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void WhitespaceAnalyzerProtectsUrlsAndEmails()
        {
            const string source = "متن https://example.com/a,b و test@example.com";
            var issues = new WhitespaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "SPACE-AFTER-PUNCTUATION" &&
                x.StartOffset == source.IndexOf(",b", System.StringComparison.Ordinal) + 1));
        }


        [TestMethod]
        public void HalfSpaceAnalyzerDoesNotGuessMiPrefixWithoutVerbMorphology()
        {
            const string source = "میروم می‌کنم میترا نمی‌روم نمیکنم";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-MISSING-MI-PREFIX" ||
                x.RuleId == "ZWNJ-MISSING-NEMI-PREFIX"));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerTreatsAttachedPluralHaAsStylePreferenceNotDefiniteError()
        {
            const string source = "باغها کتابها کوهها";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(3, issues.Length);
            Assert.IsTrue(issues.All(x =>
                x.Severity == PersianProofreader.Core.Analysis.IssueSeverity.Information &&
                x.Confidence == PersianProofreader.Core.Analysis.IssueConfidence.Suspicious &&
                !x.CanAutoReplace));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "باغها" &&
                x.Suggestions[0].Replacement == "باغ\u200Cها"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerCoversAcademySeparateOnlyPluralExamplesWithoutAutoReplace()
        {
            // APLL 1402, printed pp. 40-41: attached plural forms in these
            // structural classes require separation (foreign words, proper
            // names, silent-heh and selected yeh-final words). Until the
            // analyzer has reliable morphology/NER, keep these review-only.
            const string source = "آنزیمها و ویتامینها و ایرانیها و سعدیها و خانهها و میوهها و نیها";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            CollectionAssert.AreEquivalent(
                new[] { "آنزیمها", "ویتامینها", "ایرانیها", "سعدیها", "خانهها", "میوهها", "نیها" },
                issues.Select(x => x.OriginalText).ToArray());
            Assert.IsTrue(issues.All(x =>
                x.Severity == PersianProofreader.Core.Analysis.IssueSeverity.Information &&
                x.Confidence == PersianProofreader.Core.Analysis.IssueConfidence.Suspicious &&
                !x.CanAutoReplace && x.Suggestions.Single().Replacement.Contains("\u200C")));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)),
                string.Join(" | ", issues.Select(x => string.Format(
                    "{0}@{1}+{2}: original=[{3}], actual=[{4}]", x.RuleId, x.StartOffset, x.Length,
                    x.OriginalText, x.StartOffset >= 0 && x.Length >= 0 && x.StartOffset <= source.Length - x.Length
                        ? source.Substring(x.StartOffset, x.Length) : "<out-of-range>"))));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerDoesNotFlagWordsOrNamesBeginningWithMi()
        {
            const string source = "میز میوه میدان میزان میهن میلاد میانه میکروب میگرن میله میخ میمون میانگین میراث میزبان میترا";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-MISSING-MI-PREFIX"));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerDoesNotSplitLexicalWordsThatEndLikeSuffixes()
        {
            const string source = "تنها تنهای دختر دفتر کبوتر بستر اختر دکتر";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x =>
                x.RuleId == "ZWNJ-MISSING-PLURAL-HA" ||
                x.RuleId == "ZWNJ-MISSING-PLURAL-HAYE" ||
                x.RuleId == "ZWNJ-MISSING-SUFFIX-TAR" ||
                x.RuleId == "ZWNJ-MISSING-SUFFIX-TARIN"));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerAllowsAttachedAndSeparatedComparativeSuffixes()
        {
            const string source = "زیباتر زیبا‌تر سریعتر سریع‌تر بزرگتر بزرگ‌تر سریعترین سریع‌ترین بهتر بیشتر کمتر مهتر کهتر کلانتر";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-MISSING-SUFFIX-TAR" ||
                x.RuleId == "ZWNJ-MISSING-SUFFIX-TARIN"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerProtectsNamedWordsAndDetectsDuplicate()
        {
            var analyzer = new HalfSpaceAnalyzer();
            var issues = analyzer.Analyze("شهرها دکتر کتاب‌‌ها").ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-MISSING-PLURAL-HA" && x.OriginalText == "شهرها"));
            TextIssue duplicate = issues.Single(x => x.RuleId == "ZWNJ-DUPLICATE");
            Assert.AreEqual(IssueConfidence.CertainError, duplicate.Confidence);
            Assert.IsTrue(duplicate.CanAutoReplace);
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-EXTRA"));
        }

        [TestMethod]
        public void HalfSpaceAnalyzerPreservesMixedScriptAndDigitBoundaries()
        {
            const string source = "نسخه‌Word و Word‌فارسی و شناسه‌123";
            var issues = new HalfSpaceAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "ZWNJ-EXTRA"),
                "A language-only heuristic must not remove ZWNJ at mixed-script or digit boundaries.");
        }

        [TestMethod]
        public void HalfSpaceAnalyzerReportsSpacesAroundZwnj()
        {
            var issue = new HalfSpaceAnalyzer().Analyze("کتاب ‌ها")
                .Single(x => x.RuleId == "SPACE-AROUND-ZWNJ");
            Assert.AreEqual(" ‌", issue.OriginalText);
            Assert.AreEqual("\u200C", issue.Suggestions[0].Replacement);
        }


        [TestMethod]
        public void PunctuationAnalyzerNormalizesPersianPunctuation()
        {
            var issues = new PunctuationAnalyzer().Analyze("سلام? خوبی,خوب;خوب").ToArray();
            CollectionAssert.IsSubsetOf(
                new[] { "PUNC-ENGLISH-QUESTION", "PUNC-PERSIAN-COMMA", "PUNC-PERSIAN-SEMICOLON" },
                issues.Select(x => x.RuleId).ToArray());
            Assert.IsTrue(issues.Where(x => x.RuleId.StartsWith("PUNC-PERSIAN-") ||
                x.RuleId == "PUNC-ENGLISH-QUESTION").All(x =>
                x.Confidence == IssueConfidence.ProbableError && !x.CanAutoReplace));
        }


        [TestMethod]
        public void PunctuationAnalyzerProtectsDecimalSeparators()
        {
            var issues = new PunctuationAnalyzer().Analyze("مقدار 1,5 و 2.5").ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-PERSIAN-COMMA"));
        }

        [TestMethod]
        public void PunctuationAnalyzerAllowsQuestionExclamationPair()
        {
            var issues = new PunctuationAnalyzer().Analyze("سلام،،دنیا؟!").ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "PUNC-DUPLICATE"));
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-INVALID-SEQUENCE"));
        }


        [TestMethod]
        public void PunctuationAnalyzerAllowsEllipsis()
        {
            var issues = new PunctuationAnalyzer().Analyze("این ... ادامه دارد.").ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-DUPLICATE" ||
                x.RuleId == "PUNC-INVALID-SEQUENCE"));
        }

        [TestMethod]
        public void PunctuationAnalyzerRecommendsPersianPercentAndSingleEllipsis()
        {
            const string source = "درصد ۵۰% ... تمام شد";
            var issues = new PunctuationAnalyzer().Analyze(source).ToArray();

            var percent = issues.Single(x => x.RuleId == "PUNC-PERSIAN-PERCENT");
            Assert.AreEqual("%", percent.OriginalText);
            Assert.AreEqual("٪", percent.Suggestions.Single().Replacement);
            Assert.IsFalse(percent.CanAutoReplace);

            var ellipsis = issues.Single(x => x.RuleId == "PUNC-ELLIPSIS");
            Assert.AreEqual("...", ellipsis.OriginalText);
            Assert.AreEqual("…", ellipsis.Suggestions.Single().Replacement);
            Assert.IsFalse(ellipsis.CanAutoReplace);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));

            Assert.AreEqual(0, new PunctuationAnalyzer().Analyze("Rate 50% ... done").Count(),
                "Persian-specific punctuation suggestions must not be emitted for English-only text.");
            Assert.AreEqual(0, new PunctuationAnalyzer().Analyze("در متن https://example.com/...").Count(),
                "URLs remain protected from punctuation normalization.");
        }

        [TestMethod]
        public void PersianGuillemetsAreValidatedAsQuotationMarks()
        {
            var issues = new PunctuationAnalyzer().Analyze("«سلام").ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "PUNC-UNBALANCED-QUOTES"));
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-UNBALANCED-PARENTHESES"));
        }

        [TestMethod]
        public void ReversedPersianGuillemetsOfferTwoExactSafeCorrections()
        {
            const string source = "متن »نمونه« پایان";
            var issues = new PunctuationAnalyzer().Analyze(source)
                .Where(x => x.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS")
                .OrderBy(x => x.StartOffset).ToArray();

            Assert.AreEqual(2, issues.Length);
            Assert.AreEqual("»", issues[0].OriginalText);
            Assert.AreEqual("«", issues[0].Suggestions.Single().Replacement);
            Assert.AreEqual("«", issues[1].OriginalText);
            Assert.AreEqual("»", issues[1].Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.CanAutoReplace &&
                x.Confidence >= IssueConfidence.ProbableError && x.IsValidFor(source)));
        }

        [TestMethod]
        public void NestedCurlyQuotesDoNotBreakReversedGuillemetPairDetection()
        {
            const string source = "»بیرونی “درونی” پایان«";
            var issues = new PunctuationAnalyzer().Analyze(source)
                .Where(issue => issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS")
                .ToArray();

            Assert.AreEqual(2, issues.Length);
            var pairs = ReversedGuillemetPairPlanner.FindCompletePairs(source, issues);
            Assert.AreEqual(1, pairs.Count);
            Assert.AreEqual(source.IndexOf('»'), pairs[0].Item1);
            Assert.AreEqual(source.LastIndexOf('«'), pairs[0].Item2);

            var correctlyNested = new PunctuationAnalyzer().Analyze("«بیرونی “درونی” پایان»");
            Assert.IsFalse(correctlyNested.Any(issue =>
                issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" ||
                issue.RuleId == "PUNC-UNBALANCED-QUOTES"));
        }

        [TestMethod]
        public void CorrectPersianGuillemetsAreNotFlaggedAsReversed()
        {
            var issues = new PunctuationAnalyzer().Analyze("متن «نمونه» پایان").ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS"));
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-UNBALANCED-QUOTES"));
        }

        [TestMethod]
        public void ReversedPersianGuillemetPairProducesTwoDistinctSafeCharacterCorrections()
        {
            const string source = "متن »نمونه« پایان";
            var issues = new PunctuationAnalyzer().Analyze(source)
                .Where(x => x.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS")
                .OrderBy(x => x.StartOffset).ToArray();

            Assert.AreEqual(2, issues.Length);
            Assert.AreEqual("»", issues[0].OriginalText);
            Assert.AreEqual("«", issues[0].Suggestions.Single().Replacement);
            Assert.AreEqual("«", issues[1].OriginalText);
            Assert.AreEqual("»", issues[1].Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.CanAutoReplace && x.Length == 1));
            Assert.AreEqual(source.IndexOf('»'), issues[0].StartOffset);
            Assert.AreEqual(source.LastIndexOf('«'), issues[1].StartOffset);
        }

        [TestMethod]
        public void RemainingGuillemetCorrectionStaysActionableAfterOpeningSideIsFixed()
        {
            const string intermediate = "متن «نمونه« پایان";
            var issue = new PunctuationAnalyzer().Analyze(intermediate)
                .Single(x => x.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS");
            Assert.AreEqual("«", issue.OriginalText);
            Assert.AreEqual("»", issue.Suggestions.Single().Replacement);
            Assert.IsTrue(issue.CanAutoReplace);
        }

        [TestMethod]
        public void RemainingGuillemetCorrectionStaysActionableAfterClosingSideIsFixed()
        {
            const string intermediate = "متن »نمونه» پایان";
            var issue = new PunctuationAnalyzer().Analyze(intermediate)
                .Single(x => x.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS");
            Assert.AreEqual("»", issue.OriginalText);
            Assert.AreEqual("«", issue.Suggestions.Single().Replacement);
            Assert.IsTrue(issue.CanAutoReplace);
        }

        [TestMethod]
        public void UnbalancedOpeningBracketDoesNotOfferNoOpAutoReplacement()
        {
            var issue = new PunctuationAnalyzer().Analyze("این (متن").Single(x =>
                x.RuleId == "PUNC-UNBALANCED-PARENTHESES");
            Assert.IsFalse(issue.CanAutoReplace);
            Assert.AreEqual("(", issue.OriginalText);
            Assert.AreEqual(0, issue.Suggestions.Length);
        }

        [TestMethod]
        public void PersianEllipsisAndPercentAreReviewOnlyStyleSuggestions()
        {
            var ellipsis = new PunctuationAnalyzer().Analyze("سلام...").Single(
                issue => issue.RuleId == "PUNC-ELLIPSIS");
            Assert.AreEqual("...", ellipsis.OriginalText);
            Assert.AreEqual("…", ellipsis.Suggestions.Single().Replacement);
            Assert.AreEqual(IssueSeverity.Information, ellipsis.Severity);
            Assert.AreEqual(IssueConfidence.StyleSuggestion, ellipsis.Confidence);
            Assert.IsFalse(ellipsis.CanAutoReplace);

            var percent = new PunctuationAnalyzer().Analyze("درصد 10% در متن").Single(
                issue => issue.RuleId == "PUNC-PERSIAN-PERCENT");
            Assert.AreEqual("%", percent.OriginalText);
            Assert.AreEqual("٪", percent.Suggestions.Single().Replacement);
            Assert.AreEqual(IssueSeverity.Information, percent.Severity);
            Assert.AreEqual(IssueConfidence.StyleSuggestion, percent.Confidence);
            Assert.IsFalse(percent.CanAutoReplace);

            Assert.IsFalse(new PunctuationAnalyzer().Analyze("Value is 10% and done.")
                .Any(issue => issue.RuleId == "PUNC-PERSIAN-PERCENT"));
            Assert.IsFalse(new PunctuationAnalyzer().Analyze("در متن example.com/50%...")
                .Any(issue => issue.RuleId == "PUNC-PERSIAN-PERCENT" ||
                    issue.RuleId == "PUNC-ELLIPSIS"),
                "Bare domains and their paths are protected from punctuation suggestions.");
        }

        [TestMethod]
        public void PunctuationAnalyzerDoesNotTreatEnglishApostropheAsUnbalancedQuote()
        {
            const string source = "نسخه Word’s جدید منتشر شد.";
            var issues = new PunctuationAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "PUNC-UNBALANCED-QUOTES"));
        }

        [TestMethod]
        public void RepeatedWordAnalyzerProtectsIntentionalReduplication()
        {
            var issues = new RepeatedWordAnalyzer().Analyze("این متن متن است؛ آرام آرام، یواش یواش، کم کم").ToArray();
            Assert.AreEqual(1, issues.Length);
            Assert.AreEqual("متن متن", issues[0].OriginalText);
            Assert.AreEqual("متن", issues[0].Suggestions[0].Replacement);
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueSeverity.Information, issues[0].Severity);
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueConfidence.Suspicious, issues[0].Confidence);
            Assert.IsFalse(issues[0].CanAutoReplace);
            StringAssert.Contains(issues[0].Suggestions[0].Description, "فقط اگر تکرار سهوی است");
        }

        [TestMethod]
        public void RepeatedWordAnalyzerRespectsUnicodeBoundariesAndPersianCombiningMarks()
        {
            const string source = "Wordمتن متنWord متن متن، آرامَ آرام،";
            var issues = new RepeatedWordAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(1, issues.Length);
            Assert.AreEqual("متن متن", issues[0].OriginalText);
            Assert.AreEqual(source.IndexOf("متن متن،", System.StringComparison.Ordinal), issues[0].StartOffset);
            Assert.IsTrue(issues[0].IsValidFor(source));
        }

        [TestMethod]
        public void RepeatedWordAnalyzerProtectsCommonPersianReduplicativeExpressions()
        {
            const string source = "خیلی خیلی، بسیار بسیار، یکی یکی، نه نه، بله بله، تکه تکه، قطره قطره، دانه دانه، قدم قدم، ذره ذره، تند تند";
            Assert.AreEqual(0, new RepeatedWordAnalyzer().Analyze(source).Count(),
                "Common intensifying, distributive, dialogic and gradual expressions are not accidental duplicate-word errors.");
        }

        [TestMethod]
        public void RepeatedWordAnalyzerNeverMarksDuplicateDeletionAsBatchSafe()
        {
            var issue = new RepeatedWordAnalyzer().Analyze("کتاب کتاب روی میز").Single();
            Assert.IsFalse(issue.CanAutoReplace);
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueConfidence.Suspicious, issue.Confidence);
            StringAssert.Contains(issue.Suggestions[0].Description, "فقط اگر تکرار سهوی است");
        }

        [TestMethod]
        public void NumberStyleAnalyzerDoesNotMatchNumbersInsideUnicodeIdentifiers()
        {
            var analyzer = new NumberStyleAnalyzer();
            Assert.AreEqual(0, analyzer.Analyze("نسخه_2021_ و نسخه\u200C2022").Count(),
                "Underscores and ZWNJ keep numeric segments inside identifiers.");
            Assert.IsTrue(analyzer.Analyze("نسخه 2024")
                .Any(issue => issue.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"));
        }

        [TestMethod]
        public void NumberStyleAnalyzerDistinguishesPersianDigitsFromLatinDisplay()
        {
            var analyzer = new NumberStyleAnalyzer();
            foreach (string source in new[] { "۱۰ سال", "۱.۶۲ میکرومتر" })
            {
                var issues = analyzer.Analyze(source).ToArray();
                Assert.IsFalse(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"), source);
                Assert.IsFalse(issues.Any(x => x.RuleId == "NUM-ARABIC-DIGITS-IN-PERSIAN"), source);
            }
            Assert.IsTrue(analyzer.Analyze("سال 2026")
                .Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN" && x.OriginalText == "2026"));
            Assert.IsTrue(analyzer.Analyze("۱.۶۲ میکرومتر")
                .Any(x => x.RuleId == "NUM-DECIMAL-SEPARATOR" && x.Suggestions[0].Replacement == "۱٫۶۲"));
        }

        [TestMethod]
        public void NumberStyleAnalyzerPreservesSpacedBitUnits()
        {
            var analyzer = new NumberStyleAnalyzer();
            foreach (string source in new[] { "نسخه 64 bit آماده است", "نسخه 32 BIT آماده است" })
                Assert.IsFalse(analyzer.Analyze(source).Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"), source);
            Assert.IsTrue(analyzer.Analyze("مقدار 64 بیت ثبت شد")
                .Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"));
            Assert.IsTrue(analyzer.Analyze("سال 2026 ثبت شد")
                .Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"));
        }

        [TestMethod]
        public void NumberStyleAnalyzerDoesNotMistakeThousandsGroupsForDecimals()
        {
            const string source = "مقدار 1,234,567 و 1,234.56 و 1,5 و 2٫5 و 1٬234";
            var issues = new NumberStyleAnalyzer().Analyze(source)
                .Where(x => x.RuleId == "NUM-DECIMAL-SEPARATOR").ToArray();
            Assert.AreEqual(2, issues.Length);
            Assert.IsTrue(issues.Any(x => x.OriginalText == "1,234.56" &&
                x.Suggestions[0].Replacement == "1,234٫56"));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "1,5" &&
                x.Suggestions[0].Replacement == "1٫5"));
        }

        [TestMethod]
        public void NumberStyleAnalyzerPreservesLatinTechnicalSuffixAndFlagsStandaloneLatinNumbersInPersian()
        {
            var analyzer = new NumberStyleAnalyzer();

            Assert.IsFalse(analyzer.Analyze("نسخه 64-bit").Any(),
                "A Latin technical suffix keeps its digits Latin.");
            Assert.IsFalse(analyzer.Analyze("Word 2021").Any(),
                "A number directly associated with a Latin product name remains Latin.");
            Assert.IsTrue(analyzer.Analyze("در نسخه 64 ارائه شد")
                .Any(issue => issue.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"),
                "A standalone Latin number in Persian prose should be flagged.");
            Assert.IsTrue(analyzer.Analyze("سال 2026 ثبت شد")
                .Any(issue => issue.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"),
                "A distant or missing Latin neighbour is not proof of a technical identifier.");
            Assert.IsFalse(analyzer.Analyze("نسخهٔ ۶۴ بیت").Any(),
                "Persian digits in Persian prose are already correct.");
        }

        [TestMethod]
        public void NumberStyleAnalyzerSeparatesMixedDigitsAndStyleSuggestions()
        {
            var issues = new NumberStyleAnalyzer().Analyze("سال 2026 و عدد ۱۲3 و مقدار 1.5").ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "NUM-MIXED-DIGITS"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "NUM-DECIMAL-SEPARATOR"));
            Assert.IsTrue(issues.All(x => x.Severity == PersianProofreader.Core.Analysis.IssueSeverity.Information));
        }

        [TestMethod]
        public void NumberStyleAnalyzerIgnoresPersianDigitsAndLatinTechnicalIdentifiers()
        {
            const string source = "نسخه ۶۴ بیتی Word 2021 و اتصال 64-bit و مقدار ۱۲۳";
            var issues = new NumberStyleAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN"));
        }

        [TestMethod]
        public void PersianDigitsInPersianProseAreNeverConvertedToLatin()
        {
            const string source = "این نرم‌افزار نسخهٔ ۶۴ بیت را پشتیبانی می‌کند.";
            var issues = new NumberStyleAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText == "۶۴"),
                "Persian digits in Persian prose are already correct and must never be converted to Latin.");
        }

        [TestMethod]
        public void NumberStyleAnalyzerUsesImmediateLanguageContext()
        {
            const string source = "متن Word 2021 در نسخه 2021 Word و اتصال 64-bit و سال 2026 میلادی و شماره ١٢٣ قرارداد";
            var issues = new NumberStyleAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN" && x.OriginalText == "2021"));
            Assert.IsFalse(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN" && x.OriginalText == "64"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN" && x.OriginalText == "2026"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "NUM-ARABIC-DIGITS-IN-PERSIAN" &&
                x.OriginalText == "١٢٣" && x.Suggestions[0].Replacement == "۱۲۳"));
            const string distantEnglish = "در یک متن فارسی، برنامه Word معرفی شد و سال 2027 ثبت شد.";
            Assert.IsTrue(new NumberStyleAnalyzer().Analyze(distantEnglish)
                .Any(x => x.RuleId == "NUM-LATIN-DIGITS-IN-PERSIAN" && x.OriginalText == "2027"));
        }

        [TestMethod]
        public void CommonWritingAnalyzerMapsNormalizedRangesToOriginalText()
        {
            const string source = "بمن به منظور ثبت موضوع";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "WRITE-COMMON-MISTAKE" && x.OriginalText == "بمن"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "WRITE-WORDY-PHRASE" && x.OriginalText == "به منظور"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }


        [TestMethod]
        public void CommonWritingAnalyzerDoesNotSuggestUngrammaticalPassiveRewriteForMoredEstefade()
        {
            const string source = "این دستگاه مورد استفاده قرار گرفت.";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText == "مورد استفاده قرار گرفت"),
                "Replacing this phrase with «استفاده شد» would yield «این دستگاه استفاده شد»، which is not an equivalent grammatical construction.");
        }

        [TestMethod]
        public void CommonWritingAnalyzerAvoidsContextDependentInstrumentalAndRelationalRewrites()
        {
            const string source = "در رابطه با یکدیگر گفتگو کردند و این کار به وسیله ابزار انجام شد.";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText == "در رابطه با"),
                "«در رابطه با یکدیگر» does not always mean «درباره یکدیگر».");
            Assert.IsFalse(issues.Any(x => x.OriginalText == "به وسیله"),
                "«به وسیله» can mark an agent or instrument; replacing it with «با» can change the relation.");
        }

        [TestMethod]
        public void CommonWritingAnalyzerDoesNotMakeContextBlindModalOrCopulaRewrites()
        {
            const string source = "این موضوع مهم می‌باشد و او می‌بایست پاسخ دهد؛ شاید فردا می‌باشد."; 
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText.Contains("می")),
                "می‌باشد and می‌بایست need sentence-level syntax and meaning; a fixed replacement can change agreement, tense, or modality.");
        }

        [TestMethod]
        public void CommonWritingAnalyzerDoesNotReplaceSomeOrPartlyWithSometimes()
        {
            // «بعضاً» can mean some/partly; «گاهی» means sometimes. A context-free
            // substitution changes meaning, so this analyzer must not suggest it.
            const string source = "بعضا از نمونه‌ها بررسی شد.";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.OriginalText == "بعضا"),
                "A lexical substitution must not be proposed without sentence-level semantic analysis.");
        }

        [TestMethod]
        public void CommonWritingAnalyzerAppliesNajafiRuleForPersianJananAndMalan()
        {
            const string source = "ضایعات کشتی جاناً و مالاً بسیار سنگین بوده است.";
            var issue = new CommonWritingAnalyzer().Analyze(source)
                .Single(x => x.RuleId == "GN-JANA-MALAN");
            Assert.AreEqual("جاناً و مالاً", issue.OriginalText);
            Assert.AreEqual("از لحاظ جانی و مالی", issue.Suggestions[0].Replacement);
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueSeverity.Information, issue.Severity);
            Assert.IsFalse(issue.CanAutoReplace);
            Assert.IsTrue(issue.IsValidFor(source));
        }

        [TestMethod]
        public void SentenceStructureAnalyzerReportsSuspiciousPatterns()
        {
            const string source = "این و و آن";
            var issues = new SentenceStructureAnalyzer().Analyze(source).ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "STRUCT-REPEATED-CONJUNCTION"));
            Assert.IsTrue(issues.Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
        }

        [TestMethod]
        public void SentenceStructureAnalyzerDoesNotTreatShortVerblessTitlesAsIncompleteSentences()
        {
            const string title = "بررسی تأثیر دما بر خواص مکانیکی پلیمرها";
            Assert.IsFalse(new SentenceStructureAnalyzer().Analyze(title)
                .Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
            Assert.IsTrue(new SentenceStructureAnalyzer().Analyze("این یک جمله است")
                .Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
            Assert.IsTrue(new SentenceStructureAnalyzer().Analyze("متن بدون پایان")
                .Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
        }

        [TestMethod]
        public void SentenceStructureAnalyzerDoesNotTreatShortFragmentsAsIncompleteSentences()
        {
            var analyzer = new SentenceStructureAnalyzer();
            Assert.IsFalse(analyzer.Analyze("زیباتر").Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
            Assert.IsFalse(analyzer.Analyze("سلام دنیا").Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
            Assert.IsTrue(analyzer.Analyze("این یک جمله است").Any(x => x.RuleId == "STRUCT-MISSING-SENTENCE-END"));
        }

        [TestMethod]
        public void SentenceStructureAnalyzerDoesNotFlagLongSentences()
        {
            string source = string.Join(" ", Enumerable.Repeat("واژه", 80)) + ".";
            Assert.IsFalse(new SentenceStructureAnalyzer().Analyze(source)
                .Any(x => x.RuleId == "STRUCT-LONG-SENTENCE"));
        }


        [TestMethod]
        public void SpellAnalyzerReusesContextTokensAndHonorsCancellation()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(new[] { "کتاب" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary),
                new ThrowingTokenizer());
            const string source = "غلطواژه کتاب";
            var context = new TextAnalysisContext(source,
                new DefaultPersianTextNormalizer().Normalize(source),
                new DefaultPersianTokenizer().Tokenize(source), new AnalysisOptions());

            var issues = analyzer.Analyze(context, CancellationToken.None).ToArray();
            Assert.AreEqual(1, issues.Length);
            Assert.AreEqual("غلطواژه", issues[0].OriginalText);
            Assert.AreEqual(0, analyzer.Analyze(context, new CancellationToken(true)).Count());
        }

        [TestMethod]
        public void UnknownDictionaryWordIsReportedAsTentativeNotDefiniteSpellingError()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب", "خانه", "زیبا" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            var issue = analyzer.Analyze("این واژه تخصصی").Single(x => x.OriginalText == "واژه");
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueConfidence.Suspicious, issue.Confidence);
            Assert.AreEqual(PersianProofreader.Core.Analysis.IssueSeverity.Information, issue.Severity);
            Assert.IsFalse(issue.CanAutoReplace);
            StringAssert.Contains(issue.Explanation, "حکم قطعی");
        }

        [TestMethod]
        public void SpellAnalyzerUsesDictionaryAndPersonalVocabularySafely()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب", "سلام", "ناشناخته" });
            var personal = new PersianProofreader.Core.Spelling.PersonalVocabulary(new[] { "نام‌خاص" });
            var service = new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary);
            var analyzer = new SpellAnalyzer(dictionary, personal, service);
            const string source = "کتاب کتااب نام‌خاص غلطواژه غلطواژه غلطواژه";
            var issues = analyzer.Analyze(source).ToArray();
            Assert.AreEqual(4, issues.Length,
                "Repeated unknown words must remain visible; repetition alone does not prove a word is correct.");
            var misspelling = issues.Single(x => x.OriginalText == "کتااب");
            Assert.IsTrue(misspelling.Suggestions.Any(x => x.Replacement == "کتاب"));
            Assert.AreEqual(3, issues.Count(x => x.OriginalText == "غلطواژه"));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }


        [TestMethod]
        public void SpellAnalyzerCombinesPrimaryAndFallbackDictionaryCoverageAndSuggestions()
        {
            var primary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب" });
            var fallback = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتب" });
            var analyzer = new SpellAnalyzer(primary, null,
                new StaticSuggestionService("کتاب"), null,
                fallback, new StaticSuggestionService("کتب"));

            Assert.AreEqual(0, analyzer.Analyze("کتب").Count(),
                "A word known only to the optional secondary dictionary must not be reported as unknown.");

            var issue = analyzer.Analyze("کتبا").Single();
            CollectionAssert.AreEquivalent(new[] { "کتاب", "کتب" },
                issue.Suggestions.Select(item => item.Replacement).ToArray());
            StringAssert.Contains(issue.Explanation, "Hunspell و موتور اصلی Virastyar");
            Assert.IsFalse(issue.CanAutoReplace,
                "Suggestions from either dictionary remain review-only.");
        }

        [TestMethod]
        public void SpellAnalyzerAcceptsLexicalizedBaazFormsWithoutSpeculativeCorrections()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(new[] { "کتاب" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            Assert.AreEqual(0, analyzer.Analyze("بعضا بعضاً").Count());
        }

        [TestMethod]
        public void SpellAnalyzerDoesNotGuessCorrectionsForContextDependentMiForms()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(new[] { "کتاب" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            const string source = "میباشد میبایست می‌باشد می‌بایست نمیباشد نمیبایست نمی‌باشد نمی‌بایست";
            Assert.AreEqual(0, analyzer.Analyze(source).Count(),
                "Context-dependent mi-forms must not be presented as unknown words or receive speculative spelling suggestions.");
        }

        [TestMethod]
        public void SpellAnalyzerProtectsCommonPersianZwnjAffixes()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب", "نظیر", "زمان" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            Assert.AreEqual(0, analyzer.Analyze("کتاب‌هایی بی‌نظیر هم‌زمان کتاب‌مان").Count());
        }

        [TestMethod]
        public void SpellAnalyzerProtectsHunspellStylePersianInflections()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "رفته", "کتاب", "خانه", "زیبا" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            const string source = "رفته‌اند کتاب‌هایشان خانه‌ها زیباترین";
            Assert.AreEqual(0, analyzer.Analyze(source).Count());
        }

        [TestMethod]
        public void SpellAnalyzerCachesSuggestionsForRepeatedUnknownWordsWithinOneDocument()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(new[] { "کتاب" });
            var suggestionService = new CountingSuggestionService();
            var analyzer = new SpellAnalyzer(dictionary, null, suggestionService);
            var issues = analyzer.Analyze("کتبا کتبا کتبا").ToArray();

            Assert.AreEqual(3, issues.Length);
            Assert.AreEqual(1, suggestionService.CallCount,
                "Repeated occurrences of the same unknown word should reuse the ranked dictionary suggestions.");
            Assert.IsTrue(issues.All(issue => issue.OriginalText == "کتبا" &&
                issue.Suggestions.Any(item => item.Replacement == "کتاب")));
        }

        [TestMethod]
        public void SpellAnalyzerRanksCachedSuggestionsUsingEachDocumentFrequencyProfile()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب", "کتب" });
            var service = new StaticSuggestionService("کتب", "کتاب");
            var analyzer = new SpellAnalyzer(dictionary, null, service);

            var firstDocumentIssue = analyzer.Analyze("کتبب کتاب کتاب کتاب کتب").Single();
            Assert.AreEqual("کتاب", firstDocumentIssue.Suggestions[0].Replacement);

            var secondDocumentIssue = analyzer.Analyze("کتبب کتب کتب کتب کتاب").Single();
            Assert.AreEqual("کتب", secondDocumentIssue.Suggestions[0].Replacement);
        }

        [TestMethod]
        public void SpellAnalyzerDoesNothingWhenDictionaryIsEmpty()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(new string[0]);
            var analyzer = new SpellAnalyzer(dictionary, null,
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            Assert.AreEqual(0, analyzer.Analyze("هر واژه‌ای").Count());
        }

        [TestMethod]
        public void BundledPersianDictionaryContainsBroadVocabulary()
        {
            string path = PersianProofreader.Core.Spelling.ApplicationPaths.DictionaryPath;
            var dictionary = PersianProofreader.Core.Spelling.HunspellWordDictionary.Load(
                path, PersianProofreader.Core.Spelling.ApplicationPaths.AffixPath);
            Assert.IsTrue(dictionary.Count > 90000);
            Assert.IsTrue(dictionary.Contains("کتاب"));
            Assert.IsTrue(dictionary.Contains("خانه"));
            Assert.IsTrue(dictionary.Contains("دانشگاه"));
            Assert.IsTrue(dictionary.Contains("کتاب‌ها"));
            Assert.IsTrue(dictionary.Contains("بی‌نظیر"));
            Assert.IsTrue(dictionary.Contains("زیباترین"));
            Assert.IsTrue(dictionary.Contains("رفته‌اند"));
            var suggestions = new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary)
                .Suggest("کتبا", 5);
            Assert.IsTrue(suggestions.Contains("کتاب"));

            var analyzer = new SpellAnalyzer(dictionary, new PersianProofreader.Core.Spelling.PersonalVocabulary(),
                new PersianProofreader.Core.Spelling.DictionarySpellingSuggestionService(dictionary));
            Assert.AreEqual(0, analyzer.Analyze("این متن فارسی برای بررسی برنامه است").Count());
            var misspelling = analyzer.Analyze("این متن کتبب است")
                .Single(issue => issue.OriginalText == "کتبب");
            Assert.IsTrue(misspelling.Suggestions.Any(item => item.Replacement == "کتاب"));
            Assert.IsTrue(analyzer.Analyze("کتابترین").Any(issue => issue.OriginalText == "کتابترین"),
                "Hunspell suffixes must not be accepted unless the dictionary stem carries the matching flag.");
            Assert.AreEqual(0, analyzer.Analyze("می‌روم نمی‌روم هم‌زمان").Count(),
                "Persian productive prefixes not present in the Hunspell affix file must remain protected.");
        }

        [TestMethod]
        public void ArabicCharacterCandidatesRemainReviewOnly()
        {
            const string source = "\u064A \u0643 \u0649 \u0640 \u064E \u200B";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(6, issues.Length);
            var certain = issues.Where(x => x.RuleId == "CHAR-ARABIC-YEH" ||
                x.RuleId == "CHAR-ARABIC-KAF").ToArray();
            Assert.AreEqual(2, certain.Length);
            Assert.IsTrue(certain.All(x => x.Severity == IssueSeverity.Warning &&
                x.Confidence == IssueConfidence.CertainError && x.CanAutoReplace));
            var reviewOnly = issues.Except(certain).ToArray();
            Assert.AreEqual(4, reviewOnly.Length);
            Assert.IsTrue(reviewOnly.All(x => x.Severity == IssueSeverity.Information &&
                x.Confidence == IssueConfidence.Suspicious && !x.CanAutoReplace));
        }

        [TestMethod]
        public void ArabicDiacriticsInReligiousQuotationAreNeverAutoReplaced()
        {
            const string source = "قال تعالى: بِسْمِ اللَّهِ";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();
            Assert.IsTrue(issues.Any(x => x.RuleId == "CHAR-DIACRITIC"));
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace &&
                x.Severity == IssueSeverity.Information));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void ArabicCharacterAnalyzerPreservesPersianTanwinOnAlef()
        {
            const string source = "لطفاً، بِسْمِ";
            var issues = new ArabicCharacterAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(3, issues.Length,
                "The conventional Persian tanwin pattern after alef must be preserved, while other tashkeel remains reviewable.");
            Assert.IsFalse(issues.Any(issue => issue.OriginalText == "ً"));
            Assert.IsTrue(issues.All(issue => issue.RuleId == "CHAR-DIACRITIC"));
            Assert.IsTrue(issues.All(issue => issue.IsValidFor(source)));
        }

        [TestMethod]
        public void ArabicYehIsReportedWithoutChangingSource()
        {
            const string source = "علي";
            var issue = new ArabicCharacterAnalyzer().Analyze(source).Single();
            Assert.AreEqual(2, issue.StartOffset);
            Assert.AreEqual(source, "علي");
            Assert.AreEqual("\u06CC", issue.Suggestions[0].Replacement);
        }

        [TestMethod]
        public void SpellAnalyzerUsesVirastyarKeyboardProximityToRankEqualDistanceSuggestions()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "سلام", "کلام" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new StaticSuggestionService("کلام", "سلام"));

            // ش and س are adjacent on the standard Persian keyboard. Both suggestions
            // are one edit away, so the upstream keyboard metric should break the tie.
            var issue = analyzer.Analyze("شلام").Single();
            Assert.AreEqual("سلام", issue.Suggestions[0].Replacement);
            Assert.AreEqual("کلام", issue.Suggestions[1].Replacement);
            Assert.IsFalse(issue.CanAutoReplace,
                "Keyboard proximity may rank a suggestion but must never authorize document edits.");
        }

        [TestMethod]
        public void SpellAnalyzerDoesNotOfferRemoteNearestNeighbourForUnknownDomainWord()
        {
            var dictionary = new PersianProofreader.Core.Spelling.DictionaryWordIndex(
                new[] { "کتاب" });
            var analyzer = new SpellAnalyzer(dictionary, null,
                new StaticSuggestionService("کتاب"));
            var issue = analyzer.Analyze("پتروشیمی").Single();
            Assert.IsFalse(issue.Suggestions.Any(),
                "A distant dictionary neighbour must not be presented as a plausible spelling correction.");
        }

        [TestMethod]
        public void CommonWritingAnalyzerCatchesSelectedHighConfidenceUpstreamTyposAsReviewOnly()
        {
            const string source = "راجب آزوقه سانیه غورباقه قورباقه معزرت زهن لزت لذیز اطاق";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();

            CollectionAssert.AreEquivalent(
                new[] { "راجب", "آزوقه", "سانیه", "غورباقه", "قورباقه", "معزرت", "زهن", "لزت", "لذیز", "اطاق" },
                issues.Select(x => x.OriginalText).ToArray());
            Assert.IsTrue(issues.All(x => x.Severity == IssueSeverity.Information &&
                x.Confidence == IssueConfidence.StyleSuggestion && !x.CanAutoReplace));
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.AreEqual("راجع", issues.Single(x => x.OriginalText == "راجب").Suggestions.Single().Replacement);
            Assert.AreEqual("قورباغه", issues.Single(x => x.OriginalText == "قورباقه").Suggestions.Single().Replacement);
        }

        [TestMethod]
        public void CommonWritingRulesRespectMixedTokenBoundariesAndPersianPunctuation()
        {
            const string embedded = "WordراجبWord 123راجب ۴راجب _راجب_ راجب_ _راجب";
            Assert.AreEqual(0, new CommonWritingAnalyzer().Analyze(embedded).Count(),
                "A common typo must not be detected inside an alphanumeric or underscore identifier.");

            const string separated = "Word، راجب، Word";
            var issue = new CommonWritingAnalyzer().Analyze(separated).Single();
            Assert.AreEqual("راجب", issue.OriginalText);
            Assert.AreEqual(separated.IndexOf("راجب", System.StringComparison.Ordinal), issue.StartOffset);
            Assert.IsTrue(issue.IsValidFor(separated));
        }

        [TestMethod]
        public void CommonWritingAnalyzerDoesNotReportCorrectUpstreamTypoTargets()
        {
            const string source = "راجع آذوقه ثانیه قورباغه معذرت ذهن لذت لذیذ اتاق";
            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.IsFalse(issues.Any(x => x.RuleId.StartsWith("WRITE-TYPO-")));
        }

        [TestMethod]
        public void ReversedGuillemetPlannerOnlyReturnsCompletePairsAndSupportsMultiplePairs()
        {
            const string source = "الف »یک« ب »دو« ج";
            var issues = new PunctuationAnalyzer().Analyze(source).ToArray();
            var pairs = ReversedGuillemetPairPlanner.FindCompletePairs(source, issues);

            Assert.AreEqual(2, pairs.Count);
            Assert.AreEqual(source.IndexOf('»'), pairs[0].Item1);
            Assert.AreEqual(source.IndexOf('«'), pairs[0].Item2);
            Assert.AreEqual(source.LastIndexOf('»'), pairs[1].Item1);
            Assert.AreEqual(source.LastIndexOf('«'), pairs[1].Item2);
            Assert.AreEqual(0, ReversedGuillemetPairPlanner.FindCompletePairs(
                source, new[] { issues[0] }).Count,
                "A single character issue must never be treated as a complete pair.");
        }

        [TestMethod]
        public void ReversedGuillemetPlannerRejectsAnIncompleteIntermediatePair()
        {
            const string source = "الف «یک« ب";
            var issues = new PunctuationAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(0, ReversedGuillemetPairPlanner.FindCompletePairs(source, issues).Count);
        }


        [TestMethod]
        public void ReversedGuillemetPlannerRejectsUnsafeOrStalePairMembers()
        {
            const string source = "متن »نمونه« پایان";

            var unsafeIssues = new PunctuationAnalyzer().Analyze(source).ToArray();
            unsafeIssues.Single(issue => issue.OriginalText == "»").CanAutoReplace = false;
            Assert.AreEqual(0, ReversedGuillemetPairPlanner.FindCompletePairs(
                source, unsafeIssues).Count,
                "A pair is not batch-safe when either member is not explicitly replaceable.");

            var staleIssues = new PunctuationAnalyzer().Analyze(source).ToArray();
            staleIssues.Single(issue => issue.OriginalText == "«").OriginalText = "x";
            Assert.AreEqual(0, ReversedGuillemetPairPlanner.FindCompletePairs(
                source, staleIssues).Count,
                "A pair with a stale source range must not be offered.");
        }

        [TestMethod]
        public void ReversedGuillemetPlannerRequiresTheExactOppositeGlyphSuggestions()
        {
            const string source = "متن »نمونه« پایان";
            var issues = new PunctuationAnalyzer().Analyze(source).ToArray();
            TextIssue opening = issues.Single(issue => issue.OriginalText == "»");
            opening.Suggestions = new[]
            {
                new CorrectionSuggestion { Replacement = "»", Score = 1.0 }
            };

            Assert.AreEqual(0, ReversedGuillemetPairPlanner.FindCompletePairs(
                source, issues).Count,
                "A complete pair must not be accepted unless both replacement glyphs are exact.");
        }


        [TestMethod]
        public void PunctuationAnalyzerOffersBothExactCorrectionsForReversedPersianGuillemets()
        {
            const string source = "پیش‌متن »عبارت فارسی« پس‌متن";
            var issues = new PunctuationAnalyzer().Analyze(source)
                .Where(issue => issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS")
                .OrderBy(issue => issue.StartOffset).ToArray();

            Assert.AreEqual(2, issues.Length);
            Assert.AreEqual("»", issues[0].OriginalText);
            Assert.AreEqual("«", issues[0].Suggestions.Single().Replacement);
            Assert.AreEqual("«", issues[1].OriginalText);
            Assert.AreEqual("»", issues[1].Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(issue => issue.CanAutoReplace && issue.IsValidFor(source)));
        }

        [TestMethod]
        public void PunctuationAnalyzerKeepsSingleSideGuillemetCorrectionActionable()
        {
            const string afterOpeningCorrection = "متن «عبارت« پایان";
            var issues = new PunctuationAnalyzer().Analyze(afterOpeningCorrection)
                .Where(issue => issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS").ToArray();

            Assert.AreEqual(1, issues.Length);
            Assert.AreEqual("«", issues[0].OriginalText);
            Assert.AreEqual("»", issues[0].Suggestions.Single().Replacement);
            Assert.IsTrue(issues[0].CanAutoReplace);
            Assert.IsTrue(issues[0].IsValidFor(afterOpeningCorrection));
        }

        [TestMethod]
        public void PunctuationAnalyzerDoesNotFlagAlreadyCorrectPersianGuillemets()
        {
            const string source = "متن «عبارت فارسی» ادامه";
            var issues = new PunctuationAnalyzer().Analyze(source)
                .Where(issue => issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS").ToArray();

            Assert.AreEqual(0, issues.Length);
        }

    }
}