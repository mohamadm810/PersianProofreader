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
        Bookmarks Bookmarks { get; }
        Range Content { get; }
        StoryRanges StoryRanges { get; }
        Paragraphs Paragraphs { get; }
        Range Range(ref object start, ref object end);
        Range GoTo(ref object what, ref object which, ref object count, ref object name);
        int ComputeStatistics(WdStatistic statistic, ref object includeFootnotes);
    }

    public interface Selection
    {
        Document Document { get; }
        Range Range { get; }
    }

    public enum WdStoryType
    {
        wdMainTextStory = 1,
        wdFootnotesStory = 2,
        wdEndnotesStory = 3,
        wdCommentsStory = 4,
        wdTextFrameStory = 5,
        wdEvenPagesHeaderStory = 6,
        wdPrimaryHeaderStory = 7,
        wdFirstPageHeaderStory = 8,
        wdEvenPagesFooterStory = 9,
        wdPrimaryFooterStory = 10,
        wdFirstPageFooterStory = 11,
        wdFootnoteSeparatorStory = 12,
        wdFootnoteContinuationSeparatorStory = 13,
        wdFootnoteContinuationNoticeStory = 14,
        wdEndnoteSeparatorStory = 15,
        wdEndnoteContinuationSeparatorStory = 16,
        wdEndnoteContinuationNoticeStory = 17
    }

    public interface StoryRanges
    {
        Range this[WdStoryType storyType] { get; }
    }

    public interface Range
    {
        WdStoryType StoryType { get; }
        Range NextStoryRange { get; }
        int Start { get; }
        int End { get; }
        string Text { get; set; }
        Paragraphs Paragraphs { get; }
        CountedCollection Fields { get; }
        CountedCollection Hyperlinks { get; }
        CountedCollection OMaths { get; }
        CountedCollection ContentControls { get; }
        Range Duplicate { get; }
        ParagraphFormat ParagraphFormat { get; }
        Bookmarks Bookmarks { get; }
        object get_Information(WdInformation information);
        void SetRange(int start, int end);
        void Collapse(WdCollapseDirection direction);
        void Select();
    }

    public enum WdCollapseDirection
    {
        wdCollapseEnd = 0,
        wdCollapseStart = 1
    }

    public enum WdInformation
    {
        wdActiveEndPageNumber = 3
    }

    public enum WdGoToItem
    {
        wdGoToPage = 1
    }

    public enum WdGoToDirection
    {
        wdGoToAbsolute = 1
    }

    public enum WdStatistic
    {
        wdStatisticPages = 2
    }

    public interface Bookmarks
    {
        Bookmark get_Item(ref object index);
    }

    public interface Bookmark
    {
        Range Range { get; }
    }

    public interface CountedCollection
    {
        int Count { get; }
    }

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
