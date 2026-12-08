using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class TextProcessingTests
    {
        [TestMethod]
        public void NormalizerMapsArabicFormsToPersian()
        {
            var result = new DefaultPersianTextNormalizer().Normalize("ي ك ى");
            Assert.AreEqual("ی ک ی", result.Value);
        }

        [TestMethod]
        public void NormalizerMapsSpaceLikeCharactersAndZeroWidthSpace()
        {
            var result = new DefaultPersianTextNormalizer().Normalize("الف\u00A0ب\u202Fج\u2007د\u200Bهـ");
            Assert.AreEqual("الف ب ج د\u200Cه", result.Value);
        }

        [TestMethod]
        public void DiacriticsAndTatweelAreRemovedOnlyFromAnalyticCopy()
        {
            const string source = "سَ\u08E4\u0610ــــلام";
            var result = new DefaultPersianTextNormalizer().Normalize(source);
            Assert.AreEqual("سلام", result.Value);
            Assert.AreEqual(source, result.OriginalText);
            var range = result.MapToOriginal(0, 4);
            Assert.AreEqual(0, range.Start);
            Assert.AreEqual(source.Length, range.Length);
        }


        [TestMethod]
        public void ArabicExtendedCombiningMarksAreRemovedButLatinAccentsArePreserved()
        {
            var result = new DefaultPersianTextNormalizer().Normalize("cafe\u0301 س\u08E4لام");
            Assert.AreEqual("cafe\u0301 سلام", result.Value);
        }

        [TestMethod]
        public void OffsetMapsHandleDeletedCharactersAtEveryBoundary()
        {
            const string source = "\u064Eس\u064E\u0640ل\u064Eام\u0640";
            var result = new DefaultPersianTextNormalizer().Normalize(source);
            Assert.AreEqual("سلام", result.Value);
            Assert.AreEqual(0, result.MapToNormalized(0));
            Assert.AreEqual(1, result.MapToNormalized(2));
            var last = result.MapToOriginal(result.Value.Length - 1, 1);
            Assert.AreEqual(7, last.Start);
            Assert.AreEqual(1, last.Length);
            var whole = result.MapToOriginal(0, result.Value.Length);
            Assert.AreEqual(1, whole.Start);
            Assert.AreEqual(7, whole.Length);
        }

        [TestMethod]
        public void OffsetMapsSupportEmptyAndAllDeletedInputs()
        {
            var normalizer = new DefaultPersianTextNormalizer();
            var empty = normalizer.Normalize(string.Empty);
            Assert.AreEqual(string.Empty, empty.Value);
            Assert.AreEqual(0, empty.MapToNormalized(0));
            Assert.AreEqual(0, empty.MapToOriginal(0, 0).Start);

            const string deleted = "\u064E\u0640\u0650";
            var allDeleted = normalizer.Normalize(deleted);
            Assert.AreEqual(string.Empty, allDeleted.Value);
            Assert.AreEqual(0, allDeleted.MapToNormalized(deleted.Length));
            Assert.AreEqual(deleted.Length, allDeleted.MapToOriginal(0, 0).Start);
        }

        [TestMethod]
        public void NormalizedTextRejectsInconsistentBidirectionalOffsetMaps()
        {
            Assert.ThrowsException<System.ArgumentException>(() =>
                new NormalizedText("a\u064Eb", "ab",
                    new[] { 0, 2 }, new[] { 0, 0, 1, 2 }));
        }

        [TestMethod]
        public void NormalizerOffsetMapsAreConsistentAcrossShortUnicodeSequences()
        {
            char[] alphabet = { 'ا', '\u064E', '\u0640', '\u064A', '\u200B' };
            var normalizer = new DefaultPersianTextNormalizer();
            for (int encoded = 0; encoded < 625; encoded++)
            {
                int value = encoded;
                var chars = new char[4];
                for (int i = 0; i < chars.Length; i++)
                {
                    chars[i] = alphabet[value % alphabet.Length];
                    value /= alphabet.Length;
                }

                string source = new string(chars);
                NormalizedText normalized = normalizer.Normalize(source);
                int retainedBefore = 0;
                for (int originalOffset = 0; originalOffset <= source.Length; originalOffset++)
                {
                    Assert.AreEqual(retainedBefore, normalized.MapToNormalized(originalOffset),
                        "Incorrect forward map at offset " + originalOffset + " in " + encoded);
                    if (originalOffset < source.Length &&
                        source[originalOffset] != '\u064E' && source[originalOffset] != '\u0640')
                        retainedBefore++;
                }

                for (int start = 0; start < normalized.Value.Length; start++)
                {
                    for (int length = 1; length <= normalized.Value.Length - start; length++)
                    {
                        OriginalTextRange range = normalized.MapToOriginal(start, length);
                        string remapped = normalizer.Normalize(source.Substring(range.Start, range.Length)).Value;
                        Assert.AreEqual(normalized.Value.Substring(start, length), remapped,
                            "Round-trip range mismatch in source " + encoded);
                    }
                }
            }
        }

        [TestMethod]
        public void MultipleSpacesAreNotCollapsed()
        {
            Assert.AreEqual("الف   ب", new DefaultPersianTextNormalizer().Normalize("الف   ب").Value);
        }

        [TestMethod]
        public void TokenizerKeepsZwnjWordTogetherAndClassifiesKinds()
        {
            var tokens = new DefaultPersianTokenizer().Tokenize("می‌روم Word فارسیWord ۱۲.۵");
            Assert.AreEqual(PersianTokenType.Word, tokens[0].Type);
            Assert.AreEqual("می‌روم", tokens[0].Value);
            Assert.AreEqual(PersianTokenType.Latin, tokens[2].Type);
            Assert.AreEqual(PersianTokenType.Mixed, tokens[4].Type);
            Assert.AreEqual(PersianTokenType.Number, tokens[6].Type);
        }

        [TestMethod]
        public void UrlTrailingPeriodIsSeparatePunctuation()
        {
            var tokens = new DefaultPersianTokenizer().Tokenize("https://example.com/path.");
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual("https://example.com/path", tokens[0].Value);
            Assert.AreEqual(".", tokens[1].Value);
        }

        [TestMethod]
        public void TokenizerPreservesBalancedUrlParenthesesAndSeparatesUnmatchedClosers()
        {
            const string source = "https://example.com/a_(b). https://example.com/a_(b)).";
            var tokens = new DefaultPersianTokenizer().Tokenize(source);
            var protectedTokens = tokens.Where(token => token.Type == PersianTokenType.Symbol)
                .Select(token => token.Value).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "https://example.com/a_(b)",
                "https://example.com/a_(b)"
            }, protectedTokens);
            Assert.IsTrue(tokens.Any(token => token.Value == ")"));
            Assert.IsTrue(tokens.Any(token => token.Value == "."));
            Assert.AreEqual(source, string.Concat(tokens.Select(token => token.Value)));
        }

        [TestMethod]
        public void TokenizerFindsMultipleProtectedRangesWithoutLosingTrailingPunctuation()
        {
            const string source = "https://a.example/x, test@example.com; C:\\Program Files\\file.txt https://b.example/y.";
            var tokens = new DefaultPersianTokenizer().Tokenize(source);
            var protectedTokens = tokens.Where(token => token.Type == PersianTokenType.Symbol)
                .Select(token => token.Value).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "https://a.example/x", "test@example.com", "C:\\Program Files\\file.txt",
                "https://b.example/y"
            }, protectedTokens);
            Assert.IsTrue(tokens.Any(token => token.Value == ","));
            Assert.IsTrue(tokens.Any(token => token.Value == ";"));
            Assert.IsTrue(tokens.Any(token => token.Value == "."));
            Assert.AreEqual(source, string.Concat(tokens.Select(token => token.Value)));
        }

        [TestMethod]
        public void TokenizerKeepsCombiningMarksWithTheirBaseWord()
        {
            const string source = "س\u064Eلام cafe\u0301";
            var tokens = new DefaultPersianTokenizer().Tokenize(source);
            Assert.AreEqual("س\u064Eلام", tokens[0].Value);
            Assert.AreEqual(PersianTokenType.Word, tokens[0].Type);
            Assert.AreEqual("cafe\u0301", tokens[2].Value);
            Assert.AreEqual(PersianTokenType.Latin, tokens[2].Type);
        }

        [TestMethod]
        public void TokenizerKeepsEmojiSurrogateAndJoinerSequencesTogether()
        {
            const string family = "\U0001F469\u200D\U0001F469\u200D\U0001F467";
            var tokens = new DefaultPersianTokenizer().Tokenize(family);
            Assert.AreEqual(1, tokens.Count);
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual(family, tokens[0].Value);
            Assert.AreEqual(family.Length, tokens[0].Length);
        }

        [TestMethod]
        public void TokenizerKeepsRegionalIndicatorFlagPairsTogether()
        {
            const string flag = "\U0001F1FA\U0001F1F8";
            var tokens = new DefaultPersianTokenizer().Tokenize(flag);
            Assert.AreEqual(1, tokens.Count);
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual(flag, tokens[0].Value);
            Assert.AreEqual(4, tokens[0].Length);
        }

        [TestMethod]
        public void TokenizerKeepsKeycapEmojiTogether()
        {
            const string keycap = "1\uFE0F\u20E3";
            var tokens = new DefaultPersianTokenizer().Tokenize(keycap);
            Assert.AreEqual(1, tokens.Count);
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual(keycap, tokens[0].Value);
        }

        [TestMethod]
        public void TokenizerClassifiesSingleLatinLetterAndEmojiModifierSequence()
        {
            const string tonedEmoji = "\U0001F44D\U0001F3FD";
            var tokens = new DefaultPersianTokenizer().Tokenize("A " + tonedEmoji);
            Assert.AreEqual(PersianTokenType.Latin, tokens[0].Type);
            Assert.AreEqual(1, tokens[0].Length);
            Assert.AreEqual(PersianTokenType.Symbol, tokens[2].Type);
            Assert.AreEqual(tonedEmoji, tokens[2].Value);
        }

        [TestMethod]
        public void TokenizerPreservesContiguousUtf16Coverage()
        {
            const string source = "الف\r\n\U0001F469\u200D\U0001F467 cafe\u0301 ۱۲.۵";
            var tokens = new DefaultPersianTokenizer().Tokenize(source);
            int nextOffset = 0;
            var rebuilt = new System.Text.StringBuilder();
            foreach (var token in tokens)
            {
                Assert.AreEqual(nextOffset, token.StartOffset, "Gap or overlap before token: " + token.Value);
                Assert.IsTrue(token.Length > 0);
                Assert.AreEqual(token.Length, token.Value.Length);
                rebuilt.Append(token.Value);
                nextOffset = token.EndOffset;
            }
            Assert.AreEqual(source.Length, nextOffset);
            Assert.AreEqual(source, rebuilt.ToString());
        }

        [TestMethod]
        public void EmailAndWindowsPathAreProtectedSymbols()
        {
            var tokens = new DefaultPersianTokenizer().Tokenize("a@example.com C:\\Users\\Test\\file.txt");
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual(PersianTokenType.Symbol, tokens.Last().Type);
        }
    }
}