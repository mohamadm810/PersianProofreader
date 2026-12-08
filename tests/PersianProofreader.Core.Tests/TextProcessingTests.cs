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
            const string source = "سَــــلام";
            var result = new DefaultPersianTextNormalizer().Normalize(source);
            Assert.AreEqual("سلام", result.Value);
            Assert.AreEqual(source, result.OriginalText);
            var range = result.MapToOriginal(0, 4);
            Assert.AreEqual(0, range.Start);
            Assert.AreEqual(source.Length, range.Length);
        }


        [TestMethod]
        public void OffsetMapsHandleDeletedCharactersAtEveryBoundary()
        {
            const string source = "\u064Eس\u064E\u0640ل\u064Eام\u0640";
            var result = new DefaultPersianTextNormalizer().Normalize(source);
            Assert.AreEqual("سلام", result.Value);
            Assert.AreEqual(1, result.MapToNormalized(0));
            Assert.AreEqual(1, result.MapToNormalized(2));
            Assert.AreEqual(source.Length, result.MapToOriginal(result.Value.Length - 1, 1).Start +
                result.MapToOriginal(result.Value.Length - 1, 1).Length);
            var whole = result.MapToOriginal(0, result.Value.Length);
            Assert.AreEqual(0, whole.Start);
            Assert.AreEqual(source.Length, whole.Length);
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
            Assert.AreEqual(deleted.Length, allDeleted.MapToNormalized(deleted.Length));
            Assert.AreEqual(deleted.Length, allDeleted.MapToOriginal(0, 0).Start);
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
        public void EmailAndWindowsPathAreProtectedSymbols()
        {
            var tokens = new DefaultPersianTokenizer().Tokenize("a@example.com C:\\Users\\Test\\file.txt");
            Assert.AreEqual(PersianTokenType.Symbol, tokens[0].Type);
            Assert.AreEqual(PersianTokenType.Symbol, tokens.Last().Type);
        }
    }
}