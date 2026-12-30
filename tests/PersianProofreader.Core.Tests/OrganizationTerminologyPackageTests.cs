using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PersianProofreader.Core.Advanced;

namespace PersianProofreader.Core.Tests
{
    [TestClass]
    public class OrganizationTerminologyPackageTests
    {
        private static string TempPath() { return Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".nvp"); }

        [TestMethod]
        public void PackageRoundTripsAndExposesOnlyApprovedTermsForUse()
        {
            string path = TempPath();
            try
            {
                var package = OrganizationTerminologyPackage.Create("آزمایشگاه نمونه", "2026.12", new[]
                {
                    new OrganizationTerm { Source="gas chromatography", Preferred="کروماتوگرافی گازی",
                        Domain="نفت", Definition="روش جداسازی", SourceReference="روش اجرایی GC-01",
                        Approval=OrganizationTermApproval.Approved },
                    new OrganizationTerm { Source="sample id", Preferred="شناسه نمونه",
                        Domain="عمومی", Approval=OrganizationTermApproval.Pending }
                });
                package.Export(path);
                var imported = OrganizationTerminologyPackage.Import(path);
                Assert.AreEqual("آزمایشگاه نمونه", imported.Organization);
                Assert.AreEqual("2026.12", imported.PackageVersion);
                Assert.AreEqual(2, imported.Entries.Count);
                Assert.AreEqual(1, imported.ApprovedEntries.Count);
                Assert.AreEqual("کروماتوگرافی گازی", imported.FindApprovedTerms("نفت").Single().Preferred);
                Assert.AreEqual(0, imported.FindApprovedTerms("عمومی").Count);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void PackageRejectsDuplicateTermsAndInvalidApprovals()
        {
            Assert.ThrowsException<ArgumentException>(() => OrganizationTerminologyPackage.Create("Org", "1", new[]
            {
                new OrganizationTerm { Source="API", Preferred="رابط", Domain="فنی", Approval=OrganizationTermApproval.Approved },
                new OrganizationTerm { Source="api", Preferred="واسط", Domain="فنی", Approval=OrganizationTermApproval.Pending }
            }));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => OrganizationTerminologyPackage.Create("Org", "1", new[]
            {
                new OrganizationTerm { Source="x", Preferred="y", Approval=(OrganizationTermApproval)99 }
            }));
        }

        [TestMethod]
        public void PackageImportRejectsUnsupportedOrCorruptedFiles()
        {
            string path = TempPath();
            try
            {
                File.WriteAllText(path, "NEVISA-ORG-TERMS\t99\tT3Jn\tMQ==\n");
                Assert.ThrowsException<InvalidDataException>(() => OrganizationTerminologyPackage.Import(path));
                File.WriteAllText(path, "NEVISA-ORG-TERMS\t1\t%%%\tMQ==\n");
                Assert.ThrowsException<InvalidDataException>(() => OrganizationTerminologyPackage.Import(path));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [TestMethod]
        public void PackageReturnsDefensiveCopies()
        {
            var package = OrganizationTerminologyPackage.Create("Org", "1", new[]
            {
                new OrganizationTerm { Source="term", Preferred="اصطلاح", Approval=OrganizationTermApproval.Approved }
            });
            var exposed = package.Entries[0];
            exposed.Preferred = "تغییر بیرونی";
            Assert.AreEqual("اصطلاح", package.Entries[0].Preferred);
        }
    }
}
