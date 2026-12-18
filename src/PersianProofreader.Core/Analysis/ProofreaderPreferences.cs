using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PersianProofreader.Core.Analysis
{
    /// <summary>
    /// User-owned, offline proofreading preferences. No document text is stored here.
    /// </summary>
    public sealed class ProofreaderPreferences
    {
        private readonly HashSet<IssueCategory> _enabledCategories;

        public IssueConfidence MinimumConfidence { get; set; }
        public bool IncludeInformational { get; set; }
        public bool EnableLongSentenceWarnings { get; set; }
        public bool AutomaticRecheck { get; set; }
        public int MaximumIssues { get; set; }
        public int MaximumSuggestions { get; set; }

        public ProofreaderPreferences()
        {
            _enabledCategories = new HashSet<IssueCategory>(
                Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>());
            MinimumConfidence = IssueConfidence.Suspicious;
            IncludeInformational = true;
            EnableLongSentenceWarnings = false;
            AutomaticRecheck = true;
            MaximumIssues = 5000;
            MaximumSuggestions = 5;
        }

        public bool IsCategoryEnabled(IssueCategory category)
        {
            return _enabledCategories.Contains(category);
        }

        public void SetCategoryEnabled(IssueCategory category, bool enabled)
        {
            if (!Enum.IsDefined(typeof(IssueCategory), category))
                throw new ArgumentOutOfRangeException(nameof(category));
            if (enabled) _enabledCategories.Add(category);
            else _enabledCategories.Remove(category);
        }

        public AnalysisOptions CreateAnalysisOptions()
        {
            Validate();
            var options = new AnalysisOptions
            {
                MaximumIssues = MaximumIssues,
                ContextLength = 55,
                MaxSuggestionsPerIssue = MaximumSuggestions,
                MinimumConfidence = MinimumConfidence,
                IncludeInformational = IncludeInformational,
                ContinueOnAnalyzerError = true
            };
            if (!EnableLongSentenceWarnings)
                options.DisabledRuleIds.Add("STRUCT-LONG-SENTENCE");
            foreach (IssueCategory category in Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>())
                if (!_enabledCategories.Contains(category))
                    options.DisabledCategories.Add(category);
            return options;
        }

        private void Validate()
        {
            if (!Enum.IsDefined(typeof(IssueConfidence), MinimumConfidence))
                throw new ArgumentOutOfRangeException(nameof(MinimumConfidence));
            if (MaximumIssues < 1 || MaximumIssues > 100000)
                throw new ArgumentOutOfRangeException(nameof(MaximumIssues));
            if (MaximumSuggestions < 0 || MaximumSuggestions > 100)
                throw new ArgumentOutOfRangeException(nameof(MaximumSuggestions));
        }

        public static string SettingsPath
        {
            get
            {
                return Path.Combine(PersianProofreader.Core.Spelling.ApplicationPaths.RootDirectory,
                    "settings.ini");
            }
        }

        public static ProofreaderPreferences Load(string path = null)
        {
            var preferences = new ProofreaderPreferences();
            path = string.IsNullOrWhiteSpace(path) ? SettingsPath : path;
            if (!File.Exists(path)) return preferences;

            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#", StringComparison.Ordinal))
                        continue;
                    string[] parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    string key = parts[0].Trim();
                    string value = parts[1].Trim();
                    switch (key)
                    {
                        case "minimumConfidence":
                            if (Enum.TryParse(value, true, out IssueConfidence confidence) &&
                                Enum.IsDefined(typeof(IssueConfidence), confidence))
                                preferences.MinimumConfidence = confidence;
                            break;
                        case "includeInformational":
                            if (bool.TryParse(value, out bool include)) preferences.IncludeInformational = include;
                            break;
                        case "enableLongSentenceWarnings":
                            if (bool.TryParse(value, out bool longSentences)) preferences.EnableLongSentenceWarnings = longSentences;
                            break;
                        case "automaticRecheck":
                            if (bool.TryParse(value, out bool automatic)) preferences.AutomaticRecheck = automatic;
                            break;
                        case "maximumIssues":
                            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int maximum) &&
                                maximum >= 1 && maximum <= 100000)
                                preferences.MaximumIssues = maximum;
                            break;
                        case "maximumSuggestions":
                            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int suggestions) &&
                                suggestions >= 0 && suggestions <= 100)
                                preferences.MaximumSuggestions = suggestions;
                            break;
                        case "enabledCategories":
                            var parsedCategories = new HashSet<IssueCategory>();
                            foreach (string name in value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                                if (Enum.TryParse(name.Trim(), true, out IssueCategory category) &&
                                    Enum.IsDefined(typeof(IssueCategory), category))
                                    parsedCategories.Add(category);
                            // An explicitly empty list means the user disabled every category.
                            // An unknown non-empty value is treated as corruption, not as that choice.
                            if (value.Length == 0 || parsedCategories.Count > 0)
                            {
                                preferences._enabledCategories.Clear();
                                foreach (IssueCategory category in parsedCategories)
                                    preferences._enabledCategories.Add(category);
                            }
                            break;
                    }
                }
            }
            catch
            {
                // A malformed preferences file must never prevent Word from loading the add-in.
                return new ProofreaderPreferences();
            }
            return preferences;
        }

        public void Save(string path = null)
        {
            Validate();
            path = Path.GetFullPath(string.IsNullOrWhiteSpace(path) ? SettingsPath : path);
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string temporary = path + ".tmp";
            string[] lines =
            {
                "version=1",
                "minimumConfidence=" + MinimumConfidence,
                "includeInformational=" + IncludeInformational.ToString(CultureInfo.InvariantCulture),
                "enableLongSentenceWarnings=" + EnableLongSentenceWarnings.ToString(CultureInfo.InvariantCulture),
                "automaticRecheck=" + AutomaticRecheck.ToString(CultureInfo.InvariantCulture),
                "maximumIssues=" + MaximumIssues.ToString(CultureInfo.InvariantCulture),
                "maximumSuggestions=" + MaximumSuggestions.ToString(CultureInfo.InvariantCulture),
                "enabledCategories=" + string.Join(",", _enabledCategories.OrderBy(x => x).Select(x => x.ToString()))
            };
            try
            {
                File.WriteAllLines(temporary, lines);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch { /* Preserve the original settings-save failure. */ }
                throw;
            }
        }
    }
}
