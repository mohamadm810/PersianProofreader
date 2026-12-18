using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PersianProofreader.WordIntegration.Tests
{
    [TestClass]
    public sealed class WordTextChunkReaderTests
    {
        [TestMethod]
        public async Task ReadsExactAbsoluteRangesAndReassemblesTextInOrder()
        {
            const string text = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var calls = new List<string>();
            var progress = new List<string>();

            string result = await WordTextChunkReader.ReadAsync(10, 35, 8,
                (start, end) =>
                {
                    calls.Add(start + ":" + end);
                    return text.Substring(start, end - start);
                },
                CancellationToken.None,
                (completed, total) => progress.Add(completed + ":" + total));

            CollectionAssert.AreEqual(new[] { "10:18", "18:26", "26:34", "34:35" }, calls);
            CollectionAssert.AreEqual(new[] { "8:25", "16:25", "24:25", "25:25" }, progress);
            Assert.AreEqual(text.Substring(10, 25), result);
        }

        [TestMethod]
        public async Task EmptyRangeReturnsEmptyTextWithoutCallingReader()
        {
            int calls = 0;
            string result = await WordTextChunkReader.ReadAsync(20, 20, 4,
                (start, end) => { calls++; return string.Empty; }, CancellationToken.None);

            Assert.AreEqual(string.Empty, result);
            Assert.AreEqual(0, calls);
        }

        [TestMethod]
        public async Task CancellationBetweenChunksStopsBeforeNextComRead()
        {
            using (var cancellation = new CancellationTokenSource())
            {
                int calls = 0;
                await Assert.ThrowsExceptionAsync<OperationCanceledException>(async () =>
                    await WordTextChunkReader.ReadAsync(0, 20, 5,
                        (start, end) =>
                        {
                            calls++;
                            cancellation.Cancel();
                            return new string('x', end - start);
                        }, cancellation.Token));

                Assert.AreEqual(1, calls);
            }
        }

        [TestMethod]
        public async Task RejectsChunkLengthMismatchToProtectWordOffsets()
        {
            await Assert.ThrowsExceptionAsync<InvalidOperationException>(async () =>
                await WordTextChunkReader.ReadAsync(10, 15, 5,
                    (start, end) => "short", CancellationToken.None));
        }

        [TestMethod]
        public async Task RejectsInvalidRangesAndChunkSizes()
        {
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
                await WordTextChunkReader.ReadAsync(-1, 2, 1, (a, b) => "x", CancellationToken.None));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
                await WordTextChunkReader.ReadAsync(3, 2, 1, (a, b) => "x", CancellationToken.None));
            await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
                await WordTextChunkReader.ReadAsync(0, 2, 0, (a, b) => "xx", CancellationToken.None));
        }
    }
}