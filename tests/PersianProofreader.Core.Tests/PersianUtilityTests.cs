using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Utilities;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class PersianUtilityTests
    {
        [TestMethod]
        public void NumberWordsConvertZeroAndCompoundNumbers()
        {
            Assert.AreEqual("صفر", PersianNumberWords.Convert(0));
            Assert.AreEqual("بیست و یک", PersianNumberWords.Convert(21));
            Assert.AreEqual("یک هزار و دویست و سی و چهار", PersianNumberWords.Convert(1234));
            Assert.AreEqual("منفی چهل و دو", PersianNumberWords.Convert(-42));
        }

        [TestMethod]
        public void NumberWordsHandleLongMinimumWithoutOverflow()
        {
            string words = PersianNumberWords.Convert(long.MinValue);
            StringAssert.StartsWith(words, "منفی نه کوینتیلیون");
            StringAssert.Contains(words, "هزار");
        }

        [TestMethod]
        public void PersianCalendarConvertsKnownNowruzDates()
        {
            Assert.AreEqual(new DateTime(2023, 3, 21),
                PersianCalendarConverter.ToGregorianDate(1402, 1, 1));
            Assert.AreEqual("۱۴۰۳/۰۱/۰۱",
                PersianCalendarConverter.ToPersianDate(new DateTime(2024, 3, 20)));
        }

        [TestMethod]
        public void PersianCalendarParsesPersianDigitsAndValidatesDay()
        {
            Assert.AreEqual(new DateTime(2024, 3, 20),
                PersianCalendarConverter.ToGregorianDate("۱۴۰۳/۰۱/۰۱"));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => PersianCalendarConverter.ToGregorianDate(1402, 12, 30));
        }

        [TestMethod]
        public void PinglishConverterHandlesCommonWordsAndDigraphs()
        {
            Assert.AreEqual("سلام", PinglishConverter.Convert("salam"));
            Assert.AreEqual("خداحافظ", PinglishConverter.Convert("khodahafez"));
            Assert.AreEqual("چطوری؟", PinglishConverter.Convert("chetori؟"));
            Assert.AreEqual("ش", PinglishConverter.Convert("sh"));
        }

        [TestMethod]
        public void PinglishConverterPreservesPunctuationAndNonLatinText()
        {
            Assert.AreEqual("سلام! ۱۲۳", PinglishConverter.Convert("salam! ۱۲۳"));
            Assert.AreEqual(string.Empty, PinglishConverter.Convert(string.Empty));
            Assert.ThrowsException<ArgumentNullException>(() => PinglishConverter.Convert(null));
        }

        [TestMethod]
        public void DigitConversionPreservesNonNumericCharacters()
        {
            Assert.AreEqual("Word ۲۰۲۶/۰۱", PersianCalendarConverter.ToPersianDigits("Word 2026/01"));
            Assert.AreEqual("Word 2026/01", PersianCalendarConverter.ToLatinDigits("Word ۲۰۲۶/۰۱"));
        }
    }
}
