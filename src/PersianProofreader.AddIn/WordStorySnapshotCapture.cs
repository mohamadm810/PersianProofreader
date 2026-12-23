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
                    Word.Range current = null;
                    try
                    {
                        current = storyRanges[storyType];
                        int storyIndex = 0;
                        while (current != null)
                        {
                            storyIndex++;
                            snapshots.Add(new WordStoryTextSnapshot(
                                Convert.ToInt32(storyType, System.Globalization.CultureInfo.InvariantCulture),
                                storyIndex,
                                new WordTextSnapshot(current.Text ?? string.Empty, current.Start)));

                            Word.Range next = null;
                            try
                            {
                                next = current.NextStoryRange;
                            }
                            catch
                            {
                                // Some story types do not expose linked ranges.
                            }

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
                    catch
                    {
                        // A missing story type is normal (for example, no footnotes).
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
