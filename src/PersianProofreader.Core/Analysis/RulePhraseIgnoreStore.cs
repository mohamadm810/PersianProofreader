using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PersianProofreader.Core.Analysis
{
    /// <summary>
    /// Persists explicit user decisions to ignore one rule for one exact phrase.
    /// Only the selected phrase and rule identifier are stored; document names and
    /// surrounding document text are never recorded.
    /// </summary>
    public sealed class RulePhraseIgnoreStore
    {
        private const string Header = "# NEVISA_RULE_PHRASE_IGNORE_V1";
        private readonly string _path;
        private readonly object _syncRoot = new object();
        private readonly Dictionary<string, Entry> _entries =
            new Dictionary<string, Entry>(StringComparer.Ordinal);

        private sealed class Entry
        {
            public string RuleId;
            public string Phrase;
        }

        private RulePhraseIgnoreStore(string path)
        {
            _path = Path.GetFullPath(path);
        }

        public static RulePhraseIgnoreStore Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("An ignore-store path is required.", nameof(path));

            var store = new RulePhraseIgnoreStore(path);
            if (!File.Exists(store._path)) return store;

            foreach (string line in File.ReadAllLines(store._path, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line) ||
                    string.Equals(line, Header, StringComparison.Ordinal)) continue;

                int separator = line.IndexOf('\t');
                if (separator <= 0 || separator == line.Length - 1 ||
                    line.IndexOf('\t', separator + 1) >= 0) continue;

                try
                {
                    string ruleId = Encoding.UTF8.GetString(
                        Convert.FromBase64String(line.Substring(0, separator)));
                    string phrase = Encoding.UTF8.GetString(
                        Convert.FromBase64String(line.Substring(separator + 1)));
                    if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrWhiteSpace(phrase))
                        continue;

                    string key = CreateKey(ruleId, phrase);
                    if (!store._entries.ContainsKey(key))
                        store._entries.Add(key, new Entry { RuleId = ruleId, Phrase = phrase });
                }
                catch (FormatException)
                {
                    // Ignore a malformed row without losing other valid user choices.
                }
            }

            return store;
        }

        public bool Contains(string ruleId, string phrase)
        {
            if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrWhiteSpace(phrase))
                return false;
            lock (_syncRoot) return _entries.ContainsKey(CreateKey(ruleId, phrase));
        }

        public bool Add(string ruleId, string phrase)
        {
            if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrWhiteSpace(phrase))
                return false;

            string key = CreateKey(ruleId, phrase);
            lock (_syncRoot)
            {
                if (_entries.ContainsKey(key)) return false;
                _entries.Add(key, new Entry { RuleId = ruleId, Phrase = phrase });
                return true;
            }
        }

        public bool Remove(string ruleId, string phrase)
        {
            if (string.IsNullOrWhiteSpace(ruleId) || string.IsNullOrWhiteSpace(phrase))
                return false;
            lock (_syncRoot) return _entries.Remove(CreateKey(ruleId, phrase));
        }

        public void Save()
        {
            Entry[] snapshot;
            lock (_syncRoot)
            {
                snapshot = _entries.Values
                    .OrderBy(entry => CreateKey(entry.RuleId, entry.Phrase), StringComparer.Ordinal)
                    .ToArray();
            }

            string directory = Path.GetDirectoryName(_path);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string temporary = _path + ".tmp";
            try
            {
                var lines = new List<string> { Header };
                lines.AddRange(snapshot.Select(entry =>
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(entry.RuleId)) + "\t" +
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(entry.Phrase))));
                File.WriteAllLines(temporary, lines.ToArray(), new UTF8Encoding(false));

                if (File.Exists(_path)) File.Replace(temporary, _path, null);
                else File.Move(temporary, _path);
            }
            catch
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch { /* Preserve the original save failure. */ }
                throw;
            }
        }

        private static string CreateKey(string ruleId, string phrase)
        {
            return ruleId + "\u001f" + phrase;
        }
    }
}