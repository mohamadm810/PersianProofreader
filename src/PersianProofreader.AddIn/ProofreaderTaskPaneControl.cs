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
    /// <summary>Persian proofreading pane. Document edits happen only after explicit user actions.</summary>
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
        private readonly ListBox _suggestions;
        private readonly Button _applyButton;
        private readonly Button _applyRuleButton;
        private readonly Button _paragraphCheckButton;
        private readonly Button _paragraphFixButton;
        private readonly Button _addToDictionaryButton;
        private const float StandardFirstLineIndentPoints = 28.3465f;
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
            _details = new TextBox { Dock = DockStyle.Bottom, Height = 125, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, RightToLeft = RightToLeft.Yes, BorderStyle = BorderStyle.FixedSingle };
            _suggestions = new ListBox { Dock = DockStyle.Bottom, Height = 82, IntegralHeight = false, RightToLeft = RightToLeft.Yes, HorizontalScrollbar = true };
            _applyButton = new Button { Text = "اعمال پیشنهاد انتخاب‌شده", Dock = DockStyle.Bottom, Height = 36, Enabled = false };
            _applyRuleButton = new Button { Text = "اصلاح همه موارد امن از همین نوع", Dock = DockStyle.Bottom, Height = 34, Enabled = false };
            _paragraphCheckButton = new Button { Text = "بررسی تورفتگی اول پاراگراف (۱ سانتی‌متر)", Dock = DockStyle.Top, Height = 30 };
            _paragraphFixButton = new Button { Text = "اصلاح تورفتگی پاراگراف‌ها", Dock = DockStyle.Top, Height = 30 };
            _addToDictionaryButton = new Button { Text = "افزودن واژه به واژه‌نامه شخصی", Dock = DockStyle.Bottom, Height = 34, Visible = false };
            Controls.Add(_issues);
            Controls.Add(_suggestions);
            Controls.Add(_applyRuleButton);
            Controls.Add(_applyButton);
            Controls.Add(_addToDictionaryButton);
            Controls.Add(_details);
            Controls.Add(_status);
            Controls.Add(_paragraphFixButton);
            Controls.Add(_paragraphCheckButton);
            Controls.Add(_analyzeButton);
            Controls.Add(_analyzeSelectionButton);
            _analyzeButton.Click += AnalyzeButton_Click;
            _analyzeSelectionButton.Click += AnalyzeSelectionButton_Click;
            _issues.SelectedIndexChanged += Issues_SelectedIndexChanged;
            _suggestions.SelectedIndexChanged += (s, e) => _applyButton.Enabled = _issues.SelectedItem != null && _suggestions.SelectedItem != null;
            _applyButton.Click += ApplySuggestion_Click;
            _applyRuleButton.Click += ApplyRuleSuggestions_Click;
            _paragraphCheckButton.Click += CheckParagraphIndent_Click;
            _paragraphFixButton.Click += FixParagraphIndent_Click;
            _addToDictionaryButton.Click += AddToPersonalDictionary_Click;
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
                _suggestions.Items.Clear();
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;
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
                "نوع ایراد: {0}\r\nمتن فعلی: «{1}»\r\nچرا ایراد است؟ {2}\r\nشناسه فنی: {3}",
                FriendlyRuleName(issue.RuleId, issue.Message), issue.OriginalText,
                issue.Explanation ?? issue.Message ?? "برای این مورد توضیح بیشتری ثبت نشده است.", issue.RuleId);
            _suggestions.Items.Clear();
            foreach (var suggestion in issue.Suggestions ?? new PersianProofreader.Core.Analysis.CorrectionSuggestion[0])
                _suggestions.Items.Add(new SuggestionListItem(suggestion));
            if (_suggestions.Items.Count > 0) _suggestions.SelectedIndex = 0;
            _applyButton.Enabled = _suggestions.Items.Count > 0;
            _applyRuleButton.Enabled = issue.CanAutoReplace && _currentIssues.Any(x =>
                x.RuleId == issue.RuleId && x.CanAutoReplace && x.HasSuggestions &&
                x.Confidence >= IssueConfidence.ProbableError);
            _addToDictionaryButton.Visible = issue.Category == IssueCategory.Spelling;
            _addToDictionaryButton.Enabled = issue.Category == IssueCategory.Spelling;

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


        private void ApplySuggestion_Click(object sender, EventArgs e)
        {
            var issueItem = _issues.SelectedItem as IssueListItem;
            var suggestionItem = _suggestions.SelectedItem as SuggestionListItem;
            if (issueItem == null || suggestionItem == null || _snapshot == null) return;
            Word.Document document = null;
            Word.Range range = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document))
                {
                    _status.Text = "متن سند پس از بررسی تغییر کرده است؛ ابتدا دوباره بررسی کنید.";
                    return;
                }
                if (!TryGetCurrentIssueRange(document, _snapshot, issueItem.Issue, out range))
                {
                    _status.Text = "متن این ایراد دیگر با نسخه بررسی‌شده یکسان نیست؛ دوباره بررسی کنید.";
                    return;
                }
                // Replacement is performed only after an explicit click and live-range validation.
                range.Text = suggestionItem.Suggestion.Replacement ?? string.Empty;
                _snapshot = null;
                _currentIssues = new TextIssue[0];
                _issues.Items.Clear();
                _suggestions.Items.Clear();
                _details.Text = string.Empty;
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;
                _status.Text = "اصلاح اعمال شد. برای به‌روزرسانی فهرست، سند را دوباره بررسی کنید.";
            }
            catch (Exception ex) { _status.Text = "اعمال اصلاح انجام نشد: " + ex.Message; }
            finally
            {
                if (range != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(range);
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private static string FriendlyRuleName(string ruleId, string fallback)
        {
            switch (ruleId ?? string.Empty)
            {
                case "ZWNJ-MISSING-PLURAL-HA": return "نیم‌فاصله در پسوند «ها» رعایت نشده است";
                case "ZWNJ-MISSING-PLURAL-HAYE": return "نیم‌فاصله در پسوند «های» رعایت نشده است";
                case "ZWNJ-MISSING-MI-PREFIX": return "نیم‌فاصله پس از پیشوند «می» لازم است";
                case "ZWNJ-MISSING-NEMI-PREFIX": return "نیم‌فاصله پس از پیشوند «نمی» لازم است";
                case "ZWNJ-MISSING-SUFFIX-TAR": return "نیم‌فاصله پیش از پسوند «تر» لازم است";
                case "ZWNJ-MISSING-SUFFIX-TARIN": return "نیم‌فاصله پیش از پسوند «ترین» لازم است";
                case "NUM-LATIN-DIGITS-IN-PERSIAN": return "رقم لاتین در متن فارسی";
                case "NUM-ARABIC-DIGITS-IN-PERSIAN": return "رقم عربی به‌جای رقم فارسی";
                case "NUM-MIXED-DIGITS": return "ترکیب چند نوع رقم در یک عدد";
                case "SPELL-UNKNOWN-WORD": return "واژه در واژه‌نامه نیست؛ نیازمند بررسی بافت";
                case "NUM-DECIMAL-SEPARATOR": return "نشانه اعشار ناهماهنگ";
                default: return string.IsNullOrWhiteSpace(fallback) ? "ایراد نگارشی" : fallback;
            }
        }



        private void AddToPersonalDictionary_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || selected.Issue.Category != IssueCategory.Spelling) return;

            Word.Document document = null;
            Word.Range range = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || _snapshot == null || !IsSnapshotCurrent(document) ||
                    !TryGetCurrentIssueRange(document, _snapshot, selected.Issue, out range))
                {
                    _status.Text = "سند پس از بررسی تغییر کرده است؛ ابتدا دوباره بررسی کنید.";
                    return;
                }

                string path = PersianProofreader.Core.Spelling.ApplicationPaths.PersonalVocabularyPath;
                var vocabulary = PersianProofreader.Core.Spelling.PersonalVocabulary.Load(path);
                bool added = vocabulary.Add(selected.Issue.OriginalText);
                if (added) vocabulary.Save(path);

                _bridge = null; // Rebuild the analyser with the updated personal dictionary.
                _snapshot = null;
                _currentIssues = new TextIssue[0];
                _issues.Items.Clear();
                _suggestions.Items.Clear();
                _details.Clear();
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;
                _addToDictionaryButton.Visible = false;
                _status.Text = added
                    ? "واژه «" + selected.Issue.OriginalText + "» به واژه‌نامه شخصی افزوده شد؛ دوباره بررسی کنید."
                    : "این واژه از قبل در واژه‌نامه شخصی ثبت شده است.";
            }
            catch (Exception ex)
            {
                _status.Text = "ذخیره واژه انجام نشد: " + ex.Message;
            }
            finally
            {
                if (range != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(range);
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private void ApplyRuleSuggestions_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || _snapshot == null || _currentIssues == null) return;

            var candidates = _currentIssues
                .Where(issue => issue.RuleId == selected.Issue.RuleId &&
                    issue.CanAutoReplace && issue.Confidence >= IssueConfidence.ProbableError &&
                    issue.HasSuggestions && issue.IsValidFor(_snapshot.Text))
                .Select(issue => new BatchCandidate(issue,
                    issue.Suggestions.OrderByDescending(item => item.Score).First()))
                .Where(item => !string.Equals(item.Issue.OriginalText,
                    item.Suggestion.Replacement ?? string.Empty, StringComparison.Ordinal))
                .OrderBy(item => item.Issue.StartOffset)
                .ThenByDescending(item => item.Issue.Length)
                .ToList();

            // Overlapping detections must never be edited in the same batch.
            var safe = new List<BatchCandidate>();
            foreach (BatchCandidate candidate in candidates)
            {
                if (safe.Count > 0)
                {
                    TextIssue previous = safe[safe.Count - 1].Issue;
                    if (candidate.Issue.StartOffset < previous.StartOffset + previous.Length ||
                        candidate.Issue.StartOffset == previous.StartOffset)
                        continue;
                }
                safe.Add(candidate);
            }

            if (safe.Count == 0)
            {
                _status.Text = "برای این قاعده مورد امنی جهت اصلاح گروهی وجود ندارد.";
                return;
            }

            var preview = new System.Text.StringBuilder();
            preview.AppendLine("فقط موارد همین قاعده و فقط پیشنهادهای امن اعمال می‌شوند.");
            preview.AppendLine("تعداد تغییرها: " + safe.Count);
            preview.AppendLine();
            foreach (BatchCandidate candidate in safe.Take(12))
            {
                preview.AppendLine("«" + candidate.Issue.OriginalText + "»  ←  «" +
                    (candidate.Suggestion.Replacement ?? string.Empty) + "»");
            }
            if (safe.Count > 12) preview.AppendLine("و " + (safe.Count - 12) + " مورد دیگر…");
            preview.AppendLine();
            preview.Append("پیش از تغییر، کل متن سند دوباره اعتبارسنجی می‌شود. ادامه می‌دهید؟");

            if (MessageBox.Show(preview.ToString(), "پیش‌نمایش اصلاح گروهی",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            Word.Document document = null;
            int applied = 0;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document))
                {
                    _status.Text = "سند پس از بررسی تغییر کرده است؛ برای اصلاح گروهی دوباره بررسی کنید.";
                    return;
                }

                // Apply from the end of the document toward the beginning so earlier
                // Word character offsets remain valid after each replacement.
                foreach (BatchCandidate candidate in safe.OrderByDescending(x => x.Issue.StartOffset))
                {
                    object start = _snapshot.GetAbsoluteStart(candidate.Issue);
                    object end = _snapshot.GetAbsoluteEnd(candidate.Issue);
                    Word.Range range = document.Range(ref start, ref end);
                    try
                    {
                        if (!string.Equals(range.Text ?? string.Empty,
                            candidate.Issue.OriginalText, StringComparison.Ordinal))
                            throw new InvalidOperationException("یکی از بخش‌های متن تغییر کرده است؛ عملیات متوقف شد.");
                        range.Text = candidate.Suggestion.Replacement ?? string.Empty;
                        applied++;
                    }
                    finally
                    {
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(range);
                    }
                }
            }
            catch (Exception ex)
            {
                _status.Text = "اصلاح گروهی پس از " + applied + " تغییر متوقف شد: " + ex.Message;
            }
            finally
            {
                if (document != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }

            if (applied > 0)
            {
                _snapshot = null;
                _currentIssues = new TextIssue[0];
                _issues.Items.Clear();
                _suggestions.Items.Clear();
                _details.Clear();
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;
                if (applied == safe.Count)
                    _status.Text = "اصلاح گروهی کامل شد: " + applied + " مورد. برای بررسی مجدد سند، دکمه بررسی را بزنید.";
            }
        }

        private void CheckParagraphIndent_Click(object sender, EventArgs e)
        {
            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }
                int scanned;
                int needsFix = ProcessParagraphIndentation(document, false, out scanned);
                _status.Text = "تورفتگی سطر اول: " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف غیرخالی با مقدار ۱ سانتی‌متر فاصله دارد.";
            }
            catch (Exception ex) { _status.Text = "بررسی تورفتگی انجام نشد: " + ex.Message; }
            finally
            {
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private void FixParagraphIndent_Click(object sender, EventArgs e)
        {
            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }
                int scanned;
                int needsFix = ProcessParagraphIndentation(document, false, out scanned);
                if (needsFix == 0)
                {
                    _status.Text = "تمام پاراگراف‌های غیرخالی تورفتگی سطر اول یک سانتی‌متری دارند.";
                    return;
                }

                string prompt = "برای " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف غیرخالی، تورفتگی سطر اول روی ۱ سانتی‌متر تنظیم شود؟" +
                    Environment.NewLine + Environment.NewLine +
                    "این کار قالب‌بندی پاراگراف‌ها را تغییر می‌دهد، نه متن آن‌ها.";
                if (MessageBox.Show(prompt, "تأیید اصلاح تورفتگی",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                int changed = ProcessParagraphIndentation(document, true, out scanned);
                _status.Text = "تورفتگی سطر اول " + changed + " پاراگراف روی ۱ سانتی‌متر تنظیم شد.";
            }
            catch (Exception ex) { _status.Text = "اصلاح تورفتگی انجام نشد: " + ex.Message; }
            finally
            {
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private static int ProcessParagraphIndentation(Word.Document document, bool apply, out int scanned)
        {
            scanned = 0;
            int changed = 0;
            Word.Paragraphs paragraphs = null;
            try
            {
                paragraphs = document.Paragraphs;
                for (int i = 1; i <= paragraphs.Count; i++)
                {
                    Word.Paragraph paragraph = null;
                    Word.Range range = null;
                    Word.ParagraphFormat format = null;
                    try
                    {
                        paragraph = paragraphs[i];
                        range = paragraph.Range;
                        string paragraphText = (range.Text ?? string.Empty).Trim('\r', '\n', '\a', ' ', '\t');
                        if (paragraphText.Length == 0) continue;
                        scanned++;
                        format = range.ParagraphFormat;
                        if (Math.Abs(format.FirstLineIndent - StandardFirstLineIndentPoints) <= 0.75f)
                            continue;
                        changed++;
                        if (apply) format.FirstLineIndent = StandardFirstLineIndentPoints;
                    }
                    finally
                    {
                        if (format != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(format);
                        if (range != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(range);
                        if (paragraph != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(paragraph);
                    }
                }
            }
            finally
            {
                if (paragraphs != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(paragraphs);
            }
            return changed;
        }

        private sealed class BatchCandidate
        {
            public TextIssue Issue { get; private set; }
            public CorrectionSuggestion Suggestion { get; private set; }
            public BatchCandidate(TextIssue issue, CorrectionSuggestion suggestion)
            {
                Issue = issue;
                Suggestion = suggestion;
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
                return string.Format("{0}  |  {1}", FriendlyRuleName(Issue.RuleId, Issue.Message),
                    Issue.OriginalText.Replace("\r", " ").Replace("\n", " "));
            }
        }

        private sealed class SuggestionListItem
        {
            public CorrectionSuggestion Suggestion { get; private set; }
            public SuggestionListItem(CorrectionSuggestion suggestion) { Suggestion = suggestion; }
            public override string ToString()
            {
                return (Suggestion.Replacement ?? string.Empty) +
                    (string.IsNullOrWhiteSpace(Suggestion.Description) ? string.Empty : "  —  " + Suggestion.Description);
            }
        }
    }
}
