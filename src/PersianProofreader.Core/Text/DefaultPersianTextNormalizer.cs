using System;
using System.Collections.Generic;

namespace PersianProofreader.Core.Text
{
    public interface IPersianTextNormalizer
    {
        NormalizedText Normalize(string originalText);
    }

    public sealed class DefaultPersianTextNormalizer : IPersianTextNormalizer
    {
        public NormalizedText Normalize(string originalText)
        {
            if (originalText == null) throw new ArgumentNullException(nameof(originalText));
            var output = new System.Text.StringBuilder(originalText.Length);
            var n2o = new List<int>(originalText.Length);
            var o2n = new int[originalText.Length + 1];

            for (int i = 0; i < originalText.Length; i++)
            {
                o2n[i] = output.Length;
                char c = originalText[i];
                if (c == PersianCharacterUtility.Tatweel || PersianCharacterUtility.IsArabicDiacritic(c))
                    continue;

                if (c == PersianCharacterUtility.ArabicYeh || c == PersianCharacterUtility.AlefMaksura)
                    c = PersianCharacterUtility.PersianYeh;
                else if (c == PersianCharacterUtility.ArabicKaf)
                    c = PersianCharacterUtility.PersianKaf;
                else if (c == PersianCharacterUtility.ZeroWidthSpace)
                    c = PersianCharacterUtility.Zwnj;
                else if (c == '\u00A0' || c == '\u202F' || c == '\u2007')
                    c = ' ';

                output.Append(c);
                n2o.Add(i);
            }
            o2n[originalText.Length] = output.Length;
            return new NormalizedText(originalText, output.ToString(), n2o.ToArray(), o2n);
        }
    }
}