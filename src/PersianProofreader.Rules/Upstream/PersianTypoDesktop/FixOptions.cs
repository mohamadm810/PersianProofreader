using System.Collections.Generic;

namespace PersianProofreader.Rules.Upstream.PersianTypoDesktop
{
    // Compatibility surface retaining upstream defaults from Persian Typo Desktop.
    public sealed class CustomWord
    {
        public bool On { get; set; } = true;
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
    }

    public sealed class FixOptions
    {
        public bool FixArabicYK { get; set; } = true;
        public bool FixArabicAlef { get; set; } = true;
        public bool FixTashkeel { get; set; } = true;
        public bool FixKashida { get; set; } = true;
        public bool FixZWNJ { get; set; } = true;
        // Independent switch matching the upstream normalization stage; it is not the same as lexical ZWNJ correction.
        public bool NormalizeZWNJSpacing { get; set; } = true;
        public bool FixAttachedHa { get; set; } = true;
        public bool FixCompounds { get; set; } = true;
        public bool FixCommonTypos { get; set; } = true;
        public bool FixPunctuation { get; set; } = true;
        public bool FixPersianPunct { get; set; } = true;
        public bool FixDoubleSpace { get; set; } = true;
        public bool FixArabicDigits { get; set; } = true;
        public bool FixLatinDigits { get; set; } = false;
        public bool FixSeparators { get; set; } = false;
        public bool FixRepeat { get; set; } = false;
        public bool FixQuotes { get; set; } = false;
        public List<CustomWord> CustomWords { get; set; } = new List<CustomWord>();
    }

    // Original upstream result model required by Fixer.FixTypingValue.
    public sealed class TypingResult
    {
        public string Text { get; set; } = string.Empty;
        public int Cursor { get; set; }
    }
}
