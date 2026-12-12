using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using PersianProofreader.Core.Text;
using WeCantSpell.Hunspell;

namespace PersianProofreader.Core.Spelling
{
    /// <summary>
    /// Uses the managed WeCantSpell.Hunspell port for complete Hunspell parsing,
    /// including compound rules, affix combinations, REP/MAP and native suggestions.
    /// </summary>
    public sealed class ManagedHunspellWordDictionary : IWordDictionary
    {
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        private readonly WordList _wordList;
        private readonly HashSet<string> _rootWords;
        private readonly Dictionary<string, int> _frequencies;

        private ManagedHunspellWordDictionary(WordList wordList, HashSet<string> rootWords,
            Dictionary<string, int> frequencies)
        {
            _wordList = wordList ?? throw new ArgumentNullException(nameof(wordList));
            _rootWords = rootWords ?? throw new ArgumentNullException(nameof(rootWords));
            _frequencies = frequencies ?? new Dictionary<string, int>(StringComparer.Ordinal);
            if (_wordList.IsEmpty || _rootWords.Count == 0)
                throw new InvalidDataException("Hunspell dictionary loaded but contains no root entries.");
        }

        public int Count { get { return _rootWords.Count; } }
        public IEnumerable<string> Words { get { return _rootWords.ToArray(); } }

        public int GetFrequency(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return 0;
            return _frequencies.TryGetValue(Normalize(word), out int frequency) ? frequency : 0;
        }

        public bool Contains(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            return _wordList.Check(Normalize(word));
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            if (string.IsNullOrWhiteSpace(word) || maximumCount <= 0) return new string[0];
            return _wordList.Suggest(Normalize(word))
                .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
                .Distinct(StringComparer.Ordinal)
                .Take(maximumCount)
                .ToArray();
        }

        public static ManagedHunspellWordDictionary Load(string dictionaryPath, string affixPath, string supplementalLexiconPath = null)
        {
            if (string.IsNullOrWhiteSpace(dictionaryPath))
                throw new ArgumentException("A Hunspell dictionary path is required.", nameof(dictionaryPath));
            if (string.IsNullOrWhiteSpace(affixPath))
                throw new ArgumentException("A Hunspell affix path is required.", nameof(affixPath));
            if (!File.Exists(dictionaryPath))
                throw new FileNotFoundException("Hunspell dictionary file was not found.", dictionaryPath);
            if (!File.Exists(affixPath))
                throw new FileNotFoundException("Hunspell affix file was not found.", affixPath);

            WordList wordList = WordList.CreateFromFiles(dictionaryPath, affixPath);
            HashSet<string> rootWords = LoadRootWords(dictionaryPath);
            var frequencies = new Dictionary<string, int>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(supplementalLexiconPath) && File.Exists(supplementalLexiconPath))
            {
                foreach (string line in File.ReadLines(supplementalLexiconPath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] fields = line.Split('\t');
                    if (fields.Length < 2) continue;
                    string word = Normalize(fields[0]);
                    if (word.Length < 2 || word.Any(char.IsWhiteSpace)) continue;
                    if (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture,
                        out int frequency) || frequency <= 0) continue;
                    if (!IsValidSupplementalWord(word)) continue;

                    // Add frequency-backed Hazm words as independent roots so Hunspell's
                    // own suggestion engine can also propose them.
                    wordList.Add(word);
                    rootWords.Add(word);
                    frequencies[word] = Math.Max(frequency,
                        frequencies.TryGetValue(word, out int previous) ? previous : 0);
                }
            }
            return new ManagedHunspellWordDictionary(wordList, rootWords, frequencies);
        }

        private static HashSet<string> LoadRootWords(string dictionaryPath)
        {
            var words = new HashSet<string>(StringComparer.Ordinal);
            bool firstEntry = true;
            foreach (string rawLine in File.ReadLines(dictionaryPath))
            {
                if (string.IsNullOrWhiteSpace(rawLine)) continue;
                string line = rawLine.Trim();
                if (firstEntry)
                {
                    firstEntry = false;
                    if (int.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                        continue;
                }
                if (line.StartsWith("#", StringComparison.Ordinal)) continue;

                // Hunspell dictionary entries store flags after the final slash.
                // Keep the lexical root independently of flag encoding so this
                // enumerable remains reliable even when the library's RootWords
                // iterator is unavailable for a loaded WordList.
                int flagSeparator = line.LastIndexOf('/');
                string word = flagSeparator < 0 ? line : line.Substring(0, flagSeparator);
                word = Normalize(word);
                if (word.Length > 0) words.Add(word);
            }
            return words;
        }

        private static string Normalize(string word)
        {
            return Normalizer.Normalize(word.Trim()).Value;
        }

        private static bool IsValidSupplementalWord(string value)
        {
            bool hasPersianLetter = false;
            for (int i = 0; i < value.Length; i++)
            {
                if (PersianCharacterUtility.IsPersianLetter(value[i]))
                {
                    hasPersianLetter = true;
                    continue;
                }
                if (value[i] == '\u200C' && i > 0 && i + 1 < value.Length &&
                    PersianCharacterUtility.IsPersianLetter(value[i - 1]) &&
                    PersianCharacterUtility.IsPersianLetter(value[i + 1]))
                    continue;
                return false;
            }
            return hasPersianLetter;
        }
    }

    public sealed class ManagedHunspellSuggestionService : ISpellingSuggestionService
    {
        private readonly ManagedHunspellWordDictionary _dictionary;

        public ManagedHunspellSuggestionService(ManagedHunspellWordDictionary dictionary)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            return _dictionary.Suggest(word, maximumCount);
        }
    }
}