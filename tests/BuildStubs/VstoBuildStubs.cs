using System;
using System.Windows.Forms;
using Microsoft.Office.Core;
using Microsoft.Office.Tools;
using Word = Microsoft.Office.Interop.Word;

namespace Microsoft.Office.Interop.Word
{
    // Compile-only Word object-model contracts. The actual VSTO host uses the Office PIA.
    public delegate void ApplicationEvents4_WindowSelectionChangeEventHandler(Selection selection);
    public delegate void ApplicationEvents4_DocumentChangeEventHandler();

    public interface ApplicationEvents4_Event
    {
        event ApplicationEvents4_WindowSelectionChangeEventHandler WindowSelectionChange;
        event ApplicationEvents4_DocumentChangeEventHandler DocumentChange;
    }

    public interface Application
    {
        Document ActiveDocument { get; }
        Documents Documents { get; }
        Selection Selection { get; }
        UndoRecord UndoRecord { get; }
    }

    public interface Documents
    {
        int Count { get; }
    }

    public interface UndoRecord
    {
        void StartCustomRecord(string name);
        void EndCustomRecord();
    }

    public interface Document
    {
        string FullName { get; }
        Range Content { get; }
        Paragraphs Paragraphs { get; }
        Range Range(ref object start, ref object end);
    }

    public interface Selection
    {
        Range Range { get; }
    }

    public interface Range
    {
        int Start { get; }
        int End { get; }
        string Text { get; set; }
        ParagraphFormat ParagraphFormat { get; }
        Paragraphs Paragraphs { get; }
        Fields Fields { get; }
        Tables Tables { get; }
        Footnotes Footnotes { get; }
        Endnotes Endnotes { get; }
        void SetRange(int start, int end);
        void Select();
    }

    public interface Fields { int Count { get; } }
    public interface Tables { int Count { get; } }
    public interface Footnotes { int Count { get; } }
    public interface Endnotes { int Count { get; } }

    public interface Paragraphs
    {
        int Count { get; }
        Paragraph this[int index] { get; }
    }

    public interface Paragraph
    {
        Range Range { get; }
    }

    public interface ParagraphFormat
    {
        float FirstLineIndent { get; set; }
    }
}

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
