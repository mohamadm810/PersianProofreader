using System.Collections.Generic;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class ArabicCharacterAnalyzer : TextAnalyzerBase
    {
        private static readonly Upstream.Virastyar.PersianCharFilter UpstreamCharacterFilter =
            new Upstream.Virastyar.PersianCharFilter();
        private const Upstream.Virastyar.FilteringCharacterCategory PreserveDedicatedMappings =
            Upstream.Virastyar.FilteringCharacterCategory.HalfSpace |
            Upstream.Virastyar.FilteringCharacterCategory.ArabicDigit |
            Upstream.Virastyar.FilteringCharacterCategory.Erab;

        public override string AnalyzerId { get { return "CHAR"; } }
        public override IssueCategory Category { get { return IssueCategory.Character; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new System.ArgumentNullException(nameof(text));
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                string id = null;
                string replacement = null;
                string message = null;
                string upstreamReplacement =
                    c == PersianCharacterUtility.ArabicYeh ||
                    c == PersianCharacterUtility.ArabicKaf ||
                    c == PersianCharacterUtility.AlefMaksura
                        ? c.ToString()
                        : UpstreamCharacterFilter.FilterChar(c, PreserveDedicatedMappings);
                if (!string.Equals(upstreamReplacement, c.ToString(), System.StringComparison.Ordinal))
                {
                    id = "CHAR-ARABIC-PRESENTATION";
                    replacement = upstreamReplacement;
                    message = "صورت نمایشی عربی به‌جای نویسه پایه";
                }
                else if (c == PersianCharacterUtility.ZeroWidthSpace &&
                    i > 0 && i + 1 < text.Length &&
                    PersianCharacterUtility.IsPersianLetter(text[i - 1]) &&
                    PersianCharacterUtility.IsPersianLetter(text[i + 1]))
                {
                    id = "CHAR-LEGACY-HALFSPACE";
                    replacement = PersianCharacterUtility.Zwnj.ToString();
                    message = "فاصله مجازی قدیمی به‌جای نیم‌فاصله معیار";
                }
                else if (c == PersianCharacterUtility.ArabicYeh)
                {
                    id = "CHAR-ARABIC-YEH"; replacement = PersianCharacterUtility.PersianYeh.ToString();
                    message = "ی عربی به‌جای ی فارسی";
                }
                else if (c == PersianCharacterUtility.ArabicKaf)
                {
                    id = "CHAR-ARABIC-KAF"; replacement = PersianCharacterUtility.PersianKaf.ToString();
                    message = "ک عربی به‌جای ک فارسی";
                }
                else if (c == PersianCharacterUtility.AlefMaksura)
                {
                    id = "CHAR-ALEF-MAKSURA"; replacement = PersianCharacterUtility.PersianYeh.ToString();
                    message = "الف مقصوره در متن فارسی";
                }
                else if (c == PersianCharacterUtility.Tatweel)
                {
                    id = "CHAR-TATWEEL"; replacement = string.Empty;
                    message = "کشیده در متن";
                }
                else if (PersianCharacterUtility.IsArabicDiacritic(c) && !IsTanwinOnPersianAlef(text, i))
                {
                    id = "CHAR-DIACRITIC"; replacement = string.Empty;
                    message = "اعراب‌گذاری عربی در متن فارسی";
                }
                else if (PersianCharacterUtility.IsInvisibleControl(c))
                {
                    id = "CHAR-INVISIBLE"; replacement = string.Empty;
                    message = "نویسه نامرئی یا کنترلی";
                }

                if (id == null) continue;
                // Arabic quotations may intentionally retain Arabic Yeh/Kaf.
                // Keep automatic normalization outside explicit quoted spans only.
                if ((id == "CHAR-ARABIC-YEH" || id == "CHAR-ARABIC-KAF") &&
                    IsInsideQuotedSpan(text, i)) continue;
                bool certainPersianLetterMapping = id == "CHAR-ARABIC-YEH" || id == "CHAR-ARABIC-KAF";
                yield return new TextIssue
                {
                    Id = id, RuleId = id, Category = IssueCategory.Character,
                    Severity = certainPersianLetterMapping ? IssueSeverity.Warning : IssueSeverity.Information,
                    Confidence = certainPersianLetterMapping ? IssueConfidence.CertainError : IssueConfidence.Suspicious,
                    StartOffset = i, Length = 1, OriginalText = c.ToString(),
                    Message = message,
                    Explanation = "این نویسه در متن فارسی ممکن است ناهماهنگی ایجاد کند؛ اما در نقل‌قول عربی، متن دینی یا نام خاص می‌تواند صورت درست و عمدی باشد. پیش از اصلاح، بافت را بررسی کنید.",
                    Suggestions = new[] { new CorrectionSuggestion
                    {
                        Replacement = replacement,
                        Description = replacement.Length == 0 ? "حذف نویسه" : "جایگزینی با نویسه معیار",
                        Score = 1.0
                    }},
                    CanAutoReplace = certainPersianLetterMapping
                };
            }
        }

        private static bool IsInsideQuotedSpan(string text, int index)
        {
            var openings = new System.Collections.Generic.Stack<char>();
            for (int i = 0; i <= index && i < text.Length; i++)
            {
                char current = text[i];
                if (current == '"')
                {
                    if (openings.Count > 0 && openings.Peek() == '"') openings.Pop();
                    else openings.Push('"');
                }
                else if (current == '«' || current == '“' || current == '‘')
                {
                    openings.Push(current);
                }
                else if (current == '»' || current == '”' || current == '’')
                {
                    char expected = current == '»' ? '«' : current == '”' ? '“' : '‘';
                    if (openings.Count > 0 && openings.Peek() == expected) openings.Pop();
                }
            }
            return openings.Count > 0;
        }

        private static bool IsTanwinOnPersianAlef(string text, int index)
        {
            // The common Persian tanwin spelling pattern (اً) is lexical orthography,
            // not decorative Arabic tashkeel. Preserve it as the MIT-licensed upstream
            // Persian Typo Fixer does; other diacritics remain review-only findings.
            return index > 0 && text[index] == '\u064B' && text[index - 1] == '\u0627';
        }
    }
}
