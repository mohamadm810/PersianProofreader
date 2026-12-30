using System;
using System.Runtime.InteropServices;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// Captures only the body range of the page containing Word's current selection.
    /// Word resolves physical page boundaries with Document.GoTo; no full-document
    /// text read is needed. This is selection-based, not viewport-based.
    /// </summary>
    internal static class WordPageRangeCapture
    {
        // Resolve the page containing the current selection without moving it.
        internal static int CurrentSelectionPageNumber(Word.Selection selection)
        {
            Word.Range anchor = null;
            try
            {
                anchor = selection.Range;
                anchor.Collapse(Word.WdCollapseDirection.wdCollapseStart);
                if (anchor.StoryType != Word.WdStoryType.wdMainTextStory) return 0;
                return Convert.ToInt32(anchor.get_Information(Word.WdInformation.wdActiveEndPageNumber),
                    System.Globalization.CultureInfo.InvariantCulture);
            }
            finally { Release(anchor); }
        }

        internal static WordPageRangeSnapshot Capture(Word.Selection selection)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            Word.Document document = null;
            Word.Range anchor = null, start = null, next = null, body = null;
            try
            {
                document = selection.Document;
                anchor = selection.Range;
                anchor.Collapse(Word.WdCollapseDirection.wdCollapseStart);
                if (anchor.StoryType != Word.WdStoryType.wdMainTextStory)
                    throw new InvalidOperationException("برای بررسی صفحه، متن اصلی سند باید نمایان باشد.");
                int pageNumber = Convert.ToInt32(anchor.get_Information(Word.WdInformation.wdActiveEndPageNumber),
                    System.Globalization.CultureInfo.InvariantCulture);
                if (pageNumber < 1) throw new InvalidOperationException("شماره صفحه معتبر نیست.");
                object what = Word.WdGoToItem.wdGoToPage;
                object which = Word.WdGoToDirection.wdGoToAbsolute;
                object count = pageNumber;
                object name = Type.Missing;
                start = document.GoTo(ref what, ref which, ref count, ref name);
                body = document.Content;
                object includeFootnotes = false;
                int total = document.ComputeStatistics(Word.WdStatistic.wdStatisticPages, ref includeFootnotes);
                int end = body.End;
                if (pageNumber < total)
                {
                    count = pageNumber + 1;
                    next = document.GoTo(ref what, ref which, ref count, ref name);
                    end = next.Start;
                }
                if (end < start.Start || start.Start < body.Start || end > body.End)
                    throw new InvalidOperationException("محدوده صفحه معتبر نیست.");
                body.SetRange(start.Start, end);
                return new WordPageRangeSnapshot(pageNumber, new WordTextSnapshot(body.Text ?? string.Empty, body.Start));
            }
            finally
            {
                Release(body); Release(next); Release(start); Release(anchor); Release(document);
            }
        }

        private static void Release(object value)
        {
            if (value == null || !Marshal.IsComObject(value)) return;
            try { Marshal.ReleaseComObject(value); }
            catch { /* Cleanup must not mask a page-capture or Word COM failure. */ }
        }
    }

    internal sealed class WordPageRangeSnapshot
    {
        internal int PageNumber { get; private set; }
        internal WordTextSnapshot Snapshot { get; private set; }

        internal WordPageRangeSnapshot(int pageNumber, WordTextSnapshot snapshot)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
            PageNumber = pageNumber;
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        }
    }
}
