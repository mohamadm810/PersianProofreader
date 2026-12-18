using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public sealed class PersonalVocabularyIssueFilterTests
    {
        [TestMethod]
        public void RemovesEveryKnownSpellingOccurrenceButPreservesOtherFindings()
        {
            var vocabulary = new PersonalVocabulary(new[] { "کتاب" });
            var issues = new[]
            {
                new TextIssue { Category = IssueCategory.Spelling, OriginalText = "کتاب", StartOffset = 0 },
                new TextIssue { Category = IssueCategory.Spelling, OriginalText = "كتاب", StartOffset = 10 },
                new TextIssue { Category = IssueCategory.Spelling, OriginalText = "قلم", StartOffset = 20 },
                new TextIssue { Category = IssueCategory.HalfSpace, OriginalText = "کتابها", StartOffset = 30 }
            };

            var remaining = PersonalVocabularyIssueFilter
                .RemoveKnownSpellingIssues(issues, vocabulary).ToArray();

            Assert.AreEqual(2, remaining.Length);
            Assert.IsTrue(remaining.Any(x => x.Category == IssueCategory.Spelling &&
                x.OriginalText == "قلم"));
            Assert.IsTrue(remaining.Any(x => x.Category == IssueCategory.HalfSpace &&
                x.OriginalText == "کتابها"));
            Assert.IsFalse(remaining.Any(x => x.Category == IssueCategory.Spelling &&
                vocabulary.Contains(x.OriginalText)));
        }


        [TestMethod]
        public void DiscardsNullEntriesWithoutLosingValidFindings()
        {
            var vocabulary = new PersonalVocabulary();
            var validIssue = new TextIssue
            {
                Category = IssueCategory.Whitespace,
                OriginalText = "  ",
                StartOffset = 0
            };

            var remaining = PersonalVocabularyIssueFilter
                .RemoveKnownSpellingIssues(new TextIssue[] { null, validIssue }, vocabulary).ToArray();

            Assert.AreEqual(1, remaining.Length);
            Assert.AreSame(validIssue, remaining[0]);
        }

        [TestMethod]
        public void RejectsNullInputsInsteadOfSilentlyDroppingFindings()
        {
            Assert.ThrowsException<System.ArgumentNullException>(() =>
                PersonalVocabularyIssueFilter.RemoveKnownSpellingIssues(null, new PersonalVocabulary()));
            Assert.ThrowsException<System.ArgumentNullException>(() =>
                PersonalVocabularyIssueFilter.RemoveKnownSpellingIssues(
                    new TextIssue[0], null));
        }
    }
}