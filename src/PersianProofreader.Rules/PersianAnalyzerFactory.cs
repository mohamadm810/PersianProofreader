using System.Collections.Generic;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Rules
{
    public static class PersianAnalyzerFactory
    {
        public static IReadOnlyList<ITextAnalyzer> Create(
            IWordDictionary dictionary = null, IPersonalVocabulary personalVocabulary = null)
        {
            dictionary = dictionary ?? DictionaryWordIndex.Load(ApplicationPaths.DictionaryPath);
            personalVocabulary = personalVocabulary ?? PersonalVocabulary.Load(ApplicationPaths.PersonalVocabularyPath);
            var suggestions = new DictionarySpellingSuggestionService(dictionary);

            return new ITextAnalyzer[]
            {
                new ArabicCharacterAnalyzer(),
                new WhitespaceAnalyzer(),
                new HalfSpaceAnalyzer(),
                new PunctuationAnalyzer(),
                new RepeatedWordAnalyzer(),
                new NumberStyleAnalyzer(),
                new SpellAnalyzer(dictionary, personalVocabulary, suggestions),
                new CommonWritingAnalyzer(),
                new SentenceStructureAnalyzer()
            };
        }
    }
}