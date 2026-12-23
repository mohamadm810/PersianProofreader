using System;
using System.Collections.Generic;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// Captures every available Word story range on the caller's STA thread.
    /// Only immutable text snapshots leave this helper; all COM references are
    /// released before it returns. A story type may contain multiple linked ranges,
    /// so StoryIndex is maintained independently for each story type.
    /// </summary>
    internal static class WordStorySnapshotCapture
    {
        public static WordStorySnapshotCollection Capture(Word.Document document)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));

            Word.StoryRanges storyRanges = null;
            var snapshots = new List<WordStoryTextSnapshot>();
            try
            {
                storyRanges = document.StoryRanges;
                foreach (Word.WdStoryType storyType in Enum.GetValues(typeof(Word.WdStoryType)))
                {
                    // Separator and continuation stories are Word layout machinery,
                    // not user-authored prose (WdStoryType values 12 through 17).
                    int typeNumber = (int)storyType;
                    if (typeNumber < 1 || typeNumber > 11) continue;
                    Word.Range current = null;
                    try
                    {
                        // Word reports error 5941 when this story type is absent.
                        // Other failures must not silently produce a partial document scan.
                        try { current = storyRanges[storyType]; }
                        catch (System.Runtime.InteropServices.COMException ex)
                            when (ex.ErrorCode == unchecked((int)0x800A1735))
                        { continue; }
                        int storyIndex = 0;
                        while (current != null)
                        {
                            storyIndex++;
                            snapshots.Add(new WordStoryTextSnapshot(
                                Convert.ToInt32(storyType, System.Globalization.CultureInfo.InvariantCulture),
                                storyIndex,
                                new WordTextSnapshot(current.Text ?? string.Empty, current.Start)));

                            Word.Range next = current.NextStoryRange;

                            // Clear the local reference before releasing the COM object so
                            // the finally block cannot release the same RCW twice if an
                            // exception occurs while advancing to the next linked range.
                            Word.Range previous = current;
                            current = null;
                            SafeRelease(previous);
                            current = next;
                            next = null;
                        }
                    }
                     finally
                    {
                        SafeRelease(current);
                    }
                }

                return new WordStorySnapshotCollection(snapshots);
            }
            finally
            {
                SafeRelease(storyRanges);
            }
        }

        private static void SafeRelease(object value)
        {
            if (value == null || !System.Runtime.InteropServices.Marshal.IsComObject(value))
                return;
            try { System.Runtime.InteropServices.Marshal.ReleaseComObject(value); }
            catch { }
        }
    }
}
