using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class UpstreamPersianLexiconAnalyzerTests
    {
        private readonly UpstreamPersianLexiconAnalyzer _analyzer =
            new UpstreamPersianLexiconAnalyzer();

        [TestMethod]
        public void PortsHighConfidenceCommonTyposFromPersianTypoFixer()
        {
            const string source = "هوله عملت غیمه";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.AreEqual(3, issues.Length);
            Assert.AreEqual(issues.Length, issues.Select(x => x.RuleId).Distinct().Count());
            Assert.AreEqual("حوله", issues.Single(x => x.OriginalText == "هوله").Suggestions.Single().Replacement);
            Assert.AreEqual("املت", issues.Single(x => x.OriginalText == "عملت").Suggestions.Single().Replacement);
            Assert.AreEqual("قیمه", issues.Single(x => x.OriginalText == "غیمه").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void PortsInflectedHamzaAndStemVariantsWithoutReplacingTheWholeWord()
        {
            const string source = "تاثیرات و تاسیسات و بنیانگزاران";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.AreEqual("تأثیر", issues.Single(x => x.OriginalText == "تاثیر").Suggestions.Single().Replacement);
            Assert.AreEqual("تأسیس", issues.Single(x => x.OriginalText == "تاسیس").Suggestions.Single().Replacement);
            Assert.AreEqual("بنیانگذار", issues.Single(x => x.OriginalText == "بنیانگزار").Suggestions.Single().Replacement);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void CompoundSuggestionsAreExplicitlyStylisticAndNeverAutoApplied()
        {
            const string source = "این خوش حال کننده و به عنوان نمونه است.";
            var issues = _analyzer.Analyze(source).ToArray();

            var compound = issues.Single(x => x.OriginalText == "خوش حال");
            Assert.AreEqual("خوشحال", compound.Suggestions.Single().Replacement);
            Assert.AreEqual(IssueConfidence.StyleSuggestion, compound.Confidence);
            Assert.IsFalse(compound.CanAutoReplace);
            Assert.IsTrue(compound.IsValidFor(source));
        }

        [TestMethod]
        public void DesktopPairsAlreadyCoveredBySemanticAnalyzerAreNotDuplicated()
        {
            const string source = "حول شدم، حول شد، حول شده، هول محور، حل دادن، حل داد، غریب الوقوع";
            var upstreamIssues = _analyzer.Analyze(source).ToArray();
            var semanticIssues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(1, upstreamIssues.Length);
            Assert.AreEqual("غریب الوقوع", upstreamIssues[0].OriginalText);
            Assert.AreEqual("قریب‌الوقوع", upstreamIssues[0].Suggestions.Single().Replacement);
            Assert.AreEqual(6, semanticIssues.Length);
            Assert.IsTrue(upstreamIssues.Concat(semanticIssues).All(x => !x.CanAutoReplace));
            Assert.IsTrue(upstreamIssues.Concat(semanticIssues).All(x => x.IsValidFor(source)));
        }

        [TestMethod]
        public void GozarPairsAreHandledBySemanticAnalyzerWithoutDuplicateUpstreamRules()
        {
            const string source = "نمازگذار خدمتگذار خوابگذار سپاسگذار شکرگذار";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());

            var issues = new SemanticAmbiguityAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(5, issues.Length);
            CollectionAssert.AreEqual(
                new[] { "نمازگزار", "خدمتگزار", "خوابگزار", "سپاسگزار", "شکرگزار" },
                issues.Select(x => x.Suggestions.Single().Replacement).ToArray());
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace && x.IsValidFor(source)));
        }

        [TestMethod]
        public void CommonWritingRulesAreNotDuplicatedByUpstreamPort()
        {
            const string source = "سانیه راجب آزوقه اطاق غورباقه قورباقه معزرت زهن لزت لذیز";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());

            var issues = new CommonWritingAnalyzer().Analyze(source).ToArray();
            Assert.AreEqual(10, issues.Length);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
        }

        [TestMethod]
        public void SubstringTypoRulesAvoidMixedAndNumericIdentifiersButKeepPersianInflections()
        {
            const string embedded = "WordتاثیرWord 123تاثیر ۴تاثیر _تاثیر_ تاثیر_ _تاثیر " +
                "Word‌تاثیر تاثیر‌Word 123‌تاثیر تاثیر‌۴ " +
                "Word‌بی‌تاثیر بی‌تاثیر‌Word";
            Assert.AreEqual(0, _analyzer.Analyze(embedded).Count(),
                "Substring typo rules must not rewrite a fragment of a mixed-script or numeric identifier, including across ZWNJ.");

            const string valid = "بی‌تاثیر و تاثیرات";
            var issues = _analyzer.Analyze(valid)
                .Where(issue => issue.OriginalText == "تاثیر").ToArray();
            Assert.AreEqual(2, issues.Length,
                "Persian affixes and ZWNJ compounds must remain eligible for the upstream substring rules.");
            Assert.IsTrue(issues.All(issue => issue.Suggestions.Single().Replacement == "تأثیر"));
            Assert.IsTrue(issues.All(issue => issue.IsValidFor(valid)));
        }

        [TestMethod]
        public void CommonTypoRulesDoNotMatchInsideMixedOrIdentifierTokens()
        {
            const string embedded = "WordهولهWord 123هوله ۴هوله _هوله_ هوله_ _هوله";
            Assert.AreEqual(0, _analyzer.Analyze(embedded).Count(),
                "A common-typo entry must be an independent token, not a substring of an identifier.");

            const string separated = "Word، هوله، Word";
            var issue = _analyzer.Analyze(separated).Single();
            Assert.AreEqual("هوله", issue.OriginalText);
            Assert.AreEqual(separated.IndexOf("هوله", System.StringComparison.Ordinal), issue.StartOffset);
            Assert.IsTrue(issue.IsValidFor(separated));
        }

        [TestMethod]
        public void DoesNotFlagAlreadyCorrectCommonForms()
        {
            const string source = "حوله ثانیه راجع آذوقه املت قیمه خوشحال";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }
    }
}