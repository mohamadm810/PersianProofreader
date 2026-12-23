using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Core.Text;
using SCICT.NLP.Utility.StringDistance;

namespace PersianProofreader.Rules
{
    public sealed class SpellAnalyzer : TextAnalyzerBase
    {
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        // Reuses Virastyar's Persian keyboard geometry for conservative suggestion ranking.
        private static readonly PersianKeyboardKeyDistance PersianKeyboard = new PersianKeyboardKeyDistance();
        private readonly IWordDictionary _dictionary;
        private readonly IPersonalVocabulary _personalVocabulary;
        private readonly ISpellingSuggestionService _suggestions;
        private readonly IWordDictionary _fallbackDictionary;
        private readonly ISpellingSuggestionService _fallbackSuggestions;
        private readonly IPersianTokenizer _tokenizer;
        private readonly bool _generateSuggestions;

        public SpellAnalyzer(IWordDictionary dictionary, IPersonalVocabulary personalVocabulary,
            ISpellingSuggestionService suggestions, IPersianTokenizer tokenizer = null,
            IWordDictionary fallbackDictionary = null, ISpellingSuggestionService fallbackSuggestions = null, bool generateSuggestions = true)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
            _personalVocabulary = personalVocabulary;
            _suggestions = suggestions ?? throw new ArgumentNullException(nameof(suggestions));
            _fallbackDictionary = fallbackDictionary;
            _fallbackSuggestions = fallbackSuggestions;
            _tokenizer = tokenizer ?? new DefaultPersianTokenizer();
            _generateSuggestions = generateSuggestions;
        }

        public override string AnalyzerId { get { return "SPELL-UNKNOWN-WORD"; } }
        public override IssueCategory Category { get { return IssueCategory.Spelling; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            return AnalyzeTokens(text, _tokenizer.Tokenize(text), CancellationToken.None);
        }

        public override IEnumerable<TextIssue> Analyze(TextAnalysisContext context, CancellationToken cancellationToken)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return AnalyzeTokens(context.OriginalText, context.Tokens, cancellationToken);
        }

