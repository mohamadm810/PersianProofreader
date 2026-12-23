using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class NumberStyleAnalyzer : TextAnalyzerBase
    {
        private static readonly Regex Number = new Regex(
            @"(?<![\p{L}\p{M}\p{N}\p{Pc}\u200C])(?<value>[0-9\u0660-\u0669\u06F0-\u06F9]+(?:[.,\u066B\u066C][0-9\u0660-\u0669\u06F0-\u06F9]+)*)(?![\p{L}\p{M}\p{N}\p{Pc}\u200C])",
            RegexOptions.Compiled);

        public override string AnalyzerId { get { return "NUM"; } }
        public override IssueCategory Category { get { return IssueCategory.NumberStyle; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            foreach (Match m in Number.Matches(text))
            {
                string value = m.Groups["value"].Value;
                bool hasLatin = false, hasArabic = false, hasPersian = false;
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    hasLatin |= PersianCharacterUtility.IsLatinDigit(c);
                    hasArabic |= PersianCharacterUtility.IsArabicDigit(c);
                    hasPersian |= PersianCharacterUtility.IsPersianDigit(c);
                }

                if ((hasLatin ? 1 : 0) + (hasArabic ? 1 : 0) + (hasPersian ? 1 : 0) > 1)
                    yield return Create("NUM-MIXED-DIGITS", text, m.Index, m.Length,
                        PersianCharacterUtility.ConvertDigitsToPersian(value),
                        "در یک عدد از چند گونه رقم استفاده شده است.");
                else if (hasLatin && PersianCharacterUtility.IsPersianContext(text, m.Index) && !IsPartOfLatinIdentifier(text, m.Index, m.Length))
                    yield return Create("NUM-LATIN-DIGITS-IN-PERSIAN", text, m.Index, m.Length,
                        PersianCharacterUtility.ConvertDigitsToPersian(value),
                        "ارقام فارسی در متن فارسی یکدست‌تر هستند.");
                else if (hasArabic && PersianCharacterUtility.IsPersianContext(text, m.Index) && !IsPartOfLatinIdentifier(text, m.Index, m.Length))
                    yield return Create("NUM-ARABIC-DIGITS-IN-PERSIAN", text, m.Index, m.Length,
                        PersianCharacterUtility.ConvertDigitsToPersian(value),
                        "از ارقام فارسی استفاده کنید؛ این ارقام عربی‌اند.");

                // A Persian-digit number is already Persian; do not offer a digit conversion.
                int decimalIndex = FindDecimalSeparatorIndex(value);
                if (!hasPersian && decimalIndex > 0 && decimalIndex < value.Length - 1 && value[decimalIndex] != '\u066B' &&
                    PersianCharacterUtility.IsPersianContext(text, m.Index) &&
                    !IsPartOfLatinIdentifier(text, m.Index, m.Length))
                {
                    string replacement = value.Substring(0, decimalIndex) + '\u066B' + value.Substring(decimalIndex + 1);
                    yield return Create("NUM-DECIMAL-SEPARATOR", text, m.Index, m.Length,
                        replacement, "برای جداکننده اعشار از نشانه اعشار معیار استفاده شود.");
                }
            }
        }


        private static bool IsPartOfLatinIdentifier(string text, int start, int length)
        {
            // A numeric suffix in a technical identifier remains Latin even when it
            // follows Persian prose, for example "نسخهٔ 64-bit".
            int after = start + length;
            // Keep the conventional spaced technical unit "64 bit" intact.
            // Match the complete token, not prefixes such as "bitrate".
            int unit = after;
            while (unit < text.Length && (text[unit] == ' ' || text[unit] == '\t')) unit++;
            if (unit > after && unit + 3 <= text.Length &&
                string.Compare(text, unit, "bit", 0, 3, StringComparison.OrdinalIgnoreCase) == 0 &&
                (unit + 3 == text.Length || !char.IsLetterOrDigit(text[unit + 3]) && text[unit + 3] != '_'))
                return true;
            if (after < text.Length && (text[after] == '-' || text[after] == '\u2011'))
            {
                int next = after + 1;
                while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
                if (next < text.Length && PersianCharacterUtility.IsLatinLetter(text[next])) return true;
            }

            int previousScript = FindAdjacentScript(text, start - 1, -1);
            int nextScript = FindAdjacentScript(text, after, 1);
            // A technical number is exempt only when an adjacent token is explicitly Latin.
            // Missing context (sentence boundary, punctuation, or a Persian-only neighbour)
            // must never be treated as evidence that the number belongs to an identifier.
            return previousScript == -1 || nextScript == -1;
        }

        // Inspect only the adjacent word across ordinary whitespace.
        // This distinguishes "Word 2021" and "نسخه 2021 Word" from
        // Persian prose such as "در متن فارسی، سال 2026 ثبت شد".
        private static int FindAdjacentScript(string text, int index, int direction)
        {
            while (index >= 0 && index < text.Length && char.IsWhiteSpace(text[index]))
                index += direction;
            if (index < 0 || index >= text.Length) return 0;

            char c = text[index];
            if (PersianCharacterUtility.IsPersianLetter(c)) return 1;
            if (PersianCharacterUtility.IsLatinLetter(c)) return -1;
            return 0;
        }

        private static int FindDecimalSeparatorIndex(string value)
        {
            int arabicDecimal = value.LastIndexOf('\u066B');
            if (arabicDecimal >= 0) return arabicDecimal;

            int lastDot = value.LastIndexOf('.');
            int lastComma = value.LastIndexOf(',');
            if (lastDot >= 0 && lastComma >= 0) return Math.Max(lastDot, lastComma);

            if (lastDot >= 0)
            {
                if (value.IndexOf('.') != lastDot && IsThreeDigitGrouping(value, '.')) return -1;
                return lastDot;
            }

            if (lastComma >= 0)
                return IsThreeDigitGrouping(value, ',') ? -1 : lastComma;
            return -1;
        }

        private static bool IsThreeDigitGrouping(string value, char separator)
        {
            string[] groups = value.Split(separator);
            return groups.Length >= 2 && groups[0].Length >= 1 && groups[0].Length <= 3 &&
                groups.Skip(1).All(group => group.Length == 3);
        }

        private static TextIssue Create(string id, string source, int start, int length,
            string replacement, string explanation)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.NumberStyle,
                Severity = IssueSeverity.Information, Confidence = IssueConfidence.StyleSuggestion,
                StartOffset = start, Length = length, OriginalText = source.Substring(start, length),
                Message = "یکدست‌سازی شیوه نگارش عدد", Explanation = explanation,
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement, Description = "یکدست‌سازی عدد", Score = 0.9
                }},
                CanAutoReplace = false
            };
        }
    }
}