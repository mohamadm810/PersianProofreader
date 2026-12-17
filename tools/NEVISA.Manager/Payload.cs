using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;

namespace NEVISA.Manager
{
    internal static class Payload
    {
        private const string ResourceName = "NEVISA.Payload.zip";

        internal static Stream Open()
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
            if (stream == null) throw new InvalidOperationException("محتوای نصب‌کننده داخل فایل اجرایی پیدا نشد.");
            return stream;
        }

        internal static int VerifyEmbeddedPayload()
        {
            try
            {
                using (var stream = Open())
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, false))
                {
                    string[] required =
                    {
                        "app/PersianProofreader.AddIn.vsto",
                        "prerequisites/vstor_redist.exe",
                        "scripts/Install-WordAddIn.ps1",
                        "scripts/Uninstall-WordAddIn.ps1"
                    };
                    foreach (string item in required)
                    {
                        if (!archive.Entries.Any(e => string.Equals(e.FullName.Replace('\\', '/'), item, StringComparison.OrdinalIgnoreCase)))
                            throw new InvalidDataException("فایل ضروری در بسته وجود ندارد: " + item);
                    }
                }
                Console.WriteLine("Embedded NEVISA payload verified.");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        internal static string ExtractTo(string targetDirectory)
        {
            Directory.CreateDirectory(targetDirectory);
            using (var stream = Open())
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, false))
            {
                string root = Path.GetFullPath(targetDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    string destination = Path.GetFullPath(Path.Combine(targetDirectory, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                    if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("مسیر ناامن در بسته نصب شناسایی شد.");
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        Directory.CreateDirectory(destination);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    entry.ExtractToFile(destination, true);
                }
            }
            return targetDirectory;
        }
    }
}
