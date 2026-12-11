using System.Collections.Generic;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Text;

namespace PersianProofreader.Rules
{
    public sealed class ArabicCharacterAnalyzer : TextAnalyzerBase
    {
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
                if (c == PersianCharacterUtility.ArabicYeh)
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
                else if (PersianCharacterUtility.IsArabicDiacritic(c))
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
                yield return new TextIssue
                {
                    Id = id, RuleId = id, Category = IssueCategory.Character,
                    Severity = IssueSeverity.Information, Confidence = IssueConfidence.Suspicious,
                    StartOffset = i, Length = 1, OriginalText = c.ToString(),
                    Message = message,
                    Explanation = "این نویسه در متن فارسی ممکن است ناهماهنگی ایجاد کند؛ اما در نقل‌قول عربی، متن دینی یا نام خاص می‌تواند صورت درست و عمدی باشد. پیش از اصلاح، بافت را بررسی کنید.",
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
