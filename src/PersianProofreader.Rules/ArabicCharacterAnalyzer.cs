using System;
using System.Collections.Generic;
using PersianProofreader.Rules.Upstream.Virastyar;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Uses Virastyar's GPL-3.0 character map for Arabic/Persian variants and
    /// preserves the existing conservative checks for tatweel, diacritics and controls.
    /// </summary>
    public sealed class ArabicCharacterAnalyzer : TextAnalyzerBase
    {
        private static readonly PersianCharFilter UpstreamFilter = new PersianCharFilter();

        public override string AnalyzerId { get { return "CHAR"; } }
        public override IssueCategory Category { get { return IssueCategory.Character; } }

        public override IEnumerable<TextIssue> Analyze(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                string replacement = UpstreamFilter.FilterChar(c);
                string id = null;
                string message = null;

                if (c == '\u200B')
                {
                    // Preserve the established analyzer contract: a zero-width space is an
                    // invisible control, but Virastyar's mapping gives a safer ZWNJ suggestion.
                    id = "CHAR-INVISIBLE";
                    replacement = "\u200C";
                    message = "نویسه نامرئی جایگزین نیم‌فاصله استاندارد است";
                }
                else if (c == '\u200E' || c == '\u200F')
                {
                    // Directional marks are controls, not word separators; do not turn them into ZWNJ.
                    id = "CHAR-INVISIBLE";
                    replacement = string.Empty;
                    message = "نویسه کنترلی جهت متن";
                }
                else if (!string.Equals(replacement, c.ToString(), StringComparison.Ordinal))
                {
                    if (c == PersianCharacterUtility.AlefMaksura)
                    {
                        id = "CHAR-ALEF-MAKSURA";
                        message = "الف مقصوره در متن فارسی";
                    }
                    else if (c >= '\u0660' && c <= '\u0669')
                    {
                        // NumberStyleAnalyzer owns Arabic-digit consistency and offers a whole-number correction.
                        continue;
                    }
                    else if (c == '\u0643' || c == '\u06AA' || c == '\uFEDA' || c == '\uFED9')
                    {
                        id = "CHAR-ARABIC-KAF";
                        message = "صورت غیراستاندارد کاف به ک فارسی";
                    }
                    else if (c == '\u0649' || c == '\u064A' || c == '\uFEF1' || c == '\uFEF2')
                    {
                        id = "CHAR-ARABIC-YEH";
                        message = "صورت غیراستاندارد ی به ی فارسی";
                    }
                    else if (c == '\u200B' || c == '\u00AC' || c == '\u001F' ||
                             c == '\u200D' || c == '\u200E' || c == '\u200F')
                    {
                        id = "CHAR-NONSTANDARD-HALFSPACE";
                        message = "نویسه جایگزین نیم‌فاصله استاندارد است";
                    }
                    else if (c >= '\uE800' && c <= '\uE8FF')
                    {
                        id = "CHAR-LEGACY-DIACRITIC";
                        message = "اعراب اختصاصی فونت به نویسه‌های استاندارد تبدیل می‌شود";
                    }
                    else
                    {
                        id = "CHAR-PRESENTATION-FORM";
                        message = "شکل نمایشی مستقل حرف به نویسه پایه تبدیل می‌شود";
                    }
                }
                else if (c == PersianCharacterUtility.AlefMaksura)
                {
                    id = "CHAR-ALEF-MAKSURA";
                    replacement = PersianCharacterUtility.PersianYeh.ToString();
                    message = "الف مقصوره در متن فارسی";
                }
                else if (c == PersianCharacterUtility.Tatweel)
                {
                    id = "CHAR-TATWEEL";
                    replacement = string.Empty;
                    message = "کشیده در متن";
                }
                else if (PersianCharacterUtility.IsArabicDiacritic(c))
                {
                    id = "CHAR-DIACRITIC";
                    replacement = string.Empty;
                    message = "اعراب‌گذاری عربی در متن فارسی";
                }
                else if (PersianCharacterUtility.IsInvisibleControl(c))
                {
                    id = "CHAR-INVISIBLE";
                    replacement = string.Empty;
                    message = "نویسه نامرئی یا کنترلی";
                }

                if (id == null) continue;
                yield return new TextIssue
                {
                    Id = id, RuleId = id, Category = IssueCategory.Character,
                    Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                    StartOffset = i, Length = 1, OriginalText = c.ToString(),
                    Message = message,
                    Explanation = "این پیشنهاد بر پایه نگاشت نویسه‌های Virastyar و قواعد موجود ساخته شده است. در نقل‌قول عربی، متن دینی، نام خاص یا متن دارای اعراب ممکن است صورت اصلی عمدی باشد؛ پیش از اعمال بافت را بررسی کنید.",
                    Suggestions = new[] { new CorrectionSuggestion
                    {
                        Replacement = replacement,
                        Description = replacement.Length == 0 ? "حذف نویسه" : "جایگزینی با نویسه معیار",
                        Score = 1.0
                    }},
                    CanAutoReplace = false
                };
            }
        }
    }
}
