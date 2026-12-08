using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Analysis;
using PersianProofreader.Rules;

namespace PersianProofreader.Corpus.Tests
{
    [TestClass]
    public class CorpusSmokeTests
    {
        [DataTestMethod]
        [DataRow("این  یک آزمون است")]
        [DataRow("متن فارسی با نویسه ي عربی")]
        [DataRow("کتاب ها و واژه های فارسی")]
        [DataRow("این متن نباید خودکار تغییر کند.")]
        public void CorpusSamplesRemainAnalyzable(string sample)
        {
            var engine = new AnalysisEngine(new ITextAnalyzer[] { new WhitespaceAnalyzer(), new ArabicCharacterAnalyzer() });
            var issues = engine.Analyze(sample);
            Assert.IsNotNull(issues);
            Assert.IsTrue(sample.Length > 0);
        }
    }
}
