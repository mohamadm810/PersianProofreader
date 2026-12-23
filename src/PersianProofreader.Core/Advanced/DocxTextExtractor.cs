using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace PersianProofreader.Core.Advanced
{
    /// <summary>
    /// Safely extracts the main document text from a DOCX package without launching Word
    /// or executing embedded content. Headers, footers, comments and metadata are ignored.
    /// </summary>
    public static class DocxTextExtractor
    {
        private const long MaximumDocumentXmlBytes = 32L * 1024L * 1024L;
        private const long MaximumDocumentCharacters = 32L * 1024L * 1024L;
        private static readonly XNamespace WordNamespace =
            "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        public static string Read(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A DOCX path is required.", nameof(path));
            if (!File.Exists(path)) throw new FileNotFoundException("DOCX file was not found.", path);

            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var archive = new ZipArchive(file, ZipArchiveMode.Read, false))
            {
                ZipArchiveEntry entry = archive.GetEntry("word/document.xml");
                if (entry == null)
                    throw new InvalidDataException("The DOCX package does not contain word/document.xml.");
                if (entry.Length <= 0 || entry.Length > MaximumDocumentXmlBytes)
                    throw new InvalidDataException("The DOCX document body is empty or exceeds the safe extraction limit.");

                var settings = new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = MaximumDocumentCharacters,
                    IgnoreComments = true,
                    IgnoreProcessingInstructions = true
                };

                using (Stream stream = entry.Open())
                using (XmlReader reader = XmlReader.Create(stream, settings))
                {
                    XDocument document = XDocument.Load(reader, LoadOptions.None);
                    XElement body = document.Root == null ? null : document.Root.Element(WordNamespace + "body");
                    if (body == null)
                        throw new InvalidDataException("The DOCX document body is not valid WordprocessingML.");

                    var output = new StringBuilder();
                    foreach (XElement paragraph in body.Descendants(WordNamespace + "p"))
                    {
                        foreach (XElement element in paragraph.Descendants())
                        {
                            if (element.Name == WordNamespace + "t")
                                output.Append(element.Value);
                            else if (element.Name == WordNamespace + "tab")
                                output.Append('\t');
                            else if (element.Name == WordNamespace + "br" || element.Name == WordNamespace + "cr")
                                output.Append('\n');
                        }
                        output.AppendLine();
                        if (output.Length > MaximumDocumentCharacters)
                            throw new InvalidDataException("The extracted DOCX text exceeds the safe extraction limit.");
                    }
                    return output.ToString();
                }
            }
        }

        public static string ReadTextFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A file path is required.", nameof(path));
            string extension = Path.GetExtension(path);
            if (string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
                return Read(path);
            if (string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase))
                return File.ReadAllText(path, Encoding.UTF8);
            throw new NotSupportedException("Only TXT, MD and DOCX files are supported.");
        }
    }
}
