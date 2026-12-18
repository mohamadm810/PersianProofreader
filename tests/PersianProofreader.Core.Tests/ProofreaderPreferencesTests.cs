using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public sealed class ProofreaderPreferencesTests
    {
        private static string NewSettingsPath()
        {
            return Path.Combine(Path.GetTempPath(), "PersianProofreader-" + Guid.NewGuid().ToString("N") + ".ini");
        }

        private static void DeleteSettings(string path)
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
        }

        [TestMethod]
        public void SettingsPathUsesTheSharedLocalApplicationDataRoot()
        {
            Assert.AreEqual(
                Path.Combine(ApplicationPaths.RootDirectory, "settings.ini"),
                ProofreaderPreferences.SettingsPath);
        }

        [TestMethod]
        public void DefaultsPreserveTheCurrentFullProofreadingBehavior()
        {
            var preferences = new ProofreaderPreferences();
            AnalysisOptions options = preferences.CreateAnalysisOptions();

            Assert.AreEqual(IssueConfidence.Suspicious, preferences.MinimumConfidence);
            Assert.IsTrue(preferences.IncludeInformational);
            Assert.IsFalse(preferences.EnableLongSentenceWarnings);
            Assert.IsTrue(options.DisabledRuleIds.Contains("STRUCT-LONG-SENTENCE"));
            Assert.IsTrue(preferences.AutomaticRecheck);
            Assert.AreEqual(5000, preferences.MaximumIssues);
            Assert.AreEqual(5, preferences.MaximumSuggestions);
            Assert.AreEqual(0, options.DisabledCategories.Count);
            Assert.AreEqual(5000, options.MaximumIssues);
            Assert.AreEqual(55, options.ContextLength);
            Assert.AreEqual(5, options.MaxSuggestionsPerIssue);
            Assert.IsTrue(options.ContinueOnAnalyzerError);
        }

        [TestMethod]
        public void CategoryAndConfidencePreferencesFlowIntoAnalysisOptions()
        {
            var preferences = new ProofreaderPreferences
            {
                MinimumConfidence = IssueConfidence.ProbableError,
                IncludeInformational = false,
                AutomaticRecheck = false,
                MaximumIssues = 2500,
                MaximumSuggestions = 3
            };
            preferences.SetCategoryEnabled(IssueCategory.Spelling, false);
            preferences.SetCategoryEnabled(IssueCategory.Punctuation, false);

            AnalysisOptions options = preferences.CreateAnalysisOptions();

            Assert.AreEqual(IssueConfidence.ProbableError, options.MinimumConfidence);
            Assert.IsFalse(options.IncludeInformational);
            Assert.AreEqual(2500, options.MaximumIssues);
            Assert.AreEqual(3, options.MaxSuggestionsPerIssue);
            Assert.IsTrue(options.DisabledCategories.Contains(IssueCategory.Spelling));
            Assert.IsTrue(options.DisabledCategories.Contains(IssueCategory.Punctuation));
            Assert.IsFalse(options.DisabledCategories.Contains(IssueCategory.HalfSpace));
        }

        [TestMethod]
        public void SaveAndLoadRoundTripAllUserPreferences()
        {
            string path = NewSettingsPath();
            try
            {
                var original = new ProofreaderPreferences
                {
                    MinimumConfidence = IssueConfidence.CertainError,
                    IncludeInformational = false,
                    AutomaticRecheck = false,
                    MaximumIssues = 12500,
                    MaximumSuggestions = 9,
                    EnableLongSentenceWarnings = true
                };
                original.SetCategoryEnabled(IssueCategory.Spelling, false);
                original.SetCategoryEnabled(IssueCategory.NumberStyle, false);
                original.Save(path);

                ProofreaderPreferences loaded = ProofreaderPreferences.Load(path);

                Assert.AreEqual(IssueConfidence.CertainError, loaded.MinimumConfidence);
                Assert.IsFalse(loaded.IncludeInformational);
                Assert.IsFalse(loaded.AutomaticRecheck);
                Assert.AreEqual(12500, loaded.MaximumIssues);
                Assert.AreEqual(9, loaded.MaximumSuggestions);
                Assert.IsTrue(loaded.EnableLongSentenceWarnings);
                Assert.IsFalse(loaded.CreateAnalysisOptions().DisabledRuleIds.Contains("STRUCT-LONG-SENTENCE"));
                Assert.IsFalse(loaded.IsCategoryEnabled(IssueCategory.Spelling));
                Assert.IsFalse(loaded.IsCategoryEnabled(IssueCategory.NumberStyle));
                Assert.IsTrue(loaded.IsCategoryEnabled(IssueCategory.Punctuation));
            }
            finally { DeleteSettings(path); }
        }

        [TestMethod]
        public void ExplicitEmptyCategoryListMeansAllCategoriesAreDisabled()
        {
            string path = NewSettingsPath();
            try
            {
                File.WriteAllText(path, "enabledCategories=");

                ProofreaderPreferences loaded = ProofreaderPreferences.Load(path);
                AnalysisOptions options = loaded.CreateAnalysisOptions();

                Assert.IsTrue(Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>()
                    .All(category => !loaded.IsCategoryEnabled(category)));
                Assert.AreEqual(Enum.GetValues(typeof(IssueCategory)).Length, options.DisabledCategories.Count);
            }
            finally { DeleteSettings(path); }
        }

        [TestMethod]
        public void InvalidSettingsValuesAreIgnoredAndDefaultsRemainSafe()
        {
            string path = NewSettingsPath();
            try
            {
                File.WriteAllLines(path, new[]
                {
                    "minimumConfidence=not-a-confidence",
                    "includeInformational=perhaps",
                    "enableLongSentenceWarnings=perhaps",
                    "automaticRecheck=maybe",
                    "maximumIssues=0",
                    "maximumSuggestions=101",
                    "enabledCategories=unknown-category"
                });

                ProofreaderPreferences loaded = ProofreaderPreferences.Load(path);

                Assert.AreEqual(IssueConfidence.Suspicious, loaded.MinimumConfidence);
                Assert.IsTrue(loaded.IncludeInformational);
                Assert.IsFalse(loaded.EnableLongSentenceWarnings);
                Assert.IsTrue(loaded.CreateAnalysisOptions().DisabledRuleIds.Contains("STRUCT-LONG-SENTENCE"));
                Assert.IsTrue(loaded.AutomaticRecheck);
                Assert.AreEqual(5000, loaded.MaximumIssues);
                Assert.AreEqual(5, loaded.MaximumSuggestions);
                Assert.IsTrue(Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>()
                    .All(loaded.IsCategoryEnabled));
            }
            finally { DeleteSettings(path); }
        }

        [TestMethod]
        public void SaveRejectsValuesOutsideTheSupportedPreferenceLimits()
        {
            string path = NewSettingsPath();
            try
            {
                var invalidIssueLimit = new ProofreaderPreferences { MaximumIssues = 0 };
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => invalidIssueLimit.Save(path));
                Assert.IsFalse(File.Exists(path));

                var invalidSuggestionLimit = new ProofreaderPreferences { MaximumSuggestions = 101 };
                Assert.ThrowsException<ArgumentOutOfRangeException>(() => invalidSuggestionLimit.Save(path));
                Assert.IsFalse(File.Exists(path));
            }
            finally { DeleteSettings(path); }
        }

        [TestMethod]
        public void ZeroSuggestionsIsAValidPersistedChoiceAndDisablesSuggestionOutput()
        {
            string path = NewSettingsPath();
            try
            {
                var preferences = new ProofreaderPreferences { MaximumSuggestions = 0 };
                AnalysisOptions options = preferences.CreateAnalysisOptions();
                Assert.AreEqual(0, options.MaxSuggestionsPerIssue);

                preferences.Save(path);
                ProofreaderPreferences loaded = ProofreaderPreferences.Load(path);
                Assert.AreEqual(0, loaded.MaximumSuggestions);
                Assert.AreEqual(0, loaded.CreateAnalysisOptions().MaxSuggestionsPerIssue);
            }
            finally { DeleteSettings(path); }
        }

        [TestMethod]
        public void UndefinedCategoryCannotBeAddedToPreferences()
        {
            var preferences = new ProofreaderPreferences();
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => preferences.SetCategoryEnabled((IssueCategory)999, false));
        }
    }
}
