using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PersianProofreader.Core.Analysis;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>Read-only Persian issue browser. It never writes to the Word document.</summary>
    public sealed class ProofreaderTaskPaneControl : UserControl
    {
        private readonly Word.Application _word;
        private readonly Func<WordDocumentBridge> _bridgeFactory;
        private WordDocumentBridge _bridge;
        private readonly Button _analyzeButton;
        private readonly Button _analyzeSelectionButton;
        private readonly Label _status;
        private readonly ListBox _issues;
        private readonly TextBox _details;
        private CancellationTokenSource _cancellation;
        private WordTextSnapshot _snapshot;
        private string _snapshotDocumentFullName;
        private IReadOnlyList<TextIssue> _currentIssues = new TextIssue[0];

        public ProofreaderTaskPaneControl(Word.Application word, Func<WordDocumentBridge> bridgeFactory)
        {
            _word = word ?? throw new ArgumentNullException(nameof(word));
            _bridgeFactory = bridgeFactory ?? throw new ArgumentNullException(nameof(bridgeFactory));
            RightToLeft = RightToLeft.Yes;
            BackColor = Color.White;
            Font = new Font("Tahoma", 9F);

            _analyzeButton = new Button { Text = "بررسی سند", Dock = DockStyle.Top, Height = 38 };
            _analyzeSelectionButton = new Button { Text = "بررسی متن انتخاب‌شده", Dock = DockStyle.Top, Height = 34 };
            _status = new Label { Text = "برای شروع، سند را بررسی کنید.", Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleRight };
            _issues = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
            _details = new TextBox { Dock = DockStyle.Bottom, Height = 145, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, RightToLeft = RightToLeft.Yes };
            Controls.Add(_issues);
            Controls.Add(_details);
            Controls.Add(_status);
            Controls.Add(_analyzeButton);
            Controls.Add(_analyzeSelectionButton);
            _analyzeButton.Click += AnalyzeButton_Click;
            _analyzeSelectionButton.Click += AnalyzeSelectionButton_Click;
            _issues.SelectedIndexChanged += Issues_SelectedIndexChanged;
            Disposed += (s, e) =>
            {
                CancelAnalysis();
            };
        }

        private async void AnalyzeButton_Click(object sender, EventArgs e)
        {
            await AnalyzeAsync(false);
        }

        private async void AnalyzeSelectionButton_Click(object sender, EventArgs e)
        {
            await AnalyzeAsync(true);
        }

        private async Task AnalyzeAsync(bool selectionOnly)
        {
            if (_cancellation != null)
            {
                CancelAnalysis();
                return;
            }

            Word.Selection selection = null;
            Word.Range sourceRange = null;
            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }

                // Capture only on Word's UI/STA thread. The worker receives plain text only.
                if (selectionOnly)
                {
                    selection = _word.Selection;
                    sourceRange = selection.Range;
                    if (sourceRange.Start == sourceRange.End)
                    {
                        _status.Text = "ابتدا بخشی از متن را در Word انتخاب کنید.";
                        return;
                    }
                }
                else
                {
                    sourceRange = document.Content;
                }

                // Snapshot capture is deliberately independent of engine construction.
                // This keeps all COM access on Word's STA thread and allows dictionary
                // initialization to happen later, asynchronously, without blocking startup.
                _snapshot = new WordTextSnapshot(sourceRange.Text ?? string.Empty, sourceRange.Start);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(sourceRange);
                sourceRange = null;
                if (selection != null)
                {
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(selection);
                    selection = null;
                }

                _snapshotDocumentFullName = document.FullName;
                System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
                document = null;
                _currentIssues = new TextIssue[0];
                _issues.Items.Clear();
                _details.Clear();
                _cancellation = new CancellationTokenSource();
                CancellationToken token = _cancellation.Token;
                _analyzeButton.Text = "توقف بررسی";
                _analyzeSelectionButton.Enabled = false;

                if (_bridge == null)
                {
                    _status.Text = "در حال بارگذاری موتور و واژه‌نامه آفلاین…";
                    _bridge = await Task.Run(_bridgeFactory);
                }

                if (IsDisposed || token.IsCancellationRequested) return;
                _status.Text = selectionOnly ? "در حال بررسی متن انتخاب‌شده…" : "در حال بررسی متن سند…";

                AnalysisResult result = await _bridge.AnalyzeAsync(_snapshot, new AnalysisOptions
                {
                    MaximumIssues = 5000,
                    ContextLength = 55,
                    MaxSuggestionsPerIssue = 5,
                    ContinueOnAnalyzerError = true
                }, token);

                if (IsDisposed) return;
                if (token.IsCancellationRequested || result.IsCancelled)
                {
                    _status.Text = "بررسی متوقف شد.";
                    return;
                }
                _currentIssues = result.Issues;
                foreach (TextIssue issue in _currentIssues)
                    _issues.Items.Add(new IssueListItem(issue));

                string suffix = result.AnalyzerErrors.Count == 0
                    ? string.Empty
                    : " | خطای تحلیل‌گر: " + result.AnalyzerErrors.Count;
                _status.Text = string.Format("تعداد ایرادها: {0} | زمان: {1:N0} ms{2}",
                    result.Issues.Count, result.ElapsedMilliseconds, suffix);
                if (result.Issues.Count == 0) _details.Text = "موردی پیدا نشد.";
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) _status.Text = "بررسی متوقف شد.";
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "بررسی انجام نشد: " + ex.Message;
            }
            finally
            {
                if (sourceRange != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(sourceRange);
                if (selection != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(selection);
                if (document != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
                if (_cancellation != null)
                {
                    _cancellation.Dispose();
                    _cancellation = null;
                }
                if (!IsDisposed)
                {
                    _analyzeButton.Text = "بررسی دوباره";
                    _analyzeSelectionButton.Enabled = true;
                }
            }
        }

        private void Issues_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = _issues.SelectedItem as IssueListItem;
            if (item == null || _snapshot == null || _bridge == null) return;
            TextIssue issue = item.Issue;
            _details.Text = string.Format(
                "قاعده: {0}\r\nدسته: {1} | شدت: {2}\r\nمتن: «{3}»\r\nتوضیح: {4}\r\nپیشنهادها:\r\n{5}",
                issue.RuleId, issue.Category, issue.Severity, issue.OriginalText,
                issue.Explanation ?? issue.Message ?? string.Empty,
                string.Join("\r\n", (issue.Suggestions ?? new PersianProofreader.Core.Analysis.CorrectionSuggestion[0])
                    .Select(x => "• " + x.Replacement + (string.IsNullOrWhiteSpace(x.Description) ? "" : " — " + x.Description))));

            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document))
                {
                    _status.Text = "سند از زمان بررسی تغییر کرده یا سند دیگری فعال است؛ دوباره بررسی کنید.";
                    return;
                }
                Word.Range range;
                if (!TryGetCurrentIssueRange(document, _snapshot, issue, out range))
                {
                    _status.Text = "متن سند پس از بررسی تغییر کرده؛ دوباره بررسی کنید.";
                    return;
                }
                try { range.Select(); }
                finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(range); }
            }
            catch (Exception ex)
            {
                _status.Text = "انتخاب محل ایراد ممکن نشد: " + ex.Message;
            }
            finally
            {
                if (document != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private bool TryGetCurrentIssueRange(Word.Document document, WordTextSnapshot snapshot,
            TextIssue issue, out Word.Range currentRange)
        {
            currentRange = null;
            if (document == null || snapshot == null || issue == null)
                return false;
            if (!issue.IsValidFor(snapshot.Text))
                return false;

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
                System.Runtime.InteropServices.Marshal.ReleaseComObject(candidate);
                throw;
            }

            if (!string.Equals(currentText, issue.OriginalText, StringComparison.Ordinal))
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(candidate);
                return false;
            }

            currentRange = candidate;
            return true;
        }

        private bool IsSnapshotCurrent(Word.Document document)
        {
            // Do not retain a Word.Document RCW across scans: Word owns the COM lifetime.
            // Matching the full path plus the exact captured range text is sufficient to
            // reject a different or edited active document without leaking a COM reference.
            if (!string.Equals(document.FullName, _snapshotDocumentFullName, StringComparison.Ordinal))
                return false;

            object start = _snapshot.WordStart;
            object end = _snapshot.WordEnd;
            Word.Range liveRange = document.Range(ref start, ref end);
            try
            {
                return string.Equals(liveRange.Text ?? string.Empty, _snapshot.Text, StringComparison.Ordinal);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ReleaseComObject(liveRange);
            }
        }

        private void CancelAnalysis()
        {
            if (_cancellation != null) _cancellation.Cancel();
        }

        private sealed class IssueListItem
        {
            public TextIssue Issue { get; private set; }
            public IssueListItem(TextIssue issue) { Issue = issue; }
            public override string ToString()
            {
                return string.Format("{0}  |  {1}", Issue.Severity, Issue.OriginalText.Replace("\r", " ").Replace("\n", " "));
            }
        }
    }
}
