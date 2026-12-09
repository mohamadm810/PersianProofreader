using System;
using System.Windows.Forms;
using Microsoft.Office.Tools;

namespace PersianProofreader.AddIn
{
    /// <summary>Thin adapter implemented only in the actual VSTO host project.</summary>
    internal sealed class VstoTaskPaneHost : IProofreaderPaneHost
    {
        private readonly CustomTaskPaneCollection _panes;

        public VstoTaskPaneHost(CustomTaskPaneCollection panes)
        {
            _panes = panes ?? throw new ArgumentNullException(nameof(panes));
        }

        public IProofreaderPaneHandle Add(UserControl view, string title)
        {
            return new VstoTaskPaneHandle(_panes.Add(view, title));
        }

        private sealed class VstoTaskPaneHandle : IProofreaderPaneHandle
        {
            private readonly CustomTaskPane _pane;

            public VstoTaskPaneHandle(CustomTaskPane pane)
            {
                _pane = pane ?? throw new ArgumentNullException(nameof(pane));
            }

            public int Width { get { return _pane.Width; } set { _pane.Width = value; } }
            public bool Visible { get { return _pane.Visible; } set { _pane.Visible = value; } }
            public void Dispose() { _pane.Dispose(); }
        }
    }
}
