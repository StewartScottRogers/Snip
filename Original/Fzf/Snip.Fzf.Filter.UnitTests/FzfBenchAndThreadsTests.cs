using System.Text;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// <c>--bench</c> and <c>--threads</c>. The line of timings and its counts were measured on fzf 0.76.0 (2027-01-01, Windows).
/// </summary>
[TestClass]
public sealed class FzfBenchAndThreadsTests
{
    public required TestContext TestContext { get; init; }

    [TestMethod]
    [DataRow("a\nb\n", "a", 2, 1, "50.00", null, 0)]
    [DataRow("a\nb\n", "zz", 2, 0, "0.00", null, 0)]
    [DataRow("", "a", 0, 0, "NaN", null, 0)]
    [DataRow("a\nb\nc\n", "", 3, 2, "66.67", null, 1)]
    [DataRow("a\nb\nc\n", "", 1, 1, "100.00", 1, 0)]
    public async Task RunAsync_Bench_RepeatsTheSearchForTheDurationAndPrintsItsTimings(
        string input, string query, int items, int matches, string share, int? tail, int headerLines)
    {
        FzfFilterSettings settings = new() { Bench = TimeSpan.FromMilliseconds(10), Tail = tail, HeaderLines = headerLines, Sort = false };

        (int exitCode, string output) = await RunAsync(input, query, settings, new SteppingClock());

        Assert.AreEqual(FzfFilter.MatchedExitCode, exitCode);
        Assert.AreEqual(
            $"  4 iterations  avg: 1.00ms  min: 1.00ms  max: 1.00ms  total: 0.00s  items: {items}  matches: {matches} ({share}%)  ingestion: 1.00ms\n",
            output);
    }

    [TestMethod]
    public async Task RunAsync_ABenchShorterThanOneSearch_StillSearchesOnce()
    {
        FzfFilterSettings settings = new() { Bench = TimeSpan.FromTicks(1), PrintQuery = true };

        (_, string output) = await RunAsync("a\n", "a", settings, new SteppingClock());

        Assert.StartsWith("a\n  1 iterations ", output);
    }

    [TestMethod]
    public async Task RunAsync_ANegativeBench_PrintsTheMatchesAndDoesNotStream()
    {
        FzfFilterSettings settings = new() { Bench = TimeSpan.FromSeconds(-1), Sort = false, Tail = 1 };

        (int exitCode, string output) = await RunAsync("a\nab\nac\n", "a", settings, new SteppingClock());

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("ac\n", output);
    }

    [TestMethod]
    public async Task RunAsync_AnEndlessBench_StopsWhenItIsCancelled()
    {
        using CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        SteppingClock clock = new() { Cancel = stop, CancelAfter = 1000 };
        using MemoryStream input = new("a\n"u8.ToArray());
        using StringWriter output = new();
        FzfFilterSettings settings = new() { Bench = TimeSpan.MaxValue };

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => FzfFilter.RunAsync(input, output, Query("a"), "a", settings, stop.Token, clock));

        Assert.AreEqual(string.Empty, output.ToString());
    }

    [TestMethod]
    [DataRow(0, 8, 1)]
    [DataRow(1, 8, 1)]
    [DataRow(4, 8, 4)]
    [DataRow(2000000000, 8, 8)]
    public void ThreadsUsed_AreThoseAskedForUpToTheProcessors(int asked, int processors, int used) =>
        Assert.AreEqual(used, FzfMatchOrder.ThreadsUsed(asked, processors));

    [TestMethod]
    public void Select_WithThreads_GivesTheOrderOneThreadGives()
    {
        FzfCarriedColour carried = FzfCarriedColour.None;
        byte[][] records = [.. Enumerable.Range(0, 5000).Select(number => Encoding.UTF8.GetBytes($"item {number}"))];
        IReadOnlyList<FzfFilterItem> items = FzfFilterItem.CreateAll(records, new FzfFilterSettings(), 0, ref carried);

        IReadOnlyList<FzfFilterItem> alone = FzfMatchOrder.Select(items, Query("1"), new FzfFilterSettings(), TestContext.CancellationToken);
        IReadOnlyList<FzfFilterItem> together = FzfMatchOrder.Select(items, Query("1"), new FzfFilterSettings { Threads = 4 }, TestContext.CancellationToken);

        CollectionAssert.AreEqual(alone.ToArray(), together.ToArray());
        Assert.ThrowsExactly<OperationCanceledException>(
            () => FzfMatchOrder.Select(items, Query("1"), new FzfFilterSettings { Threads = 4 }, new CancellationToken(canceled: true)));
    }

    private static FzfQuery Query(string text) => FzfQuery.Parse(text, new FzfQuerySettings { WithPositions = true });

    private async Task<(int ExitCode, string Output)> RunAsync(string text, string query, FzfFilterSettings settings, TimeProvider clock)
    {
        using MemoryStream input = new(Encoding.UTF8.GetBytes(text));
        using StringWriter output = new();
        int exitCode = await FzfFilter.RunAsync(input, output, Query(query), query, settings, TestContext.CancellationToken, clock);
        return (exitCode, output.ToString());
    }

    // A clock that moves one millisecond each time it is asked, so that a search takes one and a bench of ten makes four.
    private sealed class SteppingClock : TimeProvider
    {
        private long asked;

        public CancellationTokenSource? Cancel { get; init; }

        public int CancelAfter { get; init; }

        public override long TimestampFrequency => 1000;

        public override long GetTimestamp()
        {
            if (++asked == CancelAfter)
            {
                Cancel!.Cancel();
            }

            return asked;
        }
    }
}
