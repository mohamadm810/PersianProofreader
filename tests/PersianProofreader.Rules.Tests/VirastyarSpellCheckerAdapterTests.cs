using System;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Rules;

namespace PersianProofreader.Rules.Tests
{
    [TestClass]
    public sealed class VirastyarSpellCheckerAdapterTests
    {
        [TestMethod]
        public void ResolvesVirastyarDataFromStableInstallDirectoryBeforeShadowCopy()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string install = System.IO.Path.Combine(root, "install");
            string shadow = System.IO.Path.Combine(root, "shadow");
            string installedData = System.IO.Path.Combine(install, "data", "upstream", "virastyar");
            string shadowData = System.IO.Path.Combine(shadow, "data", "upstream", "virastyar");
            try
            {
                System.IO.Directory.CreateDirectory(installedData);
                System.IO.Directory.CreateDirectory(shadowData);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(installedData, "Dic.dat"), new byte[] { 1 });
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(installedData, "Stem.dat"), new byte[] { 1 });
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(shadowData, "Dic.dat"), new byte[] { 2 });
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(shadowData, "Stem.dat"), new byte[] { 2 });

                Assert.AreEqual(installedData,
                    VirastyarSpellCheckerAdapter.ResolveDataDirectory(install, shadow));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void FallsBackToAssemblyDirectoryWhenNoStableInstallDataExists()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            string install = System.IO.Path.Combine(root, "install");
            string assembly = System.IO.Path.Combine(root, "assembly");
            string assemblyData = System.IO.Path.Combine(assembly, "data", "upstream", "virastyar");
            try
            {
                System.IO.Directory.CreateDirectory(assemblyData);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(assemblyData, "Dic.dat"), new byte[] { 1 });
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(assemblyData, "Stem.dat"), new byte[] { 1 });

                Assert.AreEqual(assemblyData,
                    VirastyarSpellCheckerAdapter.ResolveDataDirectory(install, assembly));
            }
            finally
            {
                if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true);
            }
        }

        [TestMethod]
        public void LoadsOriginalOfflineDictionaryAndRecognizesCommonPersianWords()
        {
            Assert.IsTrue(Environment.Is64BitProcess, "The original Virastyar engine must load in the 64-bit process used by Word 2021.");
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();

            Assert.IsTrue(adapter.Count > 10000, "The original Virastyar dictionary should load a substantial lexicon.");
            Assert.IsTrue(adapter.Contains("کتاب"));
            Assert.IsTrue(adapter.Contains("خانه"));
        }

        [TestMethod]
        public void PropagatesUnderlyingEngineFailuresInsteadOfSilentlyDowngrading()
        {
            string data = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "data", "upstream", "virastyar");
            var adapter = new VirastyarSpellCheckerAdapter(
                System.IO.Path.Combine(data, "Dic.dat"),
                System.IO.Path.Combine(data, "Stem.dat"));
            FieldInfo checkerField = typeof(VirastyarSpellCheckerAdapter).GetField(
                "_checker", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(checkerField);
            object originalChecker = checkerField.GetValue(adapter);

            try
            {
                checkerField.SetValue(adapter, null);
                Assert.ThrowsException<NullReferenceException>(() => adapter.Contains("کتاب"));
                Assert.ThrowsException<NullReferenceException>(() => adapter.Suggest("کتبا", 3));
            }
            finally
            {
                checkerField.SetValue(adapter, originalChecker);
            }
        }

        [TestMethod]
        public void OriginalEngineSuggestsCorrectionForCommonTransposition()
        {
            var adapter = VirastyarSpellCheckerAdapter.LoadFromApplicationDirectory();
            var suggestions = adapter.Suggest("کتبا", 12);

            Assert.IsTrue(suggestions.Contains("کتاب"),
                "Virastyar should recover the transposed letters in this common Persian word.");
        }
    }
}
