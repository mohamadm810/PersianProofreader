using System;
using System.IO;
using SCICT.NLP.Morphology.Inflection.Conjugation;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Thread-safe, offline adapter over Virastyar's conjugation lexicon.
    /// It recognizes complete inflected verb forms; a general spelling dictionary
    /// hit alone is deliberately insufficient to authorize a می/نمی suggestion.
    /// </summary>
    internal static class VirastyarVerbMorphologyAdapter
    {
        private sealed class EngineState
        {
            public readonly object Sync = new object();
            public readonly VSpellChecker Checker;

            public EngineState(VSpellChecker checker)
            {
                Checker = checker;
            }
        }

        // Stem data is loaded once per process; all calls are serialized because
        // the legacy Virastyar pattern checker is not assumed to be thread-safe.
        private static readonly Lazy<EngineState> Shared =
            new Lazy<EngineState>(Create, true);

        private static volatile string _lastFailure;
        internal static string LastFailure { get { return _lastFailure; } }

        public static bool IsVerbForm(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;

            try
            {
                EngineState state = Shared.Value;
                lock (state.Sync)
                    return state.Checker.CheckSpell(word);
            }
            catch (Exception ex)
            {
                // Fail closed, but preserve a diagnostic for automated validation.
                // The exception message is never written to document logs.
                _lastFailure = ex.GetType().FullName + ": " + ex.Message;
                return false;
            }
        }

        private static EngineState Create()
        {
            string installDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "PersianProofreader");
            string assemblyDirectory = Path.GetDirectoryName(
                typeof(VirastyarVerbMorphologyAdapter).Assembly.Location);
            string dataDirectory = VirastyarSpellCheckerAdapter.ResolveDataDirectory(
                installDirectory, assemblyDirectory);
            string stemPath = Path.Combine(dataDirectory, "Stem.dat");

            var stems = new VerbInfoContainer();
            if (!stems.LoadStemFile(stemPath))
                throw new InvalidDataException("Virastyar verb stem data contains no usable entries.");

            return new EngineState(new VSpellChecker(stems));
        }
    }
}