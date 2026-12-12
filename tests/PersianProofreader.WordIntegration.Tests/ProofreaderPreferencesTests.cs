using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.AddIn;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public sealed class ProofreaderPreferencesTests
    {
        [TestMethod]
        public void DefaultsEnableAllCategoriesAndKeepConservativeReviewSettings()
        {
            var preferences = new ProofreaderPreferences();

            foreach (IssueCategory category in Enum.GetValues(typeof(IssueCategory)))
                Assert.IsTrue(preferences.IsCategoryEnabled(category));

            Assert.AreEqual(IssueConfidence.Suspicious, preferences.MinimumConfidence);
            Assert.IsTrue(preferences.IncludeInformational);
            Assert.IsTrue(preferences.AutomaticRecheck);
            Assert.AreEqual(5000, preferences.MaximumIssues);
            Assert.AreEqual(5, preferences.MaximumSuggestions);
        }

        [TestMethod]
        public void PreferencesRoundTripAndCreateMatchingAnalysisOptions()
        {
            string path = Path.Combine(Path.GetTempPath(),
                "persian-proofreader-preferences-" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                var source = new ProofreaderPreferences
                {
                    MinimumConfidence = IssueConfidence.ProbableError,
                    IncludeInformational = false,
                    AutomaticRecheck = false,
                    MaximumIssues = 9000,
                    MaximumSuggestions = 3
                };
                source.SetCategoryEnabled(IssueCategory.Spelling, false);
                source.SetCategoryEnabled(IssueCategory.Punctuation, true);
                source.Save(path);

                ProofreaderPreferences loaded = ProofreaderPreferences.Load(path);
                Assert.AreEqual(IssueConfidence.ProbableError, loaded.MinimumConfidence);
                Assert.IsFalse(loaded.IncludeInformational);
                Assert.IsFalse(loaded.AutomaticRecheck);
                Assert.AreEqual(9000, loaded.MaximumIssues);
                Assert.AreEqual(3, loaded.MaximumSuggestions);
                Assert.IsFalse(loaded.IsCategoryEnabled(IssueCategory.Spelling));
                Assert.IsTrue(loaded.IsCategoryEnabled(IssueCategory.Punctuation));

                AnalysisOptions options = loaded.CreateAnalysisOptions();
                options.Validate();
                Assert.IsTrue(options.DisabledCategories.Contains(IssueCategory.Spelling));
                Assert.IsFalse(options.DisabledCategories.Contains(IssueCategory.Punctuation));
                Assert.AreEqual(IssueConfidence.ProbableError, options.MinimumConfidence);
                Assert.IsFalse(options.IncludeInformational);
                Assert.AreEqual(9000, options.MaximumIssues);
                Assert.AreEqual(3, options.MaxSuggestionsPerIssue);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
        }

        [TestMethod]
        public void MissingOrMalformedSettingsFallBackToSafeDefaults()
        {
            string missing = Path.Combine(Path.GetTempPath(),
                "persian-proofreader-missing-" + Guid.NewGuid().ToString("N") + ".ini");
            ProofreaderPreferences defaults = ProofreaderPreferences.Load(missing);
            Assert.AreEqual(5000, defaults.MaximumIssues);

            string malformed = Path.Combine(Path.GetTempPath(),
                "persian-proofreader-malformed-" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                File.WriteAllText(malformed, "minimumConfidence=not-a-confidence\nmaximumIssues=-5\nenabledCategories=unknown");
                ProofreaderPreferences loaded = ProofreaderPreferences.Load(malformed);
                Assert.AreEqual(IssueConfidence.Suspicious, loaded.MinimumConfidence);
                Assert.AreEqual(5000, loaded.MaximumIssues);
                Assert.IsFalse(loaded.IsCategoryEnabled(IssueCategory.Spelling));
                Assert.IsFalse(loaded.IsCategoryEnabled(IssueCategory.Grammar));
            }
            finally
            {
                if (File.Exists(malformed)) File.Delete(malformed);
            }
        }
    }
}
