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
                try { return _checker.ContainWord(word); }
                catch { return false; }
            }
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            if (string.IsNullOrWhiteSpace(word) || maximumCount <= 0) return new string[0];
            lock (_sync)
            {
                try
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
                catch
                {
                    return new string[0];
                }
            }
        }

        public static VirastyarSpellCheckerAdapter LoadFromApplicationDirectory()
        {
            return Shared.Value;
        }

        private static VirastyarSpellCheckerAdapter CreateFromApplicationDirectory()
        {
            string baseDirectory = Path.GetDirectoryName(typeof(VirastyarSpellCheckerAdapter).Assembly.Location);
            string dataDirectory = Path.Combine(baseDirectory, "data", "upstream", "virastyar");
            return new VirastyarSpellCheckerAdapter(
                Path.Combine(dataDirectory, "Dic.dat"),
                Path.Combine(dataDirectory, "Stem.dat"));
        }
    }
}
