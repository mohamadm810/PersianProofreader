using System;
using Microsoft.Office.Tools;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>Owned by the VSTO ThisAddIn instance; construct and dispose on Word's main STA.</summary>
    public sealed class ProofreaderAddInController : IDisposable
    {
        private readonly CustomTaskPane _pane;

        public ProofreaderAddInController(Word.Application application, CustomTaskPaneCollection panes)
        {
            if (application == null) throw new ArgumentNullException(nameof(application));
            if (panes == null) throw new ArgumentNullException(nameof(panes));

            AnalysisEngine engine = new AnalysisEngine(PersianAnalyzerFactory.Create());
            var bridge = new WordDocumentBridge(engine);
            var view = new ProofreaderTaskPaneControl(application, bridge);
            _pane = panes.Add(view, "ویراستار فارسی");
            _pane.Width = 370;
            _pane.Visible = false;
        }

        public bool IsVisible { get { return _pane.Visible; } }
        public void Toggle() { _pane.Visible = !_pane.Visible; }
        public void Show() { _pane.Visible = true; }

        public void Dispose()
        {
            if (_pane != null) _pane.Dispose();
        }
    }
}
