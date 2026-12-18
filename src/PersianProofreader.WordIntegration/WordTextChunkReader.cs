using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PersianProofreader.WordIntegration
{
    /// <summary>
    /// Reads a character range in bounded chunks. The supplied reader and progress
    /// callback execute on the caller's synchronization context (Word's STA in the
    /// VSTO host); yielding between chunks keeps the Word message loop responsive.
    /// </summary>
    public static class WordTextChunkReader
    {
        public static async Task<string> ReadAsync(int start, int end, int chunkSize,
            Func<int, int, string> readChunk, CancellationToken cancellationToken,
            Action<int, int> progress = null)
        {
            if (start < 0) throw new ArgumentOutOfRangeException(nameof(start));
            if (end < start) throw new ArgumentOutOfRangeException(nameof(end));
            if (chunkSize < 1) throw new ArgumentOutOfRangeException(nameof(chunkSize));
            if (readChunk == null) throw new ArgumentNullException(nameof(readChunk));

            int totalLength = end - start;
            var output = new StringBuilder(totalLength);
            int cursor = start;

            cancellationToken.ThrowIfCancellationRequested();
            while (cursor < end)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int next = (int)Math.Min((long)end, (long)cursor + chunkSize);
                string chunk = readChunk(cursor, next) ?? string.Empty;
                int expectedLength = next - cursor;
                if (chunk.Length != expectedLength)
                    throw new InvalidOperationException(
                        "Word returned a text chunk whose length does not match its requested character range.");

                output.Append(chunk);
                cursor = next;
                if (progress != null) progress(cursor - start, totalLength);

                // Task.Yield captures the caller's synchronization context. In VSTO,
                // the next COM read therefore returns to Word's main STA after the UI
                // has had an opportunity to process cancellation and selection events.
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
            }

            return output.ToString();
        }
    }
}