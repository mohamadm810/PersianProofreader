using System;
using System.Collections.Generic;
using System.IO;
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

        private ManagedHunspellWordDictionary(WordList wordList)
        {
            _wordList = wordList ?? throw new ArgumentNullException(nameof(wordList));
            if (_wordList.IsEmpty)
                throw new InvalidDataException("Hunspell dictionary loaded but contains no root entries.");
        }

        public int Count { get { return _wordList.RootCount; } }
        public IEnumerable<string> Words { get { return _wordList.RootWords; } }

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

        public static ManagedHunspellWordDictionary Load(string dictionaryPath, string affixPath)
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
            return new ManagedHunspellWordDictionary(wordList);
        }

        private static string Normalize(string word)
        {
            return Normalizer.Normalize(word.Trim()).Value;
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