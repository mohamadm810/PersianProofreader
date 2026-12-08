using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class SpellAnalyzer : TextAnalyzerBase
    {
        private static readonly IPersianTextNormalizer Normalizer = new DefaultPersianTextNormalizer();
        private readonly IWordDictionary _dictionary;
        private readonly IPersonalVocabulary _personalVocabulary;
        private readonly ISpellingSuggestionService _suggestions;
        private readonly IPersianTokenizer _tokenizer;

        public SpellAnalyzer(IWordDictionary dictionary, IPersonalVocabulary personalVocabulary,
            ISpellingSuggestionService suggestions, IPersianTokenizer tokenizer = null)
        {
            _dictionary = dictionary ?? throw new ArgumentNullException(nameof(dictionary));
            _personalVocabulary = personalVocabulary;
            _suggestions = suggestions ?? throw new ArgumentNullException(nameof(suggestions));
            _tokenizer = tokenizer ?? new DefaultPersianTokenizer();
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
            if (_dictionary.Count == 0) yield break;

            var tokens = sourceTokens
                .Where(x => x.Type == PersianTokenType.Word && ContainsPersianLetter(x.Value))
                .ToArray();
            var counts = tokens.GroupBy(x => Normalize(x.Value), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

            foreach (PersianToken token in tokens)
            {
                if (cancellationToken.IsCancellationRequested) yield break;
                string word = Normalize(token.Value);
                if (word.Length < 2 || _dictionary.Contains(word)) continue;
                if (_personalVocabulary != null && _personalVocabulary.Contains(word)) continue;
                if (counts[word] >= 3 || IsKnownAffixedWord(word)) continue;

                IReadOnlyList<string> suggestions = _suggestions.Suggest(word, 5);
                yield return new TextIssue
                {
                    Id = RuleId, RuleId = RuleId, Category = IssueCategory.Spelling,
                    Severity = IssueSeverity.Warning, Confidence = IssueConfidence.ProbableError,
                    StartOffset = token.StartOffset, Length = token.Length, OriginalText = token.Value,
                    Message = "واژه در واژه‌نامه یافت نشد", Explanation = "این واژه در واژه‌نامه عمومی یا واژه‌نامه شخصی ثبت نشده است.",
                    Suggestions = suggestions.Select((x, i) => new CorrectionSuggestion
                    {
                        Replacement = x, Description = "پیشنهاد املایی", Score = 1.0 / (i + 1)
                    }).ToArray(),
                    CanAutoReplace = false
                };
            }
        }

        private bool IsKnownAffixedWord(string word)
        {
            if (_dictionary is HunspellWordDictionary)
            {
                string[] unmodeledPrefixes = { "نمی\u200C", "می\u200C", "هم\u200C" };
                foreach (string prefix in unmodeledPrefixes)
                    if (word.StartsWith(prefix, StringComparison.Ordinal) &&
                        _dictionary.Contains(word.Substring(prefix.Length)))
                        return true;
                return false;
            }

            string zwnj = "\u200C";
            string[] prefixes = { "نمی" + zwnj, "می" + zwnj, "بی" + zwnj, "هم" + zwnj };
            foreach (string prefix in prefixes)
                if (word.StartsWith(prefix, StringComparison.Ordinal) && _dictionary.Contains(word.Substring(prefix.Length)))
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
                    _dictionary.Contains(word.Substring(0, word.Length - suffix.Length)))
                    return true;
            foreach (string suffix in suffixes)
                if (word.EndsWith(suffix, StringComparison.Ordinal) && _dictionary.Contains(word.Substring(0, word.Length - suffix.Length)))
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