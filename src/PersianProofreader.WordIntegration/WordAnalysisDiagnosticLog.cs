using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Privacy-preserving diagnostics for Word snapshot and range failures.
    /// Never records document text, document paths, exception messages or stack traces.
    /// </summary>
    public static class WordAnalysisDiagnosticLog
    {
        private static readonly object SyncRoot = new object();

        public static void Write(string eventCode, int rangeStart, int rangeEnd,
            int textLength, Exception exception = null)
        {
            string record = FormatRecord(DateTimeOffset.UtcNow, eventCode, rangeStart,
                rangeEnd, textLength, exception);
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Nevisa", "logs");
            string path = Path.Combine(directory,
                "word-analysis-" + DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");

            try
            {
                lock (SyncRoot)
                {
                    Directory.CreateDirectory(directory);
                    File.AppendAllText(path, record + Environment.NewLine, new UTF8Encoding(false));
                }
            }
            catch
            {
                // Diagnostics must never interrupt Word editing or proofreading.
            }
        }

        public static string FormatRecord(DateTimeOffset timestamp, string eventCode,
            int rangeStart, int rangeEnd, int textLength, Exception exception = null)
        {
            string safeCode = Sanitize(eventCode);
            string exceptionType = exception == null ? string.Empty :
                Sanitize(exception.GetType().FullName);
            string hresult = exception == null ? string.Empty :
                exception.HResult.ToString("X8", CultureInfo.InvariantCulture);

            return string.Join("\t", new[]
            {
                timestamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                safeCode,
                rangeStart.ToString(CultureInfo.InvariantCulture),
                rangeEnd.ToString(CultureInfo.InvariantCulture),
                textLength.ToString(CultureInfo.InvariantCulture),
                exceptionType,
                hresult
            });
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var output = new StringBuilder(value.Length);
            foreach (char c in value)
                output.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.' ? c : '_');
            return output.ToString();
        }
    }
}