using System;
using System.Globalization;

namespace PersianProofreader.Core.Text
{
    public static class PersianCharacterUtility
    {
        public const char PersianYeh = '\u06CC';
        public const char ArabicYeh = '\u064A';
        public const char AlefMaksura = '\u0649';
        public const char PersianKaf = '\u06A9';
        public const char ArabicKaf = '\u0643';
        public const char Zwnj = '\u200C';
        public const char ZeroWidthSpace = '\u200B';
        public const char Tatweel = '\u0640';
        public const char ArabicComma = '\u060C';
        public const char ArabicSemicolon = '\u061B';
        public const char ArabicQuestion = '\u061F';

        public static bool IsPersianLetter(char c)
        {
            return (c >= '\u0621' && c <= '\u063A') || (c >= '\u0641' && c <= '\u064A') ||
                   (c >= '\u066E' && c <= '\u06D3') || (c >= '\u06FA' && c <= '\u06FC') ||
                   c == PersianYeh || c == PersianKaf;
        }

        public static bool IsLatinLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        public static bool IsPersianDigit(char c) { return c >= '\u06F0' && c <= '\u06F9'; }
        public static bool IsArabicDigit(char c) { return c >= '\u0660' && c <= '\u0669'; }
        public static bool IsLatinDigit(char c) { return c >= '0' && c <= '9'; }
        public static bool IsDigit(char c) { return IsPersianDigit(c) || IsArabicDigit(c) || IsLatinDigit(c); }
        public static bool IsSpace(char c) { return c == ' ' || c == '\t' || c == '\u00A0' || c == '\u202F' || c == '\u2007'; }
        public static bool IsLineBreak(char c) { return c == '\r' || c == '\n'; }
        public static bool IsArabicDiacritic(char c)
        {
            if (c >= '\u0600' && c <= '\u08FF')
            {
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
                return category == UnicodeCategory.NonSpacingMark ||
                    category == UnicodeCategory.SpacingCombiningMark ||
                    category == UnicodeCategory.EnclosingMark;
            }
            return false;
        }
        public static bool IsInvisibleControl(char c) { return c == '\u200B' || c == '\u200E' || c == '\u200F' || c == '\u2060' || c == '\uFEFF'; }
        public static bool IsOpeningBracket(char c) { return c == '(' || c == '[' || c == '{' || c == '«' || c == '“' || c == '‘'; }
        public static bool IsClosingBracket(char c) { return c == ')' || c == ']' || c == '}' || c == '»' || c == '”' || c == '’'; }
        public static bool IsSentenceTerminator(char c) { return c == '.' || c == '!' || c == '?' || c == ArabicQuestion || c == '؟'; }

        public static bool IsPersianContext(string text, int index)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int start = Math.Max(0, index - 24);
            int end = Math.Min(text.Length, index + 24);
            for (int i = start; i < end; i++) if (IsPersianLetter(text[i])) return true;
            return false;
        }

        public static string ConvertDigitsToPersian(string value)
        {
            if (value == null) return null;
            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (IsLatinDigit(chars[i])) chars[i] = (char)('\u06F0' + chars[i] - '0');
                else if (IsArabicDigit(chars[i])) chars[i] = (char)('\u06F0' + chars[i] - '\u0660');
            return new string(chars);
        }

        public static string ConvertDigitsToLatin(string value)
        {
            if (value == null) return null;
            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (IsPersianDigit(chars[i])) chars[i] = (char)('0' + chars[i] - '\u06F0');
                else if (IsArabicDigit(chars[i])) chars[i] = (char)('0' + chars[i] - '\u0660');
            return new string(chars);
        }
    }
}