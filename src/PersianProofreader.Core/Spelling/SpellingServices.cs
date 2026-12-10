using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Spelling
{
    public interface IWordDictionary
    {
        bool Contains(string word);
        int Count { get; }
        IEnumerable<string> Words { get; }
    }

    public interface IPersonalVocabulary
    {
        bool Contains(string word);
    }

    public interface ISpellingSuggestionService
    {
        IReadOnlyList<string> Suggest(string word, int maximumCount);
    }

    public sealed class DictionaryWordIndex : IWordDictionary
    {
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        private readonly HashSet<string> _words;

        public DictionaryWordIndex(IEnumerable<string> words)
        {
            if (words == null) throw new ArgumentNullException(nameof(words));
            _words = new HashSet<string>(words.Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Where(x => !x.StartsWith("#", StringComparison.Ordinal))
                .Select(NormalizeWord), StringComparer.Ordinal);
        }

        public int Count { get { return _words.Count; } }
        public IEnumerable<string> Words { get { return _words.ToArray(); } }

        public bool Contains(string word)
        {
            return !string.IsNullOrWhiteSpace(word) && _words.Contains(NormalizeWord(word));
        }

        public static DictionaryWordIndex Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A dictionary path is required.", nameof(path));
            if (string.Equals(Path.GetExtension(path), ".dic", StringComparison.OrdinalIgnoreCase))
                return LoadHunspell(path);
            if (!File.Exists(path)) return new DictionaryWordIndex(new string[0]);
            return new DictionaryWordIndex(File.ReadAllLines(path));
        }

        public static DictionaryWordIndex LoadHunspell(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A dictionary path is required.", nameof(path));
            if (!File.Exists(path)) throw new FileNotFoundException("Hunspell dictionary file was not found.", path);

            string[] lines = File.ReadAllLines(path);
            int firstEntryLine = 0;
            while (firstEntryLine < lines.Length && string.IsNullOrWhiteSpace(lines[firstEntryLine]))
                firstEntryLine++;

            int declaredEntryCount = -1;
            if (firstEntryLine < lines.Length &&
                int.TryParse(lines[firstEntryLine].Trim(), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int parsedCount))
            {
                declaredEntryCount = parsedCount;
                firstEntryLine++;
            }

            var words = new List<string>();
            int actualEntryCount = 0;
            for (int i = firstEntryLine; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                actualEntryCount++;

                int flagSeparator = line.LastIndexOf('/');
                string word = flagSeparator < 0 ? line : line.Substring(0, flagSeparator);
                string flags = flagSeparator < 0 ? string.Empty : line.Substring(flagSeparator + 1);
                if (word.Length == 0 || flags.Length % 2 != 0)
                    throw new InvalidDataException("Hunspell long-flag entry is malformed.");
                bool requiresAffix = false;
                bool onlyInCompound = false;
                for (int flagIndex = 0; flagIndex + 1 < flags.Length; flagIndex += 2)
                {
                    string flag = flags.Substring(flagIndex, 2);
                    if (flag == "AA") requiresAffix = true;
                    if (flag == "OO") onlyInCompound = true;
                }

                if (!requiresAffix && !onlyInCompound && word.Length > 0)
                    words.Add(word);
            }

            if (declaredEntryCount >= 0 && actualEntryCount != declaredEntryCount)
                throw new InvalidDataException("Hunspell dictionary entry count does not match its header.");
            return new DictionaryWordIndex(words);
        }

        private static string NormalizeWord(string word)
        {
            return Normalizer.Normalize(word.Trim()).Value;
        }
    }

    public sealed class PersonalVocabulary : IPersonalVocabulary
    {
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        private readonly object _syncRoot = new object();
        private readonly HashSet<string> _words;

        public PersonalVocabulary(IEnumerable<string> words = null)
        {
            _words = new HashSet<string>(StringComparer.Ordinal);
            if (words == null) return;
            foreach (string word in words)
                if (!string.IsNullOrWhiteSpace(word)) _words.Add(Normalizer.Normalize(word.Trim()).Value);
        }

        public static PersonalVocabulary Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A vocabulary path is required.", nameof(path));
            return new PersonalVocabulary(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
        }

        public void Save(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A vocabulary path is required.", nameof(path));
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string[] snapshot = GetWords().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            File.WriteAllLines(path, snapshot);
        }

        public bool Contains(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string normalized = Normalizer.Normalize(word.Trim()).Value;
            lock (_syncRoot) return _words.Contains(normalized);
        }

        public bool Add(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string normalized = Normalizer.Normalize(word.Trim()).Value;
            lock (_syncRoot) return _words.Add(normalized);
        }

        public bool Remove(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string normalized = Normalizer.Normalize(word.Trim()).Value;
            lock (_syncRoot) return _words.Remove(normalized);
        }

        public IReadOnlyCollection<string> GetWords()
        {
            lock (_syncRoot) return _words.ToArray();
        }
    }

    public static class DamerauLevenshtein
    {
        public static int Distance(string source, string target)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (target == null) throw new ArgumentNullException(nameof(target));
            int n = source.Length, m = target.Length;
            int maximum = n + m;
            var d = new int[n + 2, m + 2];
            d[0, 0] = maximum;
            for (int i = 0; i <= n; i++)
            {
                d[i + 1, 0] = maximum;
                d[i + 1, 1] = i;
            }
            for (int j = 0; j <= m; j++)
            {
                d[0, j + 1] = maximum;
                d[1, j + 1] = j;
            }

            var lastRow = new Dictionary<char, int>();
            for (int i = 1; i <= n; i++)
            {
                int lastMatchColumn = 0;
                for (int j = 1; j <= m; j++)
                {
                    int i1 = lastRow.TryGetValue(target[j - 1], out int previousRow) ? previousRow : 0;
                    int j1 = lastMatchColumn;
                    int cost = 1;
                    if (source[i - 1] == target[j - 1])
                    {
                        cost = 0;
                        lastMatchColumn = j;
                    }

                    int substitution = d[i, j] + cost;
                    int insertion = d[i + 1, j] + 1;
                    int deletion = d[i, j + 1] + 1;
                    int transposition = d[i1, j1] + (i - i1 - 1) + 1 + (j - j1 - 1);
                    d[i + 1, j + 1] = Math.Min(Math.Min(substitution, insertion),
                        Math.Min(deletion, transposition));
                }
                lastRow[source[i - 1]] = i;
            }
            return d[n + 1, m + 1];
        }
    }

    public sealed class DictionarySpellingSuggestionService : ISpellingSuggestionService
    {
        private readonly Dictionary<int, string[]> _wordsByLength;

        public DictionarySpellingSuggestionService(IWordDictionary dictionary)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            _wordsByLength = dictionary.Words
                .Where(word => !string.IsNullOrEmpty(word))
                .GroupBy(word => word.Length)
                .ToDictionary(group => group.Key,
                    group => group.OrderBy(word => word, StringComparer.Ordinal).ToArray());
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            if (string.IsNullOrWhiteSpace(word) || maximumCount <= 0 || word.Length > 64 ||
                _wordsByLength.Count == 0)
                return new string[0];

            int maximumDistance = word.Length <= 4 ? 1 : 2;
            int minimumLength = Math.Max(1, word.Length - maximumDistance);
            int maximumLength = word.Length + maximumDistance;
            var candidates = new List<Tuple<string, int>>();
            for (int length = minimumLength; length <= maximumLength; length++)
            {
                if (!_wordsByLength.TryGetValue(length, out string[] words)) continue;
                foreach (string candidate in words)
                {
                    int distance = DamerauLevenshtein.Distance(word, candidate);
                    if (distance > 0 && distance <= maximumDistance)
                        candidates.Add(Tuple.Create(candidate, distance));
                }
            }

            return candidates
                .OrderBy(item => item.Item2)
                .ThenBy(item => item.Item1, StringComparer.Ordinal)
                .Take(maximumCount)
                .Select(item => item.Item1)
                .ToArray();
        }
    }

    public static class ApplicationPaths
    {
        public static string RootDirectory
        {
            get
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PersianProofreader");
                Directory.CreateDirectory(root);
                return root;
            }
        }

        public static string DictionaryPath
        {
            get
            {
                string assemblyDirectory = Path.GetDirectoryName(typeof(ApplicationPaths).Assembly.Location);
                string installDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "PersianProofreader");
                return ResolveDictionaryPath(RootDirectory, assemblyDirectory, installDirectory);
            }
        }

        public static string ResolveDictionaryPath(string rootDirectory, string assemblyDirectory)
        {
            return ResolveDictionaryPath(rootDirectory, assemblyDirectory, null);
        }

        public static string ResolveDictionaryPath(string rootDirectory, string assemblyDirectory, string installDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("A dictionary root directory is required.", nameof(rootDirectory));
            if (string.IsNullOrWhiteSpace(assemblyDirectory))
                throw new ArgumentException("An assembly directory is required.", nameof(assemblyDirectory));

            string localHunspell = Path.Combine(rootDirectory, "fa-IR.dic");
            string localAffix = Path.Combine(rootDirectory, "fa-IR.aff");
            string dataDirectory = Path.Combine(assemblyDirectory, "data");
            string bundledHunspell = Path.Combine(dataDirectory, "fa-IR.dic");
            string bundledAffix = Path.Combine(dataDirectory, "fa-IR.aff");

            // A custom Hunspell dictionary is usable only with its matching local affix file.
            if (File.Exists(localHunspell) && File.Exists(localAffix)) return localHunspell;

            // Preserve a user's legacy text dictionary as an explicit local override.
            string localLegacy = Path.Combine(rootDirectory, "persian-dictionary.txt");
            if (File.Exists(localLegacy)) return localLegacy;

            // Prefer the stable installer directory over Assembly.Location: VSTO can
            // shadow-load referenced assemblies from a cache even when the add-in itself
            // was installed with |vstolocal.
            if (!string.IsNullOrWhiteSpace(installDirectory))
            {
                string installedData = Path.Combine(installDirectory, "data");
                string installedHunspell = Path.Combine(installedData, "fa-IR.dic");
                string installedAffix = Path.Combine(installedData, "fa-IR.aff");
                if (File.Exists(installedHunspell) && File.Exists(installedAffix)) return installedHunspell;
                string installedLegacy = Path.Combine(installedData, "persian-dictionary.txt");
                if (File.Exists(installedLegacy)) return installedLegacy;
            }

            if (File.Exists(bundledHunspell) && File.Exists(bundledAffix)) return bundledHunspell;
            string bundledLegacy = Path.Combine(dataDirectory, "persian-dictionary.txt");
            if (File.Exists(bundledLegacy)) return bundledLegacy;

            return localHunspell;
        }

        public static string AffixPath
        {
            get
            {
                string localHunspell = Path.Combine(RootDirectory, "fa-IR.dic");
                string localAffix = Path.Combine(RootDirectory, "fa-IR.aff");
                if (File.Exists(localHunspell) && File.Exists(localAffix)) return localAffix;

                string installDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "PersianProofreader", "data");
                string installedHunspell = Path.Combine(installDirectory, "fa-IR.dic");
                string installedAffix = Path.Combine(installDirectory, "fa-IR.aff");
                if (File.Exists(installedHunspell) && File.Exists(installedAffix)) return installedAffix;

                string assemblyDirectory = Path.GetDirectoryName(typeof(ApplicationPaths).Assembly.Location);
                string dataDirectory = Path.Combine(assemblyDirectory, "data");
                string bundledHunspell = Path.Combine(dataDirectory, "fa-IR.dic");
                string bundledAffix = Path.Combine(dataDirectory, "fa-IR.aff");
                if (File.Exists(bundledHunspell) && File.Exists(bundledAffix)) return bundledAffix;
                return localAffix;
            }
        }

        public static string PersonalVocabularyPath { get { return Path.Combine(RootDirectory, "personal-vocabulary.txt"); } }
        public static string LearningProfilePath { get { return Path.Combine(RootDirectory, "learning-profile.tsv"); } }
    }
}