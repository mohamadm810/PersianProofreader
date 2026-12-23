using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class PunctuationAnalyzer : TextAnalyzerBase
    {
        private const string BareDomain =
            @"(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}(?::[0-9]{1,5})?(?:/[^\s<>""']*)?";
        private static readonly Regex Protected = new Regex(
            @"(?:https?://|ftp://|www\.)[^\s<>""']+|[A-Za-z0-9_.+-]+@[A-Za-z0-9_-]+\.[A-Za-z0-9_.]+|" + BareDomain,
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex Ellipsis = new Regex(@"\.{3,}", RegexOptions.Compiled);
        private static readonly Regex PersianPercent = new Regex(
            @"(?<=[\u0600-\u06FF\u200C0-9\u06F0-\u06F9])%|%(?=[\u0600-\u06FF\u200C])",
            RegexOptions.Compiled);

        public override string AnalyzerId { get { return "PUNC"; } }
        public override IssueCategory Category { get { return IssueCategory.Punctuation; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var protectedRanges = Protected.Matches(text).Cast<Match>()
                .Select(m => Tuple.Create(m.Index, m.Index + m.Length)).ToArray();

            foreach (Match match in Ellipsis.Matches(text))
            {
                if (Overlaps(protectedRanges, match.Index, match.Index + match.Length) ||
                    !PersianCharacterUtility.IsPersianContext(text, match.Index)) continue;
                yield return CreateStyleSuggestion("PUNC-ELLIPSIS", text, match.Index, match.Length, "…",
                    "برای سه‌نقطه در متن فارسی، نویسهٔ واحد … یکدست‌تر است؛ این پیشنهاد صرفاً تایپی است.");
            }

            foreach (Match match in PersianPercent.Matches(text))
            {
                if (Overlaps(protectedRanges, match.Index, match.Index + match.Length) ||
                    !PersianCharacterUtility.IsPersianContext(text, match.Index)) continue;
                yield return CreateStyleSuggestion("PUNC-PERSIAN-PERCENT", text, match.Index, match.Length, "٪",
                    "در برخی شیوه‌نامه‌های فارسی، نشانهٔ ٪ به‌جای % به‌کار می‌رود؛ در متن‌های فنی، قرارداد سند را ملاک قرار دهید.");
            }

            for (int i = 0; i < text.Length; i++)
            {
                if (Overlaps(protectedRanges, i, i + 1) || IsDecimalSeparator(text, i)) continue;
                if (!PersianCharacterUtility.IsPersianContext(text, i)) continue;

                if (text[i] == '?')
                    yield return Create("PUNC-ENGLISH-QUESTION", text, i, 1, "؟", "نشانه پرسش فارسی در متن فارسی پیشنهاد می‌شود.");
                else if (text[i] == ',')
                    yield return Create("PUNC-PERSIAN-COMMA", text, i, 1, "،", "ویرگول فارسی در متن فارسی پیشنهاد می‌شود.");
                else if (text[i] == ';')
                    yield return Create("PUNC-PERSIAN-SEMICOLON", text, i, 1, "؛", "نقطه‌ویرگول فارسی در متن فارسی پیشنهاد می‌شود.");
            }

            int cursor = 0;
            while (cursor < text.Length)
            {
                if (!IsPunctuation(text[cursor])) { cursor++; continue; }
                int start = cursor;
                char current = text[cursor++];
                while (cursor < text.Length && text[cursor] == current) cursor++;
                int length = cursor - start;
                // Three or more consecutive full stops are a conventional ellipsis,
                // not an accidental repeated punctuation mark.
                if (length < 2 || (current == '.' && length >= 3) ||
                    Overlaps(protectedRanges, start, cursor) || IsDecimalRun(text, start, cursor)) continue;
                yield return Create("PUNC-DUPLICATE", text, start, length, current.ToString(),
                    "نشانه‌گذاری تکراری است.");
            }

            cursor = 0;
            while (cursor < text.Length)
            {
                if (!IsPunctuation(text[cursor])) { cursor++; continue; }
                int start = cursor;
                while (cursor < text.Length && IsPunctuation(text[cursor])) cursor++;
                int length = cursor - start;
                if (length < 2 || Overlaps(protectedRanges, start, cursor) || IsDecimalRun(text, start, cursor)) continue;
                string sequence = text.Substring(start, length);
                if (sequence == "؟!" || sequence == "?!") continue;
                if (sequence.Distinct().Count() == 1) continue;
                yield return Create("PUNC-INVALID-SEQUENCE", text, start, length, string.Empty,
                    "ترتیب نشانه‌های نگارشی نامتعارف است.");
            }

            foreach (var issue in FindUnbalancedPairs(text, protectedRanges, "PUNC-UNBALANCED-PARENTHESES",
                new[] { '(', '[', '{' }, new[] { ')', ']', '}' }))
                yield return issue;

            foreach (var issue in FindUnbalancedQuotes(text, protectedRanges))
                yield return issue;
        }

        private static IEnumerable<TextIssue> FindUnbalancedPairs(string text, Tuple<int, int>[] protectedRanges,
            string id, char[] opening, char[] closing)
        {
            var stack = new Stack<Tuple<char, int>>();
            for (int i = 0; i < text.Length; i++)
            {
                if (Overlaps(protectedRanges, i, i + 1)) continue;
                int openIndex = Array.IndexOf(opening, text[i]);
                int closeIndex = Array.IndexOf(closing, text[i]);
                if (openIndex >= 0) stack.Push(Tuple.Create(text[i], i));
                else if (closeIndex >= 0)
                {
                    if (stack.Count == 0 || Array.IndexOf(opening, stack.Peek().Item1) != closeIndex)
                        yield return Create(id, text, i, 1, text[i].ToString(), "جفت نشانه‌گذاری کامل نیست.");
                    else stack.Pop();
                }
            }
            while (stack.Count > 0)
            {
                int index = stack.Pop().Item2;
                yield return Create(id, text, index, 1, text[index].ToString(), "جفت نشانه‌گذاری کامل نیست.");
            }
        }

        private static IEnumerable<TextIssue> FindUnbalancedQuotes(string text, Tuple<int, int>[] protectedRanges)
        {
            var opens = new Stack<Tuple<char, int>>();
            for (int i = 0; i < text.Length; i++)
            {
                if (Overlaps(protectedRanges, i, i + 1)) continue;
                char c = text[i];
                if (c == '"')
                {
                    if (opens.Count > 0 && opens.Peek().Item1 == '"') opens.Pop();
                    else opens.Push(Tuple.Create(c, i));
                    continue;
                }

                if (c == '«' || c == '»')
                {
                    if (opens.Count > 0 && opens.Peek().Item1 == '«' && c == '»')
                    {
                        opens.Pop(); // Correct Persian guillemet pair.
                    }
                    else if (opens.Count > 0 && opens.Peek().Item1 == '»' && c == '«')
                    {
                        // A reversed Persian pair (»text«) is a deterministic,
                        // character-level correction: swap the two guillemets.
                        int openingIndex = opens.Pop().Item2;
                        yield return Create("PUNC-REVERSED-PERSIAN-GUILLEMETS", text,
                            openingIndex, 1, "«", "جهت گیومهٔ باز و بسته برعکس است؛ گیومهٔ باز باید « باشد.", true);
                        yield return Create("PUNC-REVERSED-PERSIAN-GUILLEMETS", text,
                            i, 1, "»", "جهت گیومهٔ باز و بسته برعکس است؛ گیومهٔ بسته باید » باشد.", true);
                    }
                    else if (opens.Count > 0 && opens.Peek().Item1 == '«' && c == '«')
                    {
                        // If the user applies only the opening-side correction of a
                        // reversed pair, the remaining state becomes «text«. Detect
                        // that intermediate state so the second correction remains actionable.
                        opens.Pop();
                        yield return Create("PUNC-REVERSED-PERSIAN-GUILLEMETS", text,
                            i, 1, "»", "این گیومه باید بسته باشد؛ نویسهٔ « را به » تبدیل کنید.", true);
                    }
                    else if (opens.Count > 0 && opens.Peek().Item1 == '»' && c == '»')
                    {
                        // Symmetric intermediate state after correcting only the closing side.
                        int openingIndex = opens.Pop().Item2;
                        yield return Create("PUNC-REVERSED-PERSIAN-GUILLEMETS", text,
                            openingIndex, 1, "«", "این گیومه باید باز باشد؛ نویسهٔ » را به « تبدیل کنید.", true);
                    }
                    else
                    {
                        opens.Push(Tuple.Create(c, i));
                    }
                    continue;
                }

                if (c == '“' || c == '‘') opens.Push(Tuple.Create(c, i));
                else if (c == '’' && i > 0 && i + 1 < text.Length &&
                    char.IsLetterOrDigit(text[i - 1]) && char.IsLetterOrDigit(text[i + 1]))
                {
                    // U+2019 is also a typographic apostrophe in English contractions
                    // and possessives (e.g. Word’s); it is not a closing quotation mark
                    // when embedded inside a word.
                    continue;
                }
                else if (c == '”' || c == '’')
                {
                    char expected = c == '”' ? '“' : '‘';
                    if (opens.Count > 0 && opens.Peek().Item1 == expected) opens.Pop();
                    else yield return Create("PUNC-UNBALANCED-QUOTES", text, i, 1, c.ToString(), "نقل‌قول باز و بسته با هم تطبیق ندارند.");
                }
            }
            while (opens.Count > 0)
            {
                int index = opens.Pop().Item2;
                yield return Create("PUNC-UNBALANCED-QUOTES", text, index, 1, text[index].ToString(),
                    "نقل‌قول باز و بسته با هم تطبیق ندارند.");
            }
        }

        private static TextIssue CreateStyleSuggestion(string id, string source, int start,
            int length, string replacement, string explanation)
        {
            string original = source.Substring(start, length);
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.Punctuation,
                Severity = IssueSeverity.Information, Confidence = IssueConfidence.StyleSuggestion,
                StartOffset = start, Length = length, OriginalText = original,
                Message = "پیشنهاد یکدست‌سازی نشانه‌گذاری",
                Explanation = explanation,
                Suggestions = new[] { new CorrectionSuggestion
                {
                    Replacement = replacement, Description = "پیشنهاد شیوه‌نامه‌ای؛ نیازمند تأیید کاربر",
                    Score = 0.72
                }},
                CanAutoReplace = false
            };
        }

        private static TextIssue Create(string id, string source, int start, int length,
            string replacement, string explanation, bool certainError = false)
        {
            return new TextIssue
            {
                Id = id, RuleId = id, Category = IssueCategory.Punctuation,
                Severity = IssueSeverity.Warning,
                Confidence = certainError ? IssueConfidence.CertainError : IssueConfidence.ProbableError,
                StartOffset = start, Length = length, OriginalText = source.Substring(start, length),
                Message = "نشانه‌گذاری نیازمند بازبینی است", Explanation = explanation,
                Suggestions = replacement.Length == 0 || string.Equals(replacement, source.Substring(start, length), StringComparison.Ordinal)
                    ? new CorrectionSuggestion[0]
                    : new[] { new CorrectionSuggestion
                    {
                        Replacement = replacement, Description = "اصلاح نشانه‌گذاری", Score = 1.0
                    }},
                CanAutoReplace = certainError
            };
        }


        private static bool IsDecimalSeparator(string text, int index)
        {
            return (text[index] == '.' || text[index] == ',') && index > 0 && index + 1 < text.Length &&
                   char.IsDigit(text[index - 1]) && char.IsDigit(text[index + 1]);
        }

        private static bool IsPunctuation(char c) { return "،؛,:;.!?؟".IndexOf(c) >= 0; }
        private static bool IsDecimalRun(string text, int start, int end)
        {
            return end - start == 1 && text[start] == '.' && start > 0 && end < text.Length &&
                   char.IsDigit(text[start - 1]) && char.IsDigit(text[end]);
        }
        private static bool Overlaps(Tuple<int, int>[] ranges, int start, int end)
        {
            return ranges.Any(r => start < r.Item2 && end > r.Item1);
        }
    }
}