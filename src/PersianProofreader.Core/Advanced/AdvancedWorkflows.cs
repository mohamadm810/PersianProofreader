using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace PersianProofreader.Core.Advanced
{
    public enum UserDecision { Accepted = 0, Rejected = 1, Edited = 2 }

    public sealed class SuggestionFeedback
    {
        public string RuleId { get; set; }
        public string SuggestionKey { get; set; }
        public UserDecision Decision { get; set; }
        public string PreferredReplacement { get; set; }
        public DateTime RecordedUtc { get; set; }
    }

    /// <summary>
    /// Local, privacy-preserving feedback memory. It stores rule/suggestion fingerprints and
    /// decisions only; it never stores document text or surrounding context.
    /// </summary>
    public sealed class LocalLearningStore
    {
        private readonly string _path;
        private readonly object _gate = new object();
        private readonly List<SuggestionFeedback> _items = new List<SuggestionFeedback>();

        public LocalLearningStore(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A storage path is required.", nameof(path));
            _path = path;
            Load();
        }

        public void Record(string ruleId, string originalSuggestion, UserDecision decision, string editedReplacement = null)
        {
            if (string.IsNullOrWhiteSpace(ruleId)) throw new ArgumentException("Rule ID is required.", nameof(ruleId));
            if (string.IsNullOrEmpty(originalSuggestion)) throw new ArgumentException("Suggestion is required.", nameof(originalSuggestion));
            if (!Enum.IsDefined(typeof(UserDecision), decision)) throw new ArgumentOutOfRangeException(nameof(decision));
            if (decision == UserDecision.Edited && string.IsNullOrEmpty(editedReplacement))
                throw new ArgumentException("An edited replacement is required for Edited feedback.", nameof(editedReplacement));
            if (decision == UserDecision.Edited &&
                (editedReplacement.Length > 256 || editedReplacement.IndexOfAny(new[] { '\r', '\n' }) >= 0))
                throw new ArgumentException("A learned replacement must be a single line of at most 256 characters.", nameof(editedReplacement));

            var item = new SuggestionFeedback
            {
                RuleId = ruleId.Trim(),
                SuggestionKey = Fingerprint(originalSuggestion),
                Decision = decision,
                PreferredReplacement = decision == UserDecision.Edited ? editedReplacement : null,
                RecordedUtc = DateTime.UtcNow
            };
            lock (_gate)
            {
                _items.Add(item);
                try { Persist(); }
                catch
                {
                    _items.RemoveAt(_items.Count - 1);
                    throw;
                }
            }
        }

        /// <summary>
        /// Records a set of user decisions with one durable write. This is used by
        /// multi-edit Word operations so feedback persistence does not perform one
        /// full profile rewrite for every corrected range.
        /// </summary>
        public void RecordMany(IEnumerable<Tuple<string, string, UserDecision>> decisions)
        {
            if (decisions == null) throw new ArgumentNullException(nameof(decisions));
            var pending = new List<SuggestionFeedback>();
            foreach (var decision in decisions)
            {
                if (decision == null) throw new ArgumentException("A feedback entry cannot be null.", nameof(decisions));
                string ruleId = decision.Item1;
                string suggestion = decision.Item2;
                UserDecision choice = decision.Item3;
                if (string.IsNullOrWhiteSpace(ruleId))
                    throw new ArgumentException("Rule ID is required.", nameof(decisions));
                if (string.IsNullOrEmpty(suggestion))
                    throw new ArgumentException("Suggestion is required.", nameof(decisions));
                if (!Enum.IsDefined(typeof(UserDecision), choice))
                    throw new ArgumentOutOfRangeException(nameof(decisions));
                if (choice == UserDecision.Edited)
                    throw new ArgumentException("Edited feedback requires an explicit replacement; use Record for that decision.", nameof(decisions));
                pending.Add(new SuggestionFeedback
                {
                    RuleId = ruleId.Trim(),
                    SuggestionKey = Fingerprint(suggestion),
                    Decision = choice,
                    RecordedUtc = DateTime.UtcNow
                });
            }

            if (pending.Count == 0) return;
            lock (_gate)
            {
                int originalCount = _items.Count;
                _items.AddRange(pending);
                try { Persist(); }
                catch
                {
                    _items.RemoveRange(originalCount, pending.Count);
                    throw;
                }
            }
        }

        /// <summary>Clears all locally stored feedback, preserving the profile file atomically.</summary>
        public void Clear()
        {
            lock (_gate)
            {
                if (_items.Count == 0 && !File.Exists(_path)) return;
                var previous = _items.ToArray();
                _items.Clear();
                try { Persist(); }
                catch
                {
                    _items.AddRange(previous);
                    throw;
                }
            }
        }

        public double GetPriorityMultiplier(string ruleId, string suggestion)
        {
            if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrEmpty(suggestion)) return 1.0;
            string key = Fingerprint(suggestion);
            lock (_gate)
            {
                var matching = _items.Where(x => x.RuleId == ruleId && x.SuggestionKey == key).ToList();
                int accepted = matching.Count(x => x.Decision == UserDecision.Accepted);
                int rejected = matching.Count(x => x.Decision == UserDecision.Rejected);
                int edited = matching.Count(x => x.Decision == UserDecision.Edited);
                // Bounded multiplier: feedback reorders candidates; it never changes rule truth.
                return Math.Max(0.55, Math.Min(1.35, 1.0 + accepted * 0.08 - rejected * 0.12 - edited * 0.04));
            }
        }

        public string GetPreferredReplacement(string ruleId, string suggestion)
        {
            if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrEmpty(suggestion)) return null;
            string key = Fingerprint(suggestion);
            lock (_gate)
            {
                return _items.Where(x => x.RuleId == ruleId && x.SuggestionKey == key &&
                    x.Decision == UserDecision.Edited && !string.IsNullOrEmpty(x.PreferredReplacement))
                    .OrderByDescending(x => x.RecordedUtc).Select(x => x.PreferredReplacement).FirstOrDefault();
            }
        }

        private void Load()
        {
            if (!File.Exists(_path)) return;
            lock (_gate)
            {
                foreach (string line in File.ReadAllLines(_path, Encoding.UTF8))
                {
                    string[] p = line.Split('\t');
                    int decision;
                    long ticks;
                    if (p.Length != 5 || !int.TryParse(p[2], out decision) ||
                        !Enum.IsDefined(typeof(UserDecision), decision) || !long.TryParse(p[4], out ticks)) continue;
                    try
                    {
                        _items.Add(new SuggestionFeedback {
                            RuleId = Decode(p[0]), SuggestionKey = p[1],
                            Decision = (UserDecision)decision,
                            PreferredReplacement = p[3].Length == 0 ? null : Decode(p[3]),
                            RecordedUtc = new DateTime(ticks, DateTimeKind.Utc)
                        });
                    }
                    catch { /* Ignore a corrupt individual record; preserve remaining feedback. */ }
                }
            }
        }

        private void Persist()
        {
            string directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temp = _path + ".tmp";
            File.WriteAllLines(temp, _items.Select(x => string.Join("\t",
                Encode(x.RuleId), x.SuggestionKey, ((int)x.Decision).ToString(CultureInfo.InvariantCulture),
                x.PreferredReplacement == null ? "" : Encode(x.PreferredReplacement),
                x.RecordedUtc.Ticks.ToString(CultureInfo.InvariantCulture))), new UTF8Encoding(false));
            if (File.Exists(_path)) File.Replace(temp, _path, null);
            else File.Move(temp, _path);
        }

        private static string Fingerprint(string value)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }
        private static string Encode(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }
        private static string Decode(string value) { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
    }

    public enum TerminologyKind { PersianEquivalent = 0, TechnicalTerm = 1, ForbiddenForm = 2 }

    public sealed class TerminologyEntry
    {
        public string Source { get; set; }
        public string Preferred { get; set; }
        public string Domain { get; set; }
        public TerminologyKind Kind { get; set; }
        public bool CaseSensitive { get; set; }
    }

    /// <summary>Personal, local terminology. Entries are user-controlled and never silently applied.</summary>
    public sealed class TerminologyDictionary
    {
        private readonly string _path;
        private readonly List<TerminologyEntry> _entries = new List<TerminologyEntry>();
        private readonly object _gate = new object();

        public TerminologyDictionary(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A storage path is required.", nameof(path));
            _path = path;
            Load();
        }

        public IReadOnlyList<TerminologyEntry> Entries { get { lock (_gate) return _entries.Select(Clone).ToArray(); } }

        public void AddOrUpdate(TerminologyEntry entry)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.Source) || string.IsNullOrWhiteSpace(entry.Preferred))
                throw new ArgumentException("Both source and preferred term are required.", nameof(entry));
            if (!Enum.IsDefined(typeof(TerminologyKind), entry.Kind)) throw new ArgumentOutOfRangeException(nameof(entry));

            var normalized = new TerminologyEntry
            {
                Source = entry.Source.Trim(),
                Preferred = entry.Preferred.Trim(),
                Domain = (entry.Domain ?? string.Empty).Trim(),
                Kind = entry.Kind,
                CaseSensitive = entry.CaseSensitive
            };
            if (string.Equals(normalized.Source, normalized.Preferred, StringComparison.Ordinal))
                throw new ArgumentException("Source and preferred term must differ.", nameof(entry));

            lock (_gate)
            {
                var next = _entries.Select(Clone).ToList();
                // Entry identity is the exact source spelling plus domain. Matching sensitivity
                // is a search behavior, not an identity rule; changing it must update the
                // same entry without collapsing distinct case-variant terms.
                int index = next.FindIndex(x =>
                    string.Equals(x.Source, normalized.Source, StringComparison.Ordinal) &&
                    string.Equals(x.Domain ?? "", normalized.Domain, StringComparison.OrdinalIgnoreCase));
                if (index >= 0) next[index] = normalized;
                else next.Add(normalized);

                // Persist the candidate before publishing it in memory. A failed disk write
                // must not leave the live dictionary different from the saved dictionary.
                Persist(next);
                _entries.Clear();
                _entries.AddRange(next.Select(Clone));
            }
        }

        public bool Remove(string source, string domain = null)
        {
            if (string.IsNullOrWhiteSpace(source))
                throw new ArgumentException("A source term is required.", nameof(source));
            string normalizedSource = source.Trim();
            string normalizedDomain = (domain ?? string.Empty).Trim();

            lock (_gate)
            {
                var next = _entries.Select(Clone).ToList();
                int index = next.FindIndex(x =>
                    string.Equals(x.Source, normalizedSource, StringComparison.Ordinal) &&
                    string.Equals(x.Domain ?? string.Empty, normalizedDomain, StringComparison.OrdinalIgnoreCase));
                if (index < 0) return false;

                next.RemoveAt(index);
                // Keep the live collection unchanged if persistence fails.
                Persist(next);
                _entries.Clear();
                _entries.AddRange(next.Select(Clone));
                return true;
            }
        }

        public IReadOnlyList<TerminologyMatch> FindMatches(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var matches = new List<TerminologyMatch>();
            TerminologyEntry[] snapshot;
            lock (_gate) snapshot = _entries.Select(Clone).ToArray();
            foreach (TerminologyEntry entry in snapshot)
            {
                StringComparison comparison = entry.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                int from = 0;
                while (from <= text.Length - entry.Source.Length)
                {
                    int at = text.IndexOf(entry.Source, from, comparison);
                    if (at < 0) break;
                    int end = at + entry.Source.Length;
                    if (IsBoundary(text, at - 1) && IsBoundary(text, end))
                        matches.Add(new TerminologyMatch { Start = at, Length = entry.Source.Length, Entry = entry });
                    from = at + Math.Max(1, entry.Source.Length);
                }
            }

            // Resolve overlapping terminology entries deterministically: earliest position,
            // then longest phrase. One text span should produce one actionable finding.
            var accepted = new List<TerminologyMatch>();
            foreach (TerminologyMatch candidate in matches.OrderBy(x => x.Start)
                .ThenByDescending(x => x.Length)
                // Prefer an exact case-sensitive match over a broader insensitive match
                // when both resolve to the same text span.
                .ThenByDescending(x => x.Entry.CaseSensitive))
            {
                if (accepted.Count == 0 || candidate.Start >= accepted[accepted.Count - 1].Start +
                    accepted[accepted.Count - 1].Length)
                    accepted.Add(candidate);
            }
            return accepted.ToArray();
        }

        private static bool IsBoundary(string text, int index)
        {
            if (index < 0 || index >= text.Length) return true;
            char c = text[index];
            return !char.IsLetterOrDigit(c) && c != '_' && c != '\u200c';
        }
        private void Load()
        {
            if (!File.Exists(_path)) return;
            foreach (string line in File.ReadAllLines(_path, Encoding.UTF8))
            {
                string[] p = line.Split('\t');
                int kind;
                bool cs;
                if (p.Length != 5 || !int.TryParse(p[3], out kind) || !bool.TryParse(p[4], out cs) ||
                    !Enum.IsDefined(typeof(TerminologyKind), kind)) continue;
                try
                {
                    var entry = new TerminologyEntry
                    {
                        Source = D(p[0]).Trim(), Preferred = D(p[1]).Trim(), Domain = D(p[2]).Trim(),
                        Kind = (TerminologyKind)kind, CaseSensitive = cs
                    };
                    if (!string.IsNullOrWhiteSpace(entry.Source) && !string.IsNullOrWhiteSpace(entry.Preferred) &&
                        !string.Equals(entry.Source, entry.Preferred, StringComparison.Ordinal))
                        _entries.Add(entry);
                }
                catch { /* Ignore corrupt records; retain valid entries. */ }
            }
        }
        private void Persist(IEnumerable<TerminologyEntry> entries)
        {
            string dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = _path + ".tmp";
            try
            {
                File.WriteAllLines(tmp, entries.Select(x => string.Join("\t",
                    E(x.Source), E(x.Preferred), E(x.Domain ?? ""),
                    ((int)x.Kind).ToString(CultureInfo.InvariantCulture), x.CaseSensitive.ToString())),
                    new UTF8Encoding(false));
                if (File.Exists(_path)) File.Replace(tmp, _path, null);
                else File.Move(tmp, _path);
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }
        private static string E(string x) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(x)); }
        private static string D(string x) { return Encoding.UTF8.GetString(Convert.FromBase64String(x)); }
        private static TerminologyEntry Clone(TerminologyEntry x) { return new TerminologyEntry { Source=x.Source, Preferred=x.Preferred, Domain=x.Domain, Kind=x.Kind, CaseSensitive=x.CaseSensitive }; }
    }

    public sealed class TerminologyMatch
    {
        public int Start { get; set; }
        public int Length { get; set; }
        public TerminologyEntry Entry { get; set; }
    }

    public static class PersianDigitConverter
    {
        private const string PersianDigits = "۰۱۲۳۴۵۶۷۸۹";

        /// <summary>
        /// Converts ASCII digit runs only when their local textual context is Persian.
        /// Latin identifiers (e.g. Word 2021, ISO 17025, 64-bit) are preserved.
        /// </summary>
        public static string ConvertInPersianContext(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var chars = text.ToCharArray();
            int i = 0;
            while (i < chars.Length)
            {
                if (chars[i] < '0' || chars[i] > '9') { i++; continue; }
                int start = i;
                while (i < chars.Length && chars[i] >= '0' && chars[i] <= '9') i++;
                int end = i;
                bool latin = HasAdjacentLatinLetter(chars, start - 1, -1) || HasAdjacentLatinLetter(chars, end, 1);
                bool persian = HasAdjacentPersianLetter(chars, start - 1, -1) || HasAdjacentPersianLetter(chars, end, 1);
                if (persian && !latin)
                    for (int p = start; p < end; p++) chars[p] = PersianDigits[chars[p] - '0'];
            }
            return new string(chars);
        }

        private static bool HasAdjacentLatinLetter(char[] chars, int index, int direction)
        {
            while (index >= 0 && index < chars.Length && char.IsWhiteSpace(chars[index])) index += direction;
            return index >= 0 && index < chars.Length &&
                ((chars[index] >= 'A' && chars[index] <= 'Z') || (chars[index] >= 'a' && chars[index] <= 'z'));
        }

        private static bool HasAdjacentPersianLetter(char[] chars, int index, int direction)
        {
            while (index >= 0 && index < chars.Length && char.IsWhiteSpace(chars[index])) index += direction;
            if (index < 0 || index >= chars.Length) return false;
            char c = chars[index];
            return (c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F');
        }
    }

    public static class PersianDateConverter
    {
        private static readonly PersianCalendar Calendar = new PersianCalendar();

        /// <summary>Converts a complete Gregorian date. A bare year is intentionally rejected.</summary>
        public static DateTime ToGregorian(int persianYear, int persianMonth, int persianDay)
        {
            return Calendar.ToDateTime(persianYear, persianMonth, persianDay, 0, 0, 0, 0);
        }

        public static string ToPersianDate(DateTime gregorianDate, string separator = "/")
        {
            int y = Calendar.GetYear(gregorianDate);
            int m = Calendar.GetMonth(gregorianDate);
            int d = Calendar.GetDayOfMonth(gregorianDate);
            return y.ToString("0000", CultureInfo.InvariantCulture) + separator +
                m.ToString("00", CultureInfo.InvariantCulture) + separator +
                d.ToString("00", CultureInfo.InvariantCulture);
        }

        public static bool TryParseGregorianDate(string value, out DateTime date)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out date);
        }
    }

    public sealed class SimilarityResult
    {
        public double Score { get; set; }
        public IReadOnlyList<string> SharedPhrases { get; set; }
    }

    /// <summary>Offline lexical similarity using normalized word shingles; not a plagiarism verdict.</summary>
    public static class DocumentSimilarity
    {
        public static SimilarityResult Compare(string first, string second, int shingleSize = 3)
        {
            if (first == null) throw new ArgumentNullException(nameof(first));
            if (second == null) throw new ArgumentNullException(nameof(second));
            if (shingleSize < 1 || shingleSize > 10) throw new ArgumentOutOfRangeException(nameof(shingleSize));
            var a = Shingles(first, shingleSize);
            var b = Shingles(second, shingleSize);
            int intersection = a.Intersect(b, StringComparer.Ordinal).Count();
            int union = a.Union(b, StringComparer.Ordinal).Count();
            double score = union == 0 ? (string.IsNullOrWhiteSpace(first) && string.IsNullOrWhiteSpace(second) ? 1.0 : 0.0) : (double)intersection / union;
            var shared = a.Intersect(b, StringComparer.Ordinal).Take(20).ToArray();
            return new SimilarityResult { Score = score, SharedPhrases = shared };
        }

        private static HashSet<string> Shingles(string text, int size)
        {
            string normalized = text.Replace('ي','ی').Replace('ك','ک').Replace('\u200c',' ');
            var words = normalized.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var result = new HashSet<string>(StringComparer.Ordinal);
            if (words.Length == 0) return result;
            if (words.Length < size) { result.Add(string.Join(" ", words)); return result; }
            for (int i=0; i<=words.Length-size; i++) result.Add(string.Join(" ", words.Skip(i).Take(size)));
            return result;
        }
    }

    public sealed class BatchTextDocument
    {
        public string Name { get; set; }
        public string Text { get; set; }
        public string ReadError { get; set; }
    }
    public sealed class BatchDocumentResult<T>
    {
        public string Name { get; set; }
        public T Result { get; set; }
        public string Error { get; set; }
        public bool Succeeded { get { return Error == null; } }
    }

    /// <summary>Adapter-based batch processor; file/Word adapters can supply document text without COM on worker threads.</summary>
    public static class BatchTextProcessor
    {
        public static IReadOnlyList<BatchDocumentResult<T>> Process<T>(IEnumerable<BatchTextDocument> documents,
            Func<string, T> processor, CancellationToken cancellationToken)
        {
            if (documents == null) throw new ArgumentNullException(nameof(documents));
            if (processor == null) throw new ArgumentNullException(nameof(processor));
            var output = new List<BatchDocumentResult<T>>();
            foreach (var document in documents)
            {
                if (cancellationToken.IsCancellationRequested) break;
                if (document == null) { output.Add(new BatchDocumentResult<T> { Name = "(null)", Error = "Document entry is null." }); continue; }
                if (!string.IsNullOrWhiteSpace(document.ReadError))
                {
                    output.Add(new BatchDocumentResult<T> { Name = document.Name, Error = document.ReadError });
                    continue;
                }
                try { output.Add(new BatchDocumentResult<T> { Name = document.Name, Result = processor(document.Text ?? string.Empty) }); }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) { output.Add(new BatchDocumentResult<T> { Name = document.Name, Error = ex.GetType().Name + ": " + ex.Message }); }
            }
            return output;
        }

        public static IReadOnlyList<BatchTextDocument> ReadTextFolder(string folder, bool includeMarkdown = true)
        {
            if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentException("Folder is required.", nameof(folder));
            if (!Directory.Exists(folder)) throw new DirectoryNotFoundException(folder);
            var extensions = includeMarkdown ? new[] { ".txt", ".md", ".docx" } : new[] { ".txt", ".docx" };
            string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var documents = new List<BatchTextDocument>();
            string scanRoot = string.Equals(Path.GetPathRoot(root), root, StringComparison.OrdinalIgnoreCase)
                ? root : root.TrimEnd(Path.DirectorySeparatorChar);
            CollectFolderDocuments(scanRoot, root, extensions, documents);
            return documents.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static void CollectFolderDocuments(string directory, string root, string[] extensions,
            IList<BatchTextDocument> documents)
        {
            string relativeDirectory = directory.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                ? directory.Substring(root.Length) : string.Empty;
            string[] files;
            try { files = Directory.GetFiles(directory, "*.*", SearchOption.TopDirectoryOnly); }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException ||
                ex is System.Security.SecurityException)
            {
                documents.Add(new BatchTextDocument
                {
                    Name = Path.Combine(relativeDirectory, "[پوشهٔ غیرقابل‌خواندن]"),
                    ReadError = ex.GetType().Name + ": " + ex.Message
                });
                return;
            }

            foreach (string file in files.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (!extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)) continue;
                var document = new BatchTextDocument
                {
                    // Preserve the relative path so identically named files in different
                    // subfolders remain distinguishable in the batch report.
                    Name = file.Substring(root.Length)
                };
                try { document.Text = DocxTextExtractor.ReadTextFile(file); }
                catch (Exception ex)
                {
                    // A damaged or inaccessible file must not prevent the remaining
                    // folder from being processed and reported independently.
                    document.ReadError = ex.GetType().Name + ": " + ex.Message;
                }
                documents.Add(document);
            }

            string[] directories;
            try { directories = Directory.GetDirectories(directory, "*", SearchOption.TopDirectoryOnly); }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException ||
                ex is System.Security.SecurityException)
            {
                documents.Add(new BatchTextDocument
                {
                    Name = Path.Combine(relativeDirectory, "[زیرپوشه‌های غیرقابل‌فهرست]"),
                    ReadError = ex.GetType().Name + ": " + ex.Message
                });
                return;
            }

            foreach (string child in directories.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    // Do not follow junctions/symlinks: they can escape the selected root
                    // or create recursive loops in the folder walk.
                    if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException ||
                    ex is System.Security.SecurityException)
                {
                    documents.Add(new BatchTextDocument
                    {
                        Name = Path.Combine(child.Substring(root.Length), "[پوشهٔ غیرقابل‌دسترسی]"),
                        ReadError = ex.GetType().Name + ": " + ex.Message
                    });
                    continue;
                }
                CollectFolderDocuments(child, root, extensions, documents);
            }
        }
    }

    public sealed class StyleRewriteSuggestion
    {
        public int Start { get; set; }
        public int Length { get; set; }
        public string Original { get; set; }
        public string Replacement { get; set; }
        public string Explanation { get; set; }
        public string Style { get; set; }
        public bool RequiresHumanReview { get; set; }
    }

    /// <summary>
    /// Conservative deterministic phrase-level style advisor. It does not claim semantic
    /// understanding or rewrite tense without a context-aware grammar model.
    /// </summary>
    public static class AcademicStyleAdvisor
    {
        private static readonly Tuple<string,string,string>[] ScientificRules = {
            Tuple.Create("می باشد", "است", "در نثر علمی، فعل ساده و مستقیم معمولاً موجزتر است."),
            Tuple.Create("می باشند", "هستند", "صورت ساده‌تر و روان‌تر فعل پیشنهاد می‌شود."),
            Tuple.Create("می گردد", "می‌شود", "صورت رایج‌تر و مستقیم‌تر فعل پیشنهاد می‌شود."),
            Tuple.Create("به عمل می‌آید", "می‌شود", "ساخت اداری در صورت حفظ معنا ساده‌تر می‌شود."),
            Tuple.Create("در راستای", "برای", "در صورت حفظ دقیق معنا، عبارت کوتاه‌تر مناسب‌تر است."),
            Tuple.Create("مورد بررسی قرار گرفت", "بررسی شد", "ساخت مجهول اداری در صورت حفظ معنا به فعل مستقیم تبدیل می‌شود."),
            Tuple.Create("مورد بررسی قرار می‌گیرد", "بررسی می‌شود", "ساخت اداری در صورت حفظ معنا به عبارت مستقیم‌تر تبدیل می‌شود."),
            Tuple.Create("انجام پذیرفت", "انجام شد", "صورت کوتاه‌تر و روشن‌تر فعل پیشنهاد می‌شود."),
            Tuple.Create("مورد بررسی قرار خواهد گرفت", "بررسی خواهد شد", "در صورت حفظ معنا، ساخت اداری به فعل مستقیم تبدیل می‌شود."),
            Tuple.Create("مورد استفاده قرار گرفت", "استفاده شد", "صورت کوتاه‌تر فعل در صورت سازگاری با بافت پیشنهاد می‌شود."),
            Tuple.Create("مورد استفاده قرار می‌گیرد", "استفاده می‌شود", "صورت مستقیم‌تر فعل در صورت حفظ معنا پیشنهاد می‌شود."),
            Tuple.Create("به دست آوردن", "به‌دست‌آوردن", "یکدستی نگارش ترکیب را با توجه به بافت بررسی کنید."),
            Tuple.Create("از نقطه نظر", "از دیدگاه", "عبارت کوتاه‌تر برای بیان دیدگاه پیشنهاد می‌شود."),
            Tuple.Create("با توجه به این که", "با توجه به اینکه", "پیوسته‌نویسی «اینکه» در این ساخت پیشنهاد می‌شود."),
            Tuple.Create("در نتیجه این", "در نتیجهٔ این", "اضافه در این ساخت می‌تواند رابطهٔ واژه‌ها را روشن کند."),
            Tuple.Create("از این لحاظ که", "از آنجا که", "در صورت بیان علت، پیوند کوتاه‌تر پیشنهاد می‌شود."),
            Tuple.Create("به منظور", "برای", "در کاربرد هدف‌نما، حرف اضافهٔ کوتاه‌تر و مستقیم‌تر پیشنهاد می‌شود."),
            Tuple.Create("در حال حاضر", "اکنون", "در صورت اشاره به زمان کنونی، قید کوتاه‌تر پیشنهاد می‌شود."),
            Tuple.Create("به طور کلی", "عموماً", "در صورت سازگاری با معنای جمله، قید فشرده‌تر پیشنهاد می‌شود.")
        };

        private static readonly Tuple<string,string,string>[] FormalRules = {
            Tuple.Create("میخوام", "می‌خواهم", "صورت محاوره‌ای به صورت معیار نوشتاری تبدیل می‌شود."),
            Tuple.Create("میخواد", "می‌خواهد", "صورت محاوره‌ای به صورت معیار نوشتاری تبدیل می‌شود."),
            Tuple.Create("نمیشه", "نمی‌شود", "صورت محاوره‌ای به صورت معیار نوشتاری تبدیل می‌شود."),
            Tuple.Create("میشه", "می‌شود", "صورت محاوره‌ای به صورت معیار نوشتاری تبدیل می‌شود."),
            Tuple.Create("واسه", "برای", "در متن رسمی، معادل معیار پیشنهاد می‌شود.")
        };

        private static readonly Tuple<string,string,string>[] FluentRules = {
            Tuple.Create("قابل ذکر است که", "شایان ذکر است که", "برای تنوع در نثر، عبارت جایگزین پیشنهاد می‌شود؛ بافت جمله را بررسی کنید."),
            Tuple.Create("لازم به ذکر است که", "باید یادآوری کرد که", "برای کاهش عبارت کلیشه‌ای، جایگزینی پیشنهادی ارائه شده است."),
            Tuple.Create("در این راستا", "برای این کار", "در صورت سازگاری با منظور جمله، عبارت ساده‌تر پیشنهاد می‌شود."),
            Tuple.Create("به این دلیل که", "چون", "در جمله‌های غیررسمی یا روان، پیوند کوتاه‌تر می‌تواند خوانایی را بهتر کند.")
        };

        public static IReadOnlyList<StyleRewriteSuggestion> Analyze(string text, string style = "علمی")
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            style = string.IsNullOrWhiteSpace(style) ? "علمی" : style.Trim();
            Tuple<string,string,string>[] rules;
            if (style == "علمی") rules = ScientificRules;
            else if (style == "رسمی") rules = FormalRules;
            else if (style == "روان") rules = FluentRules;
            else throw new ArgumentException("سبک پشتیبانی نمی‌شود. سبک‌های مجاز: علمی، رسمی، روان.", nameof(style));

            // Quoted material may be a verbatim citation. Never suggest rewriting it.
            // An unterminated quote conservatively protects the rest of the text.
            var quoted = QuotedCharacters(text);
            var results = new List<StyleRewriteSuggestion>();
            foreach (var rule in rules)
            {
                int from = 0;
                while (from <= text.Length - rule.Item1.Length)
                {
                    int at = text.IndexOf(rule.Item1, from, StringComparison.Ordinal);
                    if (at < 0) break;
                    int end = at + rule.Item1.Length;
                    bool leftBoundary = at == 0 || !IsWordCharacter(text[at - 1]);
                    bool rightBoundary = end == text.Length || !IsWordCharacter(text[end]);
                    if (leftBoundary && rightBoundary && !quoted.Skip(at).Take(rule.Item1.Length).Any(x => x))
                        results.Add(new StyleRewriteSuggestion { Start=at, Length=rule.Item1.Length, Original=rule.Item1,
                            Replacement=rule.Item2, Explanation=rule.Item3, Style=style, RequiresHumanReview=true });
                    from = end;
                }
            }
            return results.OrderBy(x => x.Start).ToArray();
        }

        /// <summary>
        /// Builds a review-only preview without modifying the source document.
        /// Rejects stale or overlapping suggestions rather than guessing offsets.
        /// </summary>
        public static string BuildPreview(string text, IEnumerable<StyleRewriteSuggestion> suggestions)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (suggestions == null) throw new ArgumentNullException(nameof(suggestions));
            var items = suggestions.ToArray();
            if (items.Any(x => x == null)) throw new ArgumentException("پیشنهاد تهی مجاز نیست.", nameof(suggestions));
            var ordered = items.OrderBy(x => x.Start).ToArray();
            var output = new StringBuilder(text.Length);
            int position = 0;
            foreach (var item in ordered)
            {
                if (item == null || item.Start < position || item.Length <= 0 ||
                    item.Start > text.Length - item.Length || item.Replacement == null ||
                    !string.Equals(text.Substring(item.Start, item.Length), item.Original, StringComparison.Ordinal))
                    throw new ArgumentException("پیشنهادها با متن سازگار نیستند یا هم‌پوشانی دارند.", nameof(suggestions));
                output.Append(text, position, item.Start - position);
                output.Append(item.Replacement);
                position = item.Start + item.Length;
            }
            output.Append(text, position, text.Length - position);
            return output.ToString();
        }


        private static bool[] QuotedCharacters(string text)
        {
            var protectedText = new bool[text.Length];
            var closers = new Stack<char>();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (closers.Count > 0)
                {
                    protectedText[i] = true;
                    if (c == closers.Peek()) closers.Pop();
                    else if (c == '«') closers.Push('»');
                    else if (c == '“') closers.Push('”');
                    else if (c == '‘') closers.Push('’');
                    continue;
                }
                if (c == '«') closers.Push('»');
                else if (c == '“') closers.Push('”');
                else if (c == '‘') closers.Push('’');
                else if (c == '"') closers.Push('"');
                if (closers.Count > 0) protectedText[i] = true;
            }
            return protectedText;
        }

        private static bool IsWordCharacter(char value)
        {
            return char.IsLetterOrDigit(value) || value == (char)0x200C || value == (char)0x200D;
        }
    }
}