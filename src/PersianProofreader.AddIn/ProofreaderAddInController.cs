using System;
using System.Windows.Forms;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    public interface IProofreaderPaneHandle : IDisposable
    {
        int Width { get; set; }
        bool Visible { get; set; }
    }

    public interface IProofreaderPaneHost
    {
        IProofreaderPaneHandle Add(UserControl view, string title);
    }

    /// <summary>UI/controller layer independent of VSTO-specific CustomTaskPane types.</summary>
    public sealed class ProofreaderAddInController : IDisposable
    {
        private readonly IProofreaderPaneHandle _pane;
        private readonly ProofreaderTaskPaneControl _view;

        public ProofreaderAddInController(Word.Application application, IProofreaderPaneHost panes)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (panes == null) throw new ArgumentNullException(nameof(panes));

            // Keep Word startup responsive: dictionary loading is deferred until the first
            // user-requested analysis and is performed on a worker thread by the task pane.
            Func<WordDocumentBridge> bridgeFactory = () =>
                new WordDocumentBridge(new AnalysisEngine(PersianAnalyzerFactory.Create()));
            _view = new ProofreaderTaskPaneControl(application, bridgeFactory);
            _pane = panes.Add(_view, "ویراستار فارسی");
            _pane.Width = 370;
            _pane.Visible = false;
        }

        public bool IsVisible { get { return _pane.Visible; } }
        public void Toggle() { _pane.Visible = !_pane.Visible; }
        public void Show() { _pane.Visible = true; }
        public void ApplyParagraphFormatting() { _view.ApplyParagraphFormattingFromRibbon(); }
        public void ApplyParagraphJustification() { _view.ApplyParagraphJustificationFromRibbon(); }
        public void CheckParagraphIndent() { _view.CheckParagraphIndentFromRibbon(); }
        public void ToggleTheme() { _view.ToggleThemeFromRibbon(); }
        public string GetThemeRibbonLabel() { return _view.GetThemeRibbonLabel(); }
        public void ShowAdvancedTools()
        {
            using (var dialog = new AdvancedWorkflowsDialog())
                dialog.ShowDialog();
        }

        public void Dispose()
        {
            if (_pane != null) _pane.Dispose();
        }
    }
}
