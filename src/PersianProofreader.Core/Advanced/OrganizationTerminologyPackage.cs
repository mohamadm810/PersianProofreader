using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PersianProofreader.Core.Advanced
{
    public enum OrganizationTermApproval { Pending = 0, Approved = 1, Retired = 2 }

    public sealed class OrganizationTerm
    {
        public string Source { get; set; }
        public string Preferred { get; set; }
        public string Domain { get; set; }
        public string Definition { get; set; }
        public string SourceReference { get; set; }
        public OrganizationTermApproval Approval { get; set; }
    }

    /// <summary>
    /// Read-only, versioned organization terminology package. Members can import approved
    /// entries, but cannot mutate the package through this API. No network sync is performed.
    /// </summary>
    public sealed class OrganizationTerminologyPackage
    {
        private const string Header = "NEVISA-ORG-TERMS";
        private const int CurrentVersion = 1;
        private readonly OrganizationTerm[] _entries;

        private OrganizationTerminologyPackage(string organization, string packageVersion,
            IEnumerable<OrganizationTerm> entries)
        {
            Organization = organization;
            PackageVersion = packageVersion;
            _entries = entries.Select(Clone).ToArray();
        }

        public string Organization { get; private set; }
        public string PackageVersion { get; private set; }
        public IReadOnlyList<OrganizationTerm> Entries { get { return _entries.Select(Clone).ToArray(); } }
        public IReadOnlyList<OrganizationTerm> ApprovedEntries
        {
            get { return _entries.Where(x => x.Approval == OrganizationTermApproval.Approved)
                .Select(Clone).ToArray(); }
        }

        public static OrganizationTerminologyPackage Create(string organization, string packageVersion,
            IEnumerable<OrganizationTerm> entries)
        {
            if (string.IsNullOrWhiteSpace(organization)) throw new ArgumentException("Organization name is required.", nameof(organization));
            if (string.IsNullOrWhiteSpace(packageVersion)) throw new ArgumentException("Package version is required.", nameof(packageVersion));
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            var validated = entries.Select(ValidateAndClone).ToArray();
            if (validated.Length > 100000) throw new ArgumentOutOfRangeException(nameof(entries), "Package exceeds 100,000 terms.");
            var duplicate = validated.GroupBy(x => (x.Source ?? "").Trim() + "\0" + (x.Domain ?? "").Trim(),
                StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1);
            if (duplicate) throw new ArgumentException("Duplicate source/domain entries are not allowed.", nameof(entries));
            return new OrganizationTerminologyPackage(organization.Trim(), packageVersion.Trim(), validated);
        }

        public static OrganizationTerminologyPackage Import(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Package path is required.", nameof(path));
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length < 2) throw new InvalidDataException("Organization package is empty or incomplete.");
            string[] header = lines[0].Split('\t');
            if (header.Length != 4 || header[0] != Header ||
                header[1] != CurrentVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))
                throw new InvalidDataException("Unsupported organization package format/version.");
            string organization = Decode(header[2]);
            string version = Decode(header[3]);
            var entries = new List<OrganizationTerm>();
            foreach (string line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] p = line.Split('\t');
                int approval;
                if (p.Length != 6 || !int.TryParse(p[5], out approval) ||
                    !Enum.IsDefined(typeof(OrganizationTermApproval), approval))
                    throw new InvalidDataException("Invalid organization term record.");
                entries.Add(new OrganizationTerm { Source=Decode(p[0]), Preferred=Decode(p[1]),
                    Domain=Decode(p[2]), Definition=Decode(p[3]), SourceReference=Decode(p[4]),
                    Approval=(OrganizationTermApproval)approval });
                if (entries.Count > 100000) throw new InvalidDataException("Package exceeds 100,000 terms.");
            }
            try { return Create(organization, version, entries); }
            catch (ArgumentException ex) { throw new InvalidDataException("Organization package validation failed.", ex); }
        }

        public void Export(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Package path is required.", nameof(path));
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full);
            Directory.CreateDirectory(directory);
            string temporary = full + ".tmp";
            var lines = new List<string> {
                Header + "\t" + CurrentVersion.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                "\t" + Encode(Organization) + "\t" + Encode(PackageVersion)
            };
            lines.AddRange(_entries.Select(x => string.Join("\t", Encode(x.Source), Encode(x.Preferred),
                Encode(x.Domain), Encode(x.Definition), Encode(x.SourceReference),
                ((int)x.Approval).ToString(System.Globalization.CultureInfo.InvariantCulture))));
            try
            {
                File.WriteAllLines(temporary, lines, new UTF8Encoding(false));
                if (File.Exists(full)) File.Replace(temporary, full, null);
                else File.Move(temporary, full);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        public IReadOnlyList<OrganizationTerm> FindApprovedTerms(string domain = null)
        {
            return _entries.Where(x => x.Approval == OrganizationTermApproval.Approved &&
                (string.IsNullOrWhiteSpace(domain) || string.Equals(x.Domain, domain.Trim(), StringComparison.OrdinalIgnoreCase)))
                .Select(Clone).ToArray();
        }

        private static OrganizationTerm ValidateAndClone(OrganizationTerm value)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.Source) || string.IsNullOrWhiteSpace(value.Preferred))
                throw new ArgumentException("Every term requires source and preferred forms.");
            if (!Enum.IsDefined(typeof(OrganizationTermApproval), value.Approval))
                throw new ArgumentOutOfRangeException(nameof(value.Approval));
            if (string.Equals(value.Source.Trim(), value.Preferred.Trim(), StringComparison.Ordinal))
                throw new ArgumentException("Source and preferred forms must differ.");
            return Clone(value);
        }

        private static OrganizationTerm Clone(OrganizationTerm x)
        {
            return new OrganizationTerm { Source=x.Source, Preferred=x.Preferred, Domain=x.Domain,
                Definition=x.Definition, SourceReference=x.SourceReference, Approval=x.Approval };
        }
        private static string Encode(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }
        private static string Decode(string value)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
            catch (FormatException ex) { throw new InvalidDataException("Invalid encoded organization package field.", ex); }
        }
    }
}
