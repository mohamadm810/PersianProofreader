using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Document-scoped cache of independently analyzed Word pages. It retains only
    /// compact page fingerprints and findings, not full page text snapshots, so
    /// visiting a long document does not duplicate its entire text in memory.
    /// </summary>
    public sealed class WordPageAnalysisCache
    {
        private readonly Dictionary<int, WordPageAnalysisResult> _pages =
            new Dictionary<int, WordPageAnalysisResult>();
        private string _documentIdentity;

        public string DocumentIdentity { get { return _documentIdentity; } }
        public int Count { get { return _pages.Count; } }
        public IReadOnlyList<int> CachedPageNumbers
        {
            get { return Array.AsReadOnly(_pages.Keys.OrderBy(x => x).ToArray()); }
        }

        public void BeginDocument(string documentIdentity)
        {
            if (string.IsNullOrWhiteSpace(documentIdentity))
                throw new ArgumentException("A document identity is required.", nameof(documentIdentity));
            if (!string.Equals(_documentIdentity, documentIdentity, StringComparison.Ordinal))
            {
                _pages.Clear();
                _documentIdentity = documentIdentity;
            }
        }

        public bool TryGet(int pageNumber, WordTextSnapshot currentPage,
            out WordPageAnalysisResult result)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
            if (currentPage == null) throw new ArgumentNullException(nameof(currentPage));

            WordPageAnalysisResult cached;
            if (_pages.TryGetValue(pageNumber, out cached) && cached.Matches(currentPage))
            {
                result = cached;
                return true;
            }

            // A page number can be reused after repagination. Never return findings
            // belonging to the old range/text under the new page identity.
            _pages.Remove(pageNumber);
            result = null;
            return false;
        }

        public void Store(int pageNumber, WordTextSnapshot snapshot, IEnumerable<TextIssue> issues)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (issues == null) throw new ArgumentNullException(nameof(issues));

            TextIssue[] copy = issues.ToArray();
            if (copy.Any(issue => issue == null || !issue.IsValidFor(snapshot.Text)))
                throw new ArgumentException("Every issue must belong to the supplied page snapshot.", nameof(issues));
            _pages[pageNumber] = new WordPageAnalysisResult(pageNumber, snapshot, copy);
        }

        public void Invalidate(int pageNumber)
        {
            if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
            _pages.Remove(pageNumber);
        }

        public void Clear()
        {
            _pages.Clear();
            _documentIdentity = null;
        }
    }

    /// <summary>An immutable analysis result for exactly one Word page.</summary>
    public sealed class WordPageAnalysisResult
    {
        private readonly IReadOnlyList<TextIssue> _issues;
        private readonly string _textFingerprint;

        public int PageNumber { get; private set; }
        public int WordStart { get; private set; }
        public int TextLength { get; private set; }
        public IReadOnlyList<TextIssue> Issues { get { return _issues; } }

        internal WordPageAnalysisResult(int pageNumber, WordTextSnapshot snapshot,
            IEnumerable<TextIssue> issues)
        {
            PageNumber = pageNumber;
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            WordStart = snapshot.WordStart;
            TextLength = snapshot.Text.Length;
            _textFingerprint = Fingerprint(snapshot.Text);
            _issues = Array.AsReadOnly(issues.ToArray());
        }

        internal bool Matches(WordTextSnapshot snapshot)
        {
            return snapshot != null &&
                WordStart == snapshot.WordStart &&
                TextLength == snapshot.Text.Length &&
                string.Equals(_textFingerprint, Fingerprint(snapshot.Text), StringComparison.Ordinal);
        }

        private static string Fingerprint(string text)
        {
            using (var sha = SHA256.Create())
            {
                // Hash raw UTF-16 code units so even unusual unpaired surrogate values remain distinct.
                byte[] bytes = new byte[checked(text.Length * 2)];
                Buffer.BlockCopy(text.ToCharArray(), 0, bytes, 0, bytes.Length);
                byte[] hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
    }
}
