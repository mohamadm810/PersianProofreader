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
            _normalizedToOriginal = (int[])(normalizedToOriginal ?? throw new ArgumentNullException(nameof(normalizedToOriginal))).Clone();
            _originalToNormalized = (int[])(originalToNormalized ?? throw new ArgumentNullException(nameof(originalToNormalized))).Clone();
            if (_normalizedToOriginal.Length != Value.Length || _originalToNormalized.Length != OriginalText.Length + 1)
                throw new ArgumentException("Offset maps do not match text lengths.");

            int previous = -1;
            for (int i = 0; i < _normalizedToOriginal.Length; i++)
            {
                int mapped = _normalizedToOriginal[i];
                if (mapped < 0 || mapped >= OriginalText.Length || mapped < previous)
                    throw new ArgumentException("Normalized-to-original offsets must be monotonic and in range.");
                previous = mapped;
            }

            previous = -1;
            for (int i = 0; i < _originalToNormalized.Length; i++)
            {
                int mapped = _originalToNormalized[i];
                if (mapped < 0 || mapped > Value.Length || mapped < previous)
                    throw new ArgumentException("Original-to-normalized offsets must be monotonic and in range.");
                previous = mapped;
            }

            int expectedNormalizedOffset = 0;
            for (int originalOffset = 0; originalOffset < _originalToNormalized.Length; originalOffset++)
            {
                while (expectedNormalizedOffset < _normalizedToOriginal.Length &&
                    _normalizedToOriginal[expectedNormalizedOffset] < originalOffset)
                    expectedNormalizedOffset++;

                if (_originalToNormalized[originalOffset] != expectedNormalizedOffset)
                    throw new ArgumentException("Offset maps are not mutually consistent.");
            }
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
            int normalizedEnd = normalizedStart + normalizedLength;
            int end = normalizedEnd < Value.Length
                ? _normalizedToOriginal[normalizedEnd]
                : OriginalText.Length;
            return new OriginalTextRange(start, end - start);
        }

        public int MapToNormalized(int originalOffset)
        {
            if (originalOffset < 0 || originalOffset >= _originalToNormalized.Length) throw new ArgumentOutOfRangeException(nameof(originalOffset));
            return _originalToNormalized[originalOffset];
        }
    }
}