        private IEnumerable<TextIssue> AnalyzeTokens(string text, IEnumerable<PersianToken> sourceTokens,
            CancellationToken cancellationToken)
        {
            if (_dictionary.Count == 0 && (_fallbackDictionary == null || _fallbackDictionary.Count == 0)) yield break;

            var tokens = sourceTokens
                .Where(x => x.Type == PersianTokenType.Word && ContainsPersianLetter(x.Value))
                .ToArray();
            var counts = _generateSuggestions ? tokens.GroupBy(x => Normalize(x.Value), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal) : null;

            var suggestionCache = new Dictionary<string, CorrectionSuggestion[]>(StringComparer.Ordinal);
            var knownWords = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int tokenIndex = 0; tokenIndex < tokens.Length; tokenIndex++)
            {
                if (cancellationToken.IsCancellationRequested) yield break;
                PersianToken token = tokens[tokenIndex];
                string word = Normalize(token.Value);
                if (!knownWords.TryGetValue(word, out bool known))
                {
                    known = word.Length < 2 || _dictionary.Contains(word) ||
                        (_fallbackDictionary != null && _fallbackDictionary.Contains(word)) ||
                        (_personalVocabulary != null && _personalVocabulary.Contains(word)) ||
                        IsKnownAffixedWord(word);
                    knownWords.Add(word, known);
                }
                if (known) continue;

                if (!suggestionCache.TryGetValue(word, out CorrectionSuggestion[] suggestions))
                {
                    suggestions = _generateSuggestions ? BuildDocumentRankedSuggestions(word, counts) : new CorrectionSuggestion[0];
                    suggestionCache.Add(word, suggestions);
                }
                yield return new TextIssue
                {
                    Id = RuleId, RuleId = RuleId, Category = IssueCategory.Spelling,
                    Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                    StartOffset = token.StartOffset, Length = token.Length, OriginalText = token.Value,
                    Message = "این واژه در واژه‌نامه پیدا نشد؛ لزوماً غلط نیست",
                    Explanation = BuildSpellingExplanation(),
                    Suggestions = suggestions,
                    CanAutoReplace = false
                };
            }
        }


        private string BuildSpellingExplanation()
        {
            string engines = _fallbackDictionary != null && _fallbackSuggestions != null
                ? "پوشش واژگانی و پیشنهادها از Hunspell و موتور اصلی Virastyar ترکیب شده‌اند"
                : "تشخیص فعلی بر پایه واژه‌نامه اصلی Hunspell انجام شده و موتور ثانویه Virastyar در دسترس نیست";
            return "تشخیص بر پایه واژه‌نامه است، نه حکم قطعی درباره درست‌بودن واژه. " + engines +
                "؛ پیشنهادها با فاصله املایی، نزدیکی کلیدهای صفحه‌کلید فارسی، بسامد Hazm و تکرار واژه‌های معتبر در همین سند رتبه‌بندی می‌شوند؛ پیش از پذیرش، معنی جمله را بررسی کنید.";
        }

        private CorrectionSuggestion[] BuildDocumentRankedSuggestions(string word,
            IDictionary<string, int> documentWordCounts)
        {
            // Suggestions must be real dictionary entries. The document context is a
            // conservative ranking signal, not a claim of full semantic understanding.
            IEnumerable<string> sourceCandidates = _suggestions.Suggest(word, 20);
            if (_fallbackSuggestions != null)
                sourceCandidates = sourceCandidates.Concat(_fallbackSuggestions.Suggest(word, 20));

            var candidates = sourceCandidates
                .Where(candidate => !string.IsNullOrWhiteSpace(candidate) &&
                    (_dictionary.Contains(candidate) || (_fallbackDictionary != null && _fallbackDictionary.Contains(candidate))) &&
                    ContainsPersianLetter(candidate))
                .Distinct(StringComparer.Ordinal)
                .Select(candidate =>
                {
                    string normalizedCandidate = Normalize(candidate);
                    int distance = DamerauLevenshtein.Distance(word, normalizedCandidate);
                    double score = 1.0 / (1.0 + distance);
                    if (documentWordCounts.TryGetValue(Normalize(candidate), out int occurrences))
                        score += Math.Min(0.18, occurrences * 0.06);
                    if (_dictionary is ManagedHunspellWordDictionary frequencyDictionary)
                    {
                        int frequency = frequencyDictionary.GetFrequency(candidate);
                        if (frequency > 0)
                            score += Math.Min(0.10, Math.Log10(frequency + 1) * 0.02);
                    }
                    if (HasMatchingPersianEnding(word, Normalize(candidate))) score += 0.04;
                    if (candidate.Length > 0 && word.Length > 0 && candidate[0] == word[0]) score += 0.02;
                    return new CorrectionSuggestion
                    {
                        Replacement = candidate,
                        Description = "پیشنهاد واژه‌نامه‌ای؛ نیازمند بررسی بافت جمله",
                        Score = score
                    };
                })
                .Where(item => item.Score > 0 && IsPlausibleSpellingDistance(word.Length,
                    DamerauLevenshtein.Distance(word, Normalize(item.Replacement))))
                .OrderByDescending(item => item.Score)
                .ThenBy(item => DamerauLevenshtein.Distance(word, Normalize(item.Replacement)))
                .ThenByDescending(item => GetKeyboardProximity(word, Normalize(item.Replacement)))
                .ThenBy(item => item.Replacement, StringComparer.Ordinal)
                .Take(5)
                .ToArray();

            return candidates;
        }

        private static double GetKeyboardProximity(string source, string candidate)
        {
            if (string.IsNullOrEmpty(source) || source.Length != candidate.Length)
                return 0.0;

            double proximityTotal = 0.0;
            int differingCharacters = 0;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] == candidate[i]) continue;
                double normalizedDistance = PersianKeyboard.NormalizedEuclideanDistance(
                    source[i], candidate[i]);
                if (double.IsNaN(normalizedDistance) || double.IsInfinity(normalizedDistance))
                    continue;

                proximityTotal += 1.0 - Math.Max(0.0, Math.Min(1.0, normalizedDistance));
                differingCharacters++;
            }

            return differingCharacters == 0 ? 0.0 : proximityTotal / differingCharacters;
        }

        private static bool IsPlausibleSpellingDistance(int wordLength, int distance)
        {
            // A dictionary can be incomplete. Never turn a remote nearest neighbour
            // into a seemingly useful correction for a domain term or proper name.
            int maximumDistance = wordLength <= 3 ? 1 :
                wordLength <= 7 ? 2 : 3;
            return distance <= maximumDistance;
        }

        private static bool HasMatchingPersianEnding(string source, string candidate)
        {
            string[] endings = { "\u200Cها", "\u200Cهای", "\u200Cتر", "\u200Cترین", "ها", "های", "تر", "ترین" };
            foreach (string ending in endings)
                if (source.EndsWith(ending, StringComparison.Ordinal) &&
                    candidate.EndsWith(ending, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private bool IsKnownAffixedWord(string word)
        {
            // These lexicalized, context-dependent forms cannot be safely normalized by a spelling heuristic.
            // Treat them as known to avoid speculative corrections such as splitting or rewriting می‌باشد/می‌بایست.
            string[] contextDependentForms = { "میباشد", "میبایست", "می\u200Cباشد", "می\u200Cبایست",
                "نمیباشد", "نمیبایست", "نمی\u200Cباشد", "نمی\u200Cبایست" };
            if (contextDependentForms.Contains(word, StringComparer.Ordinal)) return true;

            // Common lexicalized forms may be absent from the bundled Hunspell list.
            // Do not turn dictionary coverage gaps into spelling accusations.
            string[] acceptedLexicalForms = { "بعضا", "بعضاً" };
            if (acceptedLexicalForms.Contains(word, StringComparer.Ordinal)) return true;

            if (_dictionary is HunspellWordDictionary || _dictionary is ManagedHunspellWordDictionary)
            {
                string[] unmodeledPrefixes = { "نمی\u200C", "می\u200C", "هم\u200C" };
                foreach (string prefix in unmodeledPrefixes)
                    if (word.StartsWith(prefix, StringComparison.Ordinal) &&
                        (_dictionary.Contains(word.Substring(prefix.Length)) ||
                         (_fallbackDictionary != null && _fallbackDictionary.Contains(word.Substring(prefix.Length)))))
                        return true;
                return false;
            }

            string zwnj = "\u200C";
            string[] prefixes = { "نمی" + zwnj, "می" + zwnj, "بی" + zwnj, "هم" + zwnj };
            foreach (string prefix in prefixes)
                if (word.StartsWith(prefix, StringComparison.Ordinal) &&
                    (_dictionary.Contains(word.Substring(prefix.Length)) ||
                     (_fallbackDictionary != null && _fallbackDictionary.Contains(word.Substring(prefix.Length)))))
                    return true;

            string[] suffixes =
            {
                zwnj + "هایمان", zwnj + "هایتان", zwnj + "هایشان",
                zwnj + "هایم", zwnj + "هایت", zwnj + "هایش",
                zwnj + "هایی", zwnj + "های", zwnj + "هاست", zwnj + "ها",
                zwnj + "ترین", zwnj + "تر",
                zwnj + "ایم", zwnj + "اید", zwnj + "اند", zwnj + "ست",
                zwnj + "ام", zwnj + "ات", zwnj + "اش", zwnj + "مان",
                zwnj + "تان", zwnj + "شان", zwnj + "یم", zwnj + "ید",
                zwnj + "ند", zwnj + "ای", zwnj + "ی"
            };
            string[] unseparatedSuffixes = { "هایی", "های", "ها", "ترین", "تر" };
            foreach (string suffix in unseparatedSuffixes)
                if (word.EndsWith(suffix, StringComparison.Ordinal) &&
                    (_dictionary.Contains(word.Substring(0, word.Length - suffix.Length)) ||
                     (_fallbackDictionary != null && _fallbackDictionary.Contains(word.Substring(0, word.Length - suffix.Length)))))
                    return true;
            foreach (string suffix in suffixes)
                if (word.EndsWith(suffix, StringComparison.Ordinal) &&
                    (_dictionary.Contains(word.Substring(0, word.Length - suffix.Length)) ||
                     (_fallbackDictionary != null && _fallbackDictionary.Contains(word.Substring(0, word.Length - suffix.Length)))))
                    return true;
            return false;
        }

        private static string Normalize(string value)
        {
            return Normalizer.Normalize(value).Value;
        }

        private static bool ContainsPersianLetter(string value)
        {
            for (int i = 0; i < value.Length; i++)
                if (PersianCharacterUtility.IsPersianLetter(value[i])) return true;
            return false;
        }
    }
}