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
        IProofreaderPaneHandle Add(Control view, string title);
    }

    /// <summary>UI/controller layer independent of VSTO-specific CustomTaskPane types.</summary>
    public sealed class ProofreaderAddInController : IDisposable
    {
        private readonly IProofreaderPaneHandle _pane;

        public ProofreaderAddInController(Word.Application application, IProofreaderPaneHost panes)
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
