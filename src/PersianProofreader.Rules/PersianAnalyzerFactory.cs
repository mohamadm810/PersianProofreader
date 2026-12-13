using System;
using System.Collections.Generic;
using System.Diagnostics;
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
            // The primary Hunspell dictionary must remain usable even if an optional
            // upstream engine cannot initialize (for example, damaged or missing data).
            // Keep the failure diagnostic, but do not prevent the entire add-in from loading.
            VirastyarSpellCheckerAdapter virastyar = null;
            try
            {
                virastyar = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();
            }
            catch (Exception exception)
            {
                Trace.TraceWarning("Optional Virastyar spell engine could not be loaded; continuing with the primary dictionary. " + exception);
            }

            return Create(dictionary, personalVocabulary, virastyar, virastyar);
        }

        public static IReadOnlyList<ITextAnalyzer> Create(
            IWordDictionary dictionary, IPersonalVocabulary personalVocabulary,
            IWordDictionary fallbackDictionary, ISpellingSuggestionService fallbackSuggestions)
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
                new SpellAnalyzer(dictionary, personalVocabulary, suggestions, null, fallbackDictionary, fallbackSuggestions),
                new CommonWritingAnalyzer(),
                new UpstreamPersianLexiconAnalyzer(),
                new HazmInformalToFormalAnalyzer(ApplicationPaths.InformalDictionaryPath),
                new SemanticAmbiguityAnalyzer(),
                new SentenceStructureAnalyzer()
            };
        }
    }
}