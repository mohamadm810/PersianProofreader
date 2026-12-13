using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class PersianAnalyzerFactoryTests
    {
        [TestMethod]
        public void MissingOptionalVirastyarEngineDoesNotEscapeFactoryFallback()
        {
            var result = PersianAnalyzerFactory.TryLoadOptionalVirastyar(
                () => throw new InvalidOperationException("Simulated missing/corrupt offline Virastyar data."));

            Assert.IsNull(result,
                "The optional upstream engine must fail closed so the primary Hunspell analyzer can continue.");
        }

        [TestMethod]
        public void OptionalVirastyarLoaderRejectsNullDelegate()
        {
            Assert.ThrowsException<ArgumentNullException>(
                () => PersianAnalyzerFactory.TryLoadOptionalVirastyar(null));
        }
    }
}
