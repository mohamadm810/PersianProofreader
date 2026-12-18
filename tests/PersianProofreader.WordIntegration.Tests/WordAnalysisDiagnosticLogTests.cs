using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public sealed class WordAnalysisDiagnosticLogTests
    {
        [TestMethod]
        public void DiagnosticRecordContainsOnlyMetadataAndExceptionType()
        {
            const string privateDocumentText = "CONFIDENTIAL_DOCUMENT_TEXT";
            var exception = new InvalidOperationException(privateDocumentText);
            var timestamp = new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);

            string record = WordAnalysisDiagnosticLog.FormatRecord(timestamp,
                "range read failed", 120, 180, 60, exception);

            StringAssert.Contains(record, "range_read_failed");
            StringAssert.Contains(record, "120\t180\t60");
            StringAssert.Contains(record, typeof(InvalidOperationException).FullName);
            Assert.IsFalse(record.Contains(privateDocumentText),
                "Exception messages may contain document text and must never be logged.");
            Assert.AreEqual(7, record.Split('\t').Length);
        }

        [TestMethod]
        public void DiagnosticRecordDoesNotRequireAnException()
        {
            var timestamp = new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);

            string record = WordAnalysisDiagnosticLog.FormatRecord(timestamp,
                "snapshot stale", 10, 25, 15);

            StringAssert.Contains(record, "snapshot_stale");
            StringAssert.Contains(record, "10\t25\t15");
            Assert.AreEqual(7, record.Split('\t').Length);
        }
    }
}