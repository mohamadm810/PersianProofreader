using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.WordIntegration;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public class WordPageAnalysisCacheTests
    {
        [TestMethod]
        public void CacheKeepsPagesIndependentAndReusesOnlyMatchingPageSnapshots()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument(@"C:\\docs\\long.docx");
            var first = new WordTextSnapshot("صفحه اول", 0);
            var second = new WordTextSnapshot("صفحه دوم", 120);
            cache.Store(1, first, new PersianProofreader.Core.Analysis.TextIssue[0]);
            cache.Store(2, second, new PersianProofreader.Core.Analysis.TextIssue[0]);

            WordPageAnalysisResult result;
            Assert.IsTrue(cache.TryGet(1, new WordTextSnapshot("صفحه اول", 0), out result));
            Assert.AreEqual(1, result.PageNumber);
            Assert.IsTrue(cache.TryGet(2, new WordTextSnapshot("صفحه دوم", 120), out result));
            Assert.AreEqual(2, result.PageNumber);
            Assert.AreEqual(2, cache.Count);
        }

        [TestMethod]
        public void ChangedPageInvalidatesOnlyItsOwnCachedResult()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(1, new WordTextSnapshot("صفحه اول", 0),
                new PersianProofreader.Core.Analysis.TextIssue[0]);
            cache.Store(2, new WordTextSnapshot("صفحه دوم", 100),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            WordPageAnalysisResult result;
            Assert.IsFalse(cache.TryGet(2, new WordTextSnapshot("متن تغییرکرده", 100), out result));
            Assert.IsNull(result);
            Assert.IsTrue(cache.TryGet(1, new WordTextSnapshot("صفحه اول", 0), out result));
            Assert.AreEqual(1, cache.Count);
        }

        [TestMethod]
        public void SameLengthTextChangeInvalidatesCachedPageFingerprint()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(1, new WordTextSnapshot("متن دوم", 40),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            WordPageAnalysisResult result;
            Assert.IsFalse(cache.TryGet(1, new WordTextSnapshot("متن سوم", 40), out result));
            Assert.IsNull(result);
            Assert.AreEqual(0, cache.Count);
        }

        [TestMethod]
        public void FingerprintDistinguishesUnpairedUtf16Surrogates()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(1, new WordTextSnapshot("\uD800", 0),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            WordPageAnalysisResult result;
            Assert.IsFalse(cache.TryGet(1, new WordTextSnapshot("\uD801", 0), out result));
            Assert.IsNull(result);
        }

        [TestMethod]
        public void RepaginationInvalidatesPageWhenItsAbsoluteRangeMoves()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(3, new WordTextSnapshot("متن صفحه", 300),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            WordPageAnalysisResult result;
            Assert.IsFalse(cache.TryGet(3, new WordTextSnapshot("متن صفحه", 340), out result));
            Assert.AreEqual(0, cache.Count);
        }

        [TestMethod]
        public void SwitchingDocumentsClearsEveryCachedPage()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(1, new WordTextSnapshot("A", 0),
                new PersianProofreader.Core.Analysis.TextIssue[0]);
            cache.Store(2, new WordTextSnapshot("B", 10),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            cache.BeginDocument("doc-B");

            Assert.AreEqual(0, cache.Count);
            Assert.AreEqual("doc-B", cache.DocumentIdentity);
        }

        [TestMethod]
        public void InvalidPageNumbersAndMissingDocumentIdentityAreRejected()
        {
            var cache = new WordPageAnalysisCache();
            Assert.ThrowsException<ArgumentException>(() => cache.BeginDocument(" "));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                cache.Store(0, new WordTextSnapshot("x", 0),
                    new PersianProofreader.Core.Analysis.TextIssue[0]));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() =>
                cache.Invalidate(0));
        }

        [TestMethod]
        public void CachedPageNumbersAreSortedAndReadOnly()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            cache.Store(3, new WordTextSnapshot("C", 30),
                new PersianProofreader.Core.Analysis.TextIssue[0]);
            cache.Store(1, new WordTextSnapshot("A", 0),
                new PersianProofreader.Core.Analysis.TextIssue[0]);

            CollectionAssert.AreEqual(new[] { 1, 3 }, new System.Collections.Generic.List<int>(cache.CachedPageNumbers));
        }
        [TestMethod]
        public void ExplicitInvalidationPreservesOtherPagesAndDocumentIdentity()
        {
            var cache = new WordPageAnalysisCache();
            cache.BeginDocument("doc-A");
            var first = new WordTextSnapshot("صفحه اول", 0);
            var second = new WordTextSnapshot("صفحه دوم", 100);
            cache.Store(1, first, new PersianProofreader.Core.Analysis.TextIssue[0]);
            cache.Store(2, second, new PersianProofreader.Core.Analysis.TextIssue[0]);

            cache.Invalidate(2);

            WordPageAnalysisResult result;
            Assert.IsFalse(cache.TryGet(2, second, out result));
            Assert.IsNull(result);
            Assert.IsTrue(cache.TryGet(1, first, out result));
            Assert.AreEqual("doc-A", cache.DocumentIdentity);
            Assert.AreEqual(1, cache.Count);
        }

    }
}
