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
            Assert.IsTrue(rows.Length >= 500, "Corpus must contain at least 500 contextual cases.");
            Assert.AreEqual(rows.Length, rows.Select(x => x[1]).Distinct(StringComparer.Ordinal).Count(),
                "Every corpus sample must be a distinct input string.");
            Assert.IsTrue(rows.Count(x => x[0] == "NONE") >= 100,
                "Corpus must include at least 100 clean negative samples to measure false positives.");

            var dictionary = new DictionaryWordIndex(new[]
            {
                "سلام", "دنیا", "میترا", "آرام", "یواش", "کم", "می‌روم", "کتاب‌ها",
                "تنها", "تنهای", "دختر", "دکتر", "کبوتر", "بستر", "اختر",
                "متن", "واژه", "این", "کتاب", "دفتر", "فارسی", "موضوع",
                "سال", "عدد", "مقدار", "پایان", "جمله", "است", "روی", "میز",
                "خوبی", "آماده", "پاسخ", "ادامه", "سطر", "خانه", "گزارش",
                "زیبا", "زیباتر", "زیباترین", "سریع", "سریع‌تر", "بزرگ", "بزرگ‌تر", "به", "بررسی", "ابزار", "نتیجه", "مورد", "استفاده", "قرار", "گرفت"
            });
            var engine = new AnalysisEngine(PersianAnalyzerFactory.Create(dictionary, new PersonalVocabulary()));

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
    }
}