using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class PersianTypoFixerAnalyzerTests
    {
        private readonly PersianTypoFixerAnalyzer _analyzer = new PersianTypoFixerAnalyzer();

        [TestMethod]
        public void DoesNotNormalizeZwnjSpacingWhenZwnjOptionIsDisabled()
        {
            const string source = "می  روم";
            var options = new PersianProofreader.Rules.Upstream.PersianTypoDesktop.FixOptions
            {
                FixArabicYK = false,
                FixArabicAlef = false,
                FixTashkeel = false,
                FixKashida = false,
                FixZWNJ = false,
                NormalizeZWNJSpacing = false,
                FixAttachedHa = false,
                FixCompounds = false,
                FixCommonTypos = false,
                FixPunctuation = false,
                FixPersianPunct = false,
                FixDoubleSpace = false,
                FixArabicDigits = false,
                FixLatinDigits = false,
                FixSeparators = false,
                FixRepeat = false,
                FixQuotes = false
            };

            Assert.AreEqual(source,
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixText(source, options));
        }

        [TestMethod]
        public void ReviewOnlyRuntimeDoesNotNormalizeZwnjSpacing()
        {
            const string source = "سلام  \u200C\u200C  دانش";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count(),
                "The review-only typo adapter must leave spacing and ZWNJ decisions to dedicated analyzers.");
        }

        [TestMethod]
        public void NormalizesZwnjSpacingIndependentlyWhenZwnjWordCorrectionIsDisabled()
        {
            const string source = "سلام  \u200C\u200C  دانش";
            var options = new PersianProofreader.Rules.Upstream.PersianTypoDesktop.FixOptions
            {
                FixArabicYK = false,
                FixArabicAlef = false,
                FixTashkeel = false,
                FixKashida = false,
                FixZWNJ = false,
                NormalizeZWNJSpacing = true,
                FixAttachedHa = false,
                FixCompounds = false,
                FixCommonTypos = false,
                FixPunctuation = false,
                FixPersianPunct = false,
                FixDoubleSpace = false,
                FixArabicDigits = false,
                FixLatinDigits = false,
                FixSeparators = false,
                FixRepeat = false,
                FixQuotes = false
            };

            Assert.AreEqual("سلام\u200Cدانش",
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixText(source, options));
        }

        [TestMethod]
        public void FixTashkeelPreservesPrivateUseCharactersAndAlefTanween()
        {
            const string source = "\uE011 مُتَن اً";

            Assert.AreEqual("\uE011 متن اً",
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixTashkeel(source));
        }

        [TestMethod]
        public void FixTextPreservesPrivateUseMarkerAndUrlWhenRemovingTashkeel()
        {
            const string source = "\uE011 مُتَن https://example.com/path";
            var options = new PersianProofreader.Rules.Upstream.PersianTypoDesktop.FixOptions
            {
                FixArabicYK = false,
                FixArabicAlef = false,
                FixTashkeel = true,
                FixKashida = false,
                FixZWNJ = false,
                FixAttachedHa = false,
                FixCompounds = false,
                FixCommonTypos = false,
                FixPunctuation = false,
                FixPersianPunct = false,
                FixDoubleSpace = false,
                FixArabicDigits = false,
                FixLatinDigits = false,
                FixSeparators = false,
                FixRepeat = false,
                FixQuotes = false
            };

            Assert.AreEqual("\uE011 متن https://example.com/path",
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixText(source, options));
        }

        [TestMethod]
        public void PreservesExistingPrivateUsePlaceholderTextWhenProtectingUrls()
        {
            const string source = "\uE000A\uE001 هوله https://example.com/path";
            var options = new PersianProofreader.Rules.Upstream.PersianTypoDesktop.FixOptions
            {
                FixArabicYK = false,
                FixArabicAlef = false,
                FixTashkeel = false,
                FixKashida = false,
                FixZWNJ = false,
                FixAttachedHa = false,
                FixCompounds = false,
                FixCommonTypos = true,
                FixPunctuation = false,
                FixPersianPunct = false,
                FixDoubleSpace = false,
                FixArabicDigits = false,
                FixLatinDigits = false,
                FixSeparators = false,
                FixRepeat = false,
                FixQuotes = false
            };

            Assert.AreEqual("\uE000A\uE001 حوله https://example.com/path",
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixText(source, options));
        }

        [TestMethod]
        public void PreservesMultipleExistingPrivateUseTokensWhileProtectingMultipleUrls()
        {
            const string source = "\uE000A\uE001 هوله https://one.example و \uE000B\uE001 انشاالله https://two.example";
            var options = new PersianProofreader.Rules.Upstream.PersianTypoDesktop.FixOptions
            {
                FixArabicYK = false,
                FixArabicAlef = false,
                FixTashkeel = false,
                FixKashida = false,
                FixZWNJ = false,
                FixAttachedHa = false,
                FixCompounds = false,
                FixCommonTypos = true,
                FixPunctuation = false,
                FixPersianPunct = false,
                FixDoubleSpace = false,
                FixArabicDigits = false,
                FixLatinDigits = false,
                FixSeparators = false,
                FixRepeat = false,
                FixQuotes = false
            };

            Assert.AreEqual(
                "\uE000A\uE001 حوله https://one.example و \uE000B\uE001 ان‌شاءالله https://two.example",
                PersianProofreader.Rules.Upstream.PersianTypoDesktop.Fixer.FixText(source, options));
        }

        [TestMethod]
        public void UsesOriginalUpstreamEngineForCommonTyposAndCompounds()
        {
            const string source = "هوله و انشاالله و خوش حال";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.IsTrue(issues.Any(x => x.OriginalText == "هوله" &&
                x.Suggestions.Any(s => s.Replacement == "حوله")));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "انشاالله" &&
                x.Suggestions.Any(s => s.Replacement == "ان‌شاءالله")));
            Assert.IsTrue(issues.Any(x => x.OriginalText == "خوش حال" &&
                x.Suggestions.Any(s => s.Replacement == "خوشحال")));
        }

        [TestMethod]
        public void EveryUpstreamFindingIsReviewOnlyAndHasValidOriginalOffsets()
        {
            const string source = "هوله؛ سپس انشاالله و خوش حال.";
            var issues = _analyzer.Analyze(source).ToArray();

            Assert.IsTrue(issues.Length >= 3);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace));
        }

        [TestMethod]
        public void MapsMultipleFindingsAfterSurrogatePairsAndLineBreaksToOriginalOffsets()
        {
            const string source = "🙂 عنوان\nهوله؛ متن English، سپس انشاالله و خوش حال.\nپایان";
            var issues = _analyzer.Analyze(source).OrderBy(x => x.StartOffset).ToArray();

            Assert.AreEqual(3, issues.Length);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            CollectionAssert.AreEqual(new[] { "هوله", "انشاالله", "خوش حال" },
                issues.Select(x => x.OriginalText).ToArray());
            Assert.AreEqual(source.IndexOf("هوله", System.StringComparison.Ordinal), issues[0].StartOffset);
            Assert.AreEqual(source.IndexOf("انشاالله", System.StringComparison.Ordinal), issues[1].StartOffset);
            Assert.AreEqual(source.IndexOf("خوش حال", System.StringComparison.Ordinal), issues[2].StartOffset);
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace));
        }

        [TestMethod]
        public void ReportsRepeatedOccurrencesAsSeparateOriginalTextRanges()
        {
            const string source = "هوله و هوله؛ سپس هوله.";
            var issues = _analyzer.Analyze(source)
                .Where(x => x.OriginalText == "هوله")
                .OrderBy(x => x.StartOffset)
                .ToArray();

            Assert.AreEqual(3, issues.Length);
            Assert.AreEqual(source.IndexOf("هوله", System.StringComparison.Ordinal), issues[0].StartOffset);
            Assert.AreEqual(source.IndexOf("هوله", source.IndexOf("هوله", System.StringComparison.Ordinal) + 1,
                System.StringComparison.Ordinal), issues[1].StartOffset);
            Assert.AreEqual(source.LastIndexOf("هوله", System.StringComparison.Ordinal), issues[2].StartOffset);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.All(x => source.Substring(x.StartOffset, x.Length) == "هوله"));
        }

        [TestMethod]
        public void PreservesOriginalOffsetsForTyposSurroundingProtectedUrlsAndEmails()
        {
            const string source = "هوله https://example.com/path?x=1 و mail@example.com سپس انشاالله";
            var issues = _analyzer.Analyze(source).OrderBy(x => x.StartOffset).ToArray();

            Assert.AreEqual(2, issues.Length);
            Assert.AreEqual("هوله", issues[0].OriginalText);
            Assert.AreEqual("انشاالله", issues[1].OriginalText);
            Assert.AreEqual(source.IndexOf("هوله", System.StringComparison.Ordinal), issues[0].StartOffset);
            Assert.AreEqual(source.IndexOf("انشاالله", System.StringComparison.Ordinal), issues[1].StartOffset);
            Assert.IsTrue(issues.All(x => x.IsValidFor(source)));
            Assert.IsTrue(issues.All(x => !x.CanAutoReplace));
        }

        [TestMethod]
        public void PreservesQuotedTextAndLatinNumbersBecauseThoseModesAreDisabled()
        {
            const string source = "متن \"فارسی\" و عدد 123 و ۱۲۳";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }

        [TestMethod]
        public void LeavesAlreadyCorrectWordsUnchanged()
        {
            const string source = "حوله و ان‌شاءالله و خوشحال";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }

        [TestMethod]
        public void LeavesArabicLettersAndDigitsToDedicatedAnalyzers()
        {
            const string source = "متن ك ي و عدد ۱۲۳ و ١٢٣";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }

        [TestMethod]
        public void DoesNotModifyUrlsOrEmailAddresses()
        {
            const string source = "نشانی example.com و mail@example.com";
            Assert.AreEqual(0, _analyzer.Analyze(source).Count());
        }
    }
}
