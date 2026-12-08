using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PersianProofreader.Core.Text
{
    public sealed class DefaultPersianTokenizer : IPersianTokenizer
    {
        private static readonly Regex Protected = new Regex(
            @"(?:https?://|ftp://|www\.)[^\s]+|[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}|[A-Za-z]:\\(?:[^\\/:*?""<>|\r\n]+\\)*(?:[^\\/:*?""<>|\s]+)?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public IReadOnlyList<PersianToken> Tokenize(string originalText)
        {
            if (originalText == null) throw new ArgumentNullException(nameof(originalText));
            var protectedRanges = Protected.Matches(originalText).Cast<Match>()
                .Select(m => Tuple.Create(m.Index, m.Length)).ToList();
            var tokens = new List<PersianToken>();
            int protectedIndex = 0;
            int i = 0;
            while (i < originalText.Length)
            {
                while (protectedIndex < protectedRanges.Count &&
                    protectedRanges[protectedIndex].Item1 < i) protectedIndex++;
                var range = protectedIndex < protectedRanges.Count &&
                    protectedRanges[protectedIndex].Item1 == i
                    ? protectedRanges[protectedIndex] : null;
                if (range != null) protectedIndex++;
                if (range != null)
                {
                    int protectedLength = TrimProtectedTrailingPunctuation(originalText, i, range.Item2);
                    if (protectedLength > 0)
                    {
                        tokens.Add(Make(PersianTokenType.Symbol, originalText, i, i + protectedLength));
                        i += protectedLength;
                        continue;
                    }
                }

                int start = i;
                char c = originalText[i];
                int keycapEnd = GetKeycapEnd(originalText, i);
                if (keycapEnd > i)
                {
                    tokens.Add(Make(PersianTokenType.Symbol, originalText, i, keycapEnd));
                    i = keycapEnd;
                    continue;
                }

                if (char.IsWhiteSpace(c) || PersianCharacterUtility.IsSpace(c))
                {
                    i++;
                    while (i < originalText.Length &&
                        (char.IsWhiteSpace(originalText[i]) || PersianCharacterUtility.IsSpace(originalText[i]))) i++;
                    tokens.Add(Make(PersianTokenType.Whitespace, originalText, start, i));
                    continue;
                }

                if (PersianCharacterUtility.IsDigit(c))
                {
                    i++;
                    while (i < originalText.Length &&
                        (PersianCharacterUtility.IsDigit(originalText[i]) ||
                         (IsDecimalSeparator(originalText[i]) && i + 1 < originalText.Length &&
                          PersianCharacterUtility.IsDigit(originalText[i + 1])))) i++;
                    tokens.Add(Make(PersianTokenType.Number, originalText, start, i));
                    continue;
                }

                if (char.IsLetter(c) || c == PersianCharacterUtility.Zwnj)
                {
                    bool persian = false, latin = false;
                    i++;
                    persian |= PersianCharacterUtility.IsPersianLetter(c);
                    latin |= PersianCharacterUtility.IsLatinLetter(c);
                    while (i < originalText.Length)
                    {
                        char x = originalText[i];
                        if (char.IsLetter(x) || x == PersianCharacterUtility.Zwnj)
                        {
                            persian |= PersianCharacterUtility.IsPersianLetter(x);
                            latin |= PersianCharacterUtility.IsLatinLetter(x);
                            i++;
                        }
                        else if (IsCombiningMark(x))
                        {
                            // A combining mark belongs to the preceding base character.
                            i++;
                        }
                        else break;
                    }
                    PersianTokenType type = persian && latin ? PersianTokenType.Mixed :
                        latin ? PersianTokenType.Latin : PersianTokenType.Word;
                    tokens.Add(Make(type, originalText, start, i));
                    continue;
                }

                if (char.IsHighSurrogate(c) && i + 1 < originalText.Length &&
                    char.IsLowSurrogate(originalText[i + 1]))
                {
                    if (IsRegionalIndicator(originalText, i))
                    {
                        i += 2;
                        if (IsRegionalIndicator(originalText, i)) i += 2;
                        tokens.Add(Make(PersianTokenType.Symbol, originalText, start, i));
                        continue;
                    }

                    i += 2;
                    while (i < originalText.Length)
                    {
                        if (IsVariationSelector(originalText, i))
                        {
                            i += IsSupplementaryVariationSelector(originalText, i) ? 2 : 1;
                            continue;
                        }
                        if (IsEmojiModifier(originalText, i))
                        {
                            i += 2;
                            continue;
                        }
                        if (originalText[i] == '\u200D' && i + 2 < originalText.Length &&
                            char.IsHighSurrogate(originalText[i + 1]) &&
                            char.IsLowSurrogate(originalText[i + 2]))
                        {
                            i += 3;
                            continue;
                        }
                        break;
                    }
                    tokens.Add(Make(PersianTokenType.Symbol, originalText, start, i));
                    continue;
                }

                i++;
                var category = char.GetUnicodeCategory(c);
                PersianTokenType tokenType =
                    char.IsPunctuation(c) || category == System.Globalization.UnicodeCategory.OtherPunctuation
                        ? PersianTokenType.Punctuation
                        : char.IsSymbol(c) ? PersianTokenType.Symbol : PersianTokenType.Other;
                tokens.Add(Make(tokenType, originalText, start, i));
            }
            return tokens.AsReadOnly();
        }

        private static int GetKeycapEnd(string text, int start)
        {
            if (start >= text.Length) return start;
            char first = text[start];
            if (!((first >= '0' && first <= '9') || first == '#' || first == '*'))
                return start;

            int cursor = start + 1;
            if (cursor < text.Length && text[cursor] == '\uFE0F') cursor++;
            return cursor < text.Length && text[cursor] == '\u20E3' ? cursor + 1 : start;
        }

        private static bool IsRegionalIndicator(string text, int index)
        {
            return index + 1 < text.Length && text[index] == '\uD83C' &&
                text[index + 1] >= '\uDDE6' && text[index + 1] <= '\uDDFF';
        }

        private static bool IsCombiningMark(char c)
        {
            var category = char.GetUnicodeCategory(c);
            return category == System.Globalization.UnicodeCategory.NonSpacingMark ||
                category == System.Globalization.UnicodeCategory.SpacingCombiningMark ||
                category == System.Globalization.UnicodeCategory.EnclosingMark;
        }

        private static bool IsVariationSelector(string text, int index)
        {
            char c = text[index];
            return (c >= '\uFE00' && c <= '\uFE0F') ||
                IsSupplementaryVariationSelector(text, index);
        }

        private static bool IsSupplementaryVariationSelector(string text, int index)
        {
            return index + 1 < text.Length && text[index] == '\uDB40' &&
                text[index + 1] >= '\uDD00' && text[index + 1] <= '\uDDEF';
        }

        private static bool IsEmojiModifier(string text, int index)
        {
            return index + 1 < text.Length && text[index] == '\uD83C' &&
                text[index + 1] >= '\uDFFB' && text[index + 1] <= '\uDFFF';
        }

        private static bool IsDecimalSeparator(char c)
        {
            return c == '.' || c == ',' || c == '\u066B' || c == '\u066C';
        }

        private static int TrimProtectedTrailingPunctuation(string text, int start, int length)
        {
            int end = start + length;
            while (end > start)
            {
                char last = text[end - 1];
                if (last == '.' || last == ',' || last == '!' || last == '?' ||
                    last == '،' || last == '؛' || last == '؟')
                {
                    end--;
                    continue;
                }

                if (last == ')' || last == ']')
                {
                    char opening = last == ')' ? '(' : '[';
                    int balance = 0;
                    for (int i = start; i < end; i++)
                    {
                        if (text[i] == opening) balance++;
                        else if (text[i] == last) balance--;
                    }
                    if (balance < 0)
                    {
                        end--;
                        continue;
                    }
                }
                break;
            }
            return end - start;
        }

        private static PersianToken Make(PersianTokenType type, string text, int start, int end)
        {
            return new PersianToken(type, text.Substring(start, end - start), start, end - start);
        }
    }
}