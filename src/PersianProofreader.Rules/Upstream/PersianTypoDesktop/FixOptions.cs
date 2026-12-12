using System.Collections.Generic;

namespace PersianProofreader.Rules.Upstream.PersianTypoDesktop
{
    // Compatibility options surface for the vendored upstream Fixer.cs.
    public sealed class CustomWord
    {
        public bool On { get; set; } = true;
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
    }

    public sealed class FixOptions
    {
        public bool FixArabicYK { get; set; }
        public bool FixArabicAlef { get; set; }
        public bool FixTashkeel { get; set; }
        public bool FixKashida { get; set; }
        public bool FixZWNJ { get; set; }
        public bool FixAttachedHa { get; set; }
        public bool FixCompounds { get; set; }
        public bool FixCommonTypos { get; set; }
        public bool FixPunctuation { get; set; }
        public bool FixPersianPunct { get; set; }
        public bool FixDoubleSpace { get; set; }
        public bool FixArabicDigits { get; set; }
        public bool FixLatinDigits { get; set; }
        public bool FixSeparators { get; set; }
        public bool FixRepeat { get; set; }
        public bool FixQuotes { get; set; }
        public List<CustomWord> CustomWords { get; set; } = new List<CustomWord>();
    }

    // The upstream Fixer.cs exposes this result for its typing/cursor API.
    // The Word analyzer uses FixText, but keeps the complete upstream source buildable.
    public sealed class TypingResult
    {
        public string Text { get; set; } = string.Empty;
        public int Cursor { get; set; }
    }
    }

    // Original upstream result model required by Fixer.FixTypingValue.
    public sealed class TypingResult
    {
        public string Text { get; set; } = string.Empty;
        public int Cursor { get; set; }
}
