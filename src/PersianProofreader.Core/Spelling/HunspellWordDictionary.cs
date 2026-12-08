using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Spelling
{
    /// <summary>
    /// A bounded Persian Hunspell reader supporting long flags, standalone-word
    /// restrictions, prefix/suffix rules, and continuation classes.
    /// Compound-word construction and cross-product rules are intentionally not implemented.
    /// </summary>
    public sealed class HunspellWordDictionary : IWordDictionary
    {
        private const int MaximumAffixDepth = 4;
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();

        private readonly HashSet<string> _standaloneWords;
        private readonly Dictionary<string, List<HashSet<string>>> _entryFlags;
        private readonly Dictionary<string, List<AffixRule>> _continuationsByFlag;
        private readonly AffixRule[] _allRules;
        private readonly Dictionary<char, AffixRule[]> _prefixRulesByInitial;
        private readonly Dictionary<char, AffixRule[]> _suffixRulesByFinal;
        private readonly AffixRule[] _prefixRulesWithoutAdd;
        private readonly AffixRule[] _suffixRulesWithoutAdd;
        private readonly string[] _suggestionWords;
        private readonly string _onlyInCompoundFlag;

        private HunspellWordDictionary(HashSet<string> standaloneWords,
            Dictionary<string, List<HashSet<string>>> entryFlags,
            Dictionary<string, List<AffixRule>> continuationsByFlag,
            AffixRule[] allRules, string[] suggestionWords,
            string onlyInCompoundFlag)
        {
            _standaloneWords = standaloneWords;
            _entryFlags = entryFlags;
            _continuationsByFlag = continuationsByFlag;
            _allRules = allRules;
            _prefixRulesByInitial = allRules
                .Where(rule => rule.IsPrefix && rule.Add.Length > 0)
                .GroupBy(rule => rule.Add[0])
                .ToDictionary(group => group.Key, group => group.ToArray());
            _suffixRulesByFinal = allRules
                .Where(rule => !rule.IsPrefix && rule.Add.Length > 0)
                .GroupBy(rule => rule.Add[rule.Add.Length - 1])
                .ToDictionary(group => group.Key, group => group.ToArray());
            _prefixRulesWithoutAdd = allRules
                .Where(rule => rule.IsPrefix && rule.Add.Length == 0).ToArray();
            _suffixRulesWithoutAdd = allRules
                .Where(rule => !rule.IsPrefix && rule.Add.Length == 0).ToArray();
            _suggestionWords = suggestionWords;
            _onlyInCompoundFlag = onlyInCompoundFlag;
        }

        public int Count { get { return _standaloneWords.Count; } }
        public IEnumerable<string> Words { get { return _suggestionWords.ToArray(); } }

        public bool Contains(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string normalized = Normalize(word);
            if (normalized.Length == 0) return false;
            if (_standaloneWords.Contains(normalized)) return true;

            // Affix lookups are on the hot path for every token. Narrow candidates
            // by the first/last character of the surface form instead of scanning
            // every Hunspell rule for every word.
            if (_prefixRulesByInitial.TryGetValue(normalized[0], out AffixRule[] prefixCandidates))
                foreach (AffixRule rule in prefixCandidates)
                    if (TryResolveAffix(normalized, rule)) return true;
            foreach (AffixRule rule in _prefixRulesWithoutAdd)
                if (TryResolveAffix(normalized, rule)) return true;

            if (_suffixRulesByFinal.TryGetValue(normalized[normalized.Length - 1], out AffixRule[] suffixCandidates))
                foreach (AffixRule rule in suffixCandidates)
                    if (TryResolveAffix(normalized, rule)) return true;
            foreach (AffixRule rule in _suffixRulesWithoutAdd)
                if (TryResolveAffix(normalized, rule)) return true;

            return false;
        }

        public static HunspellWordDictionary Load(string dictionaryPath, string affixPath)
        {
            if (string.IsNullOrWhiteSpace(dictionaryPath))
                throw new ArgumentException("A Hunspell dictionary path is required.", nameof(dictionaryPath));
            if (string.IsNullOrWhiteSpace(affixPath))
                throw new ArgumentException("A Hunspell affix path is required.", nameof(affixPath));
            if (!File.Exists(dictionaryPath))
                throw new FileNotFoundException("Hunspell dictionary file was not found.", dictionaryPath);
            if (!File.Exists(affixPath))
                throw new FileNotFoundException("Hunspell affix file was not found.", affixPath);

            AffixData affix = ParseAffixFile(affixPath);
            string[] lines = File.ReadAllLines(dictionaryPath);
            int firstEntryLine = 0;
            while (firstEntryLine < lines.Length && string.IsNullOrWhiteSpace(lines[firstEntryLine]))
                firstEntryLine++;

            int declaredEntryCount = -1;
            if (firstEntryLine < lines.Length &&
                int.TryParse(lines[firstEntryLine].Trim(), NumberStyles.None,
                    CultureInfo.InvariantCulture, out int parsedCount))
            {
                declaredEntryCount = parsedCount;
                firstEntryLine++;
            }

            var entryFlags = new Dictionary<string, List<HashSet<string>>>(StringComparer.Ordinal);
            var standaloneWords = new HashSet<string>(StringComparer.Ordinal);
            var suggestionWords = new HashSet<string>(StringComparer.Ordinal);
            int actualEntryCount = 0;

            for (int i = firstEntryLine; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                actualEntryCount++;

                int separator = line.LastIndexOf('/');
                string rawWord = separator < 0 ? line : line.Substring(0, separator);
                string rawFlags = separator < 0 ? string.Empty : line.Substring(separator + 1);
                if (rawWord.Length == 0 || rawFlags.Length % 2 != 0)
                    throw new InvalidDataException("Hunspell long-flag entry is malformed.");

                string word = Normalize(rawWord);
                if (word.Length == 0)
                    throw new InvalidDataException("Hunspell dictionary contains an empty normalized word.");

                var flags = new HashSet<string>(StringComparer.Ordinal);
                for (int flagIndex = 0; flagIndex < rawFlags.Length; flagIndex += 2)
                    flags.Add(rawFlags.Substring(flagIndex, 2));

                if (!entryFlags.TryGetValue(word, out List<HashSet<string>> wordEntries))
                {
                    wordEntries = new List<HashSet<string>>();
                    entryFlags.Add(word, wordEntries);
                }
                // Preserve homographic entries independently. Merging flags can let an
                // ONLYINCOMPOUND entry poison a separate, valid standalone entry.
                wordEntries.Add(flags);

                bool onlyInCompound = flags.Contains(affix.OnlyInCompoundFlag);
                bool needsAffix = flags.Contains(affix.NeedAffixFlag);
                if (!onlyInCompound && !needsAffix)
                {
                    standaloneWords.Add(word);
                    if (affix.NoSuggestFlag == null || !flags.Contains(affix.NoSuggestFlag))
                        suggestionWords.Add(word);
                }
            }

            if (declaredEntryCount >= 0 && actualEntryCount != declaredEntryCount)
                throw new InvalidDataException("Hunspell dictionary entry count does not match its header.");

            return new HunspellWordDictionary(standaloneWords, entryFlags,
                affix.ContinuationsByFlag, affix.AllRules,
                suggestionWords.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                affix.OnlyInCompoundFlag);
        }

        private bool TryResolveAffix(string word, AffixRule rule)
        {
            return rule.TryReverse(word, out string stem) &&
                CanStem(stem, rule.Flag, 1, new HashSet<string>(StringComparer.Ordinal));
        }

        private bool CanStem(string candidate, string requiredFlag, int depth, ISet<string> visited)
        {
            if (candidate.Length == 0 || depth > MaximumAffixDepth) return false;
            string visitKey = depth.ToString(CultureInfo.InvariantCulture) + "\0" +
                requiredFlag + "\0" + candidate;
            if (!visited.Add(visitKey)) return false;

            if (_entryFlags.TryGetValue(candidate, out List<HashSet<string>> entries))
            {
                foreach (HashSet<string> flags in entries)
                    if (!flags.Contains(_onlyInCompoundFlag) && flags.Contains(requiredFlag))
                        return true;
            }

            if (!_continuationsByFlag.TryGetValue(requiredFlag, out List<AffixRule> previousRules))
                return false;

            foreach (AffixRule previousRule in previousRules)
            {
                if (previousRule.TryReverse(candidate, out string previousStem) &&
                    CanStem(previousStem, previousRule.Flag, depth + 1, visited))
                    return true;
            }
            return false;
        }

        private static string Normalize(string value)
        {
            return Normalizer.Normalize(value.Trim()).Value;
        }

        private static AffixData ParseAffixFile(string path)
        {
            string flagMode = null;
            string needAffixFlag = null;
            string onlyInCompoundFlag = null;
            string noSuggestFlag = null;
            var expectedCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var actualCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            var rulesByFlag = new Dictionary<string, List<AffixRule>>(StringComparer.Ordinal);

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;

                if (parts[0] == "FLAG")
                {
                    if (parts.Length != 2) throw new InvalidDataException("Malformed Hunspell FLAG declaration.");
                    flagMode = parts[1];
                    continue;
                }
                if (parts[0] == "NEEDAFFIX")
                {
                    if (parts.Length != 2) throw new InvalidDataException("Malformed NEEDAFFIX declaration.");
                    needAffixFlag = parts[1];
                    continue;
                }
                if (parts[0] == "ONLYINCOMPOUND")
                {
                    if (parts.Length != 2) throw new InvalidDataException("Malformed ONLYINCOMPOUND declaration.");
                    onlyInCompoundFlag = parts[1];
                    continue;
                }
                if (parts[0] == "NOSUGGEST")
                {
                    if (parts.Length != 2) throw new InvalidDataException("Malformed NOSUGGEST declaration.");
                    noSuggestFlag = parts[1];
                    continue;
                }

                if (parts[0] != "PFX" && parts[0] != "SFX") continue;
                if (parts.Length == 4 && (parts[2] == "Y" || parts[2] == "N"))
                {
                    if (parts[2] == "Y")
                        throw new NotSupportedException("Hunspell cross-product affix groups are not supported.");
                    if (!int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count < 0)
                        throw new InvalidDataException("Malformed Hunspell affix rule count.");
                    string key = parts[0] + "\0" + parts[1];
                    if (expectedCounts.ContainsKey(key))
                        throw new InvalidDataException("Duplicate Hunspell affix group.");
                    expectedCounts.Add(key, count);
                    actualCounts.Add(key, 0);
                    if (!rulesByFlag.ContainsKey(parts[1]))
                        rulesByFlag.Add(parts[1], new List<AffixRule>());
                    continue;
                }

                if (parts.Length != 5)
                    throw new InvalidDataException("Malformed Hunspell affix rule.");
                string groupKey = parts[0] + "\0" + parts[1];
                if (!expectedCounts.ContainsKey(groupKey))
                    throw new InvalidDataException("Hunspell affix rule has no group header.");

                string[] addParts = parts[3].Split(new[] { '/' }, 2);
                string strip = parts[2] == "0" ? string.Empty : parts[2];
                string add = addParts[0] == "0" ? string.Empty : addParts[0];
                var continuationFlags = new List<string>();
                if (addParts.Length == 2)
                {
                    string continuation = addParts[1];
                    if (continuation.Length % 2 != 0)
                        throw new InvalidDataException("Hunspell continuation flags must use long-flag pairs.");
                    for (int flagIndex = 0; flagIndex < continuation.Length; flagIndex += 2)
                        continuationFlags.Add(continuation.Substring(flagIndex, 2));
                }

                var rule = new AffixRule(parts[0] == "PFX", parts[1], strip, add,
                    continuationFlags, parts[4]);
                rulesByFlag[parts[1]].Add(rule);
                actualCounts[groupKey]++;
            }

            if (flagMode != "long")
                throw new NotSupportedException("Only Hunspell FLAG long dictionaries are supported.");
            if (string.IsNullOrEmpty(needAffixFlag) || string.IsNullOrEmpty(onlyInCompoundFlag))
                throw new InvalidDataException("Hunspell NEEDAFFIX and ONLYINCOMPOUND flags are required.");

            foreach (KeyValuePair<string, int> expected in expectedCounts)
                if (actualCounts[expected.Key] != expected.Value)
                    throw new InvalidDataException("Hunspell affix rule count does not match its header.");

            var continuationsByFlag = new Dictionary<string, List<AffixRule>>(StringComparer.Ordinal);
            var allRules = new List<AffixRule>();
            foreach (List<AffixRule> groupRules in rulesByFlag.Values)
            {
                foreach (AffixRule rule in groupRules)
                {
                    allRules.Add(rule);
                    foreach (string continuationFlag in rule.ContinuationFlags)
                    {
                        if (!continuationsByFlag.TryGetValue(continuationFlag, out List<AffixRule> previousRules))
                        {
                            previousRules = new List<AffixRule>();
                            continuationsByFlag.Add(continuationFlag, previousRules);
                        }
                        previousRules.Add(rule);
                    }
                }
            }

            return new AffixData(needAffixFlag, onlyInCompoundFlag, noSuggestFlag,
                continuationsByFlag, allRules.ToArray());
        }

        private sealed class AffixData
        {
            public string NeedAffixFlag { get; private set; }
            public string OnlyInCompoundFlag { get; private set; }
            public string NoSuggestFlag { get; private set; }
            public Dictionary<string, List<AffixRule>> ContinuationsByFlag { get; private set; }
            public AffixRule[] AllRules { get; private set; }

            public AffixData(string needAffixFlag, string onlyInCompoundFlag, string noSuggestFlag,
                Dictionary<string, List<AffixRule>> continuationsByFlag, AffixRule[] allRules)
            {
                NeedAffixFlag = needAffixFlag;
                OnlyInCompoundFlag = onlyInCompoundFlag;
                NoSuggestFlag = noSuggestFlag;
                ContinuationsByFlag = continuationsByFlag;
                AllRules = allRules;
            }
        }

        private sealed class AffixRule
        {
            public bool IsPrefix { get; private set; }
            public string Flag { get; private set; }
            public string Strip { get; private set; }
            public string Add { get; private set; }
            public IReadOnlyList<string> ContinuationFlags { get; private set; }
            public string Condition { get; private set; }
            private readonly Regex _conditionRegex;

            public AffixRule(bool isPrefix, string flag, string strip, string add,
                IEnumerable<string> continuationFlags, string condition)
            {
                IsPrefix = isPrefix;
                Flag = flag;
                Strip = strip;
                Add = add;
                ContinuationFlags = continuationFlags.ToArray();
                Condition = condition;
                if (Condition != ".")
                {
                    string pattern = IsPrefix ? "^" + Condition : Condition + "$";
                    try
                    {
                        _conditionRegex = new Regex(pattern, RegexOptions.CultureInvariant,
                            TimeSpan.FromMilliseconds(100));
                    }
                    catch (ArgumentException ex)
                    {
                        throw new InvalidDataException("Hunspell affix condition is not a valid pattern.", ex);
                    }
                }
            }

            public bool TryReverse(string word, out string stem)
            {
                stem = null;
                if (IsPrefix)
                {
                    if (!word.StartsWith(Add, StringComparison.Ordinal)) return false;
                    stem = Strip + word.Substring(Add.Length);
                }
                else
                {
                    if (!word.EndsWith(Add, StringComparison.Ordinal)) return false;
                    stem = word.Substring(0, word.Length - Add.Length) + Strip;
                }

                return _conditionRegex == null || _conditionRegex.IsMatch(stem);
            }
        }
    }
}
