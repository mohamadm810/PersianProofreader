using System;
using System.Threading;
using System.Threading.Tasks;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Runs analysis against immutable Word text snapshots. This assembly has no Office
    /// COM dependency; the VSTO host owns all COM capture and live-range resolution.
    /// </summary>
    public sealed class WordDocumentBridge
    {
        private readonly AnalysisEngine _engine;

        public WordDocumentBridge(AnalysisEngine engine)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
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
    }
}
