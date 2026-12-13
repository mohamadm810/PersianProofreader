using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Rules;

namespace PersianProofreader.Corpus.Tests
{
    [TestClass]
    public class CorpusSmokeTests
    {
        [TestMethod]
        public void CorpusSamplesMatchExpectedRulesAndValidRanges()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persian-corpus.tsv");
            Assert.IsTrue(File.Exists(path), "Corpus file was not copied to the test output directory.");
            var rows = File.ReadAllLines(path).Skip(1)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Split(new[] { '\t' }, 2))
                .ToArray();
            Assert.IsTrue(rows.Length >= 500, "Corpus must contain at least 500 cases.");
            Assert.AreEqual(rows.Length, rows.Select(x => x.Length == 2 ? x[1] : string.Empty)
                .Distinct(StringComparer.Ordinal).Count(), "Corpus samples must be unique.");

            var dictionary = new DictionaryWordIndex(new[]
            {
                "سلام", "دنیا", "میترا", "آرام", "یواش", "کم", "می‌روم", "کتاب‌ها",
                "تنها", "تنهای", "دختر", "دکتر", "کبوتر", "بستر", "اختر",
                "متن", "واژه", "این", "کتاب", "دفتر", "فارسی", "موضوع",
                "سال", "عدد", "مقدار", "پایان", "جمله", "است", "در", "برای", "روی", "میز",
                "خوبی", "آماده", "پاسخ", "ادامه", "سطر", "خانه", "گزارش",
                "زیبا", "زیباتر", "زیباترین", "سریع", "سریع‌تر", "بزرگ", "بزرگ‌تر", "به", "بررسی", "ابزار", "نتیجه", "مورد", "استفاده", "قرار", "گرفت"
            });
            var engine = new AnalysisEngine(PersianAnalyzerFactory.Create(dictionary, new PersonalVocabulary(), null, null));

            foreach (string[] row in rows)
            {
                Assert.AreEqual(2, row.Length, "Malformed corpus row: " + string.Join("|", row));
                string expectedRuleId = row[0];
                string sample = row[1].Replace("\\n", Environment.NewLine);
                var issues = engine.Analyze(sample);
                foreach (var issue in issues)
                    Assert.IsTrue(issue.IsValidFor(sample), "Invalid issue range in case " + expectedRuleId);

                if (expectedRuleId == "NONE")
                    Assert.AreEqual(0, issues.Count, "Unexpected issue for clean sample: " + sample + "; issues: " + string.Join(" | ", issues.Select(x => x.RuleId + " [" + x.OriginalText + "]: " + x.Explanation)));
                else
                {
                    Assert.IsTrue(issues.Any(x => x.RuleId == expectedRuleId),
                        "Expected rule " + expectedRuleId + " did not fire for sample: " + sample);

                    if (expectedRuleId == "ZWNJ-MISSING-PLURAL-HA" ||
                        expectedRuleId == "ZWNJ-MISSING-PLURAL-HAYE")
                    {
                        var preference = issues.Single(x => x.RuleId == expectedRuleId);
                        Assert.AreEqual(IssueSeverity.Information, preference.Severity,
                            "Attached plural-ha forms are a style preference, not a definite error.");
                        Assert.IsFalse(preference.CanAutoReplace,
                            "Plural-ha preference must never be applied automatically.");
                    }
                }
            }
        }

        [TestMethod]
        public void ProductionHunspellHazmAndVirastyarLexiconsAcceptEveryCuratedCleanCorpusSample()
        {
            string corpusPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persian-corpus.tsv");
            string dataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            Assert.IsTrue(File.Exists(corpusPath));
            string dictionaryPath = Path.Combine(dataPath, "fa-IR.dic");
            string affixPath = Path.Combine(dataPath, "fa-IR.aff");
            string frequencyPath = Path.Combine(dataPath, "upstream", "hazm", "words-frequency.txt");
            Assert.IsTrue(File.Exists(dictionaryPath), "Production Hunspell dictionary was not copied to the corpus test output.");
            Assert.IsTrue(File.Exists(affixPath), "Production Hunspell affix rules were not copied to the corpus test output.");
            Assert.IsTrue(File.Exists(frequencyPath), "Hazm frequency lexicon was not copied to the corpus test output.");

            var dictionary = ManagedHunspellWordDictionary.Load(
                dictionaryPath, affixPath, frequencyPath);
            var virastyar = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();
            var analyzer = new SpellAnalyzer(dictionary, new PersonalVocabulary(),
                new ManagedHunspellSuggestionService(dictionary), null, virastyar, virastyar);
            string[] cleanSamples = File.ReadAllLines(corpusPath).Skip(1)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.Split(new[] { '\t' }, 2))
                .Where(fields => fields.Length == 2 && fields[0] == "NONE")
                .Select(fields => fields[1].Replace("\\n", Environment.NewLine))
                .ToArray();

            Assert.IsTrue(cleanSamples.Length >= 350,
                "The production lexicon regression set must include at least 350 curated clean examples.");
            foreach (string sample in cleanSamples)
            {
                var issues = analyzer.Analyze(sample).ToArray();
                Assert.AreEqual(0, issues.Length,
                    "Production spelling data incorrectly flags a curated clean sample: " + sample +
                    "; suggestions: " + string.Join(" | ", issues.SelectMany(issue => issue.Suggestions)
                        .Select(suggestion => suggestion.Replacement)));
            }
        }

    }
}