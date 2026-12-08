namespace PersianProofreader.Core.Text
{
    public enum PersianTokenType { Word, Latin, Mixed, Number, Whitespace, Punctuation, Symbol, Other }

    public sealed class PersianToken
    {
        public PersianTokenType Type { get; private set; }
        public string Value { get; private set; }
        public int StartOffset { get; private set; }
        public int Length { get; private set; }
        public int EndOffset { get { return StartOffset + Length; } }

        public PersianToken(PersianTokenType type, string value, int startOffset, int length)
        {
            Type = type; Value = value; StartOffset = startOffset; Length = length;
        }
    }

    public interface IPersianTokenizer
    {
        System.Collections.Generic.IReadOnlyList<PersianToken> Tokenize(string originalText);
    }
}