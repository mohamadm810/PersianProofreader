using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PersianProofreader.Core.Analysis;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Thin Word boundary. All COM access is synchronous and must be called on
    /// Word's main STA thread. Core analysis receives only an immutable string snapshot.
    /// </summary>
    public sealed class WordDocumentBridge
    {
        private readonly AnalysisEngine _engine;

        public WordDocumentBridge(AnalysisEngine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        }

        public WordTextSnapshot Capture(Word.Range range)
        {
            if (range == null) throw new ArgumentNullException(nameof(range));
            // Read COM properties before returning. Never pass a Word RCW to a worker thread.
            int start = range.Start;
            string text = range.Text ?? string.Empty;
            return new WordTextSnapshot(text, start);
        }

        public AnalysisResult Analyze(WordTextSnapshot snapshot, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            return _engine.Analyze(snapshot.Text, options, cancellationToken);
        }

        /// <summary>
        /// Runs analysis away from Word's STA thread. Only the immutable snapshot crosses
        /// the thread boundary; no Office COM object is captured or accessed by the task.
        /// </summary>
        public Task<AnalysisResult> AnalyzeAsync(WordTextSnapshot snapshot, AnalysisOptions options,
            CancellationToken cancellationToken)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            return Task.Run(() => _engine.Analyze(snapshot.Text, options, cancellationToken));
        }

        /// <summary>
        /// Re-resolves an issue against the live document. A changed or shifted source
        /// range is rejected so the UI cannot act on stale analysis results.
        /// Caller owns the returned COM Range and must release it when appropriate.
        /// This method never changes document text.
        /// </summary>
        public bool TryGetCurrentIssueRange(Word.Document document, WordTextSnapshot snapshot,
            TextIssue issue, out Word.Range currentRange)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (issue == null) throw new ArgumentNullException(nameof(issue));
            currentRange = null;

            if (!issue.IsValidFor(snapshot.Text)) return false;

            object start = snapshot.GetAbsoluteStart(issue);
            object end = snapshot.GetAbsoluteEnd(issue);
            Word.Range candidate = document.Range(ref start, ref end);
            string currentText;
            try
            {
                currentText = candidate.Text ?? string.Empty;
            }
            catch
            {
                Marshal.ReleaseComObject(candidate);
                throw;
            }

            if (!string.Equals(currentText, issue.OriginalText, StringComparison.Ordinal))
            {
                Marshal.ReleaseComObject(candidate);
                return false;
            }

            currentRange = candidate;
            return true;
        }
    }
}
