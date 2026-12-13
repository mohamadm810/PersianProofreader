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
                .Select(NormalizeWord)
                .Where(x => x.Length > 0), StringComparer.Ordinal);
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
            {
                string normalized = NormalizeWord(word);
                if (normalized.Length > 0) _words.Add(normalized);
            }
        }

        private static string NormalizeWord(string word)
        {
            return string.IsNullOrWhiteSpace(word)
                ? string.Empty
                : Normalizer.Normalize(word.Trim()).Value.Trim();
        }

        public static PersonalVocabulary Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A vocabulary path is required.", nameof(path));
            return new PersonalVocabulary(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
        }

        public void Save(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A vocabulary path is required.", nameof(path));
            path = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string[] snapshot = GetWords().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            string temporary = path + ".tmp";
            try
            {
                File.WriteAllLines(temporary, snapshot);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch { /* Preserve the original save failure. */ }
                throw;
            }
        }

        public bool Contains(string word)
        {
            string normalized = NormalizeWord(word);
            if (normalized.Length == 0) return false;
            lock (_syncRoot) return _words.Contains(normalized);
        }

        public bool Add(string word)
        {
            string normalized = NormalizeWord(word);
            if (normalized.Length == 0) return false;
            lock (_syncRoot) return _words.Add(normalized);
        }

        public bool Remove(string word)
        {
            string normalized = NormalizeWord(word);
            if (normalized.Length == 0) return false;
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
        private sealed class SearchNode
        {
            public readonly string Word;
            public readonly int ParentDistance;
            public List<SearchNode> Children;

            public SearchNode(string word, int parentDistance)
            {
                Word = word;
                ParentDistance = parentDistance;
            }
        }

        private readonly SearchNode _root;

        public DictionarySpellingSuggestionService(IWordDictionary dictionary)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));

            // Build a BK-tree once instead of comparing every unknown token with tens
            // of thousands of same-length dictionary entries.
            string[] words = dictionary.Words
                .Where(word => !string.IsNullOrEmpty(word))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(StableHash)
                .ThenBy(word => word, StringComparer.Ordinal)
                .ToArray();

            if (words.Length == 0) return;
            _root = new SearchNode(words[0], 0);
            for (int i = 1; i < words.Length; i++)
                Insert(words[i]);
        }

        public IReadOnlyList<string> Suggest(string word, int maximumCount)
        {
            if (string.IsNullOrWhiteSpace(word) || maximumCount <= 0 || word.Length > 64 ||
                _root == null)
                return new string[0];

            int maximumDistance = word.Length <= 4 ? 1 : 2;

            // A transposition costs one unrestricted Damerau-Levenshtein edit but
            // two ordinary Levenshtein edits. Search the metric tree at twice the
            // requested radius, then apply the exact Damerau-Levenshtein threshold.
            var possibleCandidates = new List<string>();
            FindWithinLevenshteinDistance(word, maximumDistance * 2, possibleCandidates);

            return possibleCandidates
                .Select(candidate => Tuple.Create(candidate, DamerauLevenshtein.Distance(word, candidate)))
                .Where(item => item.Item2 > 0 && item.Item2 <= maximumDistance)
                .OrderBy(item => item.Item2)
                .ThenBy(item => item.Item1, StringComparer.Ordinal)
                .Take(maximumCount)
                .Select(item => item.Item1)
                .ToArray();
        }

        private void Insert(string word)
        {
            SearchNode current = _root;
            while (true)
            {
                int distance = LevenshteinDistance(word, current.Word);
                if (distance == 0) return;

                SearchNode child = current.Children == null
                    ? null
                    : current.Children.FirstOrDefault(node => node.ParentDistance == distance);
                if (child == null)
                {
                    if (current.Children == null) current.Children = new List<SearchNode>();
                    current.Children.Add(new SearchNode(word, distance));
                    return;
                }
                current = child;
            }
        }

        private void FindWithinLevenshteinDistance(string word, int radius, ICollection<string> results)
        {
            var pending = new Stack<SearchNode>();
            pending.Push(_root);
            while (pending.Count > 0)
            {
                SearchNode current = pending.Pop();
                int distance = LevenshteinDistance(word, current.Word);
                if (distance <= radius) results.Add(current.Word);

                if (current.Children == null) continue;
                int minimumEdge = distance - radius;
                int maximumEdge = distance + radius;
                foreach (SearchNode child in current.Children)
                    if (child.ParentDistance >= minimumEdge && child.ParentDistance <= maximumEdge)
                        pending.Push(child);
            }
        }

        private static int LevenshteinDistance(string source, string target)
        {
            if (source.Length == 0) return target.Length;
            if (target.Length == 0) return source.Length;

            // One-row dynamic programming keeps BK-tree construction and lookup
            // allocation-light; Levenshtein distance is a metric, unlike OSA distance.
            int[] row = new int[target.Length + 1];
            for (int j = 0; j <= target.Length; j++) row[j] = j;

            for (int i = 1; i <= source.Length; i++)
            {
                int diagonal = row[0];
                row[0] = i;
                for (int j = 1; j <= target.Length; j++)
                {
                    int previous = row[j];
                    int substitution = diagonal + (source[i - 1] == target[j - 1] ? 0 : 1);
                    int insertion = row[j - 1] + 1;
                    int deletion = previous + 1;
                    row[j] = Math.Min(substitution, Math.Min(insertion, deletion));
                    diagonal = previous;
                }
            }
            return row[target.Length];
        }

        private static ulong StableHash(string value)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                foreach (char character in value)
                {
                    hash ^= character;
                    hash *= 1099511628211UL;
                }
                return hash;
            }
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

        public static string SupplementalDictionaryPath
        {
            get
            {
                string relative = Path.Combine("data", "upstream", "hazm", "words-frequency.txt");
                string installDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "PersianProofreader");
                string installed = Path.Combine(installDirectory, relative);
                if (File.Exists(installed)) return installed;

                string assemblyDirectory = Path.GetDirectoryName(typeof(ApplicationPaths).Assembly.Location);
                string bundled = Path.Combine(assemblyDirectory, relative);
                if (File.Exists(bundled)) return bundled;
                return installed;
            }
        }

        public static string InformalDictionaryPath
        {
            get
            {
                string relative = Path.Combine("data", "upstream", "hazm", "iwords.dat");
                string installDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "PersianProofreader");
                string installed = Path.Combine(installDirectory, relative);
                if (File.Exists(installed)) return installed;

                string assemblyDirectory = Path.GetDirectoryName(typeof(ApplicationPaths).Assembly.Location);
                string bundled = Path.Combine(assemblyDirectory, relative);
                if (File.Exists(bundled)) return bundled;
                return installed;
            }
        }

        public static string PersonalVocabularyPath { get { return Path.Combine(RootDirectory, "personal-vocabulary.txt"); } }
        public static string LearningProfilePath { get { return Path.Combine(RootDirectory, "learning-profile.tsv"); } }
    }
}