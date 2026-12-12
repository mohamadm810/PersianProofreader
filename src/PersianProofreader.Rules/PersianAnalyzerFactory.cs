using System;
using System.Collections.Generic;
using System.IO;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Core.Spelling;

namespace PersianProofreader.Rules
{
    public static class PersianAnalyzerFactory
    {
        public static IReadOnlyList<ITextAnalyzer> Create(
            IWordDictionary dictionary = null, IPersonalVocabulary personalVocabulary = null)
        {
            if (dictionary == null)
            {
                string dictionaryPath = ApplicationPaths.DictionaryPath;
                dictionary = string.Equals(Path.GetExtension(dictionaryPath), ".dic", StringComparison.OrdinalIgnoreCase)
                    ? (IWordDictionary)HunspellWordDictionary.Load(dictionaryPath, ApplicationPaths.AffixPath)
                    : DictionaryWordIndex.Load(dictionaryPath);
            }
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
                new UpstreamPersianLexiconAnalyzer(),
                new SemanticAmbiguityAnalyzer(),
                new SentenceStructureAnalyzer()
            };
        }
    }
}