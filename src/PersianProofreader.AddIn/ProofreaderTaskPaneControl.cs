using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using Microsoft.Win32;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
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
        private LocalLearningStore _learningStore;
        private TerminologyDictionary _terminologyDictionary;
        private OrganizationTerminologyPackage _organizationTerminologyPackage;
        private readonly Button _terminologyButton;
        private readonly Button _settingsButton;
        private readonly Button _themeButton;
        private readonly Button _personalDictionaryButton;
        private ProofreaderPreferences _preferences;
        private string _colorTheme = "Light";
        private readonly Button _analyzeButton;
        private readonly Button _analyzeSelectionButton;
        private readonly Button _analyzeParagraphButton;
        private readonly Label _status;
        private readonly ProgressBar _analysisProgress;
        private readonly ListBox _issues;
        private readonly TextBox _details;
        private readonly ListBox _suggestions;
        private readonly Button _applyButton;
        private readonly TextBox _customReplacementBox;
        private readonly Button _applyCustomReplacementButton;
        private readonly Button _applyRuleButton;
        private readonly Button _addToDictionaryButton;
        private readonly Button _ignoreIssueButton;
        private readonly Button _manageIgnoredButton;
        private TableLayoutPanel _layout;
        private ComboBox _categoryFilter;
        private Label _issueCount;
        private Label _suggestionHeading;
        private const float StandardFirstLineIndentPoints = 28.3465f;
        private CancellationTokenSource _cancellation;
        private WordTextSnapshot _snapshot;
        private WordStorySnapshotCollection _storySnapshots;
        private readonly Dictionary<TextIssue, WordStoryTextSnapshot> _issueStories = new Dictionary<TextIssue, WordStoryTextSnapshot>();
        private string _snapshotDocumentFullName;
        private string _snapshotDocumentText;
        private int _snapshotDocumentStart;
        private Word.WdStoryType _snapshotStoryType = Word.WdStoryType.wdMainTextStory;
        private bool _snapshotCurrentParagraphOnly;
        private IReadOnlyList<TextIssue> _currentIssues = new TextIssue[0];
        private readonly HashSet<string> _ignoredIssueKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _permanentIgnoredIssueKeys = new HashSet<string>(StringComparer.Ordinal);
        private string _ignoredDocumentFullName;
        private readonly Word.ApplicationEvents4_Event _wordEvents;
        private readonly System.Windows.Forms.Timer _incrementalTimer;
        private readonly System.Windows.Forms.Timer _viewportTimer;
        private CancellationTokenSource _incrementalCancellation;
        private int _incrementalRevision;
        private bool _autoAnalysisEnabled;
        private bool _refreshingAfterEdit;
        private readonly WordPageAnalysisCache _pageAnalysisCache = new WordPageAnalysisCache();
        private bool _pageScanMode = true;
        private int _activePageNumber;
        private int _pageScanRevision;
        private CancellationTokenSource _pageCancellation;
        private bool _pageScanPaused;

        public ProofreaderTaskPaneControl(Word.Application word, Func<WordDocumentBridge> bridgeFactory)
        {
            _word = word ?? throw new ArgumentNullException(nameof(word));
            _bridgeFactory = bridgeFactory ?? throw new ArgumentNullException(nameof(bridgeFactory));
            _preferences = ProofreaderPreferences.Load();
            LoadPermanentIgnoredIssues();
            _wordEvents = (Word.ApplicationEvents4_Event)_word;
            _wordEvents.WindowSelectionChange += Word_WindowSelectionChange;
            _wordEvents.DocumentChange += Word_DocumentChange;
            _incrementalTimer = new System.Windows.Forms.Timer { Interval = 700 };
            _incrementalTimer.Tick += IncrementalTimer_Tick;
            _viewportTimer = new System.Windows.Forms.Timer { Interval = 1200 };
            _viewportTimer.Tick += ViewportTimer_Tick;
            _viewportTimer.Start();
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            RightToLeft = RightToLeft.Yes;
            BackColor = Color.White;
            Font = new Font("Tahoma", 9F);

            _analyzeButton = new Button { Text = "بررسی صفحه جاری", Height = 48, Enabled = true };
            _analyzeSelectionButton = new Button { Text = "بررسی کل سند", Height = 48 };
            _analyzeParagraphButton = new Button { Text = "بررسی پاراگراف جاری", Height = 36, Visible = false };
            _analysisProgress = new ProgressBar
            {
                Minimum = 0, Maximum = 100, Value = 0,
                Dock = DockStyle.Fill, Visible = false,
                Style = ProgressBarStyle.Continuous
            };
            _status = new AccessibleStatusLabel
            {
                Text = "برای شروع، سند را بررسی کنید.",
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.FromArgb(232, 241, 248),
                ForeColor = Color.FromArgb(44, 69, 92),
                Padding = new Padding(9, 0, 9, 0),
                AutoEllipsis = true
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
            _customReplacementBox = new TextBox { RightToLeft = RightToLeft.Yes, AccessibleName = "متن اصلاح دستی" };
            _applyCustomReplacementButton = new Button { Text = "اعمال و ثبت ویرایش دستی", Enabled = false };
            _applyRuleButton = new Button { Text = "اصلاح گروهی موارد قطعی و امن", Enabled = false };
            _addToDictionaryButton = new Button { Text = "افزودن واژه به واژه‌نامه شخصی", Visible = false };
            _ignoreIssueButton = new Button { Text = "نادیده گرفتن این مورد", Visible = false, Enabled = false };
            _manageIgnoredButton = new Button { Text = "مدیریت موارد نادیده‌گرفته‌شده" };
            _terminologyButton = new Button { Text = "مدیریت واژه‌نامه تخصصی" };
            _settingsButton = new Button { Text = "تنظیمات ⚙" };
            _themeButton = new Button { Text = "☾", Width = 34, Height = 26, AccessibleName = "تغییر پوسته شب و روز" };
            _personalDictionaryButton = new Button { Text = "مدیریت واژه‌نامه شخصی" };
            _categoryFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 132, Font = new Font("Tahoma", 8F) };
            _categoryFilter.Items.Add(new CategoryFilterItem(null, "همه دسته‌ها"));
            foreach (IssueCategory category in Enum.GetValues(typeof(IssueCategory)))
                _categoryFilter.Items.Add(new CategoryFilterItem(category, FriendlyCategoryName(category)));
            _categoryFilter.SelectedIndex = 0;
            _issues.AccessibleName = "موارد شناسایی‌شده";
            _issues.AccessibleDescription = "فهرست ایرادهای صفحهٔ جاری؛ با کلیدهای جهت‌نما مورد موردنظر را انتخاب کنید."; 
            _suggestions.AccessibleName = "پیشنهادهای اصلاح";
            _suggestions.AccessibleDescription = "پیشنهادهای مربوط به مورد انتخاب‌شده؛ برای انتخاب از کلیدهای جهت‌نما استفاده کنید."; 
            _details.AccessibleName = "توضیحات ایراد انتخاب‌شده";
            _details.AccessibleDescription = "شرح قاعده و نمونهٔ متن دارای ایراد."; 
            _analysisProgress.AccessibleName = "پیشرفت بررسی صفحه";
            _analysisProgress.AccessibleDescription = "درصد پیشرفت بررسی صفحهٔ جاری."; 
            _categoryFilter.AccessibleName = "فیلتر دسته‌بندی ایرادها";
            _categoryFilter.AccessibleDescription = "با انتخاب دسته، فهرست ایرادها محدود می‌شود."; 
            _status.AccessibleName = "وضعیت بررسی";
            _status.AccessibleDescription = "وضعیت جاری عملیات نویسا."; 
            _status.AccessibleRole = AccessibleRole.StatusBar;
            _issueCount = new Label
            {
                Text = "۰ مورد",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(91, 108, 126),
                Font = new Font("Tahoma", 8F, FontStyle.Bold)
            };
            _issueCount.AccessibleName = "تعداد موارد شناسایی‌شده";
            _issueCount.AccessibleDescription = "تعداد ایرادهای فهرست‌شده در صفحهٔ جاری.";
            _customReplacementBox.AccessibleDescription = "جایگزین دلخواه؛ با ثبت آن، ترجیح فقط به‌صورت محلی ذخیره می‌شود.";
            _applyRuleButton.AccessibleDescription = "اصلاح گروهی فقط برای موارد قطعی و امن، پس از تأیید کاربر.";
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
            StyleButton(_analyzeParagraphButton, Color.FromArgb(225, 235, 243), Color.FromArgb(34, 57, 78));
            StyleButton(_applyButton, Color.FromArgb(14, 116, 144), Color.White);
            StyleButton(_applyRuleButton, Color.FromArgb(37, 77, 117), Color.White);
            StyleButton(_addToDictionaryButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_ignoreIssueButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_manageIgnoredButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_terminologyButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_settingsButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_themeButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            StyleButton(_personalDictionaryButton, Color.FromArgb(235, 241, 246), Color.FromArgb(44, 69, 92));
            _issues.DrawItem += Issues_DrawItem;
            LoadAppearancePreferences();
            BuildProfessionalLayout();
            ApplyVisualTheme();
            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            _analyzeButton.Click += AnalyzeButton_Click;
            _analyzeSelectionButton.Click += AnalyzeSelectionButton_Click;
            _analyzeParagraphButton.Click += AnalyzeParagraphButton_Click;
            _issues.SelectedIndexChanged += Issues_SelectedIndexChanged;
            _suggestions.SelectedIndexChanged += (s, e) => _applyButton.Enabled = CanApplySelectedSuggestion();
            _customReplacementBox.TextChanged += (s, e) => _applyCustomReplacementButton.Enabled =
                !string.IsNullOrWhiteSpace(_customReplacementBox.Text) && _issues.SelectedItem is IssueListItem;
            _issues.SelectedIndexChanged += (s, e) => _applyCustomReplacementButton.Enabled =
                !string.IsNullOrWhiteSpace(_customReplacementBox.Text) && _issues.SelectedItem is IssueListItem;
            _applyCustomReplacementButton.Click += ApplyCustomReplacement_Click;
            _categoryFilter.SelectedIndexChanged += (s, e) => RefreshIssueList(false);
            _applyButton.Click += ApplySuggestion_Click;
            _applyRuleButton.Click += ApplyRuleSuggestions_Click;
            _addToDictionaryButton.Click += AddToPersonalDictionary_Click;
            _ignoreIssueButton.Click += IgnoreSelectedIssue_Click;
            _manageIgnoredButton.Click += ManageIgnoredIssues_Click;
            _terminologyButton.Click += TerminologyButton_Click;
            _settingsButton.Click += SettingsButton_Click;
            _themeButton.Click += (sender, args) => ToggleThemeFromRibbon();
            _personalDictionaryButton.Click += PersonalDictionaryButton_Click;
            // Opening the pane should start the current page without requiring a second click.
            // Defer through the existing debounce timer so Word has completed activation.
            VisibleChanged += (s, e) =>
            {
                if (IsDisposed || !_pageScanMode) return;
                if (!Visible)
                {
                    _incrementalTimer.Stop();
                    if (_pageCancellation != null && !_pageCancellation.IsCancellationRequested)
                    {
                        ++_pageScanRevision;
                        _pageCancellation.Cancel();
                    }
                    return;
                }
                QueueIncrementalRefresh();
            };
            if (Visible && _pageScanMode && _snapshot == null)
                QueueIncrementalRefresh();
            Disposed += (s, e) =>
            {
                _incrementalTimer.Stop();
                _incrementalTimer.Tick -= IncrementalTimer_Tick;
                _incrementalTimer.Dispose();
                _viewportTimer.Stop();
                _viewportTimer.Tick -= ViewportTimer_Tick;
                _viewportTimer.Dispose();
                _wordEvents.WindowSelectionChange -= Word_WindowSelectionChange;
                _wordEvents.DocumentChange -= Word_DocumentChange;
                SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
                CancelAnalysis();
                if (_pageCancellation != null)
                {
                    // The active page worker owns and disposes its source in its finally
                    // block. Detach it before cancellation so disposal cannot race that worker.
                    CancellationTokenSource pendingPage = _pageCancellation;
                    _pageCancellation = null;
                    pendingPage.Cancel();
                }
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
            // The same button also displays the stop action during a whole-document scan.
            if (_cancellation != null)
            {
                CancelAnalysis();
                return;
            }
            if (_pageCancellation != null && !_pageCancellation.IsCancellationRequested)
            {
                _incrementalTimer.Stop();
                _pageScanPaused = true;
                _pageCancellation.Cancel();
                _status.Text = "درخواست توقف بررسی صفحه ثبت شد…";
                return;
            }
            _pageScanPaused = false;
            await AnalyzeCurrentPageAsync();
        }

        private async void AnalyzeSelectionButton_Click(object sender, EventArgs e)
        {
            await AnalyzeAsync(false);
        }

        private async void AnalyzeParagraphButton_Click(object sender, EventArgs e)
        {
            await AnalyzeAsync(false, true);
        }

        private async Task AnalyzeCurrentPageAsync()
        {
            if (IsDisposed || _refreshingAfterEdit || _cancellation != null) return;
            Word.Document document = null;
            Word.Selection selection = null;
            CancellationTokenSource cancellation = null;
            int scanRevision = 0;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }
                string documentName = document.FullName;
                selection = _word.Selection;
                WordPageRangeSnapshot page = WordPageRangeCapture.Capture(selection);
                bool sameDisplayedPage = string.Equals(_snapshotDocumentFullName, documentName, StringComparison.Ordinal) &&
                    _activePageNumber == page.PageNumber && _snapshot != null &&
                    _snapshot.WordStart == page.Snapshot.WordStart &&
                    string.Equals(_snapshot.Text, page.Snapshot.Text, StringComparison.Ordinal);
                _pageAnalysisCache.BeginDocument(documentName);
                // A manual stop must not be undone by a queued caret-change refresh.
                // Moving to a different page or document resumes normal incremental scanning.
                if (_pageScanPaused && string.Equals(_snapshotDocumentFullName, documentName, StringComparison.Ordinal) &&
                    _activePageNumber == page.PageNumber) return;
                _pageScanPaused = false;
                if (sameDisplayedPage && _pageCancellation != null && !_pageCancellation.IsCancellationRequested)
                    return;
                _pageScanMode = true;
                _activePageNumber = page.PageNumber;
                _snapshotDocumentFullName = documentName;
                _snapshotDocumentText = page.Snapshot.Text;
                _snapshotDocumentStart = page.Snapshot.WordStart;
                _snapshot = page.Snapshot;
                _snapshotStoryType = Word.WdStoryType.wdMainTextStory;
                _snapshotCurrentParagraphOnly = false;
                _storySnapshots = null;
                _issueStories.Clear();

                WordPageAnalysisResult cached;
                if (_pageAnalysisCache.TryGet(page.PageNumber, page.Snapshot, out cached))
                {
                    if (sameDisplayedPage) return;
                    ++_pageScanRevision;
                    if (_pageCancellation != null) _pageCancellation.Cancel();
                    _analysisProgress.Visible = false;
                    _currentIssues = FilterIgnoredIssues(cached.Issues).ToList();
                    RefreshIssueList(true);
                    _status.Text = "صفحهٔ " + ToPersianDigits(page.PageNumber.ToString()) + " • نتیجهٔ ذخیره‌شده • " +
                        ToPersianDigits(_currentIssues.Count.ToString()) + " مورد";
                    return;
                }

                // Never leave findings from the previous page actionable while a new page is being analyzed.
                _currentIssues = new List<TextIssue>();
                RefreshIssueList(true);
                scanRevision = ++_pageScanRevision;
                if (_pageCancellation != null) _pageCancellation.Cancel();
                cancellation = new CancellationTokenSource();
                _pageCancellation = cancellation;
                _analyzeButton.Text = "توقف بررسی صفحه";
                CancellationToken token = cancellation.Token;
                _status.Text = "در حال بررسی صفحهٔ " + ToPersianDigits(page.PageNumber.ToString()) + "…";
                _analysisProgress.Value = 0;
                _analysisProgress.Visible = true;
                await EnsureBridgeAsync();
                if (IsDisposed || token.IsCancellationRequested || scanRevision != _pageScanRevision) return;

                AnalysisResult result = await _bridge.AnalyzeAsync(page.Snapshot, CreateAnalysisOptions(), token,
                    new Progress<AnalysisProgress>(value =>
                    {
                        if (IsDisposed || _analysisProgress.IsDisposed || token.IsCancellationRequested ||
                            scanRevision != _pageScanRevision) return;
                        _analysisProgress.Value = Math.Max(0, Math.Min(100, value.PercentComplete));
                    }));
                if (IsDisposed || token.IsCancellationRequested || scanRevision != _pageScanRevision || result.IsCancelled) return;

                Word.Document verifyDocument = null;
                Word.Selection verifySelection = null;
                bool stillCurrent = false;
                try
                {
                    verifyDocument = _word.ActiveDocument;
                    verifySelection = _word.Selection;
                    if (verifyDocument != null && string.Equals(verifyDocument.FullName, documentName, StringComparison.Ordinal))
                    {
                        WordPageRangeSnapshot live = WordPageRangeCapture.Capture(verifySelection);
                        stillCurrent = live.PageNumber == page.PageNumber && live.Snapshot.WordStart == page.Snapshot.WordStart &&
                            string.Equals(live.Snapshot.Text, page.Snapshot.Text, StringComparison.Ordinal);
                    }
                }
                finally { SafeReleaseComObject(verifySelection); SafeReleaseComObject(verifyDocument); }
                if (!stillCurrent)
                {
                    // Text or the active page changed while the worker was running.
                    // Do not publish stale findings; retry after Word has settled.
                    if (!IsDisposed && _pageScanMode && scanRevision == _pageScanRevision)
                    {
                        _incrementalTimer.Stop();
                        _incrementalTimer.Start();
                    }
                    return;
                }

                ApplyLearningPreferences(result.Issues);
                var issues = AddTerminologyIssues(page.Snapshot.Text, result.Issues).ToList();
                // Partial results must not become a permanent cache hit: a failed
                // analyzer may succeed on a later retry.
                if (result.AnalyzerErrors.Count == 0)
                    _pageAnalysisCache.Store(page.PageNumber, page.Snapshot, issues);
                _currentIssues = FilterIgnoredIssues(issues).ToList();
                _analysisProgress.Value = 100;
                RefreshIssueList(true);
                _status.Text = "بررسی صفحهٔ " + ToPersianDigits(page.PageNumber.ToString()) + " تمام شد • " +
                    ToPersianDigits(_currentIssues.Count.ToString()) + " مورد • " + result.ElapsedMilliseconds.ToString("N0") + " میلی‌ثانیه";
                if (result.AnalyzerErrors.Count > 0)
                {
                    _status.Text += " • بررسی ناقص؛ خطای " + ToPersianDigits(result.AnalyzerErrors.Count.ToString()) + " تحلیل‌گر";
                    _details.Text = "برخی تحلیل‌گرها اجرا نشدند. برای تلاش مجدد، بررسی صفحه جاری را بزنید.";
                }
                else if (_currentIssues.Count == 0) _details.Text = "در این صفحه موردی پیدا نشد.";
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                // A superseded worker must not overwrite the status or findings of the
                // page that is now active. Only the current revision may publish failure.
                if (!IsDisposed && (scanRevision == 0 || scanRevision == _pageScanRevision))
                {
                    _snapshot = null;
                    _storySnapshots = null;
                    _issueStories.Clear();
                    _currentIssues = new List<TextIssue>();
                    _issues.Items.Clear();
                    _suggestions.Items.Clear();
                    _details.Clear();
                    _applyButton.Enabled = false;
                    _applyRuleButton.Enabled = false;
                    _ignoreIssueButton.Enabled = false;
                    _ignoreIssueButton.Visible = false;
                    _addToDictionaryButton.Visible = false;
                    _analysisProgress.Visible = false;
                    _status.Text = "بررسی صفحه انجام نشد: " + ex.Message;
                }
            }
            finally
            {
                SafeReleaseComObject(selection);
                SafeReleaseComObject(document);
                if (cancellation != null)
                {
                    if (ReferenceEquals(_pageCancellation, cancellation))
                    {
                        _pageCancellation = null;
                        if (!IsDisposed)
                        {
                            _analysisProgress.Visible = false;
                            _analyzeButton.Text = "بررسی صفحه جاری";
                            if (cancellation.IsCancellationRequested && scanRevision == _pageScanRevision)
                                _status.Text = "بررسی صفحه متوقف شد؛ برای بررسی مجدد دکمه را بزنید.";
                        }
                    }
                    cancellation.Dispose();
                }
            }
        }

        private async Task AnalyzeAsync(bool selectionOnly, bool currentParagraphOnly = false)
        {
            if (_cancellation != null)
            {
                CancelAnalysis();
                return;
            }

            // A manual whole-document scan supersedes any page worker. Its result must
            // never be published over the new document-wide findings.
            ++_pageScanRevision;
            if (_pageCancellation != null) _pageCancellation.Cancel();

            // Invalidate previous findings before attempting capture, including when
            // the selection is empty or the active document has disappeared.
            _snapshot = null;
            _storySnapshots = null;
            _issueStories.Clear();
            _currentIssues = new TextIssue[0];
            _issues.Items.Clear();
            _suggestions.Items.Clear();
            _details.Clear();
            _applyButton.Enabled = false;
            _applyRuleButton.Enabled = false;
            _ignoreIssueButton.Enabled = false;
            _ignoreIssueButton.Visible = false;

            // A manual scan supersedes any in-flight incremental revision. Only a
            // successful full-document scan re-enables automatic incremental updates.
            _incrementalTimer.Stop();
            _autoAnalysisEnabled = false;
            _pageScanMode = false;
            _activePageNumber = 0;
            _incrementalRevision++;
            if (_incrementalCancellation != null) _incrementalCancellation.Cancel();

            Word.Selection selection = null;
            Word.Range sourceRange = null;
            Word.Range selectionRange = null;
            Word.Range fullDocumentRange = null;
            Word.Paragraphs selectedParagraphs = null;
            Word.Paragraph selectedParagraph = null;
            Word.Document document = null;
            try
            {
                document = _word.ActiveDocument;
                if (document == null) { _status.Text = "سند فعالی وجود ندارد."; return; }

                // Capture only on Word's UI/STA thread. The worker receives plain text only.
                if (selectionOnly || currentParagraphOnly)
                {
                    selection = _word.Selection;
                    selectionRange = selection.Range;
                    if (currentParagraphOnly)
                    {
                        selectedParagraphs = selectionRange.Paragraphs;
                        if (selectedParagraphs == null || selectedParagraphs.Count < 1)
                        {
                            _status.Text = "پاراگراف جاری در دسترس نیست.";
                            return;
                        }
                        selectedParagraph = selectedParagraphs[1];
                        sourceRange = selectedParagraph.Range;
                        SafeReleaseComObject(selectionRange);
                        selectionRange = null;
                    }
                    else
                    {
                        sourceRange = selectionRange;
                        selectionRange = null;
                    }
                    if (sourceRange == null || sourceRange.Start == sourceRange.End)
                    {
                        _status.Text = currentParagraphOnly
                            ? "پاراگراف جاری خالی است."
                            : "ابتدا بخشی از متن را در Word انتخاب کنید.";
                        return;
                    }
                }
                else
                {
                    sourceRange = document.Content;
                    _storySnapshots = WordStorySnapshotCapture.Capture(document);
                }

                // Keep both the selected analysis range and a full-document guard.
                // The latter prevents a duplicate phrase at a shifted offset from making
                // an old selection result appear current after edits elsewhere in Word.
                string capturedAnalysisText = sourceRange.Text ?? string.Empty;
                if (selectionOnly || currentParagraphOnly)
                {
                    fullDocumentRange = document.Content;
                    _snapshotDocumentText = fullDocumentRange.Text ?? string.Empty;
                    _snapshotDocumentStart = fullDocumentRange.Start;
                }
                else
                {
                    // Reuse the same immutable string for analysis and stale-snapshot checks.
                    _snapshotDocumentText = capturedAnalysisText;
                    _snapshotDocumentStart = sourceRange.Start;
                }
                _snapshot = new WordTextSnapshot(capturedAnalysisText, sourceRange.Start);
                _snapshotStoryType = sourceRange.StoryType;
                _snapshotCurrentParagraphOnly = currentParagraphOnly;
                if (fullDocumentRange != null)
                {
                    SafeReleaseComObject(fullDocumentRange);
                    fullDocumentRange = null;
                }
                SafeReleaseComObject(sourceRange);
                sourceRange = null;
                if (selection != null)
                {
                    SafeReleaseComObject(selection);
                    selection = null;
                }

                string activeDocumentFullName = document.FullName;
                if (!string.Equals(_ignoredDocumentFullName, activeDocumentFullName, StringComparison.Ordinal))
                {
                    _ignoredIssueKeys.Clear();
                    _ignoredDocumentFullName = activeDocumentFullName;
                }
                _snapshotDocumentFullName = activeDocumentFullName;
                SafeReleaseComObject(document);
                document = null;
                _currentIssues = new TextIssue[0];
                _ignoreIssueButton.Visible = false;
                _ignoreIssueButton.Enabled = false;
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
                    _status.Text = "در حال بارگذاری موتور و واژه‌نامه آفلاین…";
                await EnsureBridgeAsync();

                if (IsDisposed || token.IsCancellationRequested) return;
                _status.Text = selectionOnly ? "در حال بررسی متن انتخاب‌شده…" : currentParagraphOnly ? "در حال بررسی پاراگراف جاری…" : "در حال بررسی متن سند…";

                _analysisProgress.Value = 0;
                _analysisProgress.Visible = true;
                var progress = new Progress<AnalysisProgress>(value =>
                {
                    if (IsDisposed || _analysisProgress.IsDisposed || token.IsCancellationRequested) return;
                    _analysisProgress.Value = Math.Max(0, Math.Min(100, value.PercentComplete));
                    if (value.TotalAnalyzers > 0)
                        _status.Text = "در حال بررسی: " + FriendlyRuleName(value.CurrentAnalyzerRuleId, "قواعد نگارشی") +
                            " — " + value.PercentComplete.ToString() + "٪";
                });
                AnalysisResult result;
                List<TextIssue> analyzedIssues = new List<TextIssue>();
                int analyzerErrors = 0;
                double elapsedMilliseconds = 0;
                if (_storySnapshots != null)
                {
                    var storyProgress = new Progress<WordStoryAnalysisProgress>(value =>
                    {
                        if (IsDisposed || _analysisProgress.IsDisposed || token.IsCancellationRequested) return;
                        _analysisProgress.Value = Math.Max(0, Math.Min(100, value.PercentComplete));
                    });
                    var results = await WordStoryAnalysisCoordinator.AnalyzeAsync(
                        _storySnapshots, _bridge, CreateAnalysisOptions(), token, storyProgress);
                    token.ThrowIfCancellationRequested();
                    foreach (var story in results)
                    {
                        if (story.Analysis.IsCancelled) throw new OperationCanceledException(token);
                        var identity = _storySnapshots.Stories.First(x =>
                            x.StoryType == story.StoryType && x.StoryIndex == story.StoryIndex);
                        ApplyLearningPreferences(story.Analysis.Issues);
                        foreach (var issue in AddTerminologyIssues(story.Snapshot.Text, story.Analysis.Issues))
                        {
                            _issueStories[issue] = identity;
                            analyzedIssues.Add(issue);
                        }
                        analyzerErrors += story.Analysis.AnalyzerErrors.Count;
                        elapsedMilliseconds += story.Analysis.ElapsedMilliseconds;
                    }
                    result = null;
                }
                else
                {
                    result = await _bridge.AnalyzeAsync(_snapshot, CreateAnalysisOptions(), token, progress);
                    analyzerErrors = result.AnalyzerErrors.Count;
                    elapsedMilliseconds = result.ElapsedMilliseconds;
                }
                _analysisProgress.Value = result != null && result.IsCancelled ? _analysisProgress.Value : 100;

                if (IsDisposed) return;
                if (token.IsCancellationRequested || (result != null && result.IsCancelled))
                {
                    _status.Text = "بررسی متوقف شد.";
                    return;
                }

                // A document can be switched or edited while the immutable snapshot is
                // being analyzed. Never publish stale findings into the active Word pane.
                Word.Document verifyDocument = null;
                try
                {
                    verifyDocument = _word.ActiveDocument;
                    if (verifyDocument == null || !IsSnapshotCurrent(verifyDocument))
                    {
                        _status.Text = "سند یا متن هنگام بررسی تغییر کرده است؛ نتایج قدیمی نمایش داده نشد. دوباره بررسی کنید.";
                        return;
                    }
                }
                finally
                {
                    SafeReleaseComObject(verifyDocument);
                }

                if (result != null)
                {
                    ApplyLearningPreferences(result.Issues);
                    analyzedIssues.AddRange(AddTerminologyIssues(_snapshot.Text, result.Issues));
                }
                _currentIssues = FilterIgnoredIssues(analyzedIssues).ToList();
                RefreshIssueList(true);
                if (!selectionOnly && !currentParagraphOnly)
                {
                    if (_preferences.AutomaticRecheck)
                    {
                        _autoAnalysisEnabled = true;
                        // Re-capture after the manual scan: the document may have changed
                        // while analysis was running, even though its worker used a snapshot.
                        _incrementalTimer.Start();
                    }
                    else
                    {
                        _autoAnalysisEnabled = false;
                        _incrementalTimer.Stop();
                    }
                }

                string suffix = analyzerErrors == 0
                    ? string.Empty
                    : " | تحلیل‌گرهای ناموفق: " + analyzerErrors;
                _status.Text = string.Format("بررسی تمام شد • {0} مورد • {1:N0} میلی‌ثانیه{2}",
                    _currentIssues.Count, elapsedMilliseconds, suffix);
                if (analyzerErrors > 0)
                    _details.Text = "برخی تحلیل‌گرها اجرا نشدند؛ نتیجهٔ بررسی کامل نیست. برای تلاش مجدد، بررسی را دوباره اجرا کنید.";
                else if (_currentIssues.Count == 0) _details.Text = "موردی پیدا نشد.";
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
                    SafeReleaseComObject(sourceRange);
                if (selectionRange != null)
                    SafeReleaseComObject(selectionRange);
                if (selectedParagraph != null)
                    SafeReleaseComObject(selectedParagraph);
                if (selectedParagraphs != null)
                    SafeReleaseComObject(selectedParagraphs);
                if (fullDocumentRange != null)
                    SafeReleaseComObject(fullDocumentRange);
                if (selection != null)
                    SafeReleaseComObject(selection);
                if (document != null)
                    SafeReleaseComObject(document);
                if (_cancellation != null)
                {
                    _cancellation.Dispose();
                    _cancellation = null;
                }
                if (!IsDisposed)
                {
                    _analysisProgress.Visible = false;
                    _analyzeButton.Text = "بررسی دوباره";
                    _analyzeSelectionButton.Enabled = true;
                }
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

        private string OrganizationPackagePath
        {
            get { return Path.Combine(PersianProofreader.Core.Spelling.ApplicationPaths.RootDirectory, "organization-terms.nvp"); }
        }

        private OrganizationTerminologyPackage GetOrganizationPackage()
        {
            if (_organizationTerminologyPackage != null) return _organizationTerminologyPackage;
            string path = OrganizationPackagePath;
            if (!File.Exists(path)) return null;
            try { _organizationTerminologyPackage = OrganizationTerminologyPackage.Import(path); }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "بسته واژه‌نامه سازمانی بارگذاری نشد: " + ex.Message;
            }
            return _organizationTerminologyPackage;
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

                OrganizationTerminologyPackage organizationPackage = GetOrganizationPackage();
                if (organizationPackage != null)
                {
                    foreach (OrganizationTerm entry in organizationPackage.ApprovedEntries)
                    {
                        int from = 0;
                        while (from <= text.Length - entry.Source.Length)
                        {
                            int at = text.IndexOf(entry.Source, from, StringComparison.OrdinalIgnoreCase);
                            if (at < 0) break;
                            int end = at + entry.Source.Length;
                            bool leftBoundary = at == 0 || (!char.IsLetterOrDigit(text[at - 1]) && text[at - 1] != '_' && text[at - 1] != '\u200c');
                            bool rightBoundary = end == text.Length || (!char.IsLetterOrDigit(text[end]) && text[end] != '_' && text[end] != '\u200c');
                            if (leftBoundary && rightBoundary)
                            {
                                output.Add(new TextIssue
                                {
                                    Id = "ORGTERM:" + at.ToString() + ":" + entry.Source.Length.ToString(),
                                    RuleId = "ORG_TERMINOLOGY",
                                    Category = IssueCategory.WritingStyle,
                                    Severity = IssueSeverity.Information,
                                    Confidence = IssueConfidence.StyleSuggestion,
                                    StartOffset = at,
                                    Length = entry.Source.Length,
                                    OriginalText = text.Substring(at, entry.Source.Length),
                                    Message = "ناهماهنگی با واژه‌نامه مصوب سازمان",
                                    Explanation = (string.IsNullOrWhiteSpace(entry.Domain) ? "" : "حوزه: " + entry.Domain + Environment.NewLine) +
                                        (string.IsNullOrWhiteSpace(entry.Definition) ? "" : entry.Definition + Environment.NewLine) +
                                        "صورت ترجیحی مصوب: «" + entry.Preferred + "»" +
                                        (string.IsNullOrWhiteSpace(entry.SourceReference) ? "" : Environment.NewLine + "مرجع: " + entry.SourceReference),
                                    Suggestions = new[] { new CorrectionSuggestion { Replacement = entry.Preferred,
                                        Description = "پیشنهاد واژه‌نامه سازمانی؛ فقط با انتخاب شما اعمال می‌شود.", Score = 1.0 } },
                                    CanAutoReplace = false
                                });
                            }
                            from = at + Math.Max(1, entry.Source.Length);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "واژه‌نامه تخصصی بارگذاری نشد: " + ex.Message;
            }
            return output.OrderBy(x => x.StartOffset).ThenBy(x => x.RuleId == "TERMINOLOGY" ? 1 : 0).ToArray();
        }

        private async void TerminologyButton_Click(object sender, EventArgs e)
        {
            bool changed = false;
            using (var dialog = new Form
            {
                Text = "مدیریت واژه‌نامه تخصصی",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(430, 380),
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
                var count = new Label { Left = 15, Top = 263, Width = 390, Height = 26, TextAlign = ContentAlignment.MiddleRight };
                var import = new Button { Text = "ورود CSV", Left = 15, Top = 296, Width = 190, Height = 30 };
                var export = new Button { Text = "خروجی CSV", Left = 215, Top = 296, Width = 190, Height = 30 };
                var importOrganization = new Button { Text = "ورود بسته واژه‌نامه سازمانی (فقط موارد مصوب)", Left = 15, Top = 330, Width = 390, Height = 32 };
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
                        changed = true;
                        sourceBox.Clear(); preferredBox.Clear();
                        refreshCount();
                        _status.Text = "مدخل واژه‌نامه تخصصی ذخیره شد؛ نتایج پس از بستن پنجره به‌روزرسانی می‌شوند.";
                    }
                    catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                };
                importOrganization.Click += (s, args) =>
                {
                    using (var picker = new OpenFileDialog { Filter = "بسته واژه‌نامه نویسا (*.nvp)|*.nvp|همه فایل‌ها (*.*)|*.*", CheckFileExists = true })
                    {
                        if (picker.ShowDialog(dialog) != DialogResult.OK) return;
                        try
                        {
                            OrganizationTerminologyPackage package = OrganizationTerminologyPackage.Import(picker.FileName);
                            package.Export(OrganizationPackagePath);
                            _organizationTerminologyPackage = package;
                            changed = true;
                            refreshCount();
                            _status.Text = "بسته سازمانی «" + package.Organization + "» بارگذاری شد؛ فقط " + package.ApprovedEntries.Count + " اصطلاح مصوب در بررسی‌ها اعمال می‌شود.";
                        }
                        catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "خطا در ورود بسته سازمانی", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                import.Click += (s, args) =>
                {
                    using (var picker = new OpenFileDialog { Filter = "بسته واژه‌نامه نویسا|*.csv", Title = "ورود واژه‌نامه تخصصی" })
                    {
                        if (picker.ShowDialog(dialog) != DialogResult.OK) return;
                        int imported = 0, skipped = 0;
                        try
                        {
                            string[] lines = File.ReadAllLines(picker.FileName, Encoding.UTF8);
                            int start = lines.Length > 0 && lines[0].StartsWith("#NEVISA-TERMS,1", StringComparison.Ordinal) ? 2 : 1;
                            for (int lineIndex = start; lineIndex < lines.Length; lineIndex++)
                            {
                                if (string.IsNullOrWhiteSpace(lines[lineIndex])) continue;
                                try
                                {
                                    List<string> fields = ParseTerminologyCsvLine(lines[lineIndex]);
                                    if (fields.Count != 5) { skipped++; continue; }
                                    TerminologyKind kind;
                                    int kindValue;
                                    if (int.TryParse(fields[3], out kindValue) && Enum.IsDefined(typeof(TerminologyKind), kindValue))
                                        kind = (TerminologyKind)kindValue;
                                    else if (!Enum.TryParse(fields[3], true, out kind) || !Enum.IsDefined(typeof(TerminologyKind), kind))
                                    { skipped++; continue; }
                                    if (!bool.TryParse(fields[4], out bool caseSensitive)) { skipped++; continue; }
                                    changed = true;
                                    GetTerminologyDictionary().AddOrUpdate(new TerminologyEntry
                                    {
                                        Source = fields[0], Preferred = fields[1], Domain = fields[2],
                                        Kind = kind, CaseSensitive = caseSensitive
                                    });
                                    imported++;
                                }
                                catch { skipped++; }
                            }
                            refreshCount();
                            _status.Text = "ورود واژه‌نامه انجام شد؛ " + imported + " مدخل وارد و " + skipped + " ردیف رد شد.";
                        }
                        catch (Exception ex) { MessageBox.Show(dialog, "ورود واژه‌نامه انجام نشد: " + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                export.Click += (s, args) =>
                {
                    using (var picker = new SaveFileDialog { Filter = "بسته واژه‌نامه نویسا|*.csv", FileName = "Nevisa-Terminology.csv", Title = "خروجی واژه‌نامه تخصصی" })
                    {
                        if (picker.ShowDialog(dialog) != DialogResult.OK) return;
                        try
                        {
                            var entries = GetTerminologyDictionary().Entries;
                            var lines = new List<string> { "#NEVISA-TERMS,1", "Source,Preferred,Domain,Kind,CaseSensitive" };
                            foreach (TerminologyEntry entry in entries)
                                lines.Add(string.Join(",", new[] { entry.Source, entry.Preferred, entry.Domain ?? string.Empty,
                                    ((int)entry.Kind).ToString(), entry.CaseSensitive.ToString() }.Select(EscapeTerminologyCsv)));
                            File.WriteAllLines(picker.FileName, lines, new UTF8Encoding(true));
                            _status.Text = "بسته واژه‌نامه با " + entries.Count + " مدخل ذخیره شد.";
                        }
                        catch (Exception ex) { MessageBox.Show(dialog, "خروجی واژه‌نامه انجام نشد: " + ex.Message, "خطا", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                refreshCount();
                OrganizationTerminologyPackage existingPackage = GetOrganizationPackage();
                if (existingPackage != null) count.Text += " • مصوب سازمانی: " + existingPackage.ApprovedEntries.Count;
                dialog.Controls.AddRange(new Control[] { sourceLabel, sourceBox, preferredLabel, preferredBox,
                    domainLabel, domainBox, kindBox, save, close, count, import, export, importOrganization });
                dialog.AcceptButton = save;
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
            if (changed)
            {
                _pageAnalysisCache.Clear();
                ++_pageScanRevision;
                if (_pageCancellation != null) _pageCancellation.Cancel();
                if (_snapshot != null)
                {
                    if (!_pageScanMode) { _pageScanMode = true; _activePageNumber = 0; }
                    await AnalyzeCurrentPageAsync();
                }
            }
        }

        private static string EscapeTerminologyCsv(string value)
        {
            value = value ?? string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static List<string> ParseTerminologyCsvLine(string line)
        {
            var fields = new List<string>();
            var value = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (quoted)
                {
                    if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { value.Append('"'); i++; }
                    else if (ch == '"') quoted = false;
                    else value.Append(ch);
                }
                else if (ch == ',') { fields.Add(value.ToString()); value.Clear(); }
                else if (ch == '"' && value.Length == 0) quoted = true;
                else value.Append(ch);
            }
            if (quoted) throw new FormatException("CSV contains an unclosed quoted field.");
            fields.Add(value.ToString());
            return fields;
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
                _pageAnalysisCache.Clear();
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
                _pageAnalysisCache.Clear();
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "اصلاح انجام شد؛ ذخیره ترجیحات گروهی ممکن نشد: " + ex.Message;
            }
        }

        private async Task<WordDocumentBridge> EnsureBridgeAsync()
        {
            if (_bridge != null) return _bridge;
            if (_bridgeInitializationTask == null)
                _bridgeInitializationTask = Task.Run(_bridgeFactory);

            Task<WordDocumentBridge> initialization = _bridgeInitializationTask;
            try
            {
                WordDocumentBridge bridge = await initialization;
                if (bridge == null)
                    throw new InvalidOperationException("The proofreading engine factory returned no engine.");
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
            if (IsDisposed || _refreshingAfterEdit) return;

            // A document switch must invalidate the old issue list even when the user
            // has disabled automatic rechecking. The event runs on Word's STA, so COM
            // identity inspection remains here; background workers still receive strings only.
            bool resumeAutomaticAnalysis = _pageScanMode || _autoAnalysisEnabled;
            Word.Document activeDocument = null;
            try
            {
                activeDocument = _word.ActiveDocument;
                string activeName = activeDocument == null ? null : activeDocument.FullName;
                bool sameSnapshot = _snapshot != null &&
                    string.Equals(activeName, _snapshotDocumentFullName, StringComparison.Ordinal) &&
                    activeDocument != null && IsSnapshotCurrent(activeDocument);
                if (sameSnapshot) return;

                ClearDocumentFindings();
                if (activeDocument == null)
                {
                    _status.Text = "سند فعالی وجود ندارد.";
                    return;
                }

                _status.Text = "سند فعال تغییر کرد؛ صفحهٔ جاری آمادهٔ بررسی است.";
                if (resumeAutomaticAnalysis && Visible)
                    _ = AnalyzeCurrentPageAsync();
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

        private void ViewportTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || !Visible || !_pageScanMode || _refreshingAfterEdit || _cancellation != null ||
                _activePageNumber == 0 || _incrementalTimer.Enabled) return;
            Word.Selection selection = null;
            try
            {
                selection = _word.Selection;
                int visiblePage = WordPageRangeCapture.VisiblePageNumber(selection);
                if (visiblePage > 0 && visiblePage != _activePageNumber)
                {
                    // A page worker must not continue consuming CPU after the viewport
                    // moves. Its revision/token guards prevent publishing old findings.
                    if (_pageCancellation != null && !_pageCancellation.IsCancellationRequested)
                        _pageCancellation.Cancel();
                    QueueIncrementalRefresh();
                }
            }
            catch (System.Runtime.InteropServices.COMException) { }
            catch (InvalidOperationException) { }
            finally { SafeReleaseComObject(selection); }
        }

        private void Word_WindowSelectionChange(Word.Selection selection)
        {
            if (IsDisposed || !Visible || !_pageScanMode || _refreshingAfterEdit) return;
            // Debounce caret movement; capture only the active page after the user pauses.
            _incrementalTimer.Stop();
            _incrementalTimer.Start();
        }

        private void QueueIncrementalRefresh()
        {
            if (IsDisposed || (!_pageScanMode && (!_autoAnalysisEnabled || _snapshot == null)) || _refreshingAfterEdit) return;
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
            _pageScanMode = true;
            _activePageNumber = 0;
            _pageScanPaused = false;
            _pageAnalysisCache.Clear();
            _pageScanRevision++;
            if (_pageCancellation != null) _pageCancellation.Cancel();
            _incrementalRevision++;
            _snapshot = null;
            _storySnapshots = null;
            _issueStories.Clear();
            _snapshotStoryType = Word.WdStoryType.wdMainTextStory;
            _snapshotCurrentParagraphOnly = false;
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
            _analyzeButton.Text = "بررسی صفحه جاری";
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
            if (IsDisposed || !Visible || _refreshingAfterEdit) return;
            if (_pageScanMode)
            {
                if (_cancellation != null) { _incrementalTimer.Start(); return; }
                await AnalyzeCurrentPageAsync();
                return;
            }
            if (!_autoAnalysisEnabled || _snapshot == null) return;
            if (_cancellation != null)
            {
                _incrementalTimer.Start();
                return;
            }

            Word.Document document = null;
            Word.Range content = null;
            WordTextSnapshot currentSnapshot = null;
            string documentName = null;
            bool documentChanged = false;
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
                documentChanged = !string.Equals(documentName, _snapshotDocumentFullName, StringComparison.Ordinal);

                content = document.Content;
                currentSnapshot = new WordTextSnapshot(content.Text ?? string.Empty, content.Start);
            }
            catch (Exception ex)
            {
                // Word may throw COMException from ActiveDocument when the final
                // document has just been closed. Detect the empty Documents collection
                // and clear stale, no-longer-actionable findings instead of leaving them
                // visible until another document is opened.
                if (HasNoOpenDocuments())
                {
                    ClearDocumentFindings();
                    if (!IsDisposed) _status.Text = "سند فعالی وجود ندارد.";
                }
                else if (!IsDisposed)
                {
                    _status.Text = "به‌روزرسانی خودکار انجام نشد: " + ex.Message;
                }
                return;
            }
            finally
            {
                if (content != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(content);
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }

            // A different active document must never inherit findings or offsets from
            // the previous document. Start a fresh full scan after releasing all COM
            // objects; the incremental merger is valid only within one document.
            if (documentChanged)
            {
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
                _ignoreIssueButton.Enabled = false;
                // A document switch must not implicitly start an expensive full-document
                // scan. Only the explicit whole-document command may do that.
                ClearDocumentFindings();
                _status.Text = "سند فعال تغییر کرد؛ بررسی صفحهٔ جاری آغاز می‌شود…";
                await AnalyzeCurrentPageAsync();
                return;
            }

            if (_storySnapshots != null)
            {
                // Incremental merging is main-story only. Re-scan all stories when
                // any story changes, including changes outside document.Content.
                Word.Document live = null;
                bool unchanged = false;
                try
                {
                    live = _word.ActiveDocument;
                    unchanged = live != null && IsSnapshotCurrent(live);
                }
                catch { }
                finally { SafeReleaseComObject(live); }
                if (!unchanged)
                {
                    _pageScanMode = true;
                    _activePageNumber = 0;
                    _pageAnalysisCache.Clear();
                    await AnalyzeCurrentPageAsync();
                }
                return;
            }
            if (currentSnapshot == null || string.Equals(currentSnapshot.Text, _snapshot.Text, StringComparison.Ordinal))
                return;

            WordTextSnapshot baseSnapshot = _snapshot;
            IReadOnlyList<TextIssue> baseIssues = _currentIssues
                .Where(issue => issue.RuleId != "TERMINOLOGY").ToArray();
            int revision = ++_incrementalRevision;
            if (_incrementalCancellation != null)
            {
                _incrementalCancellation.Cancel();
            }
            var cancellation = new CancellationTokenSource();
            _incrementalCancellation = cancellation;
            CancellationToken token = cancellation.Token;

            try
            {
                await EnsureBridgeAsync();
                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision) return;

                AnalysisResult result = await _bridge.AnalyzeChangedParagraphsAsync(
                    baseSnapshot, currentSnapshot, CreateAnalysisOptions(), token);

                if (IsDisposed || token.IsCancellationRequested || revision != _incrementalRevision ||
                    result.IsCancelled) return;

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
                // A newer document revision superseded this analysis.
            }
            catch (Exception ex)
            {
                if (!IsDisposed && revision == _incrementalRevision)
                    _status.Text = "تحلیل افزایشی انجام نشد: " + ex.Message;
            }
            finally
            {
                if (ReferenceEquals(_incrementalCancellation, cancellation))
                    _incrementalCancellation = null;
                // Each revision owns its source until its worker completes, even if a
                // newer edit has already replaced the active source.
                cancellation.Dispose();
            }
        }

        private void Issues_SelectedIndexChanged(object sender, EventArgs e)
        {
            var item = _issues.SelectedItem as IssueListItem;
            if (item == null || _snapshot == null || _bridge == null) return;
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
                            // Duplicate the issue range so the anchor stays in the same
                            // story (document.Range always addresses the main story).
                            Word.Range visibleAnchor = range.Duplicate;
                            visibleAnchor.SetRange(Convert.ToInt32(visibleStart), Convert.ToInt32(visibleEnd));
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

        /// <summary>
        /// Word field codes expose structural control characters in Range.Text. Never
        /// replace a range containing those markers: assigning Range.Text would destroy
        /// the field. The interop Range interface does not expose Fields/Hyperlinks/
        /// OMaths/ContentControls collections on every supported Office PIA, so do not
        /// compile against those unavailable members.
        /// </summary>
        private static bool IsProtectedWordRange(Word.Range range)
        {
            if (range == null) return true;
            try
            {
                string text = range.Text ?? string.Empty;
                return text.IndexOf('\u0013') >= 0 ||
                    text.IndexOf('\u0014') >= 0 ||
                    text.IndexOf('\u0015') >= 0;
            }
            catch
            {
                // If Word cannot reliably read the range, do not mutate it.
                return true;
            }
        }

        private bool TryGetCurrentIssueRange(Word.Document document, WordTextSnapshot snapshot,
            TextIssue issue, out Word.Range currentRange)
        {
            currentRange = null;
            if (document == null || snapshot == null || issue == null)
                return false;
            WordStoryTextSnapshot story;
            if (_issueStories.TryGetValue(issue, out story))
            {
                if (!WordStoryRangeResolver.TryResolveIssueRange(document, story, issue, out currentRange))
                    return false;
                if (!IsProtectedWordRange(currentRange)) return true;
                SafeReleaseComObject(currentRange);
                currentRange = null;
                return false;
            }
            if (!issue.IsValidFor(snapshot.Text))
                return false;

            object start = snapshot.GetAbsoluteStart(issue);
            object end = snapshot.GetAbsoluteEnd(issue);
            Word.Range candidate = null;
            Word.Selection liveSelection = null;
            Word.Range liveSelectionRange = null;
            try
            {
                if (_snapshotStoryType == Word.WdStoryType.wdMainTextStory)
                {
                    candidate = document.Range(ref start, ref end);
                }
                else
                {
                    liveSelection = _word.Selection;
                    liveSelectionRange = liveSelection.Range;
                    if (liveSelectionRange.StoryType != _snapshotStoryType)
                        return false;
                    candidate = liveSelectionRange.Duplicate;
                    candidate.SetRange(Convert.ToInt32(start, System.Globalization.CultureInfo.InvariantCulture),
                        Convert.ToInt32(end, System.Globalization.CultureInfo.InvariantCulture));
                }

                if (IsProtectedWordRange(candidate))
                    return false;

                string currentText = candidate.Text ?? string.Empty;
                if (!string.Equals(currentText, issue.OriginalText, StringComparison.Ordinal))
                    return false;

                currentRange = candidate;
                candidate = null;
                return true;
            }
            finally
            {
                SafeReleaseComObject(candidate);
                SafeReleaseComObject(liveSelectionRange);
                SafeReleaseComObject(liveSelection);
            }
        }

        private bool IsSnapshotCurrent(Word.Document document)
        {
            // Page mode validates only the active page; no document.Content read is performed.
            if (_pageScanMode)
            {
                if (!string.Equals(document.FullName, _snapshotDocumentFullName, StringComparison.Ordinal)) return false;
                Word.Selection pageSelection = null;
                try
                {
                    pageSelection = _word.Selection;
                    WordPageRangeSnapshot livePage = WordPageRangeCapture.Capture(pageSelection);
                    return livePage.PageNumber == _activePageNumber && livePage.Snapshot.WordStart == _snapshot.WordStart &&
                        string.Equals(livePage.Snapshot.Text, _snapshot.Text, StringComparison.Ordinal);
                }
                finally { SafeReleaseComObject(pageSelection); }
            }

            // Full-document scans retain the existing whole-story stale-result guard.
            if (!string.Equals(document.FullName, _snapshotDocumentFullName, StringComparison.Ordinal))
                return false;

            Word.Range liveContent = null;
            Word.Selection liveSelection = null;
            Word.Range liveSelectionRange = null;
            Word.Paragraphs paragraphs = null;
            Word.Paragraph paragraph = null;
            Word.Range paragraphRange = null;
            try
            {
                liveContent = document.Content;
                if (liveContent.Start != _snapshotDocumentStart ||
                    !string.Equals(liveContent.Text ?? string.Empty, _snapshotDocumentText, StringComparison.Ordinal))
                    return false;

                // The main-story document guard already validates the entire text.
                // Selecting an issue in the pane moves Word's selection, so requiring
                // the original selection to remain active would prevent applying it.
                if (_storySnapshots != null)
                {
                    // Re-capture also detects newly added or removed stories.
                    var liveStories = WordStorySnapshotCapture.Capture(document);
                    if (liveStories.Stories.Count != _storySnapshots.Stories.Count) return false;
                    foreach (var story in _storySnapshots.Stories)
                    {
                        var live = liveStories.Stories.FirstOrDefault(x =>
                            x.StoryType == story.StoryType && x.StoryIndex == story.StoryIndex);
                        if (live == null || live.TextSnapshot.WordStart != story.TextSnapshot.WordStart ||
                            !string.Equals(live.TextSnapshot.Text, story.TextSnapshot.Text, StringComparison.Ordinal))
                            return false;
                    }
                    return true;
                }
                if (_snapshotStoryType == Word.WdStoryType.wdMainTextStory)
                    return true;

                liveSelection = _word.Selection;
                liveSelectionRange = liveSelection.Range;
                if (liveSelectionRange.StoryType != _snapshotStoryType)
                    return false;

                if (_snapshotCurrentParagraphOnly)
                {
                    paragraphs = liveSelectionRange.Paragraphs;
                    if (paragraphs == null || paragraphs.Count < 1) return false;
                    paragraph = paragraphs[1];
                    paragraphRange = paragraph.Range;
                    return paragraphRange.Start == _snapshot.WordStart &&
                        string.Equals(paragraphRange.Text ?? string.Empty, _snapshot.Text, StringComparison.Ordinal);
                }

                return liveSelectionRange.Start == _snapshot.WordStart &&
                    liveSelectionRange.End == _snapshot.WordEnd &&
                    string.Equals(liveSelectionRange.Text ?? string.Empty, _snapshot.Text, StringComparison.Ordinal);
            }
            finally
            {
                SafeReleaseComObject(paragraphRange);
                SafeReleaseComObject(paragraph);
                SafeReleaseComObject(paragraphs);
                SafeReleaseComObject(liveSelectionRange);
                SafeReleaseComObject(liveSelection);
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
            if (_storySnapshots != null)
            {
                var all = new List<BatchCandidate>();
                foreach (var story in _storySnapshots.Stories)
                {
                    var issues = _currentIssues.Where(x => _issueStories.ContainsKey(x) &&
                        ReferenceEquals(_issueStories[x], story)).ToList();
                    all.AddRange(BuildSafeBatchCandidatesForStory(story.TextSnapshot, issues));
                }
                return all;
            }
            if (_snapshotStoryType != Word.WdStoryType.wdMainTextStory)
                return new List<BatchCandidate>();
            return BuildSafeBatchCandidatesForStory(_snapshot, _currentIssues);
        }

        private static List<BatchCandidate> BuildSafeBatchCandidatesForStory(
            WordTextSnapshot snapshot, IReadOnlyList<TextIssue> issues)
        {
            var candidates = issues
                .Where(issue => issue.RuleId != "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    issue.CanAutoReplace && issue.Confidence == IssueConfidence.CertainError &&
                    issue.HasSuggestions && issue.IsValidFor(snapshot.Text))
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
                .FindCompletePairs(snapshot.Text, issues))
            {
                TextIssue openingIssue = issues.FirstOrDefault(issue =>
                    issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS" &&
                    issue.StartOffset == pair.Item1 && issue.OriginalText == "»");
                TextIssue closingIssue = issues.FirstOrDefault(issue =>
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
                .FindCompletePairs(snapshot.Text, issues))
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

            WordStoryTextSnapshot selectedStory;
            _issueStories.TryGetValue(selectedIssue, out selectedStory);
            WordTextSnapshot pairSnapshot = selectedStory == null ? _snapshot : selectedStory.TextSnapshot;
            var pairIssues = selectedStory == null ? _currentIssues :
                _currentIssues.Where(x => _issueStories.ContainsKey(x) &&
                    ReferenceEquals(_issueStories[x], selectedStory)).ToList();
            Tuple<int, int> pair = ReversedGuillemetPairPlanner
                .FindCompletePairs(pairSnapshot.Text, pairIssues)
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

                TextIssue openingIssue = pairIssues.FirstOrDefault(issue =>
                    issue.StartOffset == openingIndex && issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS");
                TextIssue closingIssue = pairIssues.FirstOrDefault(issue =>
                    issue.StartOffset == closingIndex && issue.RuleId == "PUNC-REVERSED-PERSIAN-GUILLEMETS");
                if (!TryGetCurrentIssueRange(document, _snapshot, openingIssue, out openingRange) ||
                    !TryGetCurrentIssueRange(document, _snapshot, closingIssue, out closingRange))
                {
                    _status.Text = "محدودهٔ جفت گیومه در متن زنده قابل تأیید نیست؛ هیچ اصلاحی انجام نشد.";
                    return true;
                }

                if (!string.Equals(openingRange.Text, "»", StringComparison.Ordinal) ||
                    !string.Equals(closingRange.Text, "«", StringComparison.Ordinal))
                {
                    _status.Text = "علامت‌های گیومه تغییر کرده‌اند؛ هیچ اصلاحی انجام نشد.";
                    return true;
                }

                undoRecord = _word.UndoRecord;
                undoRecord.StartCustomRecord("نویسا - اصلاح جفت گیومه");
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

        private static void SafeReleaseComObject(object value)
        {
            if (value == null || !System.Runtime.InteropServices.Marshal.IsComObject(value)) return;
            try { System.Runtime.InteropServices.Marshal.ReleaseComObject(value); }
            catch { /* Cleanup must not mask the primary Word operation. */ }
        }

        private async void ApplyCustomReplacement_Click(object sender, EventArgs e)
        {
            var issueItem = _issues.SelectedItem as IssueListItem;
            string replacement = _customReplacementBox.Text;
            if (issueItem == null || _snapshot == null || string.IsNullOrWhiteSpace(replacement))
            {
                _status.Text = "ابتدا یک ایراد را انتخاب و متن اصلاح دستی را وارد کنید.";
                return;
            }
            if (string.Equals(issueItem.Issue.OriginalText, replacement, StringComparison.Ordinal))
            {
                _status.Text = "متن اصلاح دستی با متن فعلی یکسان است.";
                return;
            }

            var customSuggestion = new CorrectionSuggestion
            {
                Replacement = replacement,
                Description = "ویرایش دستی شما؛ برای یادگیری محلی ثبت می‌شود.",
                Score = 1.0
            };
            _suggestions.Items.Add(new SuggestionListItem(customSuggestion, true));
            _suggestions.SelectedIndex = _suggestions.Items.Count - 1;
            await Task.Yield();
            ApplySuggestion_Click(sender, e);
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
            if (MessageBox.Show("«" + issueItem.Issue.OriginalText + "»  ←  «" +
                (suggestionItem.Suggestion.Replacement ?? string.Empty) + "»",
                "پیش‌نمایش اصلاح", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            Word.UndoRecord singleUndo = null;
            bool singleUndoStarted = false;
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
                singleUndo = _word.UndoRecord;
                singleUndo.StartCustomRecord("نویسا - اصلاح");
                singleUndoStarted = true;
                range.Text = suggestionItem.Suggestion.Replacement ?? string.Empty;
                applied = true; // The document has changed even if optional feedback persistence fails.
                try
                {
                    if (suggestionItem.IsCustom)
                    {
                        // Store the exact source phrase as the key and the user's chosen
                        // replacement as the preference; do not fingerprint the custom
                        // replacement itself as though it were the analyzer's suggestion.
                        GetLearningStore().Record(issueItem.Issue.RuleId,
                            issueItem.Issue.OriginalText, UserDecision.Edited,
                            suggestionItem.Suggestion.Replacement);
                    }
                    else
                    {
                        RecordLearningFeedback(issueItem.Issue.RuleId,
                            suggestionItem.Suggestion.Replacement, UserDecision.Accepted);
                    }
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
                if (singleUndoStarted)
                {
                    try { singleUndo.EndCustomRecord(); }
                    catch { postApplyWarning = "پایان ثبت Undo با خطا مواجه شد؛ وضعیت سند را بررسی کنید."; }
                }
                SafeReleaseComObject(singleUndo);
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
            _status.Text = "اصلاح انجام شد؛ فهرست ایرادها بدون بستن پنل در حال بازسازی است…";

            // An explicit correction resumes review even if the previous page scan
            // was manually stopped. Otherwise the paused guard would leave stale findings.
            _pageScanPaused = false;
            // A page edit invalidates and rechecks only its own page.
            if (_pageScanMode)
            {
                if (_activePageNumber > 0) _pageAnalysisCache.Invalidate(_activePageNumber);
                _refreshingAfterEdit = false;
                _issues.Enabled = true;
                _suggestions.Enabled = true;
                await AnalyzeCurrentPageAsync();
                return;
            }

            // Manual scans (document, selection or paragraph) have different offset
            // scopes. After an edit, discard their results and return to page review.
            // Never rebuild a full document implicitly after a correction.
            if (_snapshot != null)
            {
                _pageScanMode = true;
                _activePageNumber = 0;
                _pageAnalysisCache.Clear();
                _refreshingAfterEdit = false;
                _issues.Enabled = true;
                _suggestions.Enabled = true;
                await AnalyzeCurrentPageAsync();
                return;
            }

            bool committed = false;
            try
            {
                await EnsureBridgeAsync();
                for (int attempt = 0; attempt < 3 && !IsDisposed; attempt++)
                {
                    Word.Document document = null;
                    Word.Range content = null;
                    WordTextSnapshot freshSnapshot = null;
                    string documentName = null;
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
                        freshSnapshot = new WordTextSnapshot(content.Text ?? string.Empty, content.Start);
                    }
                    finally
                    {
                        if (content != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(content);
                        if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
                    }

                    AnalysisResult result = await _bridge.AnalyzeAsync(freshSnapshot, CreateAnalysisOptions(), CancellationToken.None);
                    if (IsDisposed || result.IsCancelled) return;

                    // Do not publish offsets if the user edited or switched documents during analysis.
                    Word.Document verifyDocument = null;
                    Word.Range verifyContent = null;
                    bool stillCurrent = false;
                    try
                    {
                        verifyDocument = _word.ActiveDocument;
                        if (verifyDocument != null &&
                            string.Equals(verifyDocument.FullName, documentName, StringComparison.Ordinal))
                        {
                            verifyContent = verifyDocument.Content;
                            stillCurrent = string.Equals(verifyContent.Text ?? string.Empty,
                                freshSnapshot.Text, StringComparison.Ordinal);
                        }
                    }
                    finally
                    {
                        if (verifyContent != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(verifyContent);
                        if (verifyDocument != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(verifyDocument);
                    }
                    if (!stillCurrent) continue;

                    ApplyLearningPreferences(result.Issues);
                    _snapshot = freshSnapshot;
                    _snapshotDocumentFullName = documentName;
                    _snapshotDocumentText = freshSnapshot.Text;
                    _snapshotDocumentStart = freshSnapshot.WordStart;
                    _currentIssues = FilterIgnoredIssues(AddTerminologyIssues(freshSnapshot.Text, result.Issues)).ToList();
                    _refreshingAfterEdit = false;
                    _issues.Enabled = true;
                    _suggestions.Enabled = true;
                    RefreshIssueList(true);
                    _status.Text = string.Format("اصلاح ثبت شد • بررسی تازه کامل شد • {0} مورد",
                        _currentIssues.Count);
                    committed = true;
                    break;
                }

                if (!committed && !IsDisposed)
                    _status.Text = "متن سند هنگام بررسی تغییر می‌کند؛ فهرست قبلی حفظ شد. چند لحظه بعد به‌روزرسانی خودکار دوباره تلاش می‌کند.";
            }
            catch (Exception ex)
            {
                if (!IsDisposed) _status.Text = "به‌روزرسانی پس از اصلاح انجام نشد: " + ex.Message;
            }
            finally
            {
                _refreshingAfterEdit = false;
                if (!IsDisposed)
                {
                    _issues.Enabled = true;
                    _suggestions.Enabled = true;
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
            var oldSelection = _issues.SelectedItem as IssueListItem;
            TextIssue selectedIssue = oldSelection == null ? null : oldSelection.Issue;
            var filter = _categoryFilter == null ? null : _categoryFilter.SelectedItem as CategoryFilterItem;
            _issues.BeginUpdate();
            _issues.Items.Clear();
            IEnumerable<TextIssue> filtered = _currentIssues ?? new TextIssue[0];
            if (filter != null && filter.Category.HasValue)
                filtered = filtered.Where(issue => issue.Category == filter.Category.Value);
            foreach (TextIssue issue in filtered)
                _issues.Items.Add(new IssueListItem(issue, _issueStories.ContainsKey(issue) ? _issueStories[issue] : null));
            _issueCount.Text = ToPersianDigits(_issues.Items.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " مورد";
            if (!selectFirst && selectedIssue != null)
            {
                for (int i = 0; i < _issues.Items.Count; i++)
                {
                    var item = _issues.Items[i] as IssueListItem;
                    if (item != null && ReferenceEquals(item.Issue, selectedIssue))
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
            if (SystemInformation.HighContrast)
            {
                background = selected ? SystemColors.Highlight : SystemColors.Window;
                foreground = selected ? SystemColors.HighlightText : SystemColors.WindowText;
            }
            Color marker = SystemInformation.HighContrast ? foreground : item.Issue.Severity == IssueSeverity.Error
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
                Text = "نویسا",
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
            var headerActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 132,
                Height = 46,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            _settingsButton.Width = 92;
            _settingsButton.Height = 27;
            _themeButton.Width = 34;
            _themeButton.Height = 27;
            headerActions.Controls.Add(_themeButton);
            headerActions.Controls.Add(_settingsButton);
            header.Controls.Add(subtitle);
            header.Controls.Add(title);
            header.Controls.Add(headerActions);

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
            _customReplacementBox.Height = 27;
            _customReplacementBox.Width = 320;
            _applyCustomReplacementButton.Height = 27;
            _applyCustomReplacementButton.Width = 320;
            _applyButton.Height = 27;
            _applyRuleButton.Height = 27;
            _addToDictionaryButton.Height = 27;
            _ignoreIssueButton.Height = 27;
            _manageIgnoredButton.Height = 27;
            _manageIgnoredButton.Width = 320;
            _analyzeParagraphButton.Height = 27;
            _analyzeParagraphButton.Width = 320;
            _personalDictionaryButton.Height = 27;
            _personalDictionaryButton.Width = 320;
            _applyButton.Width = 320;
            _applyRuleButton.Width = 320;
            _addToDictionaryButton.Width = 320;
            _ignoreIssueButton.Width = 320;
            _terminologyButton.Height = 27;
            _terminologyButton.Width = 320;
            _customReplacementBox.Margin = new Padding(0, 1, 0, 1);
            _applyCustomReplacementButton.Margin = new Padding(0, 1, 0, 1);
            _applyButton.Margin = new Padding(0, 1, 0, 1);
            _applyRuleButton.Margin = new Padding(0, 1, 0, 1);
            _addToDictionaryButton.Margin = new Padding(0, 1, 0, 1);
            _ignoreIssueButton.Margin = new Padding(0, 1, 0, 1);
            _manageIgnoredButton.Margin = new Padding(0, 1, 0, 1);
            _terminologyButton.Margin = new Padding(0, 1, 0, 1);
            _analyzeParagraphButton.Margin = new Padding(0, 1, 0, 1);
            _personalDictionaryButton.Margin = new Padding(0, 1, 0, 1);
            footer.Controls.Add(_analyzeParagraphButton);
            footer.Controls.Add(new Label
            {
                Text = "اصلاح دستی برای یادگیری محلی:",
                Width = 320, Height = 20, TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(70, 85, 100)
            });
            footer.Controls.Add(_customReplacementBox);
            footer.Controls.Add(_applyCustomReplacementButton);
            footer.Controls.Add(_applyButton);
            footer.Controls.Add(_applyRuleButton);
            footer.Controls.Add(_addToDictionaryButton);
            footer.Controls.Add(_ignoreIssueButton);
            footer.Controls.Add(_manageIgnoredButton);
            footer.Controls.Add(_terminologyButton);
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
            AddLayoutRow(_analysisProgress, 8F, SizeType.Absolute);
            AddLayoutRow(issueHeader, 28F, SizeType.Absolute);
            AddLayoutRow(_issues, 42F, SizeType.Percent);
            AddLayoutRow(_details, 23F, SizeType.Percent);
            AddLayoutRow(suggestionHeader, 24F, SizeType.Absolute);
            AddLayoutRow(_suggestions, 19F, SizeType.Percent);
            AddLayoutRow(footer, 186F, SizeType.Absolute);
            Controls.Add(_layout);
            ApplyAccessibleMetadata(_layout);
            _status.AccessibleRole = AccessibleRole.StatusBar;
            HandleCreated += (sender, args) =>
            {
                if (!_pageScanMode || IsDisposed) return;
                _incrementalTimer.Stop();
                _incrementalTimer.Start();
            };
        }

        /// <summary>
        /// Gives the task pane a predictable keyboard and screen-reader surface.
        /// Explicit names already assigned by a control are preserved; otherwise its
        /// visible Persian caption is used as the accessible name.
        /// </summary>
        private static void ApplyAccessibleMetadata(Control root)
        {
            if (root == null) return;

            // TabIndex is local to each container. Assign it in the order controls
            // are added so keyboard traversal remains deterministic in RTL layouts.
            int nextTabIndex = 0;
            foreach (Control control in root.Controls)
            {
                if (string.IsNullOrWhiteSpace(control.AccessibleName))
                {
                    string caption = control.Text;
                    if (string.IsNullOrWhiteSpace(caption))
                        caption = control.Name;
                    if (!string.IsNullOrWhiteSpace(caption))
                        control.AccessibleName = caption.Trim();
                }

                if (control is Button)
                {
                    control.AccessibleRole = AccessibleRole.PushButton;
                    control.TabStop = true;
                }
                else if (control is TextBox)
                {
                    control.AccessibleRole = AccessibleRole.Text;
                    control.TabStop = true;
                }
                else if (control is ListBox)
                {
                    control.AccessibleRole = AccessibleRole.List;
                    control.TabStop = true;
                }
                else if (control is ComboBox)
                {
                    control.AccessibleRole = AccessibleRole.ComboBox;
                    control.TabStop = true;
                }
                else if (control is CheckBox)
                {
                    control.AccessibleRole = AccessibleRole.CheckButton;
                    control.TabStop = true;
                }
                else if (control is NumericUpDown)
                {
                    control.AccessibleRole = AccessibleRole.SpinButton;
                    control.TabStop = true;
                }
                else if (control is ProgressBar)
                {
                    control.AccessibleRole = AccessibleRole.ProgressBar;
                    if (string.IsNullOrWhiteSpace(control.AccessibleDescription))
                        control.AccessibleDescription = "پیشرفت بررسی سند";
                }
                else if (control is Label)
                {
                    control.AccessibleRole = AccessibleRole.StaticText;
                    control.TabStop = false;
                }

                if (control.TabStop)
                    control.TabIndex = nextTabIndex++;

                if (control.HasChildren)
                    ApplyAccessibleMetadata(control);
            }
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
                ClientSize = new Size(470, 560),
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
                categories.AccessibleName = "دسته‌های فعال برای بررسی";
                categories.AccessibleDescription = "دسته‌هایی که در تحلیل صفحه و سند بررسی می‌شوند.";
                var categoryOrder = Enum.GetValues(typeof(IssueCategory)).Cast<IssueCategory>().ToList();
                foreach (IssueCategory category in categoryOrder)
                    categories.Items.Add(FriendlyCategoryName(category), _preferences.IsCategoryEnabled(category));

                var confidenceLabel = new Label { Text = "حداقل سطح اطمینان", Left = 18, Top = 294, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var confidence = new ComboBox { Left = 238, Top = 292, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
                confidence.AccessibleName = "حداقل سطح اطمینان";
                confidence.Items.AddRange(new object[] { "همه موارد و پیشنهادهای مشکوک", "پیشنهادهای سبکی به بعد", "خطاهای محتمل به بعد", "فقط خطاهای قطعی" });
                confidence.SelectedIndex = (int)_preferences.MinimumConfidence;

                var maxIssuesLabel = new Label { Text = "حداکثر تعداد ایرادها", Left = 18, Top = 328, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var maxIssues = new NumericUpDown { Left = 238, Top = 326, Width = 210, Minimum = 1, Maximum = 100000, Increment = 500, Value = _preferences.MaximumIssues };
                maxIssues.AccessibleName = "حداکثر تعداد ایرادها";
                var maxSuggestionsLabel = new Label { Text = "تعداد پیشنهاد برای هر ایراد", Left = 18, Top = 362, Width = 205, Height = 22, TextAlign = ContentAlignment.MiddleRight };
                var maxSuggestions = new NumericUpDown { Left = 238, Top = 360, Width = 210, Minimum = 0, Maximum = 100, Value = _preferences.MaximumSuggestions };
                maxSuggestions.AccessibleName = "تعداد پیشنهاد برای هر ایراد";
                var informational = new CheckBox { Text = "نمایش هشدارها و پیشنهادهای اطلاعاتی", Left = 18, Top = 398, Width = 430, Height = 25, Checked = _preferences.IncludeInformational, TextAlign = ContentAlignment.MiddleRight };
                var automatic = new CheckBox { Text = "بازبینی خودکار پس از ویرایش متن", Left = 18, Top = 428, Width = 430, Height = 25, Checked = _preferences.AutomaticRecheck, TextAlign = ContentAlignment.MiddleRight };
                var resetLearning = new Button { Text = "پاک‌کردن حافظه یادگیری", Left = 18, Top = 474, Width = 430, Height = 30 };
                resetLearning.Click += (resetSender, resetArgs) =>
                {
                    if (MessageBox.Show("همه ترجیحات یادگیری محلی پاک شود؟ این کار قابل بازگشت نیست.",
                        "پاک‌کردن حافظه یادگیری", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    try
                    {
                        GetLearningStore().Clear();
                _pageAnalysisCache.Clear();
                        _learningStore = null;
                        _status.Text = "حافظه یادگیری محلی پاک شد.";
                    }
                    catch (Exception resetException)
                    {
                        _status.Text = "پاک‌کردن حافظه یادگیری انجام نشد: " + resetException.Message;
                    }
                };
                var save = new Button { Text = "ذخیره تنظیمات", Left = 238, Top = 514, Width = 210, Height = 30, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "انصراف", Left = 18, Top = 514, Width = 210, Height = 30, DialogResult = DialogResult.Cancel };
                dialog.Controls.AddRange(new Control[] { categoryLabel, categories, confidenceLabel, confidence,
                    maxIssuesLabel, maxIssues, maxSuggestionsLabel, maxSuggestions, informational, automatic, resetLearning, save, cancel });
                dialog.AcceptButton = save;
                dialog.CancelButton = cancel;
                ApplyDialogPalette(dialog);
                ApplyAccessibleMetadata(dialog);
                categories.BackColor = SystemInformation.HighContrast ? SystemColors.Window : (_colorTheme == "Dark" ? Color.FromArgb(43, 56, 72) : Color.White);
                categories.ForeColor = dialog.ForeColor;
                informational.ForeColor = dialog.ForeColor;
                automatic.ForeColor = dialog.ForeColor;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                var updated = new ProofreaderPreferences
                {
                    MinimumConfidence = (IssueConfidence)confidence.SelectedIndex,
                    IncludeInformational = informational.Checked,
                    AutomaticRecheck = automatic.Checked,
                    MaximumIssues = Decimal.ToInt32(maxIssues.Value),
                    MaximumSuggestions = Decimal.ToInt32(maxSuggestions.Value)
                };
                for (int i = 0; i < categoryOrder.Count; i++)
                    updated.SetCategoryEnabled(categoryOrder[i], categories.GetItemChecked(i));
                try
                {
                    updated.Save();
                    _preferences = updated;
                    // Cached findings were produced with the previous analysis options.
                    // Invalidate every page, but recheck only the active page in page mode.
                    _pageAnalysisCache.Clear();
                    ++_pageScanRevision;
                    if (_pageCancellation != null) _pageCancellation.Cancel();
                    _status.Text = "تنظیمات ویراستاری ذخیره شد؛ نتایج در حال به‌روزرسانی است…";
                    if (_snapshot != null)
                    {
                        if (!_pageScanMode) { _pageScanMode = true; _activePageNumber = 0; }
                        await AnalyzeCurrentPageAsync();
                    }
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
                Text = "تنظیمات ظاهر نویسا",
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
                ApplyAccessibleMetadata(dialog);
                theme.AccessibleName = "حالت نمایش";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _colorTheme = theme.SelectedIndex == 1 ? "Dark" : "Light";
                try { SaveAppearancePreferences(); }
                catch (Exception ex) { _status.Text = "ذخیره تنظیمات ظاهر انجام نشد: " + ex.Message; }
                ApplyVisualTheme();
            }
        }

        private void ApplyDialogPalette(Form dialog)
        {
            bool highContrast = SystemInformation.HighContrast;
            bool dark = _colorTheme == "Dark";
            dialog.BackColor = highContrast ? SystemColors.Window :
                (dark ? Color.FromArgb(29, 39, 52) : Color.FromArgb(246, 249, 252));
            dialog.ForeColor = highContrast ? SystemColors.WindowText :
                (dark ? Color.FromArgb(235, 241, 247) : Color.FromArgb(35, 51, 68));
            foreach (Control control in dialog.Controls)
            {
                control.ForeColor = highContrast ? SystemColors.WindowText : dialog.ForeColor;
                if (control is ComboBox || control is CheckedListBox || control is NumericUpDown)
                    control.BackColor = highContrast ? SystemColors.Window : (dark ? Color.FromArgb(43, 56, 72) : Color.White);
                else if (control is CheckBox || control is Label)
                    control.BackColor = highContrast ? SystemColors.Window : dialog.BackColor;
                if (control is Button)
                {
                    if (highContrast)
                    {
                        control.BackColor = SystemColors.Control;
                        control.ForeColor = SystemColors.ControlText;
                        ((Button)control).FlatStyle = FlatStyle.System;
                    }
                    else
                        StyleButton((Button)control, dark ? Color.FromArgb(48, 73, 94) : Color.FromArgb(225, 235, 243), dialog.ForeColor);
                }
            }
        }

        private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired)
                    BeginInvoke((Action)ApplyVisualTheme);
                else
                    ApplyVisualTheme();
            }
            catch (InvalidOperationException) { /* The Word task pane is closing. */ }
        }

        private void ApplyVisualTheme()
        {
            if (_layout == null) return;
            bool highContrast = SystemInformation.HighContrast;
            bool dark = _colorTheme == "Dark";
            bool classic = highContrast;
            Color page = highContrast ? SystemColors.Window :
                (dark ? Color.FromArgb(22, 30, 41) : Color.FromArgb(244, 247, 250));
            Color surface = highContrast ? SystemColors.Window :
                (dark ? Color.FromArgb(31, 43, 57) : Color.White);
            Color raised = highContrast ? SystemColors.Control :
                (dark ? Color.FromArgb(40, 54, 70) : Color.FromArgb(248, 250, 252));
            Color text = highContrast ? SystemColors.WindowText :
                (dark ? Color.FromArgb(232, 239, 246) : Color.FromArgb(37, 52, 69));
            Color muted = highContrast ? SystemColors.ControlText :
                (dark ? Color.FromArgb(177, 193, 208) : Color.FromArgb(91, 108, 126));
            Color accent = highContrast ? SystemColors.Highlight :
                (dark ? Color.FromArgb(36, 166, 157) : Color.FromArgb(14, 116, 144));
            Color accentText = highContrast ? SystemColors.HighlightText : Color.White;
            BackColor = page; _layout.BackColor = page;
            ApplyControlPalette(_layout, page, surface, raised, text, muted, accent, accentText, classic);
            StyleButton(_analyzeButton, accent, accentText);
            StyleButton(_applyButton, accent, accentText);
            StyleButton(_applyRuleButton, highContrast ? SystemColors.Highlight : (dark ? Color.FromArgb(53, 87, 119) : Color.FromArgb(37, 77, 117)), accentText);
            StyleButton(_analyzeSelectionButton, raised, text);
            StyleButton(_addToDictionaryButton, raised, text);
            StyleButton(_ignoreIssueButton, raised, text);
            StyleButton(_terminologyButton, raised, text);
            StyleButton(_settingsButton, raised, text);
            StyleButton(_personalDictionaryButton, raised, text);
            StyleButton(_themeButton, raised, text);
            _themeButton.Text = _colorTheme == "Dark" ? "☀" : "☾";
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
                    // Let Windows draw the control in High Contrast mode so hover,
                    // focus and pressed states use the active system color scheme.
                    button.FlatStyle = SystemInformation.HighContrast ? FlatStyle.System : FlatStyle.Flat;
                    if (!SystemInformation.HighContrast)
                    {
                        button.FlatAppearance.BorderSize = 1;
                        button.FlatAppearance.BorderColor = Color.FromArgb(116, 132, 148);
                    }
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
                    control.BackColor = SystemInformation.HighContrast ? SystemColors.Highlight : (_colorTheme == "Dark" ? Color.FromArgb(13, 23, 35) : (classic ? Color.FromArgb(47, 65, 84) : Color.FromArgb(24, 48, 73)));
                    foreach (Control child in control.Controls) child.ForeColor = accentText;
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
            WordStoryTextSnapshot story;
            if (_issueStories.TryGetValue(issue, out story)) snapshot = story.TextSnapshot;
            int absoluteStart = snapshot.WordStart + issue.StartOffset;
            string storyKey = _issueStories.TryGetValue(issue, out story)
                ? story.StoryType + ":" + story.StoryIndex : "main";
            return storyKey + "\u001f" + issue.RuleId + "\u001f" +
                absoluteStart.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\u001f" +
                (issue.OriginalText ?? string.Empty);
        }

        private static string PermanentIgnoredIssueKey(TextIssue issue)
        {
            if (issue == null) return string.Empty;
            return (issue.RuleId ?? string.Empty) + "\u001f" + (issue.OriginalText ?? string.Empty);
        }

        private string PermanentIgnoredIssuesPath
        {
            get
            {
                return Path.Combine(
                    PersianProofreader.Core.Spelling.ApplicationPaths.RootDirectory,
                    "ignored-issues.tsv");
            }
        }

        private void LoadPermanentIgnoredIssues()
        {
            _permanentIgnoredIssueKeys.Clear();
            string path = PermanentIgnoredIssuesPath;
            if (!File.Exists(path)) return;
            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    try
                    {
                        string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(line.Trim()));
                        int separator = decoded.IndexOf('\u001f');
                        if (separator <= 0 || separator == decoded.Length - 1) continue;
                        _permanentIgnoredIssueKeys.Add(decoded);
                    }
                    catch (FormatException) { /* Ignore malformed entries without losing the remaining list. */ }
                }
            }
            catch (IOException) { /* An unavailable ignore file must not prevent Word from loading. */ }
            catch (UnauthorizedAccessException) { /* Preserve the unavailable file without overwriting it. */ }
        }

        private void SavePermanentIgnoredIssues()
        {
            string path = PermanentIgnoredIssuesPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + ".tmp";
            string[] lines = _permanentIgnoredIssueKeys.OrderBy(x => x, StringComparer.Ordinal)
                .Select(x => Convert.ToBase64String(Encoding.UTF8.GetBytes(x))).ToArray();
            try
            {
                File.WriteAllLines(temporary, lines, Encoding.UTF8);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
                throw;
            }
        }

        private IEnumerable<TextIssue> FilterIgnoredIssues(IEnumerable<TextIssue> issues)
        {
            if (issues == null) return Enumerable.Empty<TextIssue>();
            return issues.Where(issue =>
                !_permanentIgnoredIssueKeys.Contains(PermanentIgnoredIssueKey(issue)) &&
                (_snapshot == null || !_ignoredIssueKeys.Contains(IgnoredIssueKey(issue, _snapshot))));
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

                DialogResult ignoreChoice = MessageBox.Show(this,
                    "برای نادیده‌گرفتن این مورد، «بله» را برای همیشه و در همه سندها انتخاب کنید؛ «خیر» فقط در سند فعلی نادیده می‌گیرد.",
                    "نوع نادیده‌گرفتن", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
                if (ignoreChoice == DialogResult.Cancel) return;
                // Treat an explicit ignore as negative feedback for the available
                // alternatives. The issue itself is still handled by the chosen
                // document-only/permanent ignore policy below.
                RecordLearningFeedbackBatch((selected.Issue.Suggestions ??
                    new PersianProofreader.Core.Analysis.CorrectionSuggestion[0])
                    .Where(x => x != null && !string.IsNullOrEmpty(x.Replacement))
                    .Select(x => Tuple.Create(selected.Issue.RuleId, x.Replacement, UserDecision.Rejected)));
                _ignoredDocumentFullName = _snapshotDocumentFullName;
                if (ignoreChoice == DialogResult.Yes)
                {
                    string permanentKey = PermanentIgnoredIssueKey(selected.Issue);
                    if (_permanentIgnoredIssueKeys.Add(permanentKey))
                        SavePermanentIgnoredIssues();
                }
                else
                {
                    _ignoredIssueKeys.Add(IgnoredIssueKey(selected.Issue, _snapshot));
                }
                _currentIssues = FilterIgnoredIssues(_currentIssues).ToList();
                // Rejection feedback was recorded in one batch above. Do not record
                // the same alternatives a second time: duplicate feedback would
                // overweight a single ignore action in the local learning model.
                RefreshIssueList(true);
                _status.Text = ignoreChoice == DialogResult.Yes
                    ? "این عبارت برای همین قاعده در همه سندها نادیده گرفته می‌شود."
                    : "این مورد فقط در سند فعلی نادیده گرفته شد.";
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

        private async void ManageIgnoredIssues_Click(object sender, EventArgs e)
        {
            bool changed = false;
            using (var dialog = new Form
            {
                Text = "مدیریت موارد نادیده‌گرفته‌شده",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(480, 390),
                Font = new Font("Tahoma", 9F)
            })
            {
                var heading = new Label
                {
                    Text = "این عبارت‌ها برای قاعده مشخص‌شده در همه سندها نادیده گرفته می‌شوند.",
                    Left = 14, Top = 12, Width = 450, Height = 34,
                    TextAlign = ContentAlignment.MiddleRight
                };
                var entries = new ListBox
                {
                    Left = 14, Top = 52, Width = 450, Height = 260,
                    RightToLeft = RightToLeft.Yes, HorizontalScrollbar = true
                };
                foreach (string key in _permanentIgnoredIssueKeys.OrderBy(x => x, StringComparer.Ordinal))
                {
                    int separator = key.IndexOf('\u001f');
                    if (separator <= 0) continue;
                    entries.Items.Add(new IgnoredEntryItem(key,
                        key.Substring(separator + 1) + "  —  " + key.Substring(0, separator)));
                }
                var remove = new Button { Text = "حذف مورد انتخاب‌شده", Left = 244, Top = 326, Width = 220, Height = 30 };
                var close = new Button { Text = "بستن", Left = 14, Top = 326, Width = 220, Height = 30, DialogResult = DialogResult.OK };
                remove.Click += (removeSender, removeArgs) =>
                {
                    var item = entries.SelectedItem as IgnoredEntryItem;
                    if (item == null) return;
                    _permanentIgnoredIssueKeys.Remove(item.Key);
                    entries.Items.Remove(item);
                    changed = true;
                };
                dialog.Controls.AddRange(new Control[] { heading, entries, remove, close });
                dialog.AcceptButton = close;
                ApplyDialogPalette(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK && !changed) return;
            }

            if (changed)
            {
                try
                {
                    SavePermanentIgnoredIssues();
                    if (_snapshot != null)
                    {
                        if (_pageScanMode)
                        {
                            WordPageAnalysisResult cached;
                            if (_pageAnalysisCache.TryGet(_activePageNumber, _snapshot, out cached))
                            {
                                _currentIssues = FilterIgnoredIssues(cached.Issues).ToList();
                                RefreshIssueList(true);
                            }
                            else
                            {
                                // Learning feedback can invalidate the cache. Rebuild the
                                // active page to restore previously ignored findings.
                                await AnalyzeCurrentPageAsync();
                            }
                        }
                        else
                        {
                            // Restore the current page without implicitly scanning the whole document.
                            _pageScanMode = true;
                            _activePageNumber = 0;
                            await AnalyzeCurrentPageAsync();
                        }
                    }
                    _status.Text = "فهرست موارد نادیده‌گرفته‌شده ذخیره شد.";
                }
                catch (Exception ex)
                {
                    _status.Text = "ذخیره فهرست انجام نشد: " + ex.Message;
                    LoadPermanentIgnoredIssues();
                }
            }
        }

        private sealed class IgnoredEntryItem
        {
            public string Key { get; private set; }
            private readonly string _label;
            public IgnoredEntryItem(string key, string label) { Key = key; _label = label; }
            public override string ToString() { return _label; }
        }

        private async void AddToPersonalDictionary_Click(object sender, EventArgs e)
        {
            var selected = _issues.SelectedItem as IssueListItem;
            if (selected == null || selected.Issue.Category != IssueCategory.Spelling) return;

            Word.Document document = null;
            Word.Range range = null;
            bool reanalyzeActivePage = false;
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
                if (added)
                {
                    vocabulary.Save(path);
                    // A vocabulary change can affect spelling findings on every page.
                    // Drop all page results, then rebuild only the page currently in view.
                    _pageAnalysisCache.Clear();
                    _bridge = null;
                    _bridgeInitializationTask = null;
                    reanalyzeActivePage = true;
                }
                foreach (CorrectionSuggestion suggestion in selected.Issue.Suggestions ?? new CorrectionSuggestion[0])
                    if (suggestion != null)
                        RecordLearningFeedback(selected.Issue.RuleId, suggestion.Replacement, UserDecision.Rejected);

                if (added)
                {
                    _snapshot = null;
                    _snapshotDocumentText = null;
                    _snapshotDocumentFullName = null;
                    _currentIssues = new TextIssue[0];
                    _issues.Items.Clear();
                    _suggestions.Items.Clear();
                    _details.Clear();
                    _applyButton.Enabled = false;
                    _applyRuleButton.Enabled = false;
                    _addToDictionaryButton.Visible = false;
                    _ignoreIssueButton.Visible = false;
                    _ignoreIssueButton.Enabled = false;
                    _status.Text = "واژه «" + selected.Issue.OriginalText + "» افزوده شد؛ صفحهٔ جاری دوباره بررسی می‌شود…";
                }
                else
                {
                    _status.Text = "این واژه از قبل در واژه‌نامه شخصی ثبت شده است.";
                }
            }
            catch (Exception ex)
            {
                _status.Text = "ذخیره واژه انجام نشد: " + ex.Message;
                reanalyzeActivePage = false;
            }
            finally
            {
                if (range != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(range);
                if (document != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(document);
            }

            if (reanalyzeActivePage && !IsDisposed)
                await AnalyzeCurrentPageAsync();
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
                _bridge = null;
                _bridgeInitializationTask = null;
                ClearDocumentFindings();
                _status.Text = "واژه‌نامه شخصی به‌روزرسانی شد؛ در حال بررسی صفحه جاری…";
                if (hadSnapshot) await AnalyzeCurrentPageAsync();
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
                    Word.Range range;
                    if (!TryGetCurrentIssueRange(document, _snapshot, candidate.Issue, out range))
                        throw new InvalidOperationException("یکی از محل‌ها دیگر معتبر نیست؛ هیچ تغییری اعمال نشد.");
                    if (IsProtectedWordRange(range) ||
                        !string.Equals(range.Text ?? string.Empty,
                            candidate.Issue.OriginalText, StringComparison.Ordinal))
                    {
                        SafeReleaseComObject(range);
                        throw new InvalidOperationException("یکی از بخش‌های متن تغییر کرده است؛ هیچ تغییری اعمال نشد.");
                    }
                    validatedRanges.Add(Tuple.Create(candidate, range));
                }

                // Word groups the entire batch into one Undo operation.
                undoRecord = _word.UndoRecord;
                undoRecord.StartCustomRecord("نویسا - اصلاح گروهی");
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
                int justifiedScanned;
                int needsJustify = ProcessParagraphJustification(document, false, out justifiedScanned);
                if (needsFix == 0 && needsJustify == 0)
                {
                    _status.Text = "تورفتگی و تراز پاراگراف‌های متن اصلی درست است؛ عنوان‌ها و تیترها دست‌نخورده ماندند.";
                    return;
                }

                string prompt = "تورفتگی سطر اول " + needsFix + " پاراگراف از " + scanned +
                    " پاراگراف بدنه روی ۱ سانتی‌متر تنظیم و تراز دوطرفه " + needsJustify +
                    " پاراگراف از " + justifiedScanned + " پاراگراف بدنه اعمال شود؟" +
                    Environment.NewLine + Environment.NewLine +
                    "عنوان‌ها و تیترها تغییر نمی‌کنند.";
                if (MessageBox.Show(prompt, "تأیید اصلاح تورفتگی",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                int changed = ProcessParagraphIndentation(document, true, out scanned);
                int justified = ProcessParagraphJustification(document, true, out justifiedScanned);
                _status.Text = "تورفتگی " + changed + " پاراگراف تنظیم و تراز دوطرفه " +
                    justified + " پاراگراف اعمال شد؛ عنوان‌ها و تیترها دست‌نخورده ماندند.";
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
                        if (paragraphText.Length == 0 || IsTitleOrHeadingParagraph(range)) continue;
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

        private static bool IsTitleOrHeadingParagraph(Word.Range range)
        {
            object style = null;
            try
            {
                style = range.GetType().InvokeMember("Style",
                    BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance,
                    null, range, null);
                string styleName = style as string;
                if (style != null && styleName == null)
                {
                    object localName = style.GetType().InvokeMember("NameLocal",
                        BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance,
                        null, style, null);
                    styleName = Convert.ToString(localName, System.Globalization.CultureInfo.InvariantCulture);
                }
                if (string.IsNullOrWhiteSpace(styleName)) return true;
                string[] markers = { "title", "subtitle", "heading", "عنوان", "زیرعنوان", "سرفصل", "تیتر" };
                return markers.Any(marker => styleName.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch
            {
                return true;
            }
            finally
            {
                if (style != null && System.Runtime.InteropServices.Marshal.IsComObject(style))
                    SafeReleaseComObject(style);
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
                        if (paragraphText.Length == 0 || IsTitleOrHeadingParagraph(range)) continue;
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
            private readonly WordStoryTextSnapshot _story;
            public IssueListItem(TextIssue issue, WordStoryTextSnapshot story) { Issue = issue; _story = story; }
            public override string ToString()
            {
                string location = _story == null || _story.StoryType == 1 ? "" :
                    " | " + StoryLabel(_story.StoryType) + " " + _story.StoryIndex;
                return string.Format("{0}  |  {1}{2}", FriendlyRuleName(Issue.RuleId, Issue.Message),
                    Issue.OriginalText.Replace("\r", " ").Replace("\n", " "), location);
            }
            private static string StoryLabel(int type)
            {
                switch (type)
                {
                    case 2: return "پانویس";
                    case 3: return "پی‌نوشت";
                    case 4: return "دیدگاه";
                    case 5: return "کادر متن";
                    case 6: case 7: case 10: return "سربرگ";
                    case 8: case 9: case 11: return "پابرگ";
                    default: return "بخش";
                }
            }
        }

        private sealed class SuggestionListItem
        {
            public CorrectionSuggestion Suggestion { get; private set; }
            public bool IsCustom { get; private set; }
            public SuggestionListItem(CorrectionSuggestion suggestion, bool isCustom = false)
            {
                Suggestion = suggestion;
                IsCustom = isCustom;
            }
            public override string ToString()
            {
                return (Suggestion.Replacement ?? string.Empty) +
                    (string.IsNullOrWhiteSpace(Suggestion.Description) ? string.Empty : "  —  " + Suggestion.Description);
            }
        }
    }
}
