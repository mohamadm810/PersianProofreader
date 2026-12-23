using System;
using System.Runtime.InteropServices;
using PersianProofreader.WordIntegration;
using Word = Microsoft.Office.Interop.Word;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// Resolves a captured story identity back to its live Word range. A result is
    /// returned only when both the absolute start and complete story text still match.
    /// The returned duplicate is owned by the caller and must be released.
    /// </summary>
    internal static class WordStoryRangeResolver
    {
        public static bool TryResolve(Word.Document document, WordStoryTextSnapshot snapshot,
            out Word.Range resolvedRange)
        {
            resolvedRange = null;
            if (document == null || snapshot == null) return false;

            Word.StoryRanges stories = null;
            Word.Range current = null;
            try
            {
                stories = document.StoryRanges;
                current = stories[(Word.WdStoryType)snapshot.StoryType];
                int index = 0;
                while (current != null)
                {
                    index++;
                    if (index == snapshot.StoryIndex)
                    {
                        if (current.Start != snapshot.TextSnapshot.WordStart ||
                            !string.Equals(current.Text ?? string.Empty,
                                snapshot.TextSnapshot.Text, StringComparison.Ordinal))
                            return false;

                        resolvedRange = current.Duplicate;
                        return resolvedRange != null;
                    }

                    Word.Range next = null;
                    try { next = current.NextStoryRange; }
                    catch { next = null; }

                    Word.Range previous = current;
                    current = null;
                    SafeRelease(previous);
                    current = next;
                    next = null;
                }
            }
            catch
            {
                if (resolvedRange != null)
                {
                    SafeRelease(resolvedRange);
                    resolvedRange = null;
                }
                return false;
            }
            finally
            {
                SafeRelease(current);
                SafeRelease(stories);
            }

            return false;
        }

        private static void SafeRelease(object value)
        {
            if (value == null || !Marshal.IsComObject(value)) return;
            try { Marshal.ReleaseComObject(value); }
            catch { }
        }
    }
}
