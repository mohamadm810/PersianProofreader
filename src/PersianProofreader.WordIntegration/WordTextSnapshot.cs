using System;
using System.Collections.Generic;
using System.Linq;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Immutable plain-text snapshot captured from a Word range on Word's main thread.
    /// It deliberately holds no COM objects, so analysis can run on a worker thread.
    /// </summary>
    public sealed class WordTextSnapshot
    {
        public IReadOnlyList<WordParagraphSegment> Paragraphs { get; private set; }
        public string Text { get; private set; }
        public int WordStart { get; private set; }
        public int WordEnd { get { return checked(WordStart + Text.Length); } }

        public WordTextSnapshot(string text, int wordStart, IEnumerable<WordParagraphSegment> paragraphs = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (wordStart < 0) throw new ArgumentOutOfRangeException(nameof(wordStart));
            if (text.Length > int.MaxValue - wordStart)
                throw new ArgumentOutOfRangeException(nameof(wordStart), "The Word range exceeds the supported position range.");
            Paragraphs = paragraphs == null ? null : paragraphs.Select(p => new WordParagraphSegment { TextStart = p.TextStart, TextLength = p.TextLength, WordStart = p.WordStart, WordEnd = p.WordEnd }).ToArray();
            Text = text;
            WordStart = wordStart;
        }

        public int GetAbsoluteStart(TextIssue issue)
        {
            ValidateIssue(issue);
            if (Paragraphs != null)
            {
                int start, end;
                if (!WordParagraphMap.TryMap(Paragraphs, issue.StartOffset, issue.Length, out start, out end))
                    throw new InvalidOperationException("The issue cannot be mapped safely to a Word paragraph.");
                return start;
            }
            return checked(WordStart + issue.StartOffset);
        }

        public int GetAbsoluteEnd(TextIssue issue)
        {
            ValidateIssue(issue);
            if (Paragraphs != null)
            {
                int start, end;
                if (!WordParagraphMap.TryMap(Paragraphs, issue.StartOffset, issue.Length, out start, out end))
                    throw new InvalidOperationException("The issue cannot be mapped safely to a Word paragraph.");
                return end;
            }
            return checked(WordStart + issue.StartOffset + issue.Length);
        }

        private void ValidateIssue(TextIssue issue)
        {
            if (issue == null) throw new ArgumentNullException(nameof(issue));
            if (!issue.IsValidFor(Text))
                throw new ArgumentException("The issue does not belong to this Word text snapshot.", nameof(issue));
        }
    }
}
