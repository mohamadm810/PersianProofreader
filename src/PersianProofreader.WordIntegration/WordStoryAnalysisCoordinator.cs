using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using PersianProofreader.Core.Analysis;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Analyzes each captured Word story independently. Issue offsets remain local to
    /// their own story and are always paired with StoryType/StoryIndex by the result.
    /// No Word COM object is accessed or retained by this coordinator.
    /// </summary>
    public static class WordStoryAnalysisCoordinator
    {
        public static async Task<IReadOnlyList<WordStoryAnalysisResult>> AnalyzeAsync(
            WordStorySnapshotCollection snapshots, WordDocumentBridge bridge,
            AnalysisOptions options, CancellationToken cancellationToken,
            IProgress<WordStoryAnalysisProgress> progress = null)
        {
            if (snapshots == null) throw new ArgumentNullException(nameof(snapshots));
            if (bridge == null) throw new ArgumentNullException(nameof(bridge));

            var results = new List<WordStoryAnalysisResult>();
            int total = snapshots.Stories.Count;
            for (int index = 0; index < total; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                WordStoryTextSnapshot story = snapshots.Stories[index];
                progress?.Report(new WordStoryAnalysisProgress(index, total,
                    story.StoryType, story.StoryIndex, "Analyzing"));

                AnalysisResult analysis = await bridge.AnalyzeAsync(
                    story.TextSnapshot, options, cancellationToken).ConfigureAwait(false);

                results.Add(new WordStoryAnalysisResult(story.StoryType,
                    story.StoryIndex, story.TextSnapshot, analysis));

                progress?.Report(new WordStoryAnalysisProgress(index + 1, total,
                    story.StoryType, story.StoryIndex,
                    analysis.IsCancelled ? "Cancelled" : "Completed"));

                if (analysis.IsCancelled || cancellationToken.IsCancellationRequested)
                    break;
            }

            return new ReadOnlyCollection<WordStoryAnalysisResult>(results);
        }
    }

    public sealed class WordStoryAnalysisResult
    {
        public int StoryType { get; private set; }
        public int StoryIndex { get; private set; }
        public WordTextSnapshot Snapshot { get; private set; }
        public AnalysisResult Analysis { get; private set; }

        public WordStoryAnalysisResult(int storyType, int storyIndex,
            WordTextSnapshot snapshot, AnalysisResult analysis)
        {
            if (storyType < 1) throw new ArgumentOutOfRangeException(nameof(storyType));
            if (storyIndex < 1) throw new ArgumentOutOfRangeException(nameof(storyIndex));
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            Analysis = analysis ?? throw new ArgumentNullException(nameof(analysis));
            if (!string.Equals(Snapshot.Text, Analysis.OriginalText, StringComparison.Ordinal))
                throw new ArgumentException("Analysis result must belong to the supplied story snapshot.", nameof(analysis));
            StoryType = storyType;
            StoryIndex = storyIndex;
        }
    }

    public sealed class WordStoryAnalysisProgress
    {
        public int CompletedStories { get; private set; }
        public int TotalStories { get; private set; }
        public int StoryType { get; private set; }
        public int StoryIndex { get; private set; }
        public string Stage { get; private set; }
        public int PercentComplete { get { return TotalStories == 0 ? 100 : CompletedStories * 100 / TotalStories; } }

        public WordStoryAnalysisProgress(int completedStories, int totalStories,
            int storyType, int storyIndex, string stage)
        {
            if (totalStories < 0 || completedStories < 0 || completedStories > totalStories)
                throw new ArgumentOutOfRangeException(nameof(completedStories));
            if (storyType < 1) throw new ArgumentOutOfRangeException(nameof(storyType));
            if (storyIndex < 1) throw new ArgumentOutOfRangeException(nameof(storyIndex));
            CompletedStories = completedStories;
            TotalStories = totalStories;
            StoryType = storyType;
            StoryIndex = storyIndex;
            Stage = stage ?? string.Empty;
        }
    }
}
