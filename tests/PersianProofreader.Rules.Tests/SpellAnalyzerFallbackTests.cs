using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Spelling;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class SpellAnalyzerFallbackTests
    {
        private sealed class StaticSuggestionService : ISpellingSuggestionService
        {
            private readonly string[] _suggestions;

            public StaticSuggestionService(params string[] suggestions)
            {
                _suggestions = suggestions ?? new string[0];
            }

            public System.Collections.Generic.IReadOnlyList<string> Suggest(string word, int maximumCount)
            {
                return _suggestions.Take(maximumCount).ToArray();
            }
        }

        [TestMethod]
        public void ExplanationDoesNotClaimVirastyarIsLoadedWhenFallbackIsUnavailable()
        {
            var primary = new DictionaryWordIndex(new[] { "کتاب" });
            var analyzer = new SpellAnalyzer(primary, null, new StaticSuggestionService());

            var issue = analyzer.Analyze("سلاام").Single();

            StringAssert.Contains(issue.Explanation, "در دسترس نیست");
            Assert.IsFalse(issue.Explanation.Contains("موتور اصلی Virastyar ترکیب شده"));
        }

        [TestMethod]
        public void SecondaryDictionaryPreventsFalseUnknownWordFindings()
        {
            var primary = new DictionaryWordIndex(new[] { "کتاب" });
            var secondary = new DictionaryWordIndex(new[] { "توانم" });
            var analyzer = new SpellAnalyzer(primary, null,
                new StaticSuggestionService(), null, secondary, new StaticSuggestionService());

            Assert.AreEqual(0, analyzer.Analyze("توانم").Count(),
                "A word accepted by the original Virastyar engine must not be flagged as unknown.");
        }

        [TestMethod]
        public void SecondaryDictionaryCanProvideSuggestionsWhenPrimaryDictionaryIsEmpty()
        {
            var primary = new DictionaryWordIndex(new string[0]);
            var secondary = new DictionaryWordIndex(new[] { "سلام" });
            var analyzer = new SpellAnalyzer(primary, null,
                new StaticSuggestionService(), null, secondary,
                new StaticSuggestionService("سلام"));

            var issue = analyzer.Analyze("سلاام").Single();

            Assert.AreEqual("سلاام", issue.OriginalText);
            Assert.AreEqual("سلام", issue.Suggestions.Single().Replacement);
            Assert.IsFalse(issue.CanAutoReplace);
            Assert.IsTrue(issue.IsValidFor("سلاام"));
        }

        [TestMethod]
        public void SecondarySuggestionsMustBelongToOneOfTheLoadedDictionaries()
        {
            var primary = new DictionaryWordIndex(new[] { "کتاب" });
            var secondary = new DictionaryWordIndex(new[] { "سلام" });
            var analyzer = new SpellAnalyzer(primary, null,
                new StaticSuggestionService(), null, secondary,
                new StaticSuggestionService("کلام"));

            var issue = analyzer.Analyze("سلاام").Single();

            Assert.AreEqual(0, issue.Suggestions.Count(),
                "The fallback engine must not introduce suggestions that neither dictionary accepts.");
        }
    }
}
