using System;

namespace PersianProofreader.Core.Text
{
    public sealed class OriginalTextRange
    {
        public int Start { get; private set; }
        public int Length { get; private set; }
        public OriginalTextRange(int start, int length)
        {
            if (start < 0 || length < 0) throw new ArgumentOutOfRangeException();
            Start = start; Length = length;
        }
    }

    public sealed class NormalizedText
    {
        private readonly int[] _normalizedToOriginal;
        private readonly int[] _originalToNormalized;
        public string OriginalText { get; private set; }
        public string Value { get; private set; }

        public NormalizedText(string originalText, string value, int[] normalizedToOriginal, int[] originalToNormalized)
        {
            OriginalText = originalText ?? throw new ArgumentNullException(nameof(originalText));
            Value = value ?? throw new ArgumentNullException(nameof(value));
            _normalizedToOriginal = normalizedToOriginal ?? throw new ArgumentNullException(nameof(normalizedToOriginal));
            _originalToNormalized = originalToNormalized ?? throw new ArgumentNullException(nameof(originalToNormalized));
            if (_normalizedToOriginal.Length != Value.Length || _originalToNormalized.Length != OriginalText.Length + 1)
                throw new ArgumentException("Offset maps do not match text lengths.");
        }

        public OriginalTextRange MapToOriginal(int normalizedStart, int normalizedLength)
        {
            if (normalizedStart < 0 || normalizedLength < 0 || normalizedStart > Value.Length - normalizedLength)
                throw new ArgumentOutOfRangeException();
            if (normalizedLength == 0)
            {
                int point = normalizedStart == Value.Length
                    ? OriginalText.Length
                    : _normalizedToOriginal[normalizedStart];
                return new OriginalTextRange(point, 0);
            }
            int start = _normalizedToOriginal[normalizedStart];
            int end = _normalizedToOriginal[normalizedStart + normalizedLength - 1] + 1;
            return new OriginalTextRange(start, end - start);
        }

        public int MapToNormalized(int originalOffset)
        {
            if (originalOffset < 0 || originalOffset >= _originalToNormalized.Length) throw new ArgumentOutOfRangeException(nameof(originalOffset));
            return _originalToNormalized[originalOffset];
        }
    }
}