using System;
using System.Windows.Forms;
using Microsoft.Office.Core;
using Microsoft.Office.Tools;
using Word = Microsoft.Office.Interop.Word;

namespace Microsoft.Office.Core
{
    // Compile-only contracts. The real host project references the Office PIA.
    public interface IRibbonExtensibility
    {
        string GetCustomUI(string ribbonId);
    }

    public interface IRibbonUI
    {
        void Invalidate();
    }

    public interface IRibbonControl { }
}

namespace Microsoft.Office.Tools
{
    // Compile-only surface matching the VSTO members consumed by this project.
    public sealed class CustomTaskPane : IDisposable
    {
        public int Width { get; set; }
        public bool Visible { get; set; }
        public void Dispose() { }
    }

    public sealed class CustomTaskPaneCollection
    {
        public CustomTaskPane Add(Control control, string title)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            if (title == null) throw new ArgumentNullException(nameof(title));
            return new CustomTaskPane();
        }
    }
}

namespace PersianProofreader.AddIn
{
    // The real ThisAddIn base class and generated members are supplied by VSTO.
    public partial class ThisAddIn : VstoAddInBase { }

    public class VstoAddInBase
    {
        public Word.Application Application { get; set; }
        public CustomTaskPaneCollection CustomTaskPanes { get; set; }
        public event EventHandler Startup;
        public event EventHandler Shutdown;

        protected virtual IRibbonExtensibility CreateRibbonExtensibilityObject() { return null; }

        protected void RaiseStartup() { Startup?.Invoke(this, EventArgs.Empty); }
        protected void RaiseShutdown() { Shutdown?.Invoke(this, EventArgs.Empty); }
    }
}
