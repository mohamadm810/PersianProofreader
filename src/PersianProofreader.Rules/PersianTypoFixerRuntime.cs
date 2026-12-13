using System;
using System.Collections.Generic;
using PersianProofreader.Rules.Upstream.PersianTypoDesktop;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Calls the original MIT-licensed C# engine from Persian Typo Desktop.
    /// Only compound and common-typo corrections are enabled; dedicated analyzers
    /// own character, spacing, punctuation, digit and quote rules.
    /// </summary>
    internal sealed class PersianTypoFixerRuntime
    {
        private static readonly FixOptions Options = new FixOptions
        {
            FixArabicYK = false,
            FixArabicAlef = false,
            FixTashkeel = false,
            FixKashida = false,
            FixZWNJ = false,
            NormalizeZWNJSpacing = false,
            FixAttachedHa = false,
            FixCompounds = true,
            FixCommonTypos = true,
            FixPunctuation = false,
            FixPersianPunct = false,
            FixDoubleSpace = false,
            FixArabicDigits = false,
            FixLatinDigits = false,
            FixSeparators = false,
            FixRepeat = false,
            FixQuotes = false,
            CustomWords = new List<CustomWord>()
        };

        public string FixText(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            return Fixer.FixText(text, Options);
        }
    }
}
