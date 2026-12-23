using System;
using System.Runtime.InteropServices;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// Captures only the body range of the page containing Word's current caret.
    /// The built-in \Page bookmark is resolved by Word, so pagination remains
    /// authoritative and no full-document text read is needed.
    /// </summary>
    internal static class WordPageRangeCapture
    {
        internal static int GetActivePageNumber(Word.Selection selection)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            Word.Range selectionRange = null;
            Word.Range pageAnchor = null;
            try
            {
                selectionRange = selection.Range;
                if (selectionRange == null || selectionRange.StoryType != Word.WdStoryType.wdMainTextStory)
                    return 0;
                pageAnchor = selectionRange.Duplicate;
                pageAnchor.Collapse(Word.WdCollapseDirection.wdCollapseStart);
                return Convert.ToInt32(pageAnchor.get_Information(
                    Word.WdInformation.wdActiveEndPageNumber),
                    System.Globalization.CultureInfo.InvariantCulture);
            }
            finally
            {
                Release(pageAnchor);
                Release(selectionRange);
            }
        }

        internal static WordPageRangeSnapshot Capture(Word.Selection selection)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));

            Word.Range selectionRange = null;
            Word.Document document = null;
            Word.Bookmarks bookmarks = null;
            Word.Bookmark pageBookmark = null;
            Word.Range pageRange = null;
            Word.Range pageAnchor = null;
            try
            {
                selectionRange = selection.Range;
                document = selection.Document;
                if (selectionRange == null || document == null)
                    throw new InvalidOperationException("Word did not provide the active selection range.");

                // Page-mode offsets are resolved against the main story. Never treat a
                // header, footer or text-frame offset as a body offset.
                if (selectionRange.StoryType != Word.WdStoryType.wdMainTextStory)
                    throw new InvalidOperationException("برای بررسی صفحه، نشانگر را در متن اصلی سند قرار دهید.");

                object bookmarkName = "\\Page";
                bookmarks = document.Bookmarks;
                pageBookmark = bookmarks.get_Item(ref bookmarkName);
                pageRange = pageBookmark.Range;
                if (pageRange == null || pageRange.End < pageRange.Start)
                    throw new InvalidOperationException("Word did not provide a valid active page range.");

                // The built-in \\Page bookmark resolves the first page when a
                // multi-page selection is active. Derive the page number from a
                // collapsed duplicate at the selection's story start, not its active
                // end, so the cache key always matches the captured page range.
                pageAnchor = selectionRange.Duplicate;
                pageAnchor.Collapse(Word.WdCollapseDirection.wdCollapseStart);
                int pageNumber = Convert.ToInt32(
                    pageAnchor.get_Information(Word.WdInformation.wdActiveEndPageNumber),
                    System.Globalization.CultureInfo.InvariantCulture);
                if (pageNumber < 1)
                    throw new InvalidOperationException("Word returned an invalid active page number.");

                var snapshot = new WordTextSnapshot(pageRange.Text ?? string.Empty, pageRange.Start);
                return new WordPageRangeSnapshot(pageNumber, snapshot);
            }
            finally
            {
                Release(pageAnchor);
                Release(pageRange);
                Release(pageBookmark);
                Release(bookmarks);
                Release(selectionRange);
                Release(document);
            }
        }

        private static void Release(object value)
        {
            if (value != null && Marshal.IsComObject(value))
                Marshal.ReleaseComObject(value);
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
