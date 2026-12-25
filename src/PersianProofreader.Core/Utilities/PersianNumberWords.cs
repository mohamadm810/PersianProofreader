using System;
using System.Collections.Generic;
using System.Linq;

namespace PersianProofreader.Core.Utilities
{
    /// <summary>Converts signed 64-bit integers to Persian words without external services.</summary>
    public static class PersianNumberWords
    {
        private static readonly string[] Units =
        {
            "صفر", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه",
            "ده", "یازده", "دوازده", "سیزده", "چهارده", "پانزده", "شانزده",
            "هفده", "هجده", "نوزده"
        };

        private static readonly string[] Tens =
        {
            "", "", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود"
        };

        private static readonly string[] Hundreds =
        {
            "", "صد", "دویست", "سیصد", "چهارصد", "پانصد",
            "ششصد", "هفتصد", "هشتصد", "نهصد"
        };

        private static readonly string[] Scales =
        {
            "", "هزار", "میلیون", "میلیارد", "تریلیون", "کوادریلیون", "کوینتیلیون"
        };

        public static string Convert(long value)
        {
            if (value == 0) return Units[0];

            bool negative = value < 0;
            ulong remaining = negative
                ? (ulong)(-(value + 1)) + 1UL
                : (ulong)value;
            var parts = new List<string>();
            int scale = 0;

            while (remaining > 0)
            {
                int group = (int)(remaining % 1000UL);
                if (group > 0)
                {
                    if (scale >= Scales.Length)
                        throw new ArgumentOutOfRangeException(nameof(value));
                    string groupWords = ConvertUnderThousand(group);
                    if (scale > 0) groupWords += " " + Scales[scale];
                    parts.Insert(0, groupWords);
                }
                remaining /= 1000UL;
                scale++;
            }

            string result = string.Join(" و ", parts);
            return negative ? "منفی " + result : result;
        }

        private static string ConvertUnderThousand(int value)
        {
            if (value < 20) return Units[value];
            var parts = new List<string>();
            int hundreds = value / 100;
            int remainder = value % 100;
            if (hundreds > 0) parts.Add(Hundreds[hundreds]);

            if (remainder >= 20)
            {
                parts.Add(Tens[remainder / 10]);
                if (remainder % 10 > 0) parts.Add(Units[remainder % 10]);
            }
            else if (remainder > 0)
            {
                parts.Add(Units[remainder]);
            }

            return string.Join(" و ", parts);
        }
    }
}
