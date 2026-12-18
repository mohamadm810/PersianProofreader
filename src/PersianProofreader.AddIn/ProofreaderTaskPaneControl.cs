using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Advanced;
using PersianProofreader.WordIntegration;
using PersianProofreader.Rules;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>Persian proofreading pane. Document edits happen only after explicit user actions.</summary>
    public sealed class ProofreaderTaskPaneControl : UserControl
    {
        private readonly Word.Application _word;
        private readonly Func<WordDocumentBridge> _bridgeFactory;
        private WordDocumentBridge _bridge;
        private Task<WordDocumentBridge> _bridgeInitializationTask;
        private int _bridgeGeneration;
        private LocalLearningStore _learningStore;
        private TerminologyDictionary _terminologyDictionary;
        private readonly Button _terminologyButton;
        private readonly Button _settingsButton;
        private readonly Button _personalDictionaryButton;
        private ProofreaderPreferences _preferences;
        private string _colorTheme = "Light";
        private readonly Button _analyzeButton;
        private readonly Button _analyzeSelectionButton;
        private readonly Label _status;
        private readonly ProgressBar _captureProgress;
        private readonly ListBox _issues;
        private readonly TextBox _details;
        private readonly ListBox _suggestions;
        private readonly Button _applyButton;
        private readonly Button _applyRuleButton;
        private readonly Button _paragraphCheckButton;
        private readonly Button _paragraphFixButton;
        private readonly Button _addToDictionaryButton;
        private readonly Button _ignoreIssueButton;
        private readonly Button _ignoreRulePhraseButton;
        private TableLayoutPanel _layout;
        private ComboBox _categoryFilter;
        private Label _issueCount;
        private Label _suggestionHeading;
        private const float StandardFirstLineIndentPoints = 28.3465f;
        private CancellationTokenSource _cancellation;
        private WordTextSnapshot _snapshot;
        private string _snapshotDocumentFullName;
        private string _snapshotDocumentText;
        private int _snapshotDocumentStart;
        private IReadOnlyList<TextIssue> _currentIssues = new TextIssue[0];
        private readonly HashSet<string> _ignoredIssueKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly RulePhraseIgnoreStore _ignoredRulePhraseStore;
        private string _ignoredDocumentFullName;
        private readonly Word.ApplicationEvents4_Event _wordEvents;
        private readonly System.Windows.Forms.Timer _incrementalTimer;
        private CancellationTokenSource _incrementalCancellation;
        private int _incrementalRevision;
        private bool _autoAnalysisEnabled;
        private bool _refreshingAfterEdit;
        private bool _snapshotCaptureInProgress;
        private CancellationTokenSource _mutationRefreshCancellation;
        private WordTextSnapshot _mutationRefreshSnapshot;
        private string _mutationRefreshDocumentName;

        public ProofreaderTaskPaneControl(Word.Application word, Func<WordDocumentBridge> bridgeFactory)
        {
            _word = word ?? throw new ArgumentNullException(nameof(word));
            _bridgeFactory = bridgeFactory ?? throw new ArgumentNullException(nameof(bridgeFactory));
            _preferences = ProofreaderPreferences.Load();
            _ignoredRulePhraseStore = RulePhraseIgnoreStore.Load(System.IO.Path.Combine(
                PersianProofreader.Core.Spelling.ApplicationPaths.RootDirectory, "ignored-rule-phrases.tsv"));
            _wordEvents = (Word.ApplicationEvents4_Event)_word;
            _wordEvents.WindowSelectionChange += Word_WindowSelectionChange;
            _wordEvents.DocumentChange += Word_DocumentChange;
            _incrementalTimer = new System.Windows.Forms.Timer { Interval = 700 };
            _incrementalTimer.Tick += IncrementalTimer_Tick;
            RightToLeft = RightToLeft.Yes;
            BackColor = Color.White;
            Font = new Font("Tahoma", 9F);

            _analyzeButton = new Button { Text = "بررسی کامل سند", Height = 48, Enabled = true };
            _analyzeSelectionButton = new Button { Text = "بررسی متن انتخاب‌شده", Height = 48 };
            _status = new Label
            {
                Text = "برای شروع، سند را بررسی کنید.",
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.FromArgb(232, 241, 248),
                ForeColor = Color.FromArgb(44, 69, 92),
                Padding = new Padding(9, 0, 9, 0),
                AutoEllipsis = true
            };
            _captureProgress = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Height = 8,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous,
                Visible = false
            };
            _issues = new ListBox
            {
                IntegralHeight = false,
                HorizontalScrollbar = false,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(30, 45, 62),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 38,
                Font = new Font("Tahoma", 8.5F)
            };
            _details = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                RightToLeft = RightToLeft.Yes, BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(44, 58, 74),
                Font = new Font("Tahoma", 8.5F)
            };
            _suggestions = new ListBox
            {
                IntegralHeight = false, RightToLeft = RightToLeft.Yes,
                HorizontalScrollbar = false, BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White, Font = new Font("Tahoma", 8.5F),
                ItemHeight = 31
            };
            _applyButton = new Button { Text = "اعمال پیشنهاد انتخاب‌شده", Enabled = false };
            _applyRuleButton = new Button { Text = "اصلاح گروهی موارد قطعی و امن", Enabled = false };
            _paragraphCheckButton = new Button { Text = "بررسی تورفتگی ۱ سانتی‌متر" };
            _paragraphFixButton = new Button { Text = "تنظیم تورفتگی پاراگراف‌ها" };
            _addToDictionaryButton = new Button { Text = "افزودن واژه به واژه‌نامه شخصی", Visible = false };
            _ignoreIssueButton = new Button { Text = "نادیده گرفتن این مورد", Visible = false, Enabled = false };
            _ignoreRulePhraseButton = new Button { Text = "نادیده گرفتن این قاعده برای این عبارت", Visible = false, Enabled = false };
            _terminologyButton = new Button { Text = "مدیریت واژه‌نامه تخصصی" };
            _settingsButton = new Button { Text = "تنظیمات ویراستاری" };
            _personalDictionaryButton = new Button { Text = "مدیریت واژه‌نامه شخصی" };
            _categoryFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 132, Font = new Font("Tahoma", 8F) };
            _categoryFilter.Items.Add(new CategoryFilterItem(null, "همه دسته‌ها"));
            foreach (IssueCategory category in Enum.GetValues(typeof(IssueCategory)))
                _categoryFilter.Items.Add(new CategoryFilterItem(category, FriendlyCategoryName(category)));
            _categoryFilter.SelectedIndex = 0;
            _issueCount = new Label
            {
                Text = "۰ مورد",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(91, 108, 126),
                Font = new Font("Tahoma", 8F, FontStyle.Bold)
            };
            _suggestionHeading = new Label
            {
                Text = "پیشنهاد اصلاح",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(36, 54, 74),
                Font = new Font("Tahoma", 8.5F, FontStyle.Bold)
            };

            StyleButton(_analyzeButton, Color.FromArgb(14, 116, 144), Color.White);
            StyleButton(_analyzeSelectionButton, Color.FromArgb(225, 235, 243), Color.FromArgb(34, 57, 78));
            StyleButton(_paragraphCheckButton, Color.FromArgb(239, 244, 248), Color.FromArgb(44, 69, 92));
            StyleButton(_paragraphFixButton, Color.FromArgb(239, 244, 248), Color.FromArgb(44, 69, 92));
            StyleButton(_applyButton, Color.FromArgb(14, 116, 144), Color.White);
            StyleButton(_applyRuleButton, Color.FromArgb(37, 77, 117), Color.White);
            StyleButton(_addToDictionaryButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_ignoreIssueButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_ignoreRulePhraseButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_terminologyButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_settingsButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_personalDictionaryButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            _issues.DrawItem += Issues_DrawItem;
            LoadAppearancePreferences();
            BuildProfessionalLayout();
            ApplyVisualTheme();
            _analyzeButton.Click += AnalyzeButton_Click;
            _analyzeSelectionButton.Click += AnalyzeSelectionButton_Click;
            _issues.SelectedIndexChanged += Issues_SelectedIndexChanged;
            _suggestions.SelectedIndexChanged += (s, e) => _applyButton.Enabled = CanApplySelectedSuggestion();
            _categoryFilter.SelectedIndexChanged += (s, e) => RefreshIssueList(false);
            _applyButton.Click += ApplySuggestion_Click;
            _applyRuleButton.Click += ApplyRuleSuggestions_Click;
            _paragraphCheckButton.Click += CheckParagraphIndent_Click;
            _paragraphFixButton.Click += FixParagraphIndent_Click;
            _addToDictionaryButton.Click += AddToPersonalDictionary_Click;
            _ignoreIssueButton.Click += IgnoreSelectedIssue_Click;
            _ignoreRulePhraseButton.Click += IgnoreRuleForPhrase_Click;
            _terminologyButton.Click += TerminologyButton_Click;
            _settingsButton.Click += SettingsButton_Click;
            _personalDictionaryButton.Click += PersonalDictionaryButton_Click;
            Disposed += (s, e) =>
            {
                _incrementalTimer.Stop();
                _incrementalTimer.Tick -= IncrementalTimer_Tick;
                _incrementalTimer.Dispose();
                _wordEvents.WindowSelectionChange -= Word_WindowSelectionChange;
                _wordEvents.DocumentChange -= Word_DocumentChange;
                CancelAnalysis();
                if (_incrementalCancellation != null)
                {
                    // The running revision owns and disposes its source in its finally
                    // block. Detach it here so disposal cannot race its worker.
                    CancellationTokenSource pending = _incrementalCancellation;
                    _incrementalCancellation = null;
                    pending.Cancel();
                }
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

            _incrementalTimer.Stop();
            _autoAnalysisEnabled = false;
            _incrementalRevision++;
            if (_incrementalCancellation != null) _incrementalCancellation.Cancel();

            Word.Selection selection = null;
            Word.Range sourceRange = null;
            Word.Range fullDocumentRange = null;
            Word.Document document = null;
            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;
            _snapshotCaptureInProgress = true;
            _captureProgress.Value = 0;
            _captureProgress.Visible = true;
            _analyzeButton.Text = "توقف بررسی";
            _analyzeSelectionButton.Enabled = false;

            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }

                string activeDocumentFullName = document.FullName;
                int fullDocumentStart;
                int fullDocumentEnd;
                int analysisStart;
                string capturedAnalysisText = null;

                if (selectionOnly)
                {
                    selection = _word.Selection;
                    sourceRange = selection.Range;
                    analysisStart = sourceRange.Start;
                    if (analysisStart == sourceRange.End)
                    {
                        _status.Text = "ابتدا بخشی از متن را در Word انتخاب کنید.";
                        return;
                    }

                    capturedAnalysisText = sourceRange.Text ?? string.Empty;
                    fullDocumentRange = document.Content;
                }
                else
                {
                    fullDocumentRange = document.Content;
                    analysisStart = fullDocumentRange.Start;
                }

                fullDocumentStart = fullDocumentRange.Start;
                fullDocumentEnd = fullDocumentRange.End;

                SafeReleaseComObject(sourceRange);
                sourceRange = null;
                SafeReleaseComObject(selection);
                selection = null;
                SafeReleaseComObject(fullDocumentRange);
                fullDocumentRange = null;

                _status.Text = selectionOnly
                    ? "در حال دریافت متن سند برای بررسی انتخاب…"
                    : "در حال دریافت متن سند…";
                _status.Refresh();

                _snapshotDocumentText = await ReadWordTextInChunksAsync(document,
                    activeDocumentFullName, fullDocumentStart, fullDocumentEnd, token);
                int expectedDocumentLength = Math.Max(0, fullDocumentEnd - fullDocumentStart);
                if (_snapshotDocumentText.Length != expectedDocumentLength)
                    WordAnalysisDiagnosticLog.Write("document-range-length-mismatch",
                        fullDocumentStart, fullDocumentEnd, _snapshotDocumentText.Length);

                if (IsDisposed || token.IsCancellationRequested) return;
                if (!IsCaptureDocumentCurrent(document, activeDocumentFullName,
                    fullDocumentStart, fullDocumentEnd))
                    throw new OperationCanceledException(token);

                _snapshotDocumentStart = fullDocumentStart;
                _snapshotDocumentFullName = activeDocumentFullName;
                if (!selectionOnly)
                    capturedAnalysisText = _snapshotDocumentText;

                if (capturedAnalysisText == null)
                    capturedAnalysisText = string.Empty;
                _snapshot = new WordTextSnapshot(capturedAnalysisText, analysisStart);
                _snapshotCaptureInProgress = false;
                _captureProgress.Visible = false;

                if (!string.Equals(_ignoredDocumentFullName, activeDocumentFullName, StringComparison.Ordinal))
                {
                    _ignoredIssueKeys.Clear();
                    _ignoredDocumentFullName = activeDocumentFullName;
                }

                SafeReleaseComObject(document);
                document = null;
                _currentIssues = new TextIssue[0];
                _ignoreIssueButton.Visible = false;
                _ignoreRulePhraseButton.Visible = false;
                _ignoreRulePhraseButton.Enabled = false;
                _ignoreIssueButton.Enabled = false;
                _issues.Items.Clear();
                _details.Clear();
                _suggestions.Items.Clear();
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;

                if (_bridge == null)
                    _status.Text = "در حال بارگذاری موتور و واژه‌نامه آفلاین…";
                await EnsureBridgeAsync();

                if (IsDisposed || token.IsCancellationRequested) return;
                _status.Text = selectionOnly ? "در حال بررسی متن انتخاب‌شده…" : "در حال بررسی متن سند…";

                AnalysisResult result = await _bridge.AnalyzeAsync(_snapshot, CreateAnalysisOptions(), token);

                if (IsDisposed) return;
                if (token.IsCancellationRequested || result.IsCancelled)
                {
                    _status.Text = "بررسی متوقف شد.";
                    return;
                }

                Word.Document verifyDocument = null;
                try
                {
                    verifyDocument = _word.ActiveDocument;
                    if (!IsCaptureDocumentCurrent(verifyDocument, _snapshotDocumentFullName,
                        _snapshotDocumentStart, checked(_snapshotDocumentStart + _snapshotDocumentText.Length)))
                    {
                        WordAnalysisDiagnosticLog.Write("snapshot-stale-before-publish",
                            _snapshotDocumentStart,
                            checked(_snapshotDocumentStart + _snapshotDocumentText.Length),
                            _snapshotDocumentText == null ? 0 : _snapshotDocumentText.Length);
                        _status.Text = "سند یا متن هنگام بررسی تغییر کرده است؛ نتایج قدیمی نمایش داده نشد. دوباره بررسی کنید.";
                        return;
                    }
                }
                finally
                {
                    SafeReleaseComObject(verifyDocument);
                }

                ApplyLearningPreferences(result.Issues);
                _currentIssues = FilterIgnoredIssues(AddTerminologyIssues(_snapshot.Text, result.Issues)).ToList();
                RefreshIssueList(true);
                if (!selectionOnly)
                {
                    if (_preferences.AutomaticRecheck)
                    {
                        _autoAnalysisEnabled = true;
                        _incrementalTimer.Start();
                    }
                    else
                    {
                        _autoAnalysisEnabled = false;
                        _incrementalTimer.Stop();
                    }
                }

                string suffix = result.AnalyzerErrors.Count == 0
                    ? string.Empty
                    : " | تحلیل‌گرهای ناموفق: " + result.AnalyzerErrors.Count;
                _status.Text = string.Format("بررسی تمام شد • {0} مورد • {1:N0} میلی‌ثانیه{2}",
                    _currentIssues.Count, result.ElapsedMilliseconds, suffix);
                if (_currentIssues.Count == 0) _details.Text = "موردی پیدا نشد.";
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) _status.Text = "بررسی متوقف شد.";
            }
            catch (Exception ex)
            {
                WordAnalysisDiagnosticLog.Write("manual-analysis-failed",
                    _snapshot == null ? 0 : _snapshot.WordStart,
                    _snapshot == null ? 0 : _snapshot.WordEnd,
                    _snapshot == null || _snapshot.Text == null ? 0 : _snapshot.Text.Length, ex);
                if (!IsDisposed) _status.Text = "بررسی انجام نشد: " + ex.Message;
            }
            finally
            {
                _snapshotCaptureInProgress = false;
                _captureProgress.Visible = false;
                SafeReleaseComObject(sourceRange);
                SafeReleaseComObject(fullDocumentRange);
                SafeReleaseComObject(selection);
                SafeReleaseComObject(document);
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

        private async Task<string> ReadWordTextInChunksAsync(Word.Document document,
            string expectedDocumentName, int start, int end, CancellationToken token)
        {
            const int chunkSize = 32768;
            return await WordTextChunkReader.ReadAsync(start, end, chunkSize,
                (chunkStart, chunkEnd) =>
                {
                    token.ThrowIfCancellationRequested();
                    if (!IsCaptureDocumentCurrent(document, expectedDocumentName, start, end))
                        throw new OperationCanceledException(token);

                    object rangeStart = chunkStart;
                    object rangeEnd = chunkEnd;
                    Word.Range chunk = null;
                    try
                    {
                        chunk = document.Range(ref rangeStart, ref rangeEnd);
                        string chunkText = chunk.Text ?? string.Empty;
                        int rangeLength = Math.Max(0, chunk.End - chunk.Start);
                        if (chunkText.Length != rangeLength)
                            WordAnalysisDiagnosticLog.Write("word-range-text-length-mismatch",
                                chunk.Start, chunk.End, chunkText.Length);
                        return chunkText;
                    }
                    catch (Exception ex)
                    {
                        WordAnalysisDiagnosticLog.Write("word-range-read-failed",
                            chunkStart, chunkEnd, Math.Max(0, chunkEnd - chunkStart), ex);
                        throw;
                    }
                    finally
                    {
                        SafeReleaseComObject(chunk);
                    }
                },
                token,
                (completed, total) =>
                {
                    int percent = total == 0 ? 100 : (int)Math.Min(100L, (long)completed * 100L / total);
                    _captureProgress.Value = percent;
                    _status.Text = "در حال دریافت متن سند… " + percent.ToString() + "٪";
                    _status.Refresh();
                });
        }

        private bool IsCaptureDocumentCurrent(Word.Document document, string expectedDocumentName,
            int expectedStart, int expectedEnd)
        {
            if (document == null) return false;
            Word.Document activeDocument = null;
            Word.Range content = null;
            try
            {
                if (!string.Equals(document.FullName, expectedDocumentName, StringComparison.Ordinal))
                    return false;
                activeDocument = _word.ActiveDocument;
                if (activeDocument == null ||
                    !string.Equals(activeDocument.FullName, expectedDocumentName, StringComparison.Ordinal))
                    return false;
                content = activeDocument.Content;
                return content.Start == expectedStart && content.End == expectedEnd;
            }
            catch (Exception ex)
            {
                WordAnalysisDiagnosticLog.Write("document-snapshot-check-failed",
                    expectedStart, expectedEnd, Math.Max(0, expectedEnd - expectedStart), ex);
                return false;
            }
            finally
            {
                SafeReleaseComObject(content);
                SafeReleaseComObject(activeDocument);
            }
        }

        private string TerminologyPath
        {
            get
            {
                return System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PersianProofreader", "terminology.tsv");
            }
        }

        private TerminologyDictionary GetTerminologyDictionary()
        {
            if (_terminologyDictionary == null)
                _terminologyDictionary = new TerminologyDictionary(TerminologyPath);
            return _terminologyDictionary;
        }

        private IReadOnlyList<TextIssue> AddTerminologyIssues(string text, IEnumerable<TextIssue> source)
        {
            var output = (source ?? Enumerable.Empty<TextIssue>()).ToList();
            if (string.IsNullOrEmpty(text)) return output;
            try
            {
                foreach (TerminologyMatch match in GetTerminologyDictionary().FindMatches(text))
                {
                    TerminologyEntry entry = match.Entry;
                    bool forbidden = entry.Kind == TerminologyKind.ForbiddenForm;
                    output.Add(new TextIssue
                    {
                        Id = "TERM:" + match.Start.ToString() + ":" + match.Length.ToString(),
                        RuleId = "TERMINOLOGY",
                        Category = IssueCategory.WritingStyle,
                        Severity = IssueSeverity.Information,
                        Confidence = IssueConfidence.StyleSuggestion,
                        StartOffset = match.Start,
                        Length = match.Length,
                        OriginalText = text.Substring(match.Start, match.Length),
                        Message = forbidden ? "صورت نامطلوب در واژه‌نامه تخصصی" : "ناهماهنگی با واژه‌نامه تخصصی",
                        Explanation = (string.IsNullOrWhiteSpace(entry.Domain) ? "" : "حوزه: " + entry.Domain + Environment.NewLine) +
                            (forbidden ? "این صورت در واژه‌نامه به‌عنوان صورت ممنوع ثبت شده است." : "صورت ترجیحی ثبت‌شده: «" + entry.Preferred + "»"),
                        Suggestions = new[] { new CorrectionSuggestion
                        {
                            Replacement = entry.Preferred,
                            Description = "پیشنهاد واژه‌نامه تخصصی؛ فقط با انتخاب شما اعمال می‌شود.",
                            Score = 1.0
                        } },
                        CanAutoReplace = false
                    });
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "واژه‌نامه تخصصی بارگذاری نشد: " + ex.Message;
            }
            return output.OrderBy(x => x.StartOffset).ThenBy(x => x.RuleId == "TERMINOLOGY" ? 1 : 0).ToArray();
        }

        private void TerminologyButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new Form
            {
                Text = "مدیریت واژه‌نامه تخصصی",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(430, 310),
                Font = new Font("Tahoma", 9F)
            })
            {
                var sourceLabel = new Label { Text = "صورت موجود در متن", Left = 15, Top = 15, Width = 390, Height = 22 };
                var sourceBox = new TextBox { Left = 15, Top = 38, Width = 390, RightToLeft = RightToLeft.Yes };
                var preferredLabel = new Label { Text = "صورت ترجیحی", Left = 15, Top = 70, Width = 390, Height = 22 };
                var preferredBox = new TextBox { Left = 15, Top = 93, Width = 390, RightToLeft = RightToLeft.Yes };
                var domainLabel = new Label { Text = "حوزه (اختیاری)", Left = 15, Top = 125, Width = 390, Height = 22 };
                var domainBox = new TextBox { Left = 15, Top = 148, Width = 390, RightToLeft = RightToLeft.Yes };
                var kindBox = new ComboBox { Left = 15, Top = 180, Width = 390, DropDownStyle = ComboBoxStyle.DropDownList };
                kindBox.Items.Add("معادل فارسی");
                kindBox.Items.Add("اصطلاح تخصصی");
                kindBox.Items.Add("صورت ممنوع");
                kindBox.SelectedIndex = 0;
                var save = new Button { Text = "ثبت / به‌روزرسانی", Left = 15, Top = 220, Width = 190, Height = 32 };
                var close = new Button { Text = "بستن", Left = 215, Top = 220, Width = 190, Height = 32, DialogResult = DialogResult.Cancel };
                var count = new Label { Left = 15, Top = 263, Width = 390, Height = 30, TextAlign = ContentAlignment.MiddleRight };
                Action refreshCount = () => count.Text = "تعداد مدخل‌های ذخیره‌شده: " + GetTerminologyDictionary().Entries.Count;
                save.Click += (s, args) =>
                {
                    try
                    {
                        GetTerminologyDictionary().AddOrUpdate(new TerminologyEntry
                        {
                            Source = sourceBox.Text,
                            Preferred = preferredBox.Text,
                            Domain = domainBox.Text,
                            Kind = (TerminologyKind)kindBox.SelectedIndex
                        });
                        sourceBox.Clear(); preferredBox.Clear();
                        refreshCount();
                        _status.Text = "مدخل واژه‌نامه تخصصی ذخیره شد؛ برای به‌روزرسانی موارد، سند را دوباره بررسی کنید.";
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                };
                refreshCount();
                dialog.Controls.AddRange(new Control[] { sourceLabel, sourceBox, preferredLabel, preferredBox,
                    domainLabel, domainBox, kindBox, save, close, count });
                dialog.AcceptButton = save;
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }

        private LocalLearningStore GetLearningStore()
        {
            if (_learningStore == null)
                _learningStore = new LocalLearningStore(
                    PersianProofreader.Core.Spelling.ApplicationPaths.LearningProfilePath);
            return _learningStore;
        }

        private void ApplyLearningPreferences(IEnumerable<TextIssue> issues)
        {
            if (issues == null) return;
            try
            {
                SuggestionLearningRanker.Apply(issues, GetLearningStore());
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "ترجیحات محلی بارگذاری نشد: " + ex.Message;
            }
        }

        private void RecordLearningFeedback(string ruleId, string replacement, UserDecision decision)
        {
            if (string.IsNullOrEmpty(replacement)) return;
            try
            {
                GetLearningStore().Record(ruleId, replacement, decision);
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "اصلاح انجام شد؛ ذخیره ترجیح ممکن نشد: " + ex.Message;
            }
        }

        private void RecordLearningFeedbackBatch(IEnumerable<Tuple<string, string, UserDecision>> feedback)
        {
            if (feedback == null) return;
            try
            {
                GetLearningStore().RecordMany(feedback);
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "اصلاح انجام شد؛ ذخیره ترجیحات گروهی ممکن نشد: " + ex.Message;
            }
        }

        private async Task<WordDocumentBridge> EnsureBridgeAsync()
        {
            if (_bridge != null) return _bridge;
            int requestedGeneration = _bridgeGeneration;
            if (_bridgeInitializationTask == null)
                _bridgeInitializationTask = Task.Run(_bridgeFactory);

            Task<WordDocumentBridge> initialization = _bridgeInitializationTask;
            try
            {
                WordDocumentBridge bridge = await initialization;
                if (bridge == null)
                    throw new InvalidOperationException("The proofreading engine factory returned no engine.");

                // A personal-dictionary edit can invalidate a bridge while its
                // factory is still running. Never publish that older dictionary;
                // transparently join/create the initialization for the new generation.
                if (requestedGeneration != _bridgeGeneration)
                {
                    if (ReferenceEquals(_bridgeInitializationTask, initialization))
                        _bridgeInitializationTask = null;
                    return await EnsureBridgeAsync();
                }

                if (_bridge == null) _bridge = bridge;
                return _bridge;
            }
            catch
            {
                if (ReferenceEquals(_bridgeInitializationTask, initialization))
                    _bridgeInitializationTask = null;
                throw;
            }
        }

        private void Word_DocumentChange()
        {
            if (_mutationRefreshCancellation != null) _mutationRefreshCancellation.Cancel();
            if (_cancellation != null) _cancellation.Cancel();
            if (_incrementalCancellation != null) _incrementalCancellation.Cancel();
            if (IsDisposed || _snapshot == null) return;

            // A document switch must invalidate the old issue list even when the user
            // has disabled automatic rechecking. The event runs on Word's STA, so COM
            // identity inspection remains here; background workers still receive strings only.
            bool resumeAutomaticAnalysis = _autoAnalysisEnabled;
            Word.Document activeDocument = null;
            try
            {
                activeDocument = _word.ActiveDocument;
                string activeName = activeDocument == null ? null : activeDocument.FullName;
                bool sameSnapshot = string.Equals(activeName, _snapshotDocumentFullName, StringComparison.Ordinal);
                Word.Range activeContent = null;
                try
                {
                    if (sameSnapshot && activeDocument != null)
                    {
                        activeContent = activeDocument.Content;
                        sameSnapshot = activeContent.Start == _snapshotDocumentStart &&
                            _snapshotDocumentText != null &&
                            activeContent.End == checked(_snapshotDocumentStart + _snapshotDocumentText.Length);
                    }
                }
                finally
                {
                    SafeReleaseComObject(activeContent);
                }
                if (sameSnapshot) return;

                ClearDocumentFindings();
                if (activeDocument == null)
                {
                    _status.Text = "سند فعالی وجود ندارد.";
                    return;
                }

                _status.Text = resumeAutomaticAnalysis
                    ? "سند فعال تغییر کرد؛ بررسی سند جدید آغاز می‌شود…"
                    : "سند فعال تغییر کرد؛ نتایج سند قبلی پاک شد. برای بررسی سند جدید، فرمان بررسی را اجرا کنید.";
                if (resumeAutomaticAnalysis)
                    _ = AnalyzeAsync(false);
            }
            catch (Exception ex)
            {
                // If Word cannot prove that the old snapshot still belongs to the active
                // document, fail closed: stale findings must not remain actionable.
                ClearDocumentFindings();
                if (HasNoOpenDocuments())
                    _status.Text = "سند فعالی وجود ندارد.";
                else
                    _status.Text = "هویت سند تأیید نشد؛ نتایج قبلی پاک شد. دوباره بررسی کنید. " + ex.Message;
            }
            finally
            {
                SafeReleaseComObject(activeDocument);
            }
        }

        private void Word_WindowSelectionChange(Word.Selection selection)
        {
            if (IsDisposed) return;

            if (_refreshingAfterEdit)
            {
                if (_mutationRefreshCancellation != null &&
                    (_mutationRefreshSnapshot == null ||
                     !IsSelectionParagraphUnchanged(selection, _mutationRefreshSnapshot,
                         _mutationRefreshDocumentName)))
                    _mutationRefreshCancellation.Cancel();
                return;
            }

            if (_snapshotCaptureInProgress || (_cancellation != null && _snapshot != null))
            {
                if (!IsSelectionParagraphUnchanged(selection) && _cancellation != null)
                    _cancellation.Cancel();
                return;
            }

            if (!_autoAnalysisEnabled || _snapshot == null) return;
            if (IsSelectionParagraphUnchanged(selection)) return;

            _incrementalRevision++;
            if (_incrementalCancellation != null)
            {
                _incrementalCancellation.Cancel();
                _captureProgress.Visible = false;
                _status.Text = "تغییر تازه‌ای شناسایی شد؛ بررسی افزایشی از نو آغاز می‌شود…";
            }
            _incrementalTimer.Stop();
            _incrementalTimer.Start();
        }

        private bool IsSelectionParagraphUnchanged(Word.Selection selection)
        {
            return IsSelectionParagraphUnchanged(selection, _snapshot, _snapshotDocumentFullName);
        }

        private bool IsSelectionParagraphUnchanged(Word.Selection selection,
            WordTextSnapshot snapshot, string expectedDocumentName)
        {
            Word.Document activeDocument = null;
            Word.Range selectionRange = null;
            Word.Range paragraphRange = null;
            try
            {
                if (snapshot == null || selection == null ||
                    string.IsNullOrEmpty(expectedDocumentName)) return false;
                activeDocument = _word.ActiveDocument;
                if (activeDocument == null ||
                    !string.Equals(activeDocument.FullName, expectedDocumentName, StringComparison.Ordinal))
                    return false;

                selectionRange = selection.Range;
                TextRange previousParagraph = WordParagraphChangeDetector.GetParagraphRange(
                    snapshot, selectionRange.Start);
                if (previousParagraph == null) return false;

                object paragraphStart = checked(snapshot.WordStart + previousParagraph.Start);
                object paragraphEnd = checked(snapshot.WordStart + previousParagraph.End);
                paragraphRange = activeDocument.Range(ref paragraphStart, ref paragraphEnd);
                return WordParagraphChangeDetector.IsUnchanged(snapshot,
                    (int)paragraphStart, paragraphRange.Text ?? string.Empty);
            }
            catch
            {
                return false;
            }
            finally
            {
                SafeReleaseComObject(paragraphRange);
                SafeReleaseComObject(selectionRange);
                SafeReleaseComObject(activeDocument);
            }
        }

        private void QueueIncrementalRefresh()
        {
            if (IsDisposed || !_autoAnalysisEnabled || _snapshot == null || _refreshingAfterEdit) return;
            _incrementalTimer.Stop();
            _incrementalTimer.Start();
        }

        private bool HasNoOpenDocuments()
        {
            Word.Documents documents = null;
            try
            {
                documents = _word.Documents;
                return documents.Count == 0;
            }
            catch
            {
                // A failed COM probe is not evidence that Word has no open documents.
                return false;
            }
            finally
            {
                if (documents != null)
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(documents);
            }
        }

        private void ClearDocumentFindings()
        {
            _autoAnalysisEnabled = false;
            _incrementalRevision++;
            _snapshot = null;
            _ignoredIssueKeys.Clear();
            _ignoredDocumentFullName = null;
            _snapshotDocumentFullName = null;
            _snapshotDocumentText = null;
            _snapshotDocumentStart = 0;
            _currentIssues = new TextIssue[0];
            _issues.Items.Clear();
            _suggestions.Items.Clear();
            _details.Clear();
            _applyButton.Enabled = false;
            _applyRuleButton.Enabled = false;
            _addToDictionaryButton.Visible = false;
            _ignoreIssueButton.Visible = false;
            _ignoreIssueButton.Enabled = false;
            _ignoreRulePhraseButton.Visible = false;
            _ignoreRulePhraseButton.Enabled = false;
            _analyzeButton.Text = "بررسی کامل سند";
            _analyzeSelectionButton.Enabled = true;

            if (_incrementalCancellation != null)
            {
                // The in-flight revision owns its source and disposes it in finally.
                CancellationTokenSource pending = _incrementalCancellation;
                _incrementalCancellation = null;
                pending.Cancel();
            }
        }

        private async void IncrementalTimer_Tick(object sender, EventArgs e)
        {
            _incrementalTimer.Stop();
            if (IsDisposed || !_autoAnalysisEnabled || _snapshot == null || _refreshingAfterEdit) return;
            if (_cancellation != null)
            {
                _incrementalTimer.Start();
                return;
            }

            int revision = ++_incrementalRevision;
            if (_incrementalCancellation != null) _incrementalCancellation.Cancel();
            var cancellation = new CancellationTokenSource();
            _incrementalCancellation = cancellation;
            CancellationToken token = cancellation.Token;

            Word.Document document = null;
            Word.Range content = null;
            WordTextSnapshot currentSnapshot = null;
            string documentName = null;
            bool documentChanged = false;
            int documentStart = 0;
            int documentEnd = 0;

            try
            {
                document = _word.ActiveDocument;
                if (document == null)
                {
                    ClearDocumentFindings();
                    _status.Text = "سند فعالی وجود ندارد.";
                    return;
                }

                documentName = document.FullName;
                documentChanged = !string.Equals(documentName,
                    _snapshotDocumentFullName, StringComparison.Ordinal);

                content = document.Content;
                documentStart = content.Start;
                documentEnd = content.End;
                SafeReleaseComObject(content);
                content = null;

                _captureProgress.Value = 0;
                _captureProgress.Visible = true;
                _status.Text = "در حال دریافت تغییرات سند…";
                _status.Refresh();

                string currentText = await ReadWordTextInChunksAsync(document,
                    documentName, documentStart, documentEnd, token);

                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision)
                    return;
                if (!IsCaptureDocumentCurrent(document, documentName, documentStart, documentEnd))
                {
                    QueueIncrementalRefresh();
                    return;
                }

                currentSnapshot = new WordTextSnapshot(currentText, documentStart);
                SafeReleaseComObject(document);
                document = null;

                if (documentChanged)
                {
                    // A different active document must never inherit findings or offsets
                    // from the previous document. Start a fresh full scan after releasing
                    // all COM objects; the incremental merger is valid only within one document.
                    _autoAnalysisEnabled = false;
                    _ignoredIssueKeys.Clear();
                    _ignoredDocumentFullName = null;
                    _snapshot = null;
                    _snapshotDocumentText = null;
                    _snapshotDocumentFullName = null;
                    _snapshotDocumentStart = 0;
                    _currentIssues = new TextIssue[0];
                    _issues.Items.Clear();
                    _suggestions.Items.Clear();
                    _details.Clear();
                    _applyButton.Enabled = false;
                    _applyRuleButton.Enabled = false;
                    _addToDictionaryButton.Visible = false;
                    _ignoreIssueButton.Visible = false;
                    _ignoreRulePhraseButton.Visible = false;
                    _ignoreRulePhraseButton.Enabled = false;
                    _ignoreIssueButton.Enabled = false;
                    _status.Text = "سند فعال تغییر کرد؛ بررسی کامل سند جدید آغاز می‌شود…";
                    await AnalyzeAsync(false);
                    return;
                }

                if (currentSnapshot == null) return;
                if (currentSnapshot.WordStart == _snapshot.WordStart &&
                    string.Equals(currentSnapshot.Text, _snapshot.Text, StringComparison.Ordinal))
                {
                    _status.Text = "سند تغییری نکرده است.";
                    return;
                }

                WordTextSnapshot baseSnapshot = _snapshot;
                IReadOnlyList<TextIssue> baseIssues = _currentIssues
                    .Where(issue => issue.RuleId != "TERMINOLOGY").ToArray();

                await EnsureBridgeAsync();
                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision)
                    return;

                _status.Text = "در حال تحلیل پاراگراف‌های تغییرکرده…";
                AnalysisResult result = await _bridge.AnalyzeChangedParagraphsAsync(
                    baseSnapshot, currentSnapshot, CreateAnalysisOptions(), token);

                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision ||
                    result.IsCancelled) return;

                // Analysis runs asynchronously while Word remains editable. Recheck the
                // live document identity and only the paragraphs that were reanalyzed.
                // The selection event invalidates this revision when another paragraph changes.
                Word.Document verifyDocument = null;
                Word.Range verifyContent = null;
                bool snapshotStillCurrent = false;
                try
                {
                    verifyDocument = _word.ActiveDocument;
                    if (verifyDocument != null &&
                        string.Equals(verifyDocument.FullName, documentName, StringComparison.Ordinal))
                    {
                        verifyContent = verifyDocument.Content;
                        if (verifyContent.Start == currentSnapshot.WordStart)
                        {
                            snapshotStillCurrent = WordSnapshotVerifier.VerifyChangedParagraphs(
                                baseSnapshot, currentSnapshot,
                                (absoluteStart, absoluteEnd) =>
                                    ReadWordRangeText(verifyDocument, absoluteStart, absoluteEnd));
                        }
                    }
                }
                finally
                {
                    SafeReleaseComObject(verifyContent);
                    SafeReleaseComObject(verifyDocument);
                }

                if (!snapshotStillCurrent)
                {
                    WordAnalysisDiagnosticLog.Write("incremental-range-stale",
                        currentSnapshot.WordStart, currentSnapshot.WordEnd, currentSnapshot.Text.Length);
                    if (!IsDisposed && revision == _incrementalRevision)
                        QueueIncrementalRefresh();
                    return;
                }
                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision)
                    return;

                ApplyLearningPreferences(result.Issues);
                _currentIssues = FilterIgnoredIssues(AddTerminologyIssues(currentSnapshot.Text,
                    IncrementalIssueMerger.Merge(baseSnapshot, currentSnapshot, baseIssues, result.Issues, 55))).ToList();
                _snapshot = currentSnapshot;
                _snapshotDocumentFullName = documentName;
                _snapshotDocumentText = currentSnapshot.Text;
                _snapshotDocumentStart = currentSnapshot.WordStart;
                RefreshIssueList(true);
                _status.Text = string.Format("بررسی خودکار به‌روز شد • {0} مورد", _currentIssues.Count);
            }
            catch (OperationCanceledException)
            {
                // A newer document revision superseded this chunked capture or analysis.
            }
            catch (Exception ex)
            {
                if (HasNoOpenDocuments())
                {
                    ClearDocumentFindings();
                    if (!IsDisposed) _status.Text = "سند فعالی وجود ندارد.";
                }
                else if (!IsDisposed && revision == _incrementalRevision)
                {
                    _status.Text = "تحلیل افزایشی انجام نشد: " + ex.Message;
                }
            }
            finally
            {
                if (revision == _incrementalRevision)
                    _captureProgress.Visible = false;
                SafeReleaseComObject(content);
                SafeReleaseComObject(document);
                if (ReferenceEquals(_incrementalCancellation, cancellation))
                    _incrementalCancellation = null;
                cancellation.Dispose();
            }
        }

        private void Issues_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = _issues.SelectedItem as IssueListItem;
            if (item == null || _snapshot == null || _bridge == null)
            {
                _ignoreRulePhraseButton.Visible = false;
                _ignoreRulePhraseButton.Enabled = false;
                return;
            }
            TextIssue issue = item.Issue;
            _details.Text = string.Format(
                "نوع مورد: {0}\r\nعبارت در متن: «{1}»\r\nتوضیح: {2}",
                FriendlyRuleName(issue.RuleId, issue.Message), issue.OriginalText,
                issue.Explanation ?? issue.Message ?? "برای این مورد توضیح بیشتری ثبت نشده است.");
            _suggestions.Items.Clear();
            foreach (var suggestion in issue.Suggestions ?? new PersianProofreader.Core.Analysis.CorrectionSuggestion[0])
                _suggestions.Items.Add(new SuggestionListItem(suggestion));
            if (_suggestions.Items.Count > 0) _suggestions.SelectedIndex = 0;
            _applyButton.Enabled = CanApplySelectedSuggestion();
            _applyRuleButton.Enabled = HasSafeBatchCandidates();
            _ignoreIssueButton.Visible = true;
            _ignoreIssueButton.Enabled = true;
            _ignoreRulePhraseButton.Visible = issue.Category != IssueCategory.Spelling;
            _ignoreRulePhraseButton.Enabled = issue.Category != IssueCategory.Spelling &&
                !string.IsNullOrWhiteSpace(issue.RuleId) && !string.IsNullOrWhiteSpace(issue.OriginalText);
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
                try
                {
                    if (issue.Length == 0)
                    {
                        // A zero-length insertion point is invisible in Word's selection.
                        // Select the adjacent punctuation/character as a visible anchor.
                        int absoluteStart = _snapshot.GetAbsoluteStart(issue);
                        int anchorStart = absoluteStart > _snapshot.WordStart
                            ? absoluteStart - 1 : absoluteStart;
                        int anchorEnd = Math.Min(anchorStart + 1, _snapshot.WordEnd);
                        if (anchorEnd > anchorStart)
                        {
                            object visibleStart = anchorStart;
                            object visibleEnd = anchorEnd;
                            Word.Range visibleAnchor = document.Range(ref visibleStart, ref visibleEnd);
                            try { SelectAndRevealRange(visibleAnchor); }
                            finally { System.Runtime.InteropServices.Marshal.ReleaseComObject(visibleAnchor); }
                            _status.Text = "محل نشانه‌گذاری در سند مشخص شد؛ نویسهٔ مجاور انتخاب شده است.";
                        }
                        else
                        {
                            SelectAndRevealRange(range);
                            _status.Text = "محل درج نشانه‌گذاری در سند انتخاب شد.";
                        }
                    }
                    else
                    {
                        SelectAndRevealRange(range);
                        _status.Text = "محل مورد انتخاب‌شده در متن Word مشخص شد و در پنجره Word نمایش داده شد.";
                    }
                }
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
            // User-triggered mutations require a strict whole-document snapshot match.
            // This is intentionally conservative: equal-length edits elsewhere must not
            // let repeated text at a stale offset validate the wrong occurrence.
            if (document == null ||
                !string.Equals(document.FullName, _snapshotDocumentFullName, StringComparison.Ordinal))
                return false;

            Word.Range liveContent = null;
            try
            {
                liveContent = document.Content;
                return liveContent.Start == _snapshotDocumentStart &&
                    string.Equals(liveContent.Text ?? string.Empty,
                        _snapshotDocumentText, StringComparison.Ordinal);
            }
            finally
            {
                SafeReleaseComObject(liveContent);
            }
        }


        private bool CanApplySelectedSuggestion()
        {
            var issueItem = _issues.SelectedItem as IssueListItem;
            var suggestionItem = _suggestions.SelectedItem as SuggestionListItem;
            if (issueItem == null || suggestionItem == null) return false;
            string replacement = suggestionItem.Suggestion.Replacement ?? string.Empty;
            return !string.Equals(issueItem.Issue.OriginalText, replacement, StringComparison.Ordinal);
        }

        private bool HasSafeBatchCandidates()
        {
            return BuildSafeBatchCandidates().Count >= 2;
        }

        private List<BatchCandidate> BuildSafeBatchCandidates()
        {
            if (_snapshot == null || _currentIssues == null)
                return new List<BatchCandidate>();

            var candidates = _currentIssues
                .Where(issue => issue.RuleId != "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    issue.CanAutoReplace && issue.Confidence >= IssueConfidence.ProbableError &&
                    issue.HasSuggestions && issue.IsValidFor(_snapshot.Text))
                .Select(issue => new BatchCandidate(issue,
                    issue.Suggestions.OrderByDescending(item => item.Score).First()))
                .Where(item => !string.Equals(item.Issue.OriginalText,
                    item.Suggestion.Replacement ?? string.Empty, StringComparison.Ordinal))
                .OrderBy(item => item.Issue.StartOffset)
                .ThenByDescending(item => item.Issue.Length)
                .ToList();

            // Keep the established UX contract: paired-guillemet edits can join a
            // meaningful batch, but quote-only documents do not enable group correction.
            bool hasOrdinaryCandidate = candidates.Count > 0;
            if (hasOrdinaryCandidate)
            foreach (Tuple<int, int> pair in ReversedGuillemetPairPlanner
                .FindCompletePairs(_snapshot.Text, _currentIssues))
            {
                TextIssue openingIssue = _currentIssues.FirstOrDefault(issue =>
                    issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    issue.StartOffset == pair.Item1 && issue.OriginalText == "»");
                TextIssue closingIssue = _currentIssues.FirstOrDefault(issue =>
                    issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    issue.StartOffset == pair.Item2 && issue.OriginalText == "«");
                // The pair planner verifies these exact directional replacements.
                // Do not choose an unrelated higher-scored suggestion for either glyph.
                var openingSuggestion = openingIssue == null ? null :
                    openingIssue.Suggestions.FirstOrDefault(item => item.Replacement == "«");
                var closingSuggestion = closingIssue == null ? null :
                    closingIssue.Suggestions.FirstOrDefault(item => item.Replacement == "»");
                if (openingSuggestion != null)
                    candidates.Add(new BatchCandidate(openingIssue, openingSuggestion));
                if (closingSuggestion != null)
                    candidates.Add(new BatchCandidate(closingIssue, closingSuggestion));
            }

            candidates = candidates.OrderBy(item => item.Issue.StartOffset)
                .ThenByDescending(item => item.Issue.Length).ToList();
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

            // A paired quote correction is atomic: overlap filtering cannot leave one side.
            // If overlap filtering removed every ordinary edit, do not let the
            // remaining quote pairs activate a quote-only group operation.
            if (!safe.Any(candidate =>
                candidate.Issue.RuleId != "PUNC-REVERSED-PERSIAN-GUILLEMETS"))
                safe.RemoveAll(candidate =>
                    candidate.Issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS");

            foreach (Tuple<int, int> pair in ReversedGuillemetPairPlanner
                .FindCompletePairs(_snapshot.Text, _currentIssues))
            {
                bool openingIncluded = safe.Any(candidate =>
                    candidate.Issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    candidate.Issue.StartOffset == pair.Item1);
                bool closingIncluded = safe.Any(candidate =>
                    candidate.Issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    candidate.Issue.StartOffset == pair.Item2);
                if (!openingIncluded || !closingIncluded)
                    safe.RemoveAll(candidate =>
                        candidate.Issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                        (candidate.Issue.StartOffset == pair.Item1 ||
                         candidate.Issue.StartOffset == pair.Item2));
            }
            return safe;
        }

        private async Task<bool> ApplyReversedGuillemetPairAsync(TextIssue selectedIssue)
        {
            if (_snapshot == null || _currentIssues == null || selectedIssue == null ||
                selectedIssue.RuleId != "PUNC-REVERSED-PERSIAN-GUILLEMETS")
                return false;

            Tuple<int, int> pair = ReversedGuillemetPairPlanner
                .FindCompletePairs(_snapshot.Text, _currentIssues)
                .FirstOrDefault(candidate => candidate.Item1 == selectedIssue.StartOffset ||
                    candidate.Item2 == selectedIssue.StartOffset);
            if (pair == null)
            {
                _status.Text = "جفت کامل گیومه در متن فعلی پیدا نشد؛ ابتدا سند را دوباره بررسی کنید.";
                return true;
            }
            int openingIndex = pair.Item1;
            int closingIndex = pair.Item2;

            Word.Document document = null;
            Word.Range openingRange = null;
            Word.Range closingRange = null;
            Word.UndoRecord undoRecord = null;
            bool undoStarted = false;
            bool mutationStarted = false;
            bool applied = false;
            bool refreshAfterUncertainMutation = false;
            string pairFailureStatus = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document))
                {
                    _status.Text = "متن سند پس از بررسی تغییر کرده است؛ ابتدا دوباره بررسی کنید.";
                    return true;
                }

                object openingStart = _snapshot.WordStart + openingIndex;
                object openingEnd = _snapshot.WordStart + openingIndex + 1;
                object closingStart = _snapshot.WordStart + closingIndex;
                object closingEnd = _snapshot.WordStart + closingIndex + 1;
                openingRange = document.Range(ref openingStart, ref openingEnd);
                closingRange = document.Range(ref closingStart, ref closingEnd);

                if (!string.Equals(openingRange.Text, "»", StringComparison.Ordinal) ||
                    !string.Equals(closingRange.Text, "«", StringComparison.Ordinal))
                {
                    _status.Text = "علامت‌های گیومه تغییر کرده‌اند؛ هیچ اصلاحی انجام نشد.";
                    return true;
                }

                undoRecord = _word.UndoRecord;
                undoRecord.StartCustomRecord("ویراستار فارسی - اصلاح جفت گیومه");
                undoStarted = true;

                // Both edits are one-character substitutions. Apply the later range first
                // so the earlier Word position remains stable, then the opening side.
                mutationStarted = true;
                closingRange.Text = "»";
                openingRange.Text = "«";
                applied = true;
            }
            catch (Exception ex)
            {
                var rollbackErrors = new List<string>();
                // A failed COM setter may have mutated its range before throwing. Inspect
                // both live ranges, restore only known replacement glyphs, and verify
                // every result. Unknown text must never be reported as a successful rollback.
                if (!mutationStarted)
                {
                    _status.Text = "اصلاح جفت گیومه پیش از هرگونه تغییر متوقف شد: " + ex.Message;
                }
                else
                {
                if (openingRange != null)
                {
                    try
                    {
                        string liveText = openingRange.Text ?? string.Empty;
                        if (string.Equals(liveText, "«", StringComparison.Ordinal))
                        {
                            openingRange.Text = "»";
                            liveText = openingRange.Text ?? string.Empty;
                        }
                        if (!string.Equals(liveText, "»", StringComparison.Ordinal))
                            rollbackErrors.Add("وضعیت علامت آغازین پس از بازگردانی قابل تأیید نیست: " + liveText);
                    }
                    catch (Exception rollbackException)
                    {
                        rollbackErrors.Add("بازگردانی علامت آغازین: " + rollbackException.Message);
                    }
                }
                else
                {
                    rollbackErrors.Add("محدودهٔ علامت آغازین برای بررسی بازگردانی در دسترس نیست.");
                }

                if (closingRange != null)
                {
                    try
                    {
                        string liveText = closingRange.Text ?? string.Empty;
                        if (string.Equals(liveText, "»", StringComparison.Ordinal))
                        {
                            closingRange.Text = "«";
                            liveText = closingRange.Text ?? string.Empty;
                        }
                        if (!string.Equals(liveText, "«", StringComparison.Ordinal))
                            rollbackErrors.Add("وضعیت علامت پایانی پس از بازگردانی قابل تأیید نیست: " + liveText);
                    }
                    catch (Exception rollbackException)
                    {
                        rollbackErrors.Add("بازگردانی علامت پایانی: " + rollbackException.Message);
                    }
                }
                else
                {
                    rollbackErrors.Add("محدودهٔ علامت پایانی برای بررسی بازگردانی در دسترس نیست.");
                }

                refreshAfterUncertainMutation = rollbackErrors.Count > 0;
                pairFailureStatus = "اصلاح جفت گیومه انجام نشد: " + ex.Message +
                    (rollbackErrors.Count == 0
                        ? " هر دو علامت به وضعیت اولیه بازگردانی و تأیید شدند."
                        : " بازگردانی کامل تأیید نشد؛ از Undo در Word استفاده کنید. " + string.Join(" | ", rollbackErrors));
                _status.Text = pairFailureStatus;
                }
            }
            finally
            {
                if (undoStarted && undoRecord != null)
                {
                    try { undoRecord.EndCustomRecord(); }
                    catch (Exception ex)
                    {
                        pairFailureStatus = (pairFailureStatus ?? string.Empty) + " ثبت Undo کامل نشد؛ وضعیت Undo را بررسی کنید: " + ex.Message;
                        _status.Text = pairFailureStatus;
                        refreshAfterUncertainMutation = refreshAfterUncertainMutation || mutationStarted;
                    }
                }
                SafeReleaseComObject(undoRecord);
                SafeReleaseComObject(closingRange);
                SafeReleaseComObject(openingRange);
                SafeReleaseComObject(document);
            }

            if (applied)
            {
                string acceptedGuillemet = selectedIssue.OriginalText == "»" ? "«" : "»";
                try { RecordLearningFeedback(selectedIssue.RuleId, acceptedGuillemet, UserDecision.Accepted); }
                catch { /* The document correction must not be undone by optional feedback storage. */ }
                await RefreshAfterMutationAsync();
                _status.Text = string.IsNullOrEmpty(pairFailureStatus)
                    ? "هر دو گیومه با هم اصلاح شدند."
                    : "هر دو گیومه اصلاح شدند، اما " + pairFailureStatus;
            }
            else if (refreshAfterUncertainMutation)
            {
                await RefreshAfterMutationAsync();
                if (!string.IsNullOrEmpty(pairFailureStatus)) _status.Text = pairFailureStatus + " فهرست بر اساس متن فعلی سند بازسازی شد.";
            }
            return true;
        }

        private static string ReadWordRangeText(Word.Document document, int absoluteStart, int absoluteEnd)
        {
            object start = absoluteStart;
            object end = absoluteEnd;
            Word.Range range = document.Range(ref start, ref end);
            try { return range.Text ?? string.Empty; }
            finally { SafeReleaseComObject(range); }
        }

        private static void SafeReleaseComObject(object value)
        {
            if (value == null || !System.Runtime.InteropServices.Marshal.IsComObject(value)) return;
            try { System.Runtime.InteropServices.Marshal.ReleaseComObject(value); }
            catch { /* Cleanup must not mask the primary Word operation. */ }
        }

        private async void ApplySuggestion_Click(object sender, EventArgs e)
        {
            if (_refreshingAfterEdit) return;
            var issueItem = _issues.SelectedItem as IssueListItem;
            var suggestionItem = _suggestions.SelectedItem as SuggestionListItem;
            if (issueItem == null || suggestionItem == null || _snapshot == null) return;
            if (issueItem.Issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS")
            {
                await ApplyReversedGuillemetPairAsync(issueItem.Issue);
                return;
            }
            if (string.Equals(issueItem.Issue.OriginalText,
                suggestionItem.Suggestion.Replacement ?? string.Empty, StringComparison.Ordinal))
            {
                _status.Text = "این پیشنهاد تغییری در متن ایجاد نمی‌کند.";
                return;
            }
            Word.Document document = null;
            Word.Range range = null;
            bool applied = false;
            string postApplyWarning = null;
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
                // Revalidate the exact live range immediately before the explicit edit.
                if (!string.Equals(range.Text ?? string.Empty, issueItem.Issue.OriginalText, StringComparison.Ordinal))
                {
                    _status.Text = "متن محل اصلاح تغییر کرده است؛ هیچ تغییری اعمال نشد.";
                    return;
                }
                range.Text = suggestionItem.Suggestion.Replacement ?? string.Empty;
                applied = true; // The document has changed even if optional feedback persistence fails.
                try
                {
                    RecordLearningFeedback(issueItem.Issue.RuleId,
                        suggestionItem.Suggestion.Replacement, UserDecision.Accepted);
                }
                catch (Exception feedbackException)
                {
                    postApplyWarning = "اصلاح انجام شد؛ ذخیره بازخورد انجام نشد: " + feedbackException.Message;
                    _status.Text = postApplyWarning;
                }
            }
            catch (Exception ex)
            {
                // Word COM setters can mutate the live Range and then throw. Inspect the
                // document before deciding whether the issue list is still based on live text.
                string liveText = null;
                bool inspected = false;
                if (range != null)
                {
                    try
                    {
                        liveText = range.Text ?? string.Empty;
                        inspected = true;
                    }
                    catch { /* Preserve the original COM exception and report uncertainty. */ }
                }

                if (inspected && !string.Equals(liveText, issueItem.Issue.OriginalText, StringComparison.Ordinal))
                {
                    applied = true;
                    postApplyWarning = string.Equals(liveText,
                        suggestionItem.Suggestion.Replacement ?? string.Empty, StringComparison.Ordinal)
                        ? "Word پس از اعمال اصلاح خطا گزارش کرد؛ تغییر در سند ثبت شده است."
                        : "وضعیت متن پس از خطای Word تغییر کرده است.";
                    _status.Text = postApplyWarning;
                }
                else if (inspected)
                {
                    _status.Text = "اعمال اصلاح انجام نشد و متن بدون تغییر باقی ماند: " + ex.Message;
                }
                else
                {
                    _applyButton.Enabled = false;
                    _applyRuleButton.Enabled = false;
                    _status.Text = "Word هنگام اصلاح خطا داد و وضعیت متن قابل تأیید نیست؛ برای جلوگیری از تغییر ناخواسته، دوباره سند را بررسی کنید. " + ex.Message;
                }
            }
            finally
            {
                SafeReleaseComObject(range);
                SafeReleaseComObject(document);
            }

            // Keep the existing findings visible while a fresh whole-document analysis
            // rebuilds offsets and suggestions. This makes the next correction immediately actionable.
            if (applied)
            {
                await RefreshAfterMutationAsync();
                if (!string.IsNullOrEmpty(postApplyWarning) && !IsDisposed)
                    _status.Text = postApplyWarning + " " + _status.Text;
            }
        }


        private async Task RefreshAfterMutationAsync()
        {
            if (IsDisposed || _refreshingAfterEdit) return;
            _refreshingAfterEdit = true;
            _incrementalTimer.Stop();
            _autoAnalysisEnabled = false;
            _incrementalRevision++;
            if (_incrementalCancellation != null) _incrementalCancellation.Cancel();
            _issues.Enabled = false;
            _suggestions.Enabled = false;
            _applyButton.Enabled = false;
            _applyRuleButton.Enabled = false;
            _analyzeButton.Enabled = false;
            _analyzeSelectionButton.Enabled = false;
            _captureProgress.Value = 0;
            _captureProgress.Visible = true;
            _status.Text = "اصلاح انجام شد؛ فهرست ایرادها در حال به‌روزرسانی است…";

            WordTextSnapshot baseSnapshot = _snapshot;
            string baseDocumentName = _snapshotDocumentFullName;
            bool canRefreshIncrementally = baseSnapshot != null &&
                !string.IsNullOrEmpty(baseDocumentName) &&
                string.Equals(_snapshotDocumentText, baseSnapshot.Text, StringComparison.Ordinal) &&
                _snapshotDocumentStart == baseSnapshot.WordStart;
            IReadOnlyList<TextIssue> baseIssues = (_currentIssues ?? new TextIssue[0])
                .Where(issue => issue.RuleId != "TERMINOLOGY").ToArray();

            bool committed = false;
            try
            {
                await EnsureBridgeAsync();
                for (int attempt = 0; attempt < 3 && !IsDisposed; attempt++)
                {
                    Word.Document document = null;
                    Word.Range content = null;
                    Word.Document verifyDocument = null;
                    WordTextSnapshot freshSnapshot = null;
                    string documentName = null;
                    int documentStart = 0;
                    int documentEnd = 0;
                    var attemptCancellation = new CancellationTokenSource();
                    CancellationToken token = attemptCancellation.Token;
                    _mutationRefreshCancellation = attemptCancellation;
                    _mutationRefreshSnapshot = null;
                    _mutationRefreshDocumentName = null;

                    try
                    {
                        document = _word.ActiveDocument;
                        if (document == null)
                        {
                            ClearDocumentFindings();
                            _status.Text = "سند فعالی وجود ندارد.";
                            return;
                        }

                        documentName = document.FullName;
                        content = document.Content;
                        documentStart = content.Start;
                        documentEnd = content.End;
                        SafeReleaseComObject(content);
                        content = null;
                        _mutationRefreshDocumentName = documentName;

                        _captureProgress.Value = 0;
                        _captureProgress.Visible = true;
                        _status.Text = "در حال دریافت متن سند برای به‌روزرسانی…";
                        string freshText = await ReadWordTextInChunksAsync(document,
                            documentName, documentStart, documentEnd, token);

                        if (IsDisposed || token.IsCancellationRequested) continue;
                        if (!IsCaptureDocumentCurrent(document, documentName, documentStart, documentEnd))
                            continue;

                        freshSnapshot = new WordTextSnapshot(freshText, documentStart);
                        _mutationRefreshSnapshot = freshSnapshot;
                        SafeReleaseComObject(document);
                        document = null;

                        bool useIncremental = canRefreshIncrementally &&
                            string.Equals(documentName, baseDocumentName, StringComparison.Ordinal);
                        _status.Text = useIncremental
                            ? "در حال تحلیل پاراگراف‌های اصلاح‌شده…"
                            : "در حال بررسی کامل سند فعال…";

                        AnalysisResult result = useIncremental
                            ? await _bridge.AnalyzeChangedParagraphsAsync(baseSnapshot, freshSnapshot,
                                CreateAnalysisOptions(), token)
                            : await _bridge.AnalyzeAsync(freshSnapshot, CreateAnalysisOptions(), token);
                        if (IsDisposed || token.IsCancellationRequested || result.IsCancelled)
                            continue;

                        // Re-read in bounded chunks after the worker finishes. The selection
                        // handler cancels this attempt if a changed/ambiguous paragraph is
                        // observed while either capture or analysis is yielding to Word's UI.
                        verifyDocument = _word.ActiveDocument;
                        if (!IsCaptureDocumentCurrent(verifyDocument, documentName,
                            documentStart, documentEnd))
                            continue;

                        _status.Text = "در حال اعتبارسنجی متن نهایی…";
                        _captureProgress.Value = 0;
                        string verifiedText = await ReadWordTextInChunksAsync(verifyDocument,
                            documentName, documentStart, documentEnd, token);
                        if (IsDisposed || token.IsCancellationRequested ||
                            !string.Equals(verifiedText, freshSnapshot.Text, StringComparison.Ordinal))
                            continue;

                        ApplyLearningPreferences(result.Issues);
                        IReadOnlyList<TextIssue> refreshedIssues = useIncremental
                            ? IncrementalIssueMerger.Merge(baseSnapshot, freshSnapshot, baseIssues,
                                result.Issues, 55)
                            : result.Issues;
                        _snapshot = freshSnapshot;
                        _snapshotDocumentFullName = documentName;
                        _snapshotDocumentText = freshSnapshot.Text;
                        _snapshotDocumentStart = freshSnapshot.WordStart;
                        _currentIssues = FilterIgnoredIssues(AddTerminologyIssues(
                            freshSnapshot.Text, refreshedIssues)).ToList();
                        _refreshingAfterEdit = false;
                        _issues.Enabled = true;
                        _suggestions.Enabled = true;
                        RefreshIssueList(true);
                        _status.Text = string.Format(useIncremental
                            ? "اصلاح ثبت شد • پاراگراف‌های تغییرکرده بررسی شدند • {0} مورد"
                            : "اصلاح ثبت شد • بررسی کامل انجام شد • {0} مورد",
                            _currentIssues.Count);
                        committed = true;
                        break;
                    }
                    catch (OperationCanceledException)
                    {
                        // A newer selection/document revision superseded this attempt.
                    }
                    finally
                    {
                        SafeReleaseComObject(verifyDocument);
                        SafeReleaseComObject(content);
                        SafeReleaseComObject(document);
                        if (ReferenceEquals(_mutationRefreshCancellation, attemptCancellation))
                            _mutationRefreshCancellation = null;
                        attemptCancellation.Dispose();
                        _mutationRefreshSnapshot = null;
                        _mutationRefreshDocumentName = null;
                    }
                }

                if (!committed && !IsDisposed)
                    _status.Text = "متن سند هنگام بررسی تغییر می‌کند؛ فهرست قبلی حفظ شد. چند لحظه بعد دوباره تلاش کنید.";
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "به‌روزرسانی پس از اصلاح انجام نشد: " + ex.Message;
            }
            finally
            {
                _refreshingAfterEdit = false;
                _mutationRefreshSnapshot = null;
                _mutationRefreshDocumentName = null;
                _captureProgress.Visible = false;
                if (_mutationRefreshCancellation != null)
                {
                    _mutationRefreshCancellation.Cancel();
                    _mutationRefreshCancellation.Dispose();
                    _mutationRefreshCancellation = null;
                }
                if (!IsDisposed)
                {
                    _issues.Enabled = true;
                    _suggestions.Enabled = true;
                    _analyzeButton.Enabled = true;
                    _analyzeSelectionButton.Enabled = true;
                    if (_snapshot != null && _preferences.AutomaticRecheck)
                    {
                        _autoAnalysisEnabled = true;
                        _incrementalTimer.Stop();
                        _incrementalTimer.Start();
                    }
                    else
                    {
                        _autoAnalysisEnabled = false;
                        _incrementalTimer.Stop();
                    }
                }
            }
        }

        private static void SelectAndRevealRange(Word.Range range)
        {
            // Word automatically scrolls the active window to a selected Range.
            // Avoid late-bound window calls so the add-in remains compatible with
            // the installed Office PIA and does not require Microsoft.CSharp.
            range.Select();
        }

        private static string FriendlyCategoryName(IssueCategory category)
        {
            switch (category)
            {
                case IssueCategory.Spelling: return "املایی";
                case IssueCategory.HalfSpace: return "نیم‌فاصله";
                case IssueCategory.Whitespace: return "فاصله‌گذاری";
                case IssueCategory.Character: return "نویسه‌های فارسی";
                case IssueCategory.Punctuation: return "نشانه‌گذاری";
                case IssueCategory.Repetition: return "تکرار واژه";
                case IssueCategory.NumberStyle: return "اعداد";
                case IssueCategory.Grammar: return "دستور زبان";
                case IssueCategory.WritingStyle: return "سبک نگارش";
                case IssueCategory.SuspiciousStructure: return "ساختار جمله";
                case IssueCategory.Orthography: return "رسم‌الخط";
                case IssueCategory.Typography: return "تایپوگرافی";
                case IssueCategory.Spacing: return "فاصله";
                case IssueCategory.Style: return "سبک";
                default: return "سایر";
            }
        }

        private void RefreshIssueList(bool selectFirst)
        {
            string selectedId = null;
            var oldSelection = _issues.SelectedItem as IssueListItem;
            if (oldSelection != null) selectedId = oldSelection.Issue.Id;
            var filter = _categoryFilter == null ? null : _categoryFilter.SelectedItem as CategoryFilterItem;
            _issues.BeginUpdate();
            _issues.Items.Clear();
            IEnumerable<TextIssue> filtered = _currentIssues ?? new TextIssue[0];
            if (filter != null && filter.Category.HasValue)
                filtered = filtered.Where(issue => issue.Category == filter.Category.Value);
            foreach (TextIssue issue in filtered)
                _issues.Items.Add(new IssueListItem(issue));
            _issueCount.Text = ToPersianDigits(_issues.Items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " مورد";
            if (!selectFirst && !string.IsNullOrEmpty(selectedId))
            {
                for (int i = 0; i < _issues.Items.Count; i++)
                {
                    var item = _issues.Items[i] as IssueListItem;
                    if (item != null && item.Issue.Id == selectedId)
                    {
                        _issues.SelectedIndex = i;
                        break;
                    }
                }
            }
            if (selectFirst && _issues.Items.Count > 0) _issues.SelectedIndex = 0;
            // A category filter can hide the previously selected issue. Select the
            // first remaining finding so the detail/suggestion panes never display
            // stale content from an item that is no longer in the visible list.
            if (_issues.SelectedIndex < 0 && _issues.Items.Count > 0)
                _issues.SelectedIndex = 0;
            _issues.EndUpdate();
            if (_issues.Items.Count == 0)
            {
                _details.Text = _currentIssues.Count == 0
                    ? "موردی پیدا نشد. متن از نظر قواعد فعال‌شده بررسی شد."
                    : "در این دسته موردی پیدا نشد.";
                _suggestions.Items.Clear();
                _applyButton.Enabled = false;
                _applyRuleButton.Enabled = false;
                _addToDictionaryButton.Visible = false;
                _ignoreIssueButton.Visible = false;
                _ignoreRulePhraseButton.Visible = false;
                _ignoreRulePhraseButton.Enabled = false;
                _ignoreIssueButton.Enabled = false;
            }
        }

        private static string ToPersianDigits(string value)
        {
            if (value == null) return string.Empty;
            return value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸')
                .Replace('9', '۹');
        }

        private void Issues_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _issues.Items.Count) return;
            var item = _issues.Items[e.Index] as IssueListItem;
            if (item == null) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool dark = _colorTheme == "Dark";
            Color background = selected ? (dark ? Color.FromArgb(45, 77, 91) : Color.FromArgb(224, 240, 248)) : (dark ? Color.FromArgb(31, 43, 57) : Color.White);
            Color foreground = selected ? (dark ? Color.White : Color.FromArgb(18, 68, 96)) : (dark ? Color.FromArgb(232, 239, 246) : Color.FromArgb(37, 52, 69));
            Color marker = item.Issue.Severity == IssueSeverity.Error
                ? Color.FromArgb(194, 59, 59)
                : item.Issue.Severity == IssueSeverity.Warning
                    ? Color.FromArgb(214, 143, 40)
                    : Color.FromArgb(56, 133, 160);
            using (var brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.Bounds);
            using (var markerBrush = new SolidBrush(marker))
                e.Graphics.FillRectangle(markerBrush, new Rectangle(e.Bounds.Right - 4,
                    e.Bounds.Top + 7, 3, Math.Max(12, e.Bounds.Height - 14)));

            string title = FriendlyRuleName(item.Issue.RuleId, item.Issue.Message);
            string sample = item.Issue.OriginalText.Replace("\r", " ").Replace("\n", " ");
            string line = title + "   •   «" + sample + "»";
            var textBounds = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top + 3,
                Math.Max(10, e.Bounds.Width - 18), e.Bounds.Height - 6);
            TextRenderer.DrawText(e.Graphics, line, _issues.Font, textBounds, foreground,
                TextFormatFlags.RightToLeft | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            e.DrawFocusRectangle();
        }

        private static void StyleButton(Button button, Color background, Color foreground)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = button.Parent != null && button.Parent.FindForm() != null && button.Parent.FindForm().Text.Contains("تنظیمات ظاهر") ? 1 : 0;
            button.BackColor = background;
            button.ForeColor = foreground;
            button.Font = new Font("Tahoma", 8.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(3);
            button.UseVisualStyleBackColor = false;
        }

        private void BuildProfessionalLayout()
        {
            BackColor = Color.FromArgb(244, 247, 250);
            _layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 10,
                BackColor = Color.FromArgb(244, 247, 250),
                Padding = new Padding(8),
                RightToLeft = RightToLeft.Yes
            };
            _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var header = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(24, 48, 73),
                Padding = new Padding(10, 5, 10, 4)
            };
            var title = new Label
            {
                Text = "ویراستار فارسی",
                Dock = DockStyle.Top,
                Height = 25,
                ForeColor = Color.White,
                Font = new Font("Tahoma", 12F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };
            var subtitle = new Label
            {
                Text = "بازبینی هوشمند املا، رسم‌الخط و نگارش",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(190, 211, 227),
                Font = new Font("Tahoma", 8F),
                TextAlign = ContentAlignment.MiddleRight
            };
            header.Name = "ppHeader";
            header.Controls.Add(subtitle);
            header.Controls.Add(title);

            var actions = CreateTwoColumnPanel(_analyzeButton, _analyzeSelectionButton);
            var issueHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                RightToLeft = RightToLeft.Yes
            };
            issueHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            issueHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135F));
            var issueTitlePanel = new Panel { Dock = DockStyle.Fill };
            issueTitlePanel.Controls.Add(_issueCount);
            var issueTitle = new Label
            {
                Text = "موارد شناسایی‌شده",
                Dock = DockStyle.Right,
                Width = 112,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(36, 54, 74),
                Font = new Font("Tahoma", 8.5F, FontStyle.Bold)
            };
            issueTitlePanel.Controls.Add(issueTitle);
            issueHeader.Controls.Add(issueTitlePanel, 0, 0);
            issueHeader.Controls.Add(_categoryFilter, 1, 0);

            var suggestionHeader = new Panel { Dock = DockStyle.Fill };
            suggestionHeader.Controls.Add(_suggestionHeading);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            _applyButton.Height = 27;
            _applyRuleButton.Height = 27;
            _addToDictionaryButton.Height = 27;
            _ignoreIssueButton.Height = 27;
            _ignoreRulePhraseButton.Height = 27;
            _settingsButton.Height = 27;
            _settingsButton.Width = 320;
            _personalDictionaryButton.Height = 27;
            _personalDictionaryButton.Width = 320;
            _applyButton.Width = 320;
            _applyRuleButton.Width = 320;
            _addToDictionaryButton.Width = 320;
            _ignoreIssueButton.Width = 320;
            _ignoreRulePhraseButton.Width = 320;
            _terminologyButton.Height = 27;
            _terminologyButton.Width = 320;
            _applyButton.Margin = new Padding(0, 1, 0, 1);
            _applyRuleButton.Margin = new Padding(0, 1, 0, 1);
            _addToDictionaryButton.Margin = new Padding(0, 1, 0, 1);
            _ignoreIssueButton.Margin = new Padding(0, 1, 0, 1);
            _ignoreRulePhraseButton.Margin = new Padding(0, 1, 0, 1);
            _terminologyButton.Margin = new Padding(0, 1, 0, 1);
            _settingsButton.Margin = new Padding(0, 1, 0, 1);
            _personalDictionaryButton.Margin = new Padding(0, 1, 0, 1);
            footer.Controls.Add(_applyButton);
            footer.Controls.Add(_applyRuleButton);
            footer.Controls.Add(_addToDictionaryButton);
            footer.Controls.Add(_ignoreIssueButton);
            footer.Controls.Add(_ignoreRulePhraseButton);
            footer.Controls.Add(_terminologyButton);
            footer.Controls.Add(_settingsButton);
            footer.Controls.Add(_personalDictionaryButton);
            Action resizeFooter = () =>
            {
                int availableWidth = Math.Max(170, footer.ClientSize.Width -
                    footer.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);
                foreach (Control child in footer.Controls) child.Width = availableWidth;
            };
            footer.Resize += (sender, args) => resizeFooter();
            Resize += (sender, args) => resizeFooter();

            AddLayoutRow(header, 54F, SizeType.Absolute);
            AddLayoutRow(actions, 56F, SizeType.Absolute);
            AddLayoutRow(_status, 30F, SizeType.Absolute);
            AddLayoutRow(_captureProgress, 8F, SizeType.Absolute);
            AddLayoutRow(issueHeader, 28F, SizeType.Absolute);
            AddLayoutRow(_issues, 42F, SizeType.Percent);
            AddLayoutRow(_details, 23F, SizeType.Percent);
            AddLayoutRow(suggestionHeader, 24F, SizeType.Absolute);
            AddLayoutRow(_suggestions, 19F, SizeType.Percent);
            AddLayoutRow(footer, 186F, SizeType.Absolute);
            Controls.Add(_layout);
        }

        private AnalysisOptions CreateAnalysisOptions()
        {
            return _preferences.CreateAnalysisOptions();
        }

        private async void SettingsButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new Form
            {
                Text = "تنظیمات ویراستاری فارسی",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(470, 540),
                Font = new Font("Tahoma", 9F)
            })
            {
                var categoryLabel = new Label { Text = "دسته‌های فعال برای بررسی", Left = 18, Top = 14, Width = 430, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var categories = new CheckedListBox
                {
                    Left = 18, Top = 40, Width = 430, Height = 245,
                    CheckOnClick = true, RightToLeft = RightToLeft.Yes,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Tahoma", 8.5F)
                };
                var categoryOrder = Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>().ToList();
                foreach (IssueCategory category in categoryOrder)
                    categories.Items.Add(FriendlyCategoryName(category), _preferences.IsCategoryEnabled(category));

                var confidenceLabel = new Label { Text = "حداقل سطح اطمینان", Left = 18, Top = 294, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var confidence = new ComboBox { Left = 238, Top = 292, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
                confidence.Items.AddRange(new object[] { "همه موارد و پیشنهادهای مشکوک", "پیشنهادهای سبکی به بعد", "خطاهای محتمل به بعد", "فقط خطاهای قطعی" });
                confidence.SelectedIndex = (int)_preferences.MinimumConfidence;

                var maxIssuesLabel = new Label { Text = "حداکثر تعداد ایرادها", Left = 18, Top = 328, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var maxIssues = new NumericUpDown { Left = 238, Top = 326, Width = 210, Minimum = 1, Maximum = 100000, Increment = 500, Value = _preferences.MaximumIssues };
                var maxSuggestionsLabel = new Label { Text = "تعداد پیشنهاد برای هر ایراد", Left = 18, Top = 362, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var maxSuggestions = new NumericUpDown { Left = 238, Top = 360, Width = 210, Minimum = 0, Maximum = 100, Value = _preferences.MaximumSuggestions };
                var informational = new CheckBox { Text = "نمایش هشدارها و پیشنهادهای اطلاعاتی", Left = 18, Top = 398, Width = 430, Height = 25, Checked = _preferences.IncludeInformational, TextAlign = ContentAlignment.MiddleRight };
                var automatic = new CheckBox { Text = "بازبینی خودکار پس از ویرایش متن", Left = 18, Top = 428, Width = 430, Height = 25, Checked = _preferences.AutomaticRecheck, TextAlign = ContentAlignment.MiddleRight };
                var longSentenceWarnings = new CheckBox { Text = "هشدار جمله‌های طولانی (پیش‌فرض خاموش)", Left = 18, Top = 458, Width = 430, Height = 25, Checked = _preferences.EnableLongSentenceWarnings, TextAlign = ContentAlignment.MiddleRight };
                var save = new Button { Text = "ذخیره تنظیمات", Left = 238, Top = 496, Width = 210, Height = 30, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "انصراف", Left = 18, Top = 496, Width = 210, Height = 30, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { categoryLabel, categories, confidenceLabel, confidence,
                    maxIssuesLabel, maxIssues, maxSuggestionsLabel, maxSuggestions, informational, automatic,
                    longSentenceWarnings, save, cancel });
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                ApplyDialogPalette(dialog);
                categories.BackColor = _colorTheme == "Dark" ? Color.FromArgb(43, 56, 72) : Color.White;
                categories.ForeColor = dialog.ForeColor;
                informational.ForeColor = dialog.ForeColor;
                automatic.ForeColor = dialog.ForeColor;
                longSentenceWarnings.ForeColor = dialog.ForeColor;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                var updated = new ProofreaderPreferences
                {
                    MinimumConfidence = (IssueConfidence)confidence.SelectedIndex,
                    IncludeInformational = informational.Checked,
                    AutomaticRecheck = automatic.Checked,
                    EnableLongSentenceWarnings = longSentenceWarnings.Checked,
                    MaximumIssues = Decimal.ToInt32(maxIssues.Value),
                    MaximumSuggestions = Decimal.ToInt32(maxSuggestions.Value)
                };
                for (int i = 0; i < categoryOrder.Count; i++)
                    updated.SetCategoryEnabled(categoryOrder[i], categories.GetItemChecked(i));
                try
                {
                    updated.Save();
                    _preferences = updated;
                    _status.Text = "تنظیمات ویراستاری ذخیره شد؛ نتایج سند در حال به‌روزرسانی است…";
                    if (_snapshot != null) await AnalyzeAsync(false);
                }
                catch (Exception ex)
                {
                    _status.Text = "ذخیره تنظیمات انجام نشد: " + ex.Message;
                }
            }
        }

        private string AppearanceSettingsPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersianProofreader", "appearance.ini"); }
        }

        private void LoadAppearancePreferences()
        {
            try
            {
                string path = AppearanceSettingsPath;
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2) continue;
                    if (parts[0] == "theme" && (parts[1] == "Light" || parts[1] == "Dark")) _colorTheme = parts[1];
                }
            }
            catch { _colorTheme = "Light"; }
        }

        private void SaveAppearancePreferences()
        {
            string path = AppearanceSettingsPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllLines(temp, new[] { "theme=" + _colorTheme });
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public void ToggleThemeFromRibbon()
        {
            _colorTheme = _colorTheme == "Dark" ? "Light" : "Dark";
            try { SaveAppearancePreferences(); }
            catch (Exception ex) { _status.Text = "ذخیره پوسته انجام نشد: " + ex.Message; }
            ApplyVisualTheme();
        }

        public string GetThemeRibbonLabel()
        {
            return _colorTheme == "Dark" ? "تغییر به حالت روز" : "تغییر به حالت شب";
        }

        public string GetThemeRibbonImage()
        {
            return _colorTheme == "Dark" ? "Sun" : "Moon";
        }

        private void AppearanceButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new Form
            {
                Text = "تنظیمات ظاهر ویراستار فارسی",
                Width = 330,
                Height = 175,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                Font = new Font("Tahoma", 9F)
            })
            {
                var themeLabel = new Label { Text = "حالت نمایش", Left = 18, Top = 18, Width = 270, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var theme = new ComboBox { Left = 18, Top = 45, Width = 270, DropDownStyle = ComboBoxStyle.DropDownList };
                theme.Items.Add("روز"); theme.Items.Add("شب");
                theme.SelectedIndex = _colorTheme == "Dark" ? 1 : 0;
                var ok = new Button { Text = "ذخیره", Left = 174, Top = 91, Width = 114, Height = 30, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "انصراف", Left = 18, Top = 91, Width = 114, Height = 30, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { themeLabel, theme, ok, cancel });
                dialog.AcceptButton = ok; dialog.CancelButton = cancel;
                ApplyDialogPalette(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _colorTheme = theme.SelectedIndex == 1 ? "Dark" : "Light";
                try { SaveAppearancePreferences(); }
                catch (Exception ex) { _status.Text = "ذخیره تنظیمات ظاهر انجام نشد: " + ex.Message; }
                ApplyVisualTheme();
            }
        }

        private void ApplyDialogPalette(Form dialog)
        {
            bool dark = _colorTheme == "Dark";
            dialog.BackColor = dark ? Color.FromArgb(29, 39, 52) : Color.FromArgb(246, 249, 252);
            dialog.ForeColor = dark ? Color.FromArgb(235, 241, 247) : Color.FromArgb(35, 51, 68);
            foreach (Control control in dialog.Controls)
            {
                control.ForeColor = dialog.ForeColor;
                if (control is ComboBox) { control.BackColor = dark ? Color.FromArgb(43, 56, 72) : Color.White; }
                if (control is Button) StyleButton((Button)control, dark ? Color.FromArgb(48, 73, 94) : Color.FromArgb(225, 235, 243), dialog.ForeColor);
            }
        }

        private void ApplyVisualTheme()
        {
            if (_layout == null) return;
            bool dark = _colorTheme == "Dark";
            bool classic = false;
            Color page = dark ? Color.FromArgb(22, 30, 41) : Color.FromArgb(244, 247, 250);
            Color surface = dark ? Color.FromArgb(31, 43, 57) : Color.White;
            Color raised = dark ? Color.FromArgb(40, 54, 70) : Color.FromArgb(248, 250, 252);
            Color text = dark ? Color.FromArgb(232, 239, 246) : Color.FromArgb(37, 52, 69);
            Color muted = dark ? Color.FromArgb(177, 193, 208) : Color.FromArgb(91, 108, 126);
            Color accent = dark ? Color.FromArgb(36, 166, 157) : Color.FromArgb(14, 116, 144);
            Color accentText = Color.White;
            BackColor = page; _layout.BackColor = page;
            ApplyControlPalette(_layout, page, surface, raised, text, muted, accent, accentText, classic);
            StyleButton(_analyzeButton, accent, accentText);
            StyleButton(_applyButton, accent, accentText);
            StyleButton(_applyRuleButton, dark ? Color.FromArgb(53, 87, 119) : Color.FromArgb(37, 77, 117), Color.White);
            StyleButton(_analyzeSelectionButton, raised, text);
            StyleButton(_paragraphCheckButton, raised, text);
            StyleButton(_paragraphFixButton, raised, text);
            StyleButton(_addToDictionaryButton, raised, text);
            StyleButton(_ignoreIssueButton, raised, text);
            StyleButton(_ignoreRulePhraseButton, raised, text);
            StyleButton(_terminologyButton, raised, text);
            StyleButton(_settingsButton, raised, text);
            StyleButton(_personalDictionaryButton, raised, text);
            if (classic) SetClassicButtonBorders(_layout);
            else SetModernButtonStyles(_layout, dark);
            _issues.Invalidate();
        }

        private static void SetModernButtonStyles(Control parent, bool dark)
        {
            foreach (Control control in parent.Controls)
            {
                Button button = control as Button;
                if (button != null)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                    button.FlatAppearance.MouseOverBackColor = dark ? Color.FromArgb(54, 78, 96) : Color.FromArgb(221, 239, 246);
                    button.FlatAppearance.MouseDownBackColor = dark ? Color.FromArgb(68, 96, 116) : Color.FromArgb(195, 222, 234);
                    button.Padding = new Padding(6, 2, 6, 2);
                    button.Font = new Font("Tahoma", 8.5F, FontStyle.Bold);
                }
                if (control.HasChildren) SetModernButtonStyles(control, dark);
            }
        }

        private static void SetClassicButtonBorders(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                Button button = control as Button;
                if (button != null)
                {
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 1;
                    button.FlatAppearance.BorderColor = Color.FromArgb(116, 132, 148);
                }
                if (control.HasChildren) SetClassicButtonBorders(control);
            }
        }

        private void ApplyControlPalette(Control parent, Color page, Color surface, Color raised, Color text, Color muted, Color accent, Color accentText, bool classic)
        {
            foreach (Control control in parent.Controls)
            {
                if (control.Name == "ppHeader")
                {
                    control.BackColor = _colorTheme == "Dark" ? Color.FromArgb(13, 23, 35) : (classic ? Color.FromArgb(47, 65, 84) : Color.FromArgb(24, 48, 73));
                    foreach (Control child in control.Controls) child.ForeColor = Color.White;
                    continue;
                }
                else if (control is TableLayoutPanel || control is Panel || control is FlowLayoutPanel) control.BackColor = page;
                else if (control == _issues || control == _suggestions)
                {
                    control.BackColor = surface; control.ForeColor = text;
                    ListBox list = control as ListBox;
                    if (list != null) list.BorderStyle = classic ? BorderStyle.FixedSingle : BorderStyle.None;
                }
                else if (control == _details)
                {
                    _details.BackColor = raised; _details.ForeColor = text;
                    _details.BorderStyle = classic ? BorderStyle.FixedSingle : BorderStyle.None;
                }
                else if (control == _status) { _status.BackColor = raised; _status.ForeColor = muted; }
                else if (control == _categoryFilter) { _categoryFilter.BackColor = surface; _categoryFilter.ForeColor = text; }
                else if (control is Label) { control.ForeColor = text; if (control != _status) control.BackColor = Color.Transparent; }
                else { control.BackColor = surface; control.ForeColor = text; }
                if (control.HasChildren) ApplyControlPalette(control, page, surface, raised, text, muted, accent, accentText, classic);
            }
            _issueCount.ForeColor = muted;
            _suggestionHeading.ForeColor = text;
        }

        private void AddLayoutRow(Control control, float height, SizeType sizeType)
        {
            int row = _layout.RowStyles.Count;
            _layout.RowStyles.Add(new RowStyle(sizeType, height));
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(2);
            _layout.Controls.Add(control, 0, row);
        }

        private static TableLayoutPanel CreateTwoColumnPanel(Control first, Control second)
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                RightToLeft = RightToLeft.Yes,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            first.Dock = DockStyle.Fill;
            second.Dock = DockStyle.Fill;
            panel.Controls.Add(first, 0, 0);
            panel.Controls.Add(second, 1, 0);
            return panel;
        }

        private sealed class CategoryFilterItem
        {
            public IssueCategory? Category { get; private set; }
            private readonly string _label;
            public CategoryFilterItem(IssueCategory? category, string label)
            {
                Category = category;
                _label = label;
            }
            public override string ToString() { return _label; }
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
                case "PUNC-REVERSED-PERSIAN-GUILLEMETS": return "جهت گیومه‌های فارسی برعکس است";
                default: return string.IsNullOrWhiteSpace(fallback) ? "ایراد نگارشی" : fallback;
            }
        }



        private string IgnoredIssueKey(TextIssue issue, WordTextSnapshot snapshot)
        {
            if (issue == null || snapshot == null) return string.Empty;
            int absoluteStart = snapshot.WordStart + issue.StartOffset;
            return issue.RuleId + "\u001f" +
                absoluteStart.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\u001f" +
                (issue.OriginalText ?? string.Empty);
        }

        private IEnumerable<TextIssue> FilterIgnoredIssues(IEnumerable<TextIssue> issues)
        {
            if (issues == null) return Enumerable.Empty<TextIssue>();
            return issues.Where(issue =>
                !(_snapshot != null && _ignoredIssueKeys.Contains(IgnoredIssueKey(issue, _snapshot))) &&
                !_ignoredRulePhraseStore.Contains(issue.RuleId, issue.OriginalText));
        }

        private void IgnoreSelectedIssue_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || _snapshot == null) return;

            Word.Document document = null;
            Word.Range range = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document) ||
                    !TryGetCurrentIssueRange(document, _snapshot, selected.Issue, out range))
                {
                    _status.Text = "سند یا محل این مورد تغییر کرده است؛ ابتدا دوباره بررسی کنید.";
                    return;
                }

                _ignoredDocumentFullName = _snapshotDocumentFullName;
                _ignoredIssueKeys.Add(IgnoredIssueKey(selected.Issue, _snapshot));
                _currentIssues = FilterIgnoredIssues(_currentIssues).ToList();
                foreach (CorrectionSuggestion suggestion in selected.Issue.Suggestions ?? new CorrectionSuggestion[0])
                    if (suggestion != null)
                        RecordLearningFeedback(selected.Issue.RuleId, suggestion.Replacement, UserDecision.Rejected);

                RefreshIssueList(true);
                _status.Text = "این مورد در همین سند نادیده گرفته شد؛ با تغییر متن یا محل آن ممکن است دوباره بررسی شود.";
            }
            catch (Exception ex)
            {
                _status.Text = "نادیده گرفتن مورد انجام نشد: " + ex.Message;
            }
            finally
            {
                if (range != null) SafeReleaseComObject(range);
                if (document != null) SafeReleaseComObject(document);
            }
        }

        private void IgnoreRuleForPhrase_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || selected.Issue == null || _snapshot == null ||
                selected.Issue.Category == IssueCategory.Spelling ||
                string.IsNullOrWhiteSpace(selected.Issue.RuleId) ||
                string.IsNullOrWhiteSpace(selected.Issue.OriginalText)) return;

            Word.Document document = null;
            Word.Range range = null;
            bool added = false;
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document) ||
                    !TryGetCurrentIssueRange(document, _snapshot, selected.Issue, out range))
                {
                    _status.Text = "سند یا محل این مورد تغییر کرده است؛ ابتدا دوباره بررسی کنید.";
                    return;
                }

                added = _ignoredRulePhraseStore.Add(selected.Issue.RuleId, selected.Issue.OriginalText);
                if (added)
                {
                    try { _ignoredRulePhraseStore.Save(); }
                    catch
                    {
                        _ignoredRulePhraseStore.Remove(selected.Issue.RuleId, selected.Issue.OriginalText);
                        throw;
                    }
                }

                foreach (CorrectionSuggestion suggestion in selected.Issue.Suggestions ?? new CorrectionSuggestion[0])
                    if (suggestion != null)
                        RecordLearningFeedback(selected.Issue.RuleId, suggestion.Replacement, UserDecision.Rejected);

                _currentIssues = FilterIgnoredIssues(_currentIssues).ToList();
                RefreshIssueList(true);
                _status.Text = added
                    ? "این قاعده برای عبارت «" + selected.Issue.OriginalText + "» به‌صورت دائمی نادیده گرفته می‌شود."
                    : "این قاعده برای همین عبارت از قبل در فهرست نادیده‌گرفته‌شده‌ها ثبت شده است.";
            }
            catch (Exception ex)
            {
                _status.Text = "ثبت نادیده‌گرفتن دائمی انجام نشد: " + ex.Message;
            }
            finally
            {
                if (range != null) SafeReleaseComObject(range);
                if (document != null) SafeReleaseComObject(document);
            }
        }

        private void AddToPersonalDictionary_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || selected.Issue.Category != IssueCategory.Spelling) return;
            if (_cancellation != null)
            {
                _status.Text = "ابتدا بررسی جاری را تمام یا متوقف کنید؛ سپس واژه را به واژه‌نامه بیفزایید.";
                return;
            }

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
                string acceptedWord = selected.Issue.OriginalText;
                bool added = vocabulary.Add(acceptedWord);
                if (added) vocabulary.Save(path);

                foreach (CorrectionSuggestion suggestion in selected.Issue.Suggestions ?? new CorrectionSuggestion[0])
                    if (suggestion != null)
                        RecordLearningFeedback(selected.Issue.RuleId, suggestion.Replacement, UserDecision.Rejected);

                // Invalidate in-flight incremental work before replacing the engine.
                // The revision owns/disposes its token source; cancellation is cooperative.
                _incrementalRevision++;
                if (_incrementalCancellation != null)
                    _incrementalCancellation.Cancel();

                // The generation check in EnsureBridgeAsync prevents an older factory
                // task from publishing a bridge that was built before this dictionary save.
                _bridgeGeneration++;
                _bridge = null;
                _bridgeInitializationTask = null;

                // Remove every occurrence now, without a costly full-document rescan.
                // Unrelated spelling, grammar, punctuation and half-space findings remain.
                _currentIssues = PersonalVocabularyIssueFilter
                    .RemoveKnownSpellingIssues(_currentIssues, vocabulary).ToList();
                RefreshIssueList(true);

                _status.Text = added
                    ? "واژه «" + acceptedWord + "» ذخیره شد؛ همه موارد همین واژه از فهرست حذف شدند. بررسی بعدی از واژه‌نامه به‌روز استفاده می‌کند."
                    : "این واژه از قبل در واژه‌نامه بود؛ موارد آن از فهرست حذف شدند.";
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

        private async void PersonalDictionaryButton_Click(object sender, EventArgs e)
        {
            if (_cancellation != null ||
                (_bridgeInitializationTask != null && !_bridgeInitializationTask.IsCompleted))
            {
                _status.Text = "ابتدا بررسی جاری را تمام یا متوقف کنید؛ سپس واژه‌نامه را ویرایش کنید.";
                return;
            }

            bool hadSnapshot = _snapshot != null;
            bool changed = false;
            string path = PersianProofreader.Core.Spelling.ApplicationPaths.PersonalVocabularyPath;
            PersianProofreader.Core.Spelling.PersonalVocabulary vocabulary;
            try
            {
                vocabulary = PersianProofreader.Core.Spelling.PersonalVocabulary.Load(path);
            }
            catch (Exception ex)
            {
                // A damaged or temporarily inaccessible user dictionary must not escape
                // this async-void UI event and destabilize Word. Never overwrite the file
                // automatically; let the user inspect or restore it first.
                _status.Text = "واژه‌نامه شخصی قابل خواندن نیست؛ فایل اصلی بدون تغییر باقی ماند.";
                MessageBox.Show(this,
                    "فایل واژه‌نامه شخصی باز نشد. برای جلوگیری از حذف ناخواستهٔ واژه‌ها، هیچ تغییری در آن انجام نشد.\r\n\r\n" + ex.Message,
                    "خطا در خواندن واژه‌نامه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var dialog = new Form
            {
                Text = "مدیریت واژه‌نامه شخصی",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(470, 430),
                Font = new Font("Tahoma", 9F)
            })
            {
                var heading = new Label { Text = "واژه‌های پذیرفته‌شده فقط در پروفایل محلی شما ذخیره می‌شوند.", Left = 18, Top = 12, Width = 430, Height = 25, TextAlign = ContentAlignment.MiddleRight };
                var words = new ListBox { Left = 18, Top = 42, Width = 430, Height = 245, RightToLeft = RightToLeft.Yes, HorizontalScrollbar = true };
                var wordBox = new TextBox { Left = 18, Top = 296, Width = 430, RightToLeft = RightToLeft.Yes };
                var count = new Label { Left = 18, Top = 326, Width = 430, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var add = new Button { Text = "افزودن واژه", Left = 338, Top = 354, Width = 110, Height = 30 };
                var remove = new Button { Text = "حذف انتخاب‌شده", Left = 218, Top = 354, Width = 112, Height = 30 };
                var import = new Button { Text = "ورود از فایل", Left = 108, Top = 354, Width = 102, Height = 30 };
                var export = new Button { Text = "خروجی گرفتن", Left = 18, Top = 354, Width = 82, Height = 30 };
                var close = new Button { Text = "بستن", Left = 18, Top = 392, Width = 430, Height = 28, DialogResult = DialogResult.OK };

                Action refresh = () =>
                {
                    words.BeginUpdate();
                    words.Items.Clear();
                    foreach (string word in vocabulary.GetWords().OrderBy(x => x, StringComparer.Ordinal))
                        words.Items.Add(word);
                    words.EndUpdate();
                    count.Text = "تعداد واژه‌ها: " + ToPersianDigits(vocabulary.GetWords().Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    remove.Enabled = words.Items.Count > 0;
                };
                Action saveChanges = () =>
                {
                    vocabulary.Save(path);
                    changed = true;
                    refresh();
                };
                add.Click += (s, args) =>
                {
                    try
                    {
                        if (!vocabulary.Add(wordBox.Text))
                        {
                            _status.Text = "واژه خالی است یا از قبل در واژه‌نامه وجود دارد.";
                            return;
                        }
                        saveChanges();
                        wordBox.Clear();
                        _status.Text = "واژه به واژه‌نامه شخصی افزوده شد.";
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                };
                remove.Click += (s, args) =>
                {
                    try
                    {
                        string selected = words.SelectedItem as string;
                        if (string.IsNullOrEmpty(selected)) return;
                        if (MessageBox.Show(dialog, "واژه «" + selected + "» از واژه‌نامه شخصی حذف شود؟",
                            "تأیید حذف", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                            MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                        if (vocabulary.Remove(selected)) saveChanges();
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                };
                import.Click += (s, args) =>
                {
                    using (var picker = new OpenFileDialog
                    {
                        Title = "ورود واژه‌ها",
                        Filter = "فایل متنی (*.txt)|*.txt|همه فایل‌ها (*.*)|*.*",
                        CheckFileExists = true,
                        Multiselect = false
                    })
                    {
                        if (picker.ShowDialog(dialog) != DialogResult.OK) return;
                        try
                        {
                            int added = 0;
                            foreach (string line in File.ReadAllLines(picker.FileName))
                                if (vocabulary.Add(line)) added++;
                            if (added > 0) saveChanges();
                            _status.Text = "ورود واژه‌ها انجام شد • " + ToPersianDigits(added.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " واژه جدید";
                        }
                        catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                export.Click += (s, args) =>
                {
                    using (var picker = new SaveFileDialog
                    {
                        Title = "خروجی واژه‌نامه شخصی",
                        Filter = "فایل متنی (*.txt)|*.txt",
                        DefaultExt = "txt",
                        AddExtension = true,
                        FileName = "personal-vocabulary.txt"
                    })
                    {
                        if (picker.ShowDialog(dialog) != DialogResult.OK) return;
                        try
                        {
                            File.WriteAllLines(picker.FileName,
                                vocabulary.GetWords().OrderBy(x => x, StringComparer.Ordinal));
                            _status.Text = "خروجی واژه‌نامه شخصی ذخیره شد.";
                        }
                        catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                dialog.Controls.AddRange(new Control[] { heading, words, wordBox, count, add, remove, import, export, close });
                dialog.AcceptButton = add;
                dialog.CancelButton = close;
                ApplyDialogPalette(dialog);
                words.BackColor = _colorTheme == "Dark" ? Color.FromArgb(43, 56, 72) : Color.White;
                words.ForeColor = dialog.ForeColor;
                refresh();
                dialog.ShowDialog(this);
            }

            if (changed)
            {
                _incrementalRevision++;
                if (_incrementalCancellation != null)
                    _incrementalCancellation.Cancel();
                _bridgeGeneration++;
                _bridge = null;
                _bridgeInitializationTask = null;
                ClearDocumentFindings();
                _status.Text = "واژه‌نامه شخصی به‌روزرسانی شد؛ در حال بررسی دوباره سند…";
                if (hadSnapshot) await AnalyzeAsync(false);
            }
        }

        private async void ApplyRuleSuggestions_Click(object sender, EventArgs e)
        {
            if (_snapshot == null || _currentIssues == null || _refreshingAfterEdit) return;

            // The same overlap-aware planner drives both button availability and execution.
            // A group action is never allowed to degrade into a single silent correction.
            var safe = BuildSafeBatchCandidates();
            if (safe.Count < 2)
            {
                _status.Text = "برای اصلاح گروهی دست‌کم دو اصلاح مستقل و بدون هم‌پوشانی لازم است؛ موردهای باقی‌مانده را جداگانه بررسی کنید.";
                _applyRuleButton.Enabled = false;
                return;
            }

            var preview = new System.Text.StringBuilder();
            preview.AppendLine("فقط پیشنهادهای قطعی و امن از همهٔ دسته‌ها اعمال می‌شوند.");
            preview.AppendLine("تعداد تغییرها: " + safe.Count);
            preview.AppendLine();
            foreach (BatchCandidate candidate in safe.Take(12))
                preview.AppendLine("«" + candidate.Issue.OriginalText + "»  ←  «" +
                    (candidate.Suggestion.Replacement ?? string.Empty) + "»");
            if (safe.Count > 12) preview.AppendLine("و " + (safe.Count - 12) + " مورد دیگر…");
            preview.AppendLine();
            preview.Append("پیش از هر تغییری، تمام محل‌ها اعتبارسنجی می‌شوند. ادامه می‌دهید؟");

            if (MessageBox.Show(preview.ToString(), "پیش‌نمایش اصلاح گروهی",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            Word.Document document = null;
            var validatedRanges = new List<Tuple<BatchCandidate, Word.Range>>();
            Word.UndoRecord undoRecord = null;
            bool customUndoStarted = false;
            int applied = 0;
            bool batchFailed = false;
            bool undoFinalizationFailed = false;
            bool refreshAfterUncertainMutation = false;
            string batchFailureStatus = null;
            var appliedTargets = new List<Tuple<BatchCandidate, Word.Range>>();
            var appliedFeedback = new List<Tuple<string, string, UserDecision>>();
            try
            {
                document = _word.ActiveDocument;
                if (document == null || !IsSnapshotCurrent(document))
                {
                    _status.Text = "سند پس از بررسی تغییر کرده است؛ برای اصلاح گروهی دوباره بررسی کنید.";
                    return;
                }

                // Validate every target before the first mutation. A stale later range must
                // never leave the document half-edited merely because it was discovered late.
                foreach (BatchCandidate candidate in safe.OrderByDescending(x => x.Issue.StartOffset))
                {
                    object start = _snapshot.GetAbsoluteStart(candidate.Issue);
                    object end = _snapshot.GetAbsoluteEnd(candidate.Issue);
                    Word.Range range = document.Range(ref start, ref end);
                    if (!string.Equals(range.Text ?? string.Empty,
                        candidate.Issue.OriginalText, StringComparison.Ordinal))
                    {
                        SafeReleaseComObject(range);
                        throw new InvalidOperationException("یکی از بخش‌های متن تغییر کرده است؛ هیچ تغییری اعمال نشد.");
                    }
                    validatedRanges.Add(Tuple.Create(candidate, range));
                }

                // Word groups the entire batch into one Undo operation.
                undoRecord = _word.UndoRecord;
                undoRecord.StartCustomRecord("ویراستار فارسی - اصلاح گروهی");
                customUndoStarted = true;

                foreach (var target in validatedRanges)
                {
                    string replacement = target.Item1.Suggestion.Replacement ?? string.Empty;
                    target.Item2.Text = replacement;
                    applied++;
                    appliedTargets.Add(target);
                    // Feedback is committed only for replacements that remain applied
                    // after the transaction completes.
                    appliedFeedback.Add(Tuple.Create(target.Item1.Issue.RuleId,
                        replacement, UserDecision.Accepted));
                }
            }
            catch (Exception ex)
            {
                batchFailed = true;
                if (validatedRanges.Count > 0)
                {
                    // Roll back all validated ranges, including a setter that mutated
                    // Word and then threw before it could be added to appliedTargets.
                    int initiallyAppliedCount = 0;
                    foreach (var target in validatedRanges)
                    {
                        try
                        {
                            if (string.Equals(target.Item2.Text ?? string.Empty,
                                target.Item1.Suggestion.Replacement ?? string.Empty, StringComparison.Ordinal))
                                initiallyAppliedCount++;
                        }
                        catch { /* The detailed inspection below records the failure. */ }
                    }
                    var rollbackErrors = new List<string>();
                    // Include every validated target, not only setters that returned
                    // successfully: Word COM may mutate a range and then throw.
                    // Reverse the descending-offset write order (ascending offsets)
                    // while restoring so earlier positions remain stable.
                    for (int i = validatedRanges.Count - 1; i >= 0; i--)
                    {
                        var target = validatedRanges[i];
                        string replacement = target.Item1.Suggestion.Replacement ?? string.Empty;
                        try
                        {
                            string liveText = target.Item2.Text ?? string.Empty;
                            if (string.Equals(liveText, replacement, StringComparison.Ordinal))
                                target.Item2.Text = target.Item1.Issue.OriginalText;
                            else if (!string.Equals(liveText, target.Item1.Issue.OriginalText, StringComparison.Ordinal))
                                rollbackErrors.Add("متن زندهٔ یکی از محدوده‌ها با متن اصلی و جایگزین تطبیق ندارد؛ بازگردانی خودکار آن ایمن نیست.");
                        }
                        catch (Exception rollbackException)
                        {
                            rollbackErrors.Add(rollbackException.Message);
                        }
                    }

                    // Reconstruct the surviving applied set from live ranges. This also
                    // handles a setter that changed Word's text before throwing.
                    appliedTargets.Clear();
                    foreach (var target in validatedRanges)
                    {
                        try
                        {
                            string liveText = target.Item2.Text ?? string.Empty;
                            string replacement = target.Item1.Suggestion.Replacement ?? string.Empty;
                            if (string.Equals(liveText, replacement, StringComparison.Ordinal))
                                appliedTargets.Add(target);
                        }
                        catch (Exception inspectException)
                        {
                            rollbackErrors.Add("خواندن وضعیت یکی از محدوده‌ها ممکن نشد: " + inspectException.Message);
                        }
                    }

                    applied = appliedTargets.Count;
                    appliedFeedback.Clear();
                    foreach (var target in appliedTargets)
                    {
                        appliedFeedback.Add(Tuple.Create(target.Item1.Issue.RuleId,
                            target.Item1.Suggestion.Replacement ?? string.Empty,
                            UserDecision.Accepted));
                    }

                    refreshAfterUncertainMutation = rollbackErrors.Count > 0;
                    int rollbackCompletedCount = Math.Max(0, initiallyAppliedCount - applied);
                    if (applied == 0 && rollbackErrors.Count == 0)
                        batchFailureStatus = "اعمال گروهی با خطا متوقف شد؛ هر " +
                            rollbackCompletedCount + " تغییر اعمال‌شده بازگردانی شد. " + ex.Message;
                    else if (rollbackErrors.Count > 0)
                        batchFailureStatus = "اعمال گروهی با خطا متوقف شد؛ وضعیت بازگردانی همهٔ محدوده‌ها به‌طور قطعی قابل تأیید نیست. " +
                            applied + " محدوده با متن جایگزین شناسایی شد؛ از Undo ورد برای بازگردانی و بررسی سند استفاده کنید. " +
                            ex.Message + " خطاهای بازگردانی: " + string.Join(" | ", rollbackErrors);
                    else
                        batchFailureStatus = "اعمال گروهی با خطا متوقف شد؛ " +
                            rollbackCompletedCount + " تغییر بازگردانی شد و " + applied +
                            " تغییر هنوز اعمال‌شده باقی مانده است. از Undo ورد برای بازگردانی استفاده کنید. " +
                            ex.Message;
                }
                else
                {
                    batchFailureStatus = "اصلاح گروهی انجام نشد: " + ex.Message;
                }
            }
            finally
            {
                if (customUndoStarted)
                {
                    try { undoRecord.EndCustomRecord(); }
                    catch (Exception ex)
                    {
                        undoFinalizationFailed = true;
                        refreshAfterUncertainMutation = refreshAfterUncertainMutation || batchFailed || applied > 0;
                        batchFailureStatus = (batchFailureStatus == null ? string.Empty : batchFailureStatus + " ") +
                            "پایان ثبت Undo با خطا روبه‌رو شد؛ وضعیت Undo را در Word بررسی کنید: " + ex.Message;
                    }
                }
                if (appliedFeedback.Count > 0)
                {
                    try { RecordLearningFeedbackBatch(appliedFeedback); }
                    catch (Exception feedbackException)
                    {
                        batchFailureStatus = (batchFailureStatus == null ? string.Empty : batchFailureStatus + " ") +
                            "تغییرهای سند اعمال شدند، اما ذخیره بازخورد انجام نشد: " + feedbackException.Message;
                    }
                }
                foreach (var target in validatedRanges)
                    if (target.Item2 != null)
                        SafeReleaseComObject(target.Item2);
                if (undoRecord != null)
                    SafeReleaseComObject(undoRecord);
                if (document != null)
                    SafeReleaseComObject(document);
            }

            if (batchFailureStatus != null)
                _status.Text = batchFailureStatus;
            else if (applied > 0 && undoFinalizationFailed)
                _status.Text = "تغییرها اعمال شدند، اما ثبت گروه Undo کامل نشد؛ وضعیت Undo را در Word بررسی کنید.";

            if (applied > 0 || refreshAfterUncertainMutation)
            {
                string finalStatus = batchFailureStatus;
                if (finalStatus == null && applied == safe.Count && !batchFailed && !undoFinalizationFailed)
                    finalStatus = "اصلاح گروهی کامل شد: " + applied + " مورد؛ تمام تغییرها با یک Undo بازگردانی می‌شوند.";
                await RefreshAfterMutationAsync();
                if (!string.IsNullOrEmpty(finalStatus))
                    _status.Text = finalStatus + " فهرست ایرادها بر اساس متن فعلی سند بازسازی شد.";
            }
        }

        public void ApplyParagraphFormattingFromRibbon()
        {
            FixParagraphIndent_Click(this, EventArgs.Empty);
        }

        public void ApplyParagraphJustificationFromRibbon()
        {
            FixParagraphJustification_Click(this, EventArgs.Empty);
        }

        public void CheckParagraphIndentFromRibbon()
        {
            CheckParagraphIndent_Click(this, EventArgs.Empty);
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
                _status.Text = "تورفتگی سطر اول نیازمند اصلاح: " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف غیرخالی (هدف: ۱ سانتی‌متر).";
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
                    _status.Text = "تورفتگی سطر اول تمام پاراگراف‌های غیرخالی روی ۱ سانتی‌متر است.";
                    return;
                }

                string prompt = "تورفتگی سطر اول " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف غیرخالی روی ۱ سانتی‌متر تنظیم شود؟" +
                    Environment.NewLine + Environment.NewLine +
                    "این کار فقط تورفتگی سطر اول را تغییر می‌دهد و تراز متن را دست‌نخورده می‌گذارد.";
                if (MessageBox.Show(prompt, "تأیید اصلاح تورفتگی",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                int changed = ProcessParagraphIndentation(document, true, out scanned);
                _status.Text = "تورفتگی سطر اول " + changed + " پاراگراف تنظیم شد؛ تراز متن تغییر نکرد.";
            }
            catch (Exception ex) { _status.Text = "اصلاح تورفتگی انجام نشد: " + ex.Message; }
            finally
            {
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private void FixParagraphJustification_Click(object sender, EventArgs e)
        {
            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }
                int scanned;
                int needsFix = ProcessParagraphJustification(document, false, out scanned);
                if (needsFix == 0)
                {
                    _status.Text = "تراز دوطرفه تمام پاراگراف‌های غیرخالی فعال است.";
                    return;
                }

                string prompt = "تراز دوطرفه برای " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف غیرخالی اعمال شود؟" + Environment.NewLine + Environment.NewLine +
                    "این فرمان فقط تراز پاراگراف را تغییر می‌دهد و تورفتگی را دست‌نخورده می‌گذارد.";
                if (MessageBox.Show(prompt, "تأیید تراز دوطرفه",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                int changed = ProcessParagraphJustification(document, true, out scanned);
                _status.Text = "تراز دوطرفه " + changed + " پاراگراف تنظیم شد؛ تورفتگی تغییر نکرد.";
            }
            catch (Exception ex) { _status.Text = "تنظیم تراز دوطرفه انجام نشد: " + ex.Message; }
            finally
            {
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }
        }

        private static int ProcessParagraphJustification(Word.Document document, bool apply, out int scanned)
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
                        object alignmentValue = format.GetType().InvokeMember("Alignment",
                            BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance,
                            null, format, null);
                        if (Convert.ToInt32(alignmentValue) == 3) continue;
                        changed++;
                        if (apply)
                            format.GetType().InvokeMember("Alignment",
                                BindingFlags.SetProperty | BindingFlags.Public | BindingFlags.Instance,
                                null, format, new object[] { 3 });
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
                        bool needsIndent = Math.Abs(format.FirstLineIndent - StandardFirstLineIndentPoints) > 0.75f;
                        if (!needsIndent) continue;
                        changed++;
                        if (apply)
                            format.FirstLineIndent = StandardFirstLineIndentPoints;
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
