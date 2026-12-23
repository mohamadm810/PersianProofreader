using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PersianProofreader.Core.Advanced;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;

namespace PersianProofreader.AddIn
{
    /// <summary>Offline batch proofreading and lexical document comparison.</summary>
    internal sealed class AdvancedWorkflowsDialog : Form
    {
        private readonly Button _batchButton;
        private readonly Button _compareButton;
        private readonly Button _styleButton;
        private readonly Button _selectionStyleButton;
        private readonly Button _qualityButton;
        private readonly ComboBox _styleProfile;
        private readonly string _selectedWordText;
        private readonly Button _cancelButton;
        private readonly TextBox _output;
        private readonly ProgressBar _progress;
        private CancellationTokenSource _cancellation;

        public AdvancedWorkflowsDialog(string selectedWordText = null)
        {
            _selectedWordText = selectedWordText ?? string.Empty;
            Text = "ابزارهای پیشرفته نویسا";
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new System.Drawing.Size(620, 420);
            Size = new System.Drawing.Size(760, 540);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new System.Drawing.Font("Tahoma", 9F);

            _batchButton = new Button { Text = "بررسی دسته‌ای پوشهٔ متن‌ها", Dock = DockStyle.Fill };
            _compareButton = new Button { Text = "مقایسهٔ دو سند متنی", Dock = DockStyle.Fill };
            _styleButton = new Button { Text = "پیشنهاد نثر علمی از فایل", Dock = DockStyle.Fill };
            _selectionStyleButton = new Button { Text = "تحلیل متن انتخاب‌شده در Word", Dock = DockStyle.Fill, Enabled = !string.IsNullOrWhiteSpace(_selectedWordText) };
            _qualityButton = new Button { Text = "گزارش کیفیت سند", Dock = DockStyle.Fill };
            _styleProfile = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
            _styleProfile.Items.AddRange(new object[] { "علمی", "رسمی", "روان" });
            _styleProfile.SelectedIndex = 0;
            _cancelButton = new Button { Text = "لغو عملیات", Dock = DockStyle.Fill, Enabled = false };
            _progress = new ProgressBar { Dock = DockStyle.Fill, Minimum = 0, Maximum = 100 };
            _output = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
                ScrollBars = ScrollBars.Both, WordWrap = false,
                RightToLeft = RightToLeft.Yes, Font = new System.Drawing.Font("Tahoma", 9F)
            };

            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 2 };
            for (int i = 0; i < 3; i++) actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333F));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            actions.Controls.Add(_batchButton, 0, 0);
            actions.Controls.Add(_compareButton, 1, 0);
            actions.Controls.Add(_styleButton, 2, 0);
            actions.Controls.Add(_selectionStyleButton, 0, 1);
            actions.Controls.Add(_qualityButton, 1, 1);
            actions.Controls.Add(_cancelButton, 2, 1);

            var profileRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            profileRow.Controls.Add(new Label { Text = "سبک بازنویسی:", AutoSize = true, Padding = new Padding(0, 7, 6, 0) });
            profileRow.Controls.Add(_styleProfile);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(10) };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(actions, 0, 0);
            layout.Controls.Add(profileRow, 0, 1);
            layout.Controls.Add(_progress, 0, 2);
            layout.Controls.Add(_output, 0, 3);
            Controls.Add(layout);

            _batchButton.Click += async (s, e) => await RunBatchAsync();
            _compareButton.Click += (s, e) => CompareDocuments();
            _styleButton.Click += (s, e) => AnalyzeAcademicStyle();
            _selectionStyleButton.Click += (s, e) => AnalyzeSelectedWordText();
            _qualityButton.Click += async (s, e) => await GenerateQualityReportAsync();
            _cancelButton.Click += (s, e) => _cancellation?.Cancel();
            FormClosed += (s, e) => _cancellation?.Cancel();
        }

        private async Task RunBatchAsync()
        {
            using (var picker = new FolderBrowserDialog { Description = "پوشهٔ دارای فایل‌های TXT، MD و DOCX را انتخاب کنید." })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                IReadOnlyList<BatchTextDocument> documents;
                try { documents = BatchTextProcessor.ReadTextFolder(picker.SelectedPath, true); }
                catch (Exception ex) { ShowError("خواندن پوشه ناموفق بود: " + ex.Message); return; }
                if (documents.Count == 0) { _output.Text = "در پوشه فایل TXT یا MD پیدا نشد."; return; }

                SetBusy(true);
                _output.Clear();
                _cancellation = new CancellationTokenSource();
                try
                {
                    var engine = new AnalysisEngine(PersianAnalyzerFactory.Create());
                    var options = new ProofreaderPreferences().CreateAnalysisOptions();
                    var token = _cancellation.Token;
                    IProgress<int> progress = new Progress<int>(value => _progress.Value = Math.Max(0, Math.Min(100, value)));
                    int completed = 0;
                    var results = await Task.Run(() => BatchTextProcessor.Process(documents, text =>
                    {
                        token.ThrowIfCancellationRequested();
                        AnalysisResult result = engine.Analyze(text, options, token);
                        int count = Interlocked.Increment(ref completed);
                        progress.Report(count * 100 / documents.Count);
                        return result;
                    }, token), token);

                    var report = new StringBuilder();
                    report.AppendLine("گزارش بررسی دسته‌ای آفلاین نویسا");
                    report.AppendLine("تعداد فایل‌ها: " + documents.Count);
                    report.AppendLine("زمان: " + DateTime.Now.ToString("yyyy/MM/dd HH:mm"));
                    report.AppendLine();
                    foreach (var item in results)
                    {
                        if (!item.Succeeded) { report.AppendLine("✖ " + item.Name + " — " + item.Error); continue; }
                        report.AppendLine("✔ " + item.Name + " — " + item.Result.Issues.Count + " ایراد");
                        report.AppendLine(BuildQualityMetrics(item.Result.OriginalText, item.Result));
                        foreach (var issue in item.Result.Issues.Take(20))
                            report.AppendLine("   [" + issue.Confidence + "] " + issue.OriginalText + " ← " +
                                string.Join(" / ", (issue.Suggestions ?? new CorrectionSuggestion[0]).Select(x => x.Replacement).Take(3)));
                    }
                    if (token.IsCancellationRequested) report.AppendLine("\r\nعملیات لغو شد.");
                    _output.Text = report.ToString();
                    using (var save = new SaveFileDialog { Filter = "گزارش متنی|*.txt", FileName = "Nevisa-Batch-Report.txt" })
                        if (save.ShowDialog(this) == DialogResult.OK)
                            File.WriteAllText(save.FileName, report.ToString(), new UTF8Encoding(true));
                }
                catch (OperationCanceledException) { _output.Text = "عملیات دسته‌ای لغو شد."; }
                catch (Exception ex) { ShowError("بررسی دسته‌ای با خطا روبه‌رو شد: " + ex.Message); }
                finally
                {
                    _cancellation?.Dispose();
                    _cancellation = null;
                    SetBusy(false);
                }
            }
        }

        private async Task GenerateQualityReportAsync()
        {
            using (var picker = new OpenFileDialog
            {
                Title = "سندی برای گزارش کیفیت انتخاب کنید",
                Filter = "اسناد Word و متنی|*.docx;*.txt;*.md|همه فایل‌ها|*.*"
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                SetBusy(true);
                _output.Clear();
                _progress.Value = 0;
                _cancellation = new CancellationTokenSource();
                try
                {
                    string filePath = picker.FileName;
                    CancellationToken token = _cancellation.Token;
                    var reportText = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        string source = DocxTextExtractor.ReadTextFile(filePath);
                        var engine = new AnalysisEngine(PersianAnalyzerFactory.Create());
                        var options = new ProofreaderPreferences().CreateAnalysisOptions();
                        AnalysisResult analysis = engine.Analyze(source, options, token);
                        token.ThrowIfCancellationRequested();
                        return DocumentQualityReport.Analyze(source, analysis.Issues)
                            .ToPersianText(Path.GetFileName(filePath));
                    }, token);
                    _progress.Value = 100;
                    _output.Text = reportText;
                    using (var save = new SaveFileDialog
                    {
                        Filter = "گزارش متنی|*.txt",
                        FileName = Path.GetFileNameWithoutExtension(filePath) + "-Nevisa-Quality.txt"
                    })
                    {
                        if (save.ShowDialog(this) == DialogResult.OK)
                            File.WriteAllText(save.FileName, reportText, new UTF8Encoding(true));
                    }
                }
                catch (OperationCanceledException) { _output.Text = "تهیه گزارش کیفیت لغو شد."; }
                catch (Exception ex) { ShowError("تهیه گزارش کیفیت انجام نشد: " + ex.Message); }
                finally
                {
                    _cancellation?.Dispose();
                    _cancellation = null;
                    SetBusy(false);
                }
            }
        }

        private void CompareDocuments()
        {
            using (var first = new OpenFileDialog { Title = "سند اول", Filter = "اسناد متنی و Word|*.txt;*.md;*.docx|همه فایل‌ها|*.*" })
            {
                if (first.ShowDialog(this) != DialogResult.OK) return;
                using (var second = new OpenFileDialog { Title = "سند دوم", Filter = "فایل متنی|*.txt;*.md|همه فایل‌ها|*.*" })
                {
                    if (second.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        string a = DocxTextExtractor.ReadTextFile(first.FileName);
                        string b = DocxTextExtractor.ReadTextFile(second.FileName);
                        SimilarityResult result = DocumentSimilarity.Compare(a, b);
                        var report = new StringBuilder();
                        report.AppendLine("مقایسهٔ واژگانی آفلاین");
                        report.AppendLine(Path.GetFileName(first.FileName) + " ↔ " + Path.GetFileName(second.FileName));
                        report.AppendLine("شباهت Jaccard سه‌واژه‌ای: " + (result.Score * 100).ToString("0.0") + "%");
                        report.AppendLine();
                        report.AppendLine("عبارت‌های مشترک نمونه:");
                        foreach (string phrase in result.SharedPhrases) report.AppendLine("• " + phrase);
                        report.AppendLine();
                        report.AppendLine("این شاخص فقط شباهت واژگانی را نشان می‌دهد و اثبات‌کنندهٔ سرقت ادبی نیست.");
                        _output.Text = report.ToString();
                    }
                    catch (Exception ex) { ShowError("مقایسهٔ اسناد انجام نشد: " + ex.Message); }
                }
            }
        }

        private static string BuildQualityMetrics(string text, AnalysisResult result)
        {
            text = text ?? string.Empty;
            string[] sentences = Regex.Split(text.Trim(), @"(?<=[.!?؟؛])\s+")
                .Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            int[] sentenceWords = sentences.Select(x => Regex.Matches(x, @"[\p{L}\p{N}]+").Count).ToArray();
            double average = sentenceWords.Length == 0 ? 0 : sentenceWords.Average();
            int[] ordered = sentenceWords.OrderBy(x => x).ToArray();
            double median = ordered.Length == 0 ? 0 :
                (ordered.Length % 2 == 1 ? ordered[ordered.Length / 2] :
                (ordered[ordered.Length / 2 - 1] + ordered[ordered.Length / 2]) / 2.0);
            int longSentences = sentenceWords.Count(x => x > 30);
            int[] paragraphWords = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Regex.Matches(x, @"[\p{L}\p{N}]+").Count).Where(x => x > 0).ToArray();
            int repeatedWords = 0;
            string[] tokens = Regex.Matches(text, @"[\p{L}]+").Cast<Match>()
                .Select(x => x.Value.Replace('ي', 'ی').Replace('ك', 'ک')).ToArray();
            for (int i = 1; i < tokens.Length; i++)
                if (string.Equals(tokens[i], tokens[i - 1], StringComparison.OrdinalIgnoreCase)) repeatedWords++;
            int certain = result.Issues.Count(x => x.Confidence == IssueConfidence.CertainError);
            int probable = result.Issues.Count(x => x.Confidence == IssueConfidence.ProbableError);
            int suspicious = result.Issues.Count(x => x.Confidence == IssueConfidence.Suspicious);
            int style = result.Issues.Count(x => x.Confidence == IssueConfidence.StyleSuggestion);
            return "   گزارش کیفیت: جمله " + sentences.Length + "؛ میانگین واژه/جمله " +
                average.ToString("0.0") + "؛ میانه " + median.ToString("0.0") +
                "؛ جمله‌های بیش از ۳۰ واژه " + longSentences +
                "؛ پاراگراف " + paragraphWords.Length +
                "؛ بیشترین واژه در پاراگراف " + (paragraphWords.Length == 0 ? 0 : paragraphWords.Max()) +
                "؛ تکرار واژهٔ پیاپی " + repeatedWords + "\r\n" +
                "   سطح اطمینان ایرادها: قطعی " + certain + "، محتمل " + probable +
                "، مشکوک " + suspicious + "، سبکی " + style;
        }

        private void AnalyzeAcademicStyle()
        {
            using (var picker = new OpenFileDialog
            {
                Title = "انتخاب متن برای پیشنهاد نثر علمی",
                Filter = "فایل متنی|*.txt;*.md|همه فایل‌ها|*.*"
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string text = DocxTextExtractor.ReadTextFile(picker.FileName);
                    IReadOnlyList<StyleRewriteSuggestion> suggestions = AcademicStyleAdvisor.Analyze(text, SelectedStyleProfile);
                    var report = new StringBuilder();
                    report.AppendLine("پیشنهادهای بازنویسی سبک «" + SelectedStyleProfile + "»");
                    report.AppendLine(Path.GetFileName(picker.FileName));
                    report.AppendLine("تعداد پیشنهادها: " + suggestions.Count);
                    report.AppendLine("هیچ تغییری روی فایل اعمال نشده است؛ تمام پیشنهادها نیازمند بازبینی انسانی هستند.");
                    report.AppendLine();
                    foreach (StyleRewriteSuggestion item in suggestions)
                    {
                        report.AppendLine("«" + item.Original + "» ← «" + item.Replacement + "»");
                        report.AppendLine(item.Explanation);
                        report.AppendLine();
                    }
                    _output.Text = suggestions.Count == 0
                        ? "پیشنهاد سبکی برای عبارت‌های شناخته‌شده پیدا نشد."
                        : report.ToString();
                }
                catch (Exception ex) { ShowError("تحلیل نثر علمی انجام نشد: " + ex.Message); }
            }
        }


        private void AnalyzeSelectedWordText()
        {
            if (string.IsNullOrWhiteSpace(_selectedWordText)) return;
            try
            {
                IReadOnlyList<StyleRewriteSuggestion> suggestions =
                    AcademicStyleAdvisor.Analyze(_selectedWordText, SelectedStyleProfile);
                var report = new StringBuilder();
                report.AppendLine("پیشنهادهای سبک «" + SelectedStyleProfile + "» برای متن انتخاب‌شده در Word");
                report.AppendLine("طول متن: " + _selectedWordText.Length + " نویسه");
                report.AppendLine("تعداد پیشنهادها: " + suggestions.Count);
                report.AppendLine("متن سند تغییر نکرده است؛ پیشنهادها فقط برای بازبینی نمایش داده می‌شوند.");
                report.AppendLine();
                foreach (StyleRewriteSuggestion item in suggestions)
                {
                    report.AppendLine("«" + item.Original + "» ← «" + item.Replacement + "»");
                    report.AppendLine(item.Explanation);
                    report.AppendLine();
                }
                _output.Text = suggestions.Count == 0
                    ? "برای متن انتخاب‌شده پیشنهاد سبکی شناخته‌شده‌ای پیدا نشد."
                    : report.ToString();
            }
            catch (Exception ex) { ShowError("تحلیل متن انتخاب‌شده انجام نشد: " + ex.Message); }
        }

        private string SelectedStyleProfile
        {
            get { return Convert.ToString(_styleProfile.SelectedItem) ?? "علمی"; }
        }

        private void SetBusy(bool busy)
        {
            _batchButton.Enabled = !busy;
            _compareButton.Enabled = !busy;
            _styleButton.Enabled = !busy;
            _selectionStyleButton.Enabled = !busy && !string.IsNullOrWhiteSpace(_selectedWordText);
            _qualityButton.Enabled = !busy;
            _cancelButton.Enabled = busy;
            if (!busy) _progress.Value = 0;
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, "نویسا", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }
    }
}