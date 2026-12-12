using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Review-only formal-style suggestions based on Hazm's MIT-licensed iwords.dat.
    /// Colloquial words remain valid in dialogue, quotations and informal writing.
    /// </summary>
    public sealed class HazmInformalToFormalAnalyzer : TextAnalyzerBase
    {
        private static readonly Regex PersianToken = new Regex(
            @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])" +
            @"[\u0621-\u064A\u067E\u0686\u0698\u06A9\u06AF\u06CC\u06BE\u06C0]+" +
            @"(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly IPersianTextNormalizer _normalizer;
        private readonly Dictionary<string, string> _mappings;

        public HazmInformalToFormalAnalyzer(string mappingPath)
            : this(mappingPath, new DefaultPersianTextNormalizer()) { }

        public HazmInformalToFormalAnalyzer(string mappingPath, IPersianTextNormalizer normalizer)
        {
            if (string.IsNullOrWhiteSpace(mappingPath))
                throw new ArgumentException("A Hazm informal mapping path is required.", nameof(mappingPath));
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
            _mappings = LoadMappings(mappingPath, _normalizer);
        }

        public override string AnalyzerId { get { return "HAZM-INFORMAL-TO-FORMAL"; } }
        public override IssueCategory Category { get { return IssueCategory.WritingStyle; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            NormalizedText normalized = _normalizer.Normalize(text);
            foreach (Match match in PersianToken.Matches(normalized.Value))
            {
                if (!_mappings.TryGetValue(match.Value, out string replacement)) continue;
                OriginalTextRange range = normalized.MapToOriginal(match.Index, match.Length);
                string original = text.Substring(range.Start, range.Length);
                if (string.Equals(original, replacement, StringComparison.Ordinal)) continue;
                string ruleId = "HAZM-ITF-" +
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(match.Value))
                        .TrimEnd('=').Replace('+', '-').Replace('/', '_');
                yield return new TextIssue
                {
                    Id = ruleId,
                    RuleId = ruleId,
                    Category = IssueCategory.WritingStyle,
                    Severity = IssueSeverity.Information,
                    Confidence = IssueConfidence.StyleSuggestion,
                    StartOffset = range.Start,
                    Length = range.Length,
                    OriginalText = original,
                    Message = "صورت محاوره‌ای؛ معادل رسمی پیشنهادی",
                    Explanation = "این نگاشت از واژه‌نامه محاوره‌ای Hazm آمده است. واژه محاوره‌ای در گفت‌وگو، نقل‌قول و متن غیررسمی می‌تواند درست و مناسب باشد؛ فقط اگر نثر رسمی می‌خواهید این پیشنهاد را بررسی کنید.",
                    Suggestions = new[] { new CorrectionSuggestion
                    {
                        Replacement = replacement,
                        Description = "معادل رسمی پیشنهادی؛ نیازمند تأیید کاربر",
                        Score = 0.72
                    }},
                    CanAutoReplace = false
                };
            }
        }

        private static string NormalizeMappingTarget(string value,
            IPersianTextNormalizer normalizer)
        {
            // Keep the conventional fathatan-after-alef spelling used by
            // formal targets (e.g. واقعاً); the general text normalizer
            // intentionally strips combining marks from document matching.
            const char preservedFathatan = '\uE000';
            var protectedValue = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char current = value[i];
                if (current == '\u064B' && i > 0 && value[i - 1] == '\u0627')
                    protectedValue.Append(preservedFathatan);
                else
                    protectedValue.Append(current);
            }

            return normalizer.Normalize(protectedValue.ToString()).Value
                .Replace(preservedFathatan, '\u064B');
        }

        private static Dictionary<string, string> LoadMappings(string path,
            IPersianTextNormalizer normalizer)
        {
            var mappings = new Dictionary<string, string>(StringComparer.Ordinal);
            var ambiguousSources = new HashSet<string>(StringComparer.Ordinal);
            if (!File.Exists(path)) return mappings;

            foreach (string line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#", StringComparison.Ordinal))
                    continue;
                string[] fields = line.Trim().Split(new[] { ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length < 2) continue;
                string source = normalizer.Normalize(fields[0]).Value;
                string target = NormalizeMappingTarget(
                    string.Join(" ", fields, 1, fields.Length - 1), normalizer);
                if (source.Length == 0 || target.Length == 0 ||
                    string.Equals(source, target, StringComparison.Ordinal) ||
                    ambiguousSources.Contains(source)) continue;

                if (mappings.TryGetValue(source, out string existingTarget))
                {
                    if (!string.Equals(existingTarget, target, StringComparison.Ordinal))
                    {
                        // This corpus-derived list is not context-sensitive.
                        // Never select an arbitrary target for ambiguous tokens.
                        mappings.Remove(source);
                        ambiguousSources.Add(source);
                    }
                    continue;
                }

                mappings.Add(source, target);
            }
            return mappings;
        }
    }
}