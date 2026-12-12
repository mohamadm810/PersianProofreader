using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class HazmInformalToFormalAnalyzerTests
    {
        [TestMethod]
        public void ColloquialWordsOfferFormalAlternativesWithoutBeingTreatedAsErrors()
        {
            string path = Path.Combine(Path.GetTempPath(), "hazm-iwords-test-" + System.Guid.NewGuid().ToString("N") + ".dat");
            File.WriteAllText(path, "یه یک\nواسه برای\nاونا آن‌ها\n", new UTF8Encoding(false));
            try
            {
                const string source = "یه کتاب واسه اونا";
                var issues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();

                Assert.AreEqual(3, issues.Length);
                Assert.AreEqual(issues.Length, issues.Select(x => x.RuleId).Distinct().Count());
                Assert.AreEqual("یک", issues.Single(x => x.OriginalText == "یه").Suggestions.Single().Replacement);
                Assert.AreEqual("برای", issues.Single(x => x.OriginalText == "واسه").Suggestions.Single().Replacement);
                Assert.AreEqual("آن‌ها", issues.Single(x => x.OriginalText == "اونا").Suggestions.Single().Replacement);
                Assert.IsTrue(issues.All(x => x.Confidence == IssueConfidence.StyleSuggestion &&
                    x.Severity == IssueSeverity.Information && !x.CanAutoReplace && x.IsValidFor(source)));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestMethod]
        public void HazmOwnsSharedTanvinMappingsWithoutDuplicatePtfIssues()
        {
            string path = System.IO.Path.Combine(System.AppContext.BaseDirectory,
                "data", "upstream", "hazm", "iwords.dat");
            const string source = "واقعا کاملا حتما اتفاقا ضمنا تقریبا شخصا مثلا دقیقا لطفا " +
                "فعلا مخصوصا قاعدتا خصوصا نسبتا معمولا اصلا صریحا";

            var hazmIssues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();
            var upstreamIssues = new UpstreamPersianLexiconAnalyzer().Analyze(source).ToArray();

            Assert.AreEqual(18, hazmIssues.Length);
            Assert.AreEqual(0, upstreamIssues.Length);
            Assert.IsTrue(hazmIssues.All(issue =>
                issue.Confidence == IssueConfidence.StyleSuggestion &&
                issue.Severity == IssueSeverity.Information &&
                !issue.CanAutoReplace && issue.IsValidFor(source)));
        }

        [TestMethod]
        public void MultiwordFormalTargetsArePreservedInBundledHazmMappings()
        {
            string path = Path.Combine(System.AppContext.BaseDirectory,
                "data", "upstream", "hazm", "iwords.dat");
            const string source = "اونم همینجا بازم اینکار انرا آنرا";
            var issues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();

            Assert.AreEqual(6, issues.Length);
            CollectionAssert.AreEqual(
                new[] { "آن هم", "همین جا", "باز هم", "این کار", "آن را", "آن را" },
                issues.Select(issue => issue.Suggestions.Single().Replacement).ToArray());
            Assert.IsTrue(issues.All(issue => issue.IsValidFor(source) &&
                issue.Confidence == IssueConfidence.StyleSuggestion && !issue.CanAutoReplace));
        }

        [TestMethod]
        public void FormalWordsAreNotReportedAsInformal()
        {
            string path = Path.Combine(Path.GetTempPath(), "hazm-iwords-test.dat");
            File.WriteAllText(path, "یه یک\nواسه برای\n", new UTF8Encoding(false));
            try
            {
                Assert.AreEqual(0, new HazmInformalToFormalAnalyzer(path)
                    .Analyze("یک کتاب برای شما").Count());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
        [TestMethod]
        public void AmbiguousHazmMappingsAreSuppressedInsteadOfChoosingAnArbitraryTarget()
        {
            string path = Path.Combine(Path.GetTempPath(), "hazm-iwords-ambiguous-" +
                System.Guid.NewGuid().ToString("N") + ".dat");
            File.WriteAllText(path, "تو در\nتو داخل\nصب صبر\nصب صبح\nیه یک\n",
                new UTF8Encoding(false));
            try
            {
                const string source = "تو صب یه";
                var issues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();

                Assert.AreEqual(1, issues.Length);
                Assert.AreEqual("یه", issues[0].OriginalText);
                Assert.AreEqual("یک", issues[0].Suggestions.Single().Replacement);
                Assert.IsTrue(issues.All(x => x.IsValidFor(source) && !x.CanAutoReplace));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestMethod]
        public void PersianMappingDoesNotMatchInsideMixedScriptOrNumericTokens()
        {
            string path = Path.Combine(Path.GetTempPath(), "hazm-iwords-boundary-" +
                System.Guid.NewGuid().ToString("N") + ".dat");
            File.WriteAllText(path, "واسه برای\n", new UTF8Encoding(false));
            try
            {
                var analyzer = new HazmInformalToFormalAnalyzer(path);
                const string embedded = "WordواسهWord 123واسه ۴واسه نسخهWordواسه _واسه_ واسه_ _واسه";
                Assert.AreEqual(0, analyzer.Analyze(embedded).Count(),
                    "A Persian substring inside a Latin or alphanumeric token is not an independent word.");

                const string separated = "Word، واسه، Word";
                var issue = analyzer.Analyze(separated).Single();
                Assert.AreEqual("واسه", issue.OriginalText);
                Assert.AreEqual(separated.IndexOf("واسه", System.StringComparison.Ordinal), issue.StartOffset);
                Assert.IsTrue(issue.IsValidFor(separated));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestMethod]
        public void PersianMappingPreservesOriginalOffsetsAcrossDiacriticsAndZwnjBoundaries()
        {
            string path = Path.Combine(Path.GetTempPath(), "hazm-iwords-unicode-" +
                System.Guid.NewGuid().ToString("N") + ".dat");
            File.WriteAllText(path, "واسه برای\n", new UTF8Encoding(false));
            try
            {
                const string source = "وَاسه واسه\u200C";
                var issues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();

                Assert.AreEqual(1, issues.Length,
                    "A diacritic-insensitive standalone mapping must not consume a token continued by ZWNJ.");
                Assert.AreEqual("وَاسه", issues[0].OriginalText);
                Assert.AreEqual(0, issues[0].StartOffset);
                Assert.AreEqual(5, issues[0].Length);
                Assert.IsTrue(issues[0].IsValidFor(source));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestMethod]
        public void BundledHazmMappingsAreAvailableToTheOfflineRulesAssembly()
        {
            string path = System.IO.Path.Combine(System.AppContext.BaseDirectory,
                "data", "upstream", "hazm", "iwords.dat");
            Assert.IsTrue(File.Exists(path));

            const string source = "یه کتاب واسه اونا؛ ایشالا";
            var issues = new HazmInformalToFormalAnalyzer(path).Analyze(source).ToArray();
            Assert.AreEqual(4, issues.Length);
            Assert.AreEqual("یک", issues.Single(x => x.OriginalText == "یه").Suggestions.Single().Replacement);
            Assert.AreEqual("ان‌شاءالله", issues.Single(x => x.OriginalText == "ایشالا").Suggestions.Single().Replacement);
            Assert.AreEqual(0, new UpstreamPersianLexiconAnalyzer().Analyze("ایشالا").Count());
        }

    }
}