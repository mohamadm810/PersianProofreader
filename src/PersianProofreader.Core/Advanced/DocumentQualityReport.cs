using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.Core.Advanced
{
    /// <summary>
    /// Local, descriptive document metrics. These are diagnostics, not a calibrated
    /// Persian readability grade or an objective assessment of writing quality.
    /// </summary>
    public sealed class DocumentQualityReport
    {
        public int WordCount { get; private set; }
        public int SentenceCount { get; private set; }
        public int ParagraphCount { get; private set; }
        public int LongSentenceCount { get; private set; }
        public int RepeatedWordCount { get; private set; }
        public int RepeatedPhraseCount { get; private set; }
        public int MaximumParagraphWords { get; private set; }
        public double AverageSentenceWords { get; private set; }
        public double MedianSentenceWords { get; private set; }
        public IReadOnlyDictionary<string, int> SentenceLengthDistribution { get; private set; }
        public IReadOnlyDictionary<string, int> ParagraphLengthDistribution { get; private set; }
        public int CertainIssueCount { get; private set; }
        public int ProbableIssueCount { get; private set; }
        public int SuspiciousIssueCount { get; private set; }
        public int StyleSuggestionCount { get; private set; }

        private DocumentQualityReport() { }

        public static DocumentQualityReport Analyze(string text, IEnumerable<TextIssue> issues = null)
        {
            text = text ?? string.Empty;
            string[] sentences = Regex.Split(text.Trim(), @"(?<=[.!?؟؛])\s+")
                .Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            int[] sentenceWords = sentences.Select(CountWords).ToArray();
            int[] orderedSentenceWords = sentenceWords.OrderBy(x => x).ToArray();
            int[] paragraphWords = Regex.Split(text, @"\r\n|\r|\n")
                .Select(CountWords).Where(x => x > 0).ToArray();
            string[][] sentenceTokens = sentences.Select(sentence =>
                Regex.Matches(sentence, @"[\p{L}\p{N}]+(?:\u200c[\p{L}\p{N}]+)*").Cast<Match>()
                    .Select(x => NormalizeToken(x.Value)).ToArray()).ToArray();
            string[] tokens = sentenceTokens.SelectMany(x => x).ToArray();

            int repeatedWords = 0;
            var phraseCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] group in sentenceTokens)
            {
                for (int i = 1; i < group.Length; i++)
                    if (string.Equals(group[i], group[i - 1], StringComparison.OrdinalIgnoreCase))
                        repeatedWords++;

                for (int i = 0; i + 1 < group.Length; i++)
                {
                    string phrase = group[i] + "\u001f" + group[i + 1];
                    int count;
                    phraseCounts.TryGetValue(phrase, out count);
                    phraseCounts[phrase] = count + 1;
                }
            }

            var result = new DocumentQualityReport
            {
                WordCount = tokens.Length,
                SentenceCount = sentences.Length,
                ParagraphCount = paragraphWords.Length,
                LongSentenceCount = sentenceWords.Count(x => x > 30),
                RepeatedWordCount = repeatedWords,
                RepeatedPhraseCount = phraseCounts.Values.Sum(x => Math.Max(0, x - 1)),
                MaximumParagraphWords = paragraphWords.Length == 0 ? 0 : paragraphWords.Max(),
                AverageSentenceWords = sentenceWords.Length == 0 ? 0 : sentenceWords.Average(),
                MedianSentenceWords = orderedSentenceWords.Length == 0 ? 0 :
                    orderedSentenceWords.Length % 2 == 1
                        ? orderedSentenceWords[orderedSentenceWords.Length / 2]
                        : (orderedSentenceWords[orderedSentenceWords.Length / 2 - 1] +
                           orderedSentenceWords[orderedSentenceWords.Length / 2]) / 2.0,
                SentenceLengthDistribution = BuildDistribution(sentenceWords, new[]
                {
                    Tuple.Create("۱ تا ۱۰ واژه", 1, 10),
                    Tuple.Create("۱۱ تا ۲۰ واژه", 11, 20),
                    Tuple.Create("۲۱ تا ۳۰ واژه", 21, 30),
                    Tuple.Create("بیش از ۳۰ واژه", 31, int.MaxValue)
                }),
                ParagraphLengthDistribution = BuildDistribution(paragraphWords, new[]
                {
                    Tuple.Create("۱ تا ۵۰ واژه", 1, 50),
                    Tuple.Create("۵۱ تا ۱۰۰ واژه", 51, 100),
                    Tuple.Create("۱۰۱ تا ۲۰۰ واژه", 101, 200),
                    Tuple.Create("بیش از ۲۰۰ واژه", 201, int.MaxValue)
                })
            };

            foreach (TextIssue issue in issues ?? Enumerable.Empty<TextIssue>())
            {
                if (issue == null) continue;
                switch (issue.Confidence)
                {
                    case IssueConfidence.CertainError: result.CertainIssueCount++; break;
                    case IssueConfidence.ProbableError: result.ProbableIssueCount++; break;
                    case IssueConfidence.Suspicious: result.SuspiciousIssueCount++; break;
                    case IssueConfidence.StyleSuggestion: result.StyleSuggestionCount++; break;
                }
            }
            return result;
        }

        public string ToPersianText(string documentLabel = null)
        {
            var output = new StringBuilder();
            output.AppendLine("گزارش کیفیت متن — نویسا");
            if (!string.IsNullOrWhiteSpace(documentLabel))
                output.AppendLine("سند: " + documentLabel);
            output.AppendLine();
            output.AppendLine("نمای کلی");
            output.AppendLine("واژه: " + PersianNumber(WordCount.ToString("N0", CultureInfo.InvariantCulture)) +
                " | جمله: " + PersianNumber(SentenceCount.ToString(CultureInfo.InvariantCulture)) + " | پاراگراف: " + PersianNumber(ParagraphCount.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine("میانگین واژه در جمله: " + PersianNumber(AverageSentenceWords.ToString("0.0", CultureInfo.InvariantCulture)) +
                " | میانه: " + PersianNumber(MedianSentenceWords.ToString("0.0", CultureInfo.InvariantCulture)));
            output.AppendLine("جمله‌های بیش از ۳۰ واژه: " + PersianNumber(LongSentenceCount.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine("بیشترین واژه در یک پاراگراف: " + PersianNumber(MaximumParagraphWords.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine();
            output.AppendLine("توزیع طول جمله‌ها");
            foreach (var item in SentenceLengthDistribution)
                output.AppendLine("  " + item.Key + ": " + PersianNumber(item.Value.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine();
            output.AppendLine("توزیع طول پاراگراف‌ها");
            foreach (var item in ParagraphLengthDistribution)
                output.AppendLine("  " + item.Key + ": " + PersianNumber(item.Value.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine();
            output.AppendLine("تکرارها");
            output.AppendLine("واژهٔ تکراریِ پیاپی: " + PersianNumber(RepeatedWordCount.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine("عبارت دوتاییِ تکرارشده: " + PersianNumber(RepeatedPhraseCount.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine();
            output.AppendLine("موارد ویراستاری بر اساس اطمینان");
            output.AppendLine("قطعی: " + PersianNumber(CertainIssueCount.ToString(CultureInfo.InvariantCulture)) + " | محتمل: " + PersianNumber(ProbableIssueCount.ToString(CultureInfo.InvariantCulture)) +
                " | مشکوک: " + PersianNumber(SuspiciousIssueCount.ToString(CultureInfo.InvariantCulture)) + " | سبکی: " + PersianNumber(StyleSuggestionCount.ToString(CultureInfo.InvariantCulture)));
            output.AppendLine();
            output.Append("این گزارش شاخص‌های توصیفی است؛ نمرهٔ خواناییِ اعتبارسنجی‌شده برای زبان فارسی ارائه نمی‌کند.");
            return output.ToString();
        }

        private static int CountWords(string text)
        {
            return Regex.Matches(text ?? string.Empty, @"[\p{L}\p{N}]+(?:\u200c[\p{L}\p{N}]+)*").Count;
        }

        private static string PersianNumber(string value)
        {
            return (value ?? string.Empty).Replace('0', '۰').Replace('1', '۱').Replace('2', '۲')
                .Replace('3', '۳').Replace('4', '۴').Replace('5', '۵')
                .Replace('6', '۶').Replace('7', '۷').Replace('8', '۸')
                .Replace('9', '۹');
        }

        private static string NormalizeToken(string token)
        {
            return (token ?? string.Empty).Replace('ي', 'ی').Replace('ك', 'ک').ToLowerInvariant();
        }

        private static IReadOnlyDictionary<string, int> BuildDistribution(int[] values,
            IEnumerable<Tuple<string, int, int>> buckets)
        {
            var result = new Dictionary<string, int>();
            foreach (var bucket in buckets)
                result[bucket.Item1] = values.Count(x => x >= bucket.Item2 && x <= bucket.Item3);
            return new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(result);
        }
    }
}
