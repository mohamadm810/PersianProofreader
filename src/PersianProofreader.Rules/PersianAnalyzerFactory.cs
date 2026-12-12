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
            ISpellingSuggestionService suggestions;
            if (dictionary == null)
            {
                string dictionaryPath = ApplicationPaths.DictionaryPath;
                if (string.Equals(Path.GetExtension(dictionaryPath), ".dic", StringComparison.OrdinalIgnoreCase))
                {
                    var hunspell = ManagedHunspellWordDictionary.Load(dictionaryPath, ApplicationPaths.AffixPath, ApplicationPaths.SupplementalDictionaryPath);
                    dictionary = hunspell;
                    suggestions = new ManagedHunspellSuggestionService(hunspell);
                }
                else
                {
                    dictionary = DictionaryWordIndex.Load(dictionaryPath);
                    suggestions = new DictionarySpellingSuggestionService(dictionary);
                }
            }
            else
            {
                suggestions = dictionary is ManagedHunspellWordDictionary managed
                    ? (ISpellingSuggestionService)new ManagedHunspellSuggestionService(managed)
                    : new DictionarySpellingSuggestionService(dictionary);
            }
            personalVocabulary = personalVocabulary ?? PersonalVocabulary.Load(ApplicationPaths.PersonalVocabularyPath);
            // Use the original Virastyar morphology-aware spell engine as a secondary lexical source.
            // Its dictionary and verb stems are bundled offline with the Rules assembly output.
            VirastyarSpellCheckerAdapter virastyar = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            return new ITextAnalyzer[]
            {
                new ArabicCharacterAnalyzer(),
                new WhitespaceAnalyzer(),
                new HalfSpaceAnalyzer(),
                new VerbPrefixHalfSpaceAnalyzer(dictionary),
                new PronounSuffixHalfSpaceAnalyzer(dictionary),
                new PunctuationAnalyzer(),
                new RepeatedWordAnalyzer(),
                new NumberStyleAnalyzer(),
                new SpellAnalyzer(dictionary, personalVocabulary, suggestions, null, virastyar, virastyar),
                new CommonWritingAnalyzer(),
                new PersianTypoFixerAnalyzer(),
                new HazmInformalToFormalAnalyzer(ApplicationPaths.InformalDictionaryPath),
                new SemanticAmbiguityAnalyzer(),
                new SentenceStructureAnalyzer()
            };
        }
    }
}