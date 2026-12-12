using System;
using System.IO;
using System.Reflection;
using System.Text;
using Jint;

namespace PersianProofreader.Rules
{
    /// <summary>
    /// Executes the original MIT-licensed Persian Typo Fixer engine.
    /// The upstream JavaScript is embedded unchanged; only its options are narrowed
    /// so Word's existing character, punctuation, spacing, and number analyzers remain authoritative.
    /// </summary>
    internal sealed class PersianTypoFixerRuntime
    {
        private const string ResourceName = "PersianProofreader.Rules.Upstream.PersianTypoFixer.fixes.js";
        private const string OptionsScript =
            "var __ppOptions = Object.assign({}, module.exports.PTF_DEFAULTS, {" +
            "fixArabicYK:false,fixArabicAlef:false,fixTashkeel:false,fixKashida:false," +
            "fixZWNJ:false,fixAttachedHa:false,fixCompounds:true,fixCommonTypos:true," +
            "fixPunctuation:false,fixPersianPunct:false,fixDoubleSpace:false," +
            "fixArabicDigits:false,fixLatinDigits:false,fixSeparators:false," +
            "fixRepeat:false,fixQuotes:false,customWords:[]});";

        private readonly object _sync = new object();
        private readonly Engine _engine;

        public PersianTypoFixerRuntime()
        {
            _engine = new Engine();
            _engine.Execute("var module = { exports: {} }; var exports = module.exports;");
            _engine.Execute(ReadUpstreamScript());
            _engine.Execute(OptionsScript);
            if (_engine.Evaluate("typeof module.exports.ptfFixText === 'function'").AsBoolean() == false)
                throw new InvalidOperationException("The bundled Persian Typo Fixer script does not expose ptfFixText.");
        }

        public string FixText(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            lock (_sync)
            {
                _engine.SetValue("__ppInputText", text);
                return _engine.Evaluate("module.exports.ptfFixText(__ppInputText, __ppOptions)").AsString();
            }
        }

        private static string ReadUpstreamScript()
        {
            Assembly assembly = typeof(PersianTypoFixerRuntime).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("The original Persian Typo Fixer source was not embedded in the Rules assembly.");
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
        }
    }
}
