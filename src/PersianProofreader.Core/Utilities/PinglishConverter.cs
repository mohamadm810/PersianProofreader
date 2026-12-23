using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PersianProofreader.Core.Utilities
{
    /// <summary>
    /// Converts common Latin-script Persian (Pinglish) to a Persian-script draft.
    /// Transliteration is inherently ambiguous; callers must present the result for review.
    /// </summary>
    public static class PinglishConverter
    {
        private static readonly IDictionary<string, string> CommonWords =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "salam", "سلام" }, { "salaam", "سلام" }, { "slm", "سلام" },
                { "khodahafez", "خداحافظ" }, { "khodafez", "خداحافظ" },
                { "merci", "مرسی" }, { "mersi", "مرسی" },
                { "chetori", "چطوری" }, { "chetore", "چطوره" },
                { "khoob", "خوب" }, { "khub", "خوب" }, { "khobi", "خوبی" },
                { "man", "من" }, { "to", "تو" }, { "shoma", "شما" },
                { "ma", "ما" }, { "oon", "اون" }, { "un", "اون" },
                { "in", "این" }, { "chi", "چی" }, { "chera", "چرا" },
                { "bale", "بله" }, { "are", "آره" }, { "na", "نه" },
                { "ketab", "کتاب" }, { "ketabe", "کتابه" },
                { "khane", "خانه" }, { "khune", "خونه" },
                { "doost", "دوست" }, { "dust", "دوست" },
                { "eshgh", "عشق" }, { "dooset", "دوست" },
                { "farsi", "فارسی" }, { "irani", "ایرانی" },
                { "merci", "مرسی" }, { "khahesh", "خواهش" },
                { "lotfan", "لطفاً" }, { "bebakhshid", "ببخشید" }
            };

        private static readonly KeyValuePair<string, string>[] Digraphs =
        {
            Pair("kh", "خ"), Pair("gh", "غ"), Pair("sh", "ش"),
            Pair("ch", "چ"), Pair("zh", "ژ"), Pair("th", "ث")
        };

        private static readonly IDictionary<char, string> Letters = new Dictionary<char, string>
        {
            { 'a', "ا" }, { 'b', "ب" }, { 'p', "پ" }, { 't', "ت" },
            { 's', "س" }, { 'j', "ج" }, { 'h', "ه" }, { 'd', "د" },
            { 'r', "ر" }, { 'z', "ز" }, { 'f', "ف" }, { 'q', "ق" },
            { 'k', "ک" }, { 'g', "گ" }, { 'l', "ل" }, { 'm', "م" },
            { 'n', "ن" }, { 'v', "و" }, { 'w', "و" }, { 'o', "و" },
            { 'u', "و" }, { 'i', "ی" }, { 'y', "ی" }, { 'e', "ِ" },
            { 'c', "ک" }, { 'x', "کس" }
        };

        public static string Convert(string pinglish)
        {
            if (pinglish == null) throw new ArgumentNullException(nameof(pinglish));
            var output = new StringBuilder(pinglish.Length * 2);
            int index = 0;
            while (index < pinglish.Length)
            {
                char current = pinglish[index];
                if (!char.IsLetter(current) || current > 127)
                {
                    output.Append(current);
                    index++;
                    continue;
                }

                int end = index;
                while (end < pinglish.Length && pinglish[end] <= 127 &&
                    (char.IsLetter(pinglish[end]) || pinglish[end] == '\''))
                    end++;

                string token = pinglish.Substring(index, end - index);
                if (CommonWords.TryGetValue(token, out string known))
                    output.Append(known);
                else
                    output.Append(ConvertToken(token));
                index = end;
            }
            return output.ToString();
        }

        private static string ConvertToken(string token)
        {
            var output = new StringBuilder(token.Length * 2);
            int i = 0;
            while (i < token.Length)
            {
                bool matched = false;
                foreach (var digraph in Digraphs)
                {
                    if (i + digraph.Key.Length <= token.Length &&
                        string.Compare(token, i, digraph.Key, 0, digraph.Key.Length,
                            StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        output.Append(digraph.Value);
                        i += digraph.Key.Length;
                        matched = true;
                        break;
                    }
                }
                if (matched) continue;
                char ch = char.ToLowerInvariant(token[i]);
                if (Letters.TryGetValue(ch, out string mapped)) output.Append(mapped);
                else output.Append(token[i]);
                i++;
            }
            return output.ToString();
        }

        private static KeyValuePair<string, string> Pair(string key, string value)
        {
            return new KeyValuePair<string, string>(key, value);
        }
    }
}
