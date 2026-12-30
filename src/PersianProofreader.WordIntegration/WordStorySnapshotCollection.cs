using System;
using System.Collections.Generic;
using System.Linq;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Immutable, COM-free snapshots for distinct Word stories. StoryType identifies
    /// the Word story family; StoryIndex identifies a linked range within that family.
    /// Offsets are never shared across stories, even when their text is identical.
    /// </summary>
    public sealed class WordStorySnapshotCollection
    {
        private readonly IReadOnlyList<WordStoryTextSnapshot> _stories;

        public IReadOnlyList<WordStoryTextSnapshot> Stories { get { return _stories; } }

        public WordStorySnapshotCollection(IEnumerable<WordStoryTextSnapshot> stories)
        {
            if (stories == null) throw new ArgumentNullException(nameof(stories));
            WordStoryTextSnapshot[] copy = stories.ToArray();
            if (copy.Any(x => x == null))
                throw new ArgumentException("A story snapshot cannot be null.", nameof(stories));

            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (WordStoryTextSnapshot story in copy)
            {
                string key = story.StoryType.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ":" + story.StoryIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!keys.Add(key))
                    throw new ArgumentException("Story type and index pairs must be unique.", nameof(stories));
            }
            _stories = Array.AsReadOnly(copy);
        }

        public bool TryGet(int storyType, int storyIndex, out WordStoryTextSnapshot snapshot)
        {
            snapshot = _stories.FirstOrDefault(x =>
                x.StoryType == storyType && x.StoryIndex == storyIndex);
            return snapshot != null;
        }
    }

    /// <summary>A single immutable Word story range captured on Word's STA thread.</summary>
    public sealed class WordStoryTextSnapshot
    {
        public int StoryType { get; private set; }
        public int StoryIndex { get; private set; }
        public WordTextSnapshot TextSnapshot { get; private set; }

        public WordStoryTextSnapshot(int storyType, int storyIndex, WordTextSnapshot textSnapshot)
        {
            if (storyType < 1) throw new ArgumentOutOfRangeException(nameof(storyType));
            if (storyIndex < 1) throw new ArgumentOutOfRangeException(nameof(storyIndex));
            TextSnapshot = textSnapshot ?? throw new ArgumentNullException(nameof(textSnapshot));
            StoryType = storyType;
            StoryIndex = storyIndex;
        }
    }
}
