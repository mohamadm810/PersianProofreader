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
        private IReadOnlyList<WordParagraphSegment> _paragraphs;
        // Return detached coordinates so callers cannot mutate the captured map.
        public IReadOnlyList<WordParagraphSegment> Paragraphs
        {
            get
            {
                return _paragraphs == null ? null : _paragraphs.Select(p => new WordParagraphSegment {
                    TextStart = p.TextStart, TextLength = p.TextLength,
                    WordStart = p.WordStart, WordEnd = p.WordEnd
                }).ToList().AsReadOnly();
            }
        }
        public bool HasParagraphMap { get { return _paragraphs != null && _paragraphs.Count > 0; } }
        public string Text { get; private set; }
        public int WordStart { get; private set; }
        public int WordEnd { get { return _paragraphs != null && _paragraphs.Count > 0
            ? _paragraphs[_paragraphs.Count - 1].WordEnd : checked(WordStart + Text.Length); } }

        public WordTextSnapshot(string text, int wordStart, IEnumerable<WordParagraphSegment> paragraphs = null)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (wordStart < 0) throw new ArgumentOutOfRangeException(nameof(wordStart));
            if (text.Length > int.MaxValue - wordStart)
                throw new ArgumentOutOfRangeException(nameof(wordStart), "The Word range exceeds the supported position range.");
            if (paragraphs != null)
            {
                var copy = new List<WordParagraphSegment>();
                int expected = 0;
                int previousWordEnd = wordStart;
                foreach (var p in paragraphs)
                {
                    if (p == null || p.TextStart != expected || p.TextLength < 0 ||
                        p.TextLength > text.Length - expected || p.WordStart < wordStart ||
                        p.WordEnd < p.WordStart || p.WordStart < previousWordEnd)
                        throw new ArgumentException("Invalid paragraph coordinates.", nameof(paragraphs));
                    copy.Add(new WordParagraphSegment { TextStart = p.TextStart, TextLength = p.TextLength,
                        WordStart = p.WordStart, WordEnd = p.WordEnd });
                    expected += p.TextLength;
                    previousWordEnd = p.WordEnd;
                }
                // An empty map explicitly means that Word capture could not be mapped.
                if (copy.Count > 0 && expected != text.Length)
                    throw new ArgumentException("Paragraphs must cover the snapshot.", nameof(paragraphs));
                _paragraphs = copy.AsReadOnly();
            }
            Text = text;
            WordStart = wordStart;
        }

        public int GetAbsoluteStart(TextIssue issue)
        {
            ValidateIssue(issue);
            if (_paragraphs != null)
            {
                int start, end;
                if (!WordParagraphMap.TryMap(_paragraphs, issue.StartOffset, issue.Length, out start, out end))
                    throw new InvalidOperationException("The issue cannot be mapped safely to a Word paragraph.");
                return start;
            }
            return checked(WordStart + issue.StartOffset);
        }

        public int GetAbsoluteEnd(TextIssue issue)
        {
            ValidateIssue(issue);
            if (_paragraphs != null)
            {
                int start, end;
                if (!WordParagraphMap.TryMap(_paragraphs, issue.StartOffset, issue.Length, out start, out end))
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
