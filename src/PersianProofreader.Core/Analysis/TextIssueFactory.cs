using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace PersianProofreader.Core.Analysis
{
    public static class TextIssueFactory
    {
        public static TextIssue Create(string source, string ruleId, IssueCategory category,
            IssueSeverity severity, IssueConfidence confidence, int startOffset, int length,
            string message, string explanation, IEnumerable<CorrectionSuggestion> suggestions = null,
            bool canAutoReplace = false, int contextLength = 40)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (string.IsNullOrWhiteSpace(ruleId)) throw new ArgumentException("RuleId is required.", nameof(ruleId));
            if (startOffset < 0 || length < 0 || startOffset > source.Length - length)
                throw new ArgumentOutOfRangeException(nameof(startOffset));
            if (contextLength < 0 || contextLength > 1000)
                throw new ArgumentOutOfRangeException(nameof(contextLength));

            int beforeStart = Math.Max(0, startOffset - contextLength);
            int afterStart = startOffset + length;
            int afterEnd = Math.Min(source.Length, afterStart + contextLength);
            return new TextIssue
            {
                Id = CreateStableId(source, ruleId, startOffset, length),
                RuleId = ruleId,
                Category = category,
                Severity = severity,
                Confidence = confidence,
                StartOffset = startOffset,
                Length = length,
                OriginalText = source.Substring(startOffset, length),
                Message = message ?? string.Empty,
                Explanation = explanation ?? string.Empty,
                Suggestions = (suggestions ?? Enumerable.Empty<CorrectionSuggestion>()).ToArray(),
                ContextBefore = source.Substring(beforeStart, startOffset - beforeStart),
                ContextAfter = source.Substring(afterStart, afterEnd - afterStart),
                CanAutoReplace = canAutoReplace
            };
        }

        public static string CreateStableId(string source, string ruleId, int startOffset, int length)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (string.IsNullOrWhiteSpace(ruleId)) throw new ArgumentException("RuleId is required.", nameof(ruleId));
            if (startOffset < 0 || length < 0 || startOffset > source.Length - length)
                throw new ArgumentOutOfRangeException(nameof(startOffset));

            string identity = ruleId + "\u0000" + startOffset + "\u0000" + length + "\u0000" +
                source.Substring(startOffset, length);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(identity));
                return ruleId + ":" + BitConverter.ToString(hash, 0, 8).Replace("-", string.Empty);
            }
        }
    }
}