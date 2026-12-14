using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SCICT.NLP.TextProofing.SpellChecker;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Thin adapter over the original GPL-3.0 Virastyar spell-checking engine.
    /// The original engine is built from the pinned vendor submodule; no spell
    /// checking code is reimplemented here.
    /// </summary>
    public sealed class VirastyarSpellCheckerAdapter : IWordDictionary, ISpellingSuggestionService
    {
        private static readonly Lazy<VirastyarSpellCheckerAdapter> Shared =
            new Lazy<VirastyarSpellCheckerAdapter>(CreateFromApplicationDirectory, true);
        private readonly object _sync = new object();
        private readonly PersianSpellChecker _checker;

        public VirastyarSpellCheckerAdapter(string dictionaryPath, string stemPath)
        {
            if (string.IsNullOrWhiteSpace(dictionaryPath)) throw new ArgumentException("A Virastyar dictionary path is required.", nameof(dictionaryPath));
            if (string.IsNullOrWhiteSpace(stemPath)) throw new ArgumentException("A Virastyar stem path is required.", nameof(stemPath));
            if (!File.Exists(dictionaryPath)) throw new FileNotFoundException("Virastyar dictionary data is missing.", dictionaryPath);
            if (!File.Exists(stemPath)) throw new FileNotFoundException("Virastyar verb stem data is missing.", stemPath);

            var config = new PersianSpellCheckerConfig(dictionaryPath, stemPath, 2, 12, false);
            _checker = new PersianSpellChecker(config);
            _checker.SetSpellingRules(SpellingRules.IgnoreLetters | SpellingRules.IgnoreHehYa);
        }

        public int Count
        {
            get
            {
                lock (_sync)
                    return (int)Math.Min(int.MaxValue, Math.Max(0L, _checker.DicWordCount));
            }
        }

        // Virastyar exposes its tree-backed lookup API, not an enumerable word list.
        public IEnumerable<string> Words { get { return Enumerable.Empty<string>(); } }

        public bool Contains(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            lock (_sync)
            {
                return _checker.ContainWord(word);
            }
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            if (string.IsNullOrWhiteSpace(word) || maximumCount <= 0) return new string[0];
            lock (_sync)
            {
                string[] suggestions;
                SuggestionType type;
                SpaceCorrectionState spacing;
                bool correct = _checker.CheckSpelling(word, string.Empty, string.Empty,
                    Math.Min(maximumCount, 12), out suggestions, out type, out spacing);
                if (correct || suggestions == null) return new string[0];
                return suggestions.Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim()).Distinct(StringComparer.Ordinal)
                    .Take(maximumCount).ToArray();
            }
        }

        public static VirastyarSpellCheckerAdapter LoadFromApplicationDirectory()
        {
            return Shared.Value;
        }

        private static VirastyarSpellCheckerAdapter CreateFromApplicationDirectory()
        {
            string assemblyDirectory = Path.GetDirectoryName(typeof(VirastyarSpellCheckerAdapter).Assembly.Location);
            string installDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "PersianProofreader");
            string dataDirectory = ResolveDataDirectory(assemblyDirectory, installDirectory);
            return new VirastyarSpellCheckerAdapter(
                Path.Combine(dataDirectory, "Dic.dat"),
                Path.Combine(dataDirectory, "Stem.dat"));
        }

        internal static string ResolveDataDirectory(string assemblyDirectory, string installDirectory)
        {
            if (string.IsNullOrWhiteSpace(assemblyDirectory))
                throw new ArgumentException("An assembly directory is required.", nameof(assemblyDirectory));
            if (string.IsNullOrWhiteSpace(installDirectory))
                throw new ArgumentException("An install directory is required.", nameof(installDirectory));

            string installedData = Path.Combine(installDirectory, "data", "upstream", "virastyar");
            if (HasRequiredData(installedData)) return installedData;

            // VSTO may shadow-load the add-in assembly from its deployment cache.
            // Prefer the stable installer location, but retain the adjacent data
            // directory for test hosts and portable development builds.
            string bundledData = Path.Combine(assemblyDirectory, "data", "upstream", "virastyar");
            if (HasRequiredData(bundledData)) return bundledData;

            // Return the primary deployment path so the constructor reports the
            // missing Dic.dat/Stem.dat files with their expected installed paths.
            return installedData;
        }

        private static bool HasRequiredData(string directory)
        {
            return File.Exists(Path.Combine(directory, "Dic.dat")) &&
                File.Exists(Path.Combine(directory, "Stem.dat"));
        }
    }
}
