using System.Collections;
using System.Text;
using Snip.Fzf.Algorithm;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Items;
using static Snip.Fzf.Session.Matching.MatcherFixture;

namespace Snip.Fzf.Session.Matching;

// The five-line fixture and expected outputs are Fzf.md's "Filter mode" table, measured with the pinned fzf 0.76.0.
[TestClass]
public sealed class FzfMatcherTests
{
    private static readonly string[] FiveLines = ["src/main.rs", "src/sub/lib.rs", "docs/readme.md", "data.json", "Main.go"];
    private static readonly FzfFieldDelimiter Slash = FzfFieldDelimiter.FromOption("/");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void Reset_WithOtherFields_MatchesOnThem()
    {
        (FzfQuerySettings querySettings, FzfFilterSettings filterSettings) = Settings("-n2");
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(querySettings, scheduler);
        FzfItemSnapshot items = Store(filterSettings, "one/two", "two/one").Snapshot();

        matcher.Reset(new FzfMatchRequest(items, "two") { Nth = [new FzfFieldRange(1, 1)] }, cancelRunning: false);
        scheduler.RunAll();

        CollectionAssert.AreEqual(new[] { "two/one" }, Printed(matcher.Latest));
    }

    [TestMethod]
    [DataRow("main", "", "Main.go|src/main.rs")]
    [DataRow("Main", "", "Main.go")]
    [DataRow("main", "-i", "Main.go|src/main.rs")]
    [DataRow("main", "+i", "src/main.rs")]
    [DataRow("mn", "", "Main.go|src/main.rs")]
    [DataRow("mn", "-e", "")]
    [DataRow("zzz", "", "")]
    [DataRow("'rs", "", "src/main.rs|src/sub/lib.rs")]
    [DataRow("^src", "", "src/main.rs|src/sub/lib.rs")]
    [DataRow(".rs$", "", "src/main.rs|src/sub/lib.rs")]
    [DataRow("!rs", "", "docs/readme.md|data.json|Main.go")]
    [DataRow("json | md", "", "data.json|docs/readme.md")]
    [DataRow("(", "", "")]
    [DataRow("rs", "--scheme=path", "src/sub/lib.rs|src/main.rs")]
    [DataRow("rs", "--no-sort", "src/main.rs|src/sub/lib.rs")]
    [DataRow("rs", "--tiebreak=index", "src/main.rs|src/sub/lib.rs")]
    [DataRow("main", "--tac", "Main.go|src/main.rs")]
    [DataRow("m", "-n2", "src/main.rs|docs/readme.md")]
    [DataRow("main", "--with-nth=2..", "src/main.rs")]
    [DataRow("main", "--accept-nth=1", "Main.go|src")]
    [DataRow("main", "--header-lines=1", "Main.go")]
    [DataRow("main", "--tail=1", "Main.go")]
    public void Reset_FilterModeTableQuery_ListsWhatTheHeadlessFilterPrintsInItsOrder(string query, string options, string expected)
    {
        (FzfQuerySettings querySettings, FzfFilterSettings filterSettings) = Settings(options);
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(querySettings, scheduler);

        matcher.Reset(new FzfMatchRequest(Store(filterSettings, FiveLines).Snapshot(), query) { IsFinal = true }, cancelRunning: false);
        scheduler.RunAll();

        string[] filterOrder = FilterOrder(query, querySettings, filterSettings);
        string[] listed = Printed(matcher.Latest);
        CollectionAssert.AreEqual(filterOrder, listed);
        CollectionAssert.AreEqual(expected.Split('|', StringSplitOptions.RemoveEmptyEntries), listed);
    }

    [TestMethod]
    public void Reset_GrowingQuery_ShrinksTheResultsAndMatchesAFreshSearch()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(5000)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);
        List<int> counts = [];

        foreach (string query in new[] { "t", "th", "the", "thet", "theta-1" })
        {
            matcher.Reset(new FzfMatchRequest(snapshot, query), cancelRunning: true);
            scheduler.RunAll();
            counts.Add(matcher.Latest.Count);
            CollectionAssert.AreEqual(Printed(FreshSearch(snapshot, query)), Printed(matcher.Latest), query);
        }

        CollectionAssert.AreEqual(counts.OrderByDescending(count => count).ToList(), counts);
        Assert.IsLessThan(counts[0], counts[^1]);
        Assert.IsGreaterThan(0, counts[^1]);
    }

    [TestMethod]
    public void Reset_QueryChangedMidSearch_DropsTheOldSearchAndPublishesOnlyTheNew()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(3500)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "alpha"), cancelRunning: true);
        scheduler.RunOne();
        Assert.IsEmpty(Drain(matcher));
        FzfMatchRequest latest = new(snapshot, "beta");
        matcher.Reset(latest, cancelRunning: true);
        scheduler.RunAll();

        List<FzfMatcherEvent> events = Drain(matcher);
        Assert.HasCount(2, events);
        Assert.AreSame(latest, ((FzfResultsChanged)events[0]).Request);
        Assert.AreEqual("beta", ((FzfResultsChanged)events[0]).Result.QueryText);
        Assert.IsInstanceOfType<FzfMatcherIdle>(events[1]);
        Assert.AreEqual(350, matcher.Latest.Count);
    }

    [TestMethod]
    public void Reset_ItemsAddedWhileMatching_FinishesTheRunningSearchThenSearchesTheNewItems()
    {
        FzfItemStore store = Store(new FzfFilterSettings(), Generated(2500));
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "kappa"), cancelRunning: false);
        scheduler.RunOne();
        store.AppendChunk(Records(Generated(1500, 2500)));
        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "kappa") { IsFinal = true }, cancelRunning: false);
        scheduler.RunAll();

        List<FzfMatchResult> results = Results(Drain(matcher));
        Assert.HasCount(2, results);
        Assert.AreEqual(250, results[0].Count);
        Assert.IsFalse(results[0].IsFinal);
        Assert.AreEqual(400, results[1].Count);
        Assert.IsTrue(results[1].IsFinal);
        Assert.AreEqual(4000, results[1].TotalCount);
        CollectionAssert.AreEqual(Printed(FreshSearch(store.Snapshot(), "kappa")), Printed(results[1]));
    }

    [TestMethod]
    public void Reset_ItemsAddedAfterACachedSearch_SearchesTheCachedMatchesAndTheNewItems()
    {
        FzfItemStore store = Store(new FzfFilterSettings(), Generated(3000));
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "iota"), cancelRunning: true);
        scheduler.RunAll();
        store.AppendChunk(Records(Generated(1000, 3000)));
        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "iota-3"), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(Printed(FreshSearch(store.Snapshot(), "iota-3")), Printed(matcher.Latest));
        Assert.IsGreaterThan(0, matcher.Latest.Count);
    }

    [TestMethod]
    public void Reset_TailDroppedCachedMatches_ListsOnlyTheKeptItems()
    {
        FzfItemStore store = Store(new FzfFilterSettings { Tail = 1500 }, Generated(1500));
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "zeta"), cancelRunning: true);
        scheduler.RunAll();
        store.AppendChunk(Records(Generated(1000, 1500)));
        matcher.Reset(new FzfMatchRequest(store.Snapshot(), "zeta-"), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(Printed(FreshSearch(store.Snapshot(), "zeta-")), Printed(matcher.Latest));
        Assert.AreEqual(1000, matcher.Latest.FirstKeptIndex);
        Assert.AreEqual(1500, matcher.Latest.TotalCount);
    }

    [TestMethod]
    [DataRow("eta-12", "zeta-12")]
    [DataRow("eta-12", "eta-12 txt")]
    [DataRow("^dir1", "dir1/")]
    public void Reset_QueryContainingACachedQuery_ListsWhatAFreshSearchLists(string cachedQuery, string query)
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(3000)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, cachedQuery), cancelRunning: true);
        scheduler.RunAll();
        matcher.Reset(new FzfMatchRequest(snapshot, query), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(Printed(FreshSearch(snapshot, query)), Printed(matcher.Latest));
        Assert.IsGreaterThan(0, matcher.Latest.Count);
    }

    [TestMethod]
    public void Reset_ExactQueryUnderExact_ListsWhatAFreshSearchLists()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(3000)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfQuerySettings exact = new() { Fuzzy = false };
        FzfMatcher matcher = new(exact, scheduler);
        FzfMatcher fresh = new(exact, scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "kappa-2"), cancelRunning: true);
        scheduler.RunAll();
        matcher.Reset(new FzfMatchRequest(snapshot, "kappa-29"), cancelRunning: true);
        fresh.Reset(new FzfMatchRequest(snapshot, "kappa-29"), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(Printed(fresh.Latest), Printed(matcher.Latest));
        Assert.IsGreaterThan(0, matcher.Latest.Count);
    }

    [TestMethod]
    public void Reset_SameQueryAndItems_ReturnsTheCachedResult()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), FiveLines).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "rs"), cancelRunning: true);
        scheduler.RunAll();
        FzfMatchResult first = matcher.Latest;
        matcher.Reset(new FzfMatchRequest(snapshot, "md"), cancelRunning: true);
        scheduler.RunAll();
        matcher.Reset(new FzfMatchRequest(snapshot, "rs"), cancelRunning: true);
        scheduler.RunAll();

        Assert.AreSame(first, matcher.Latest);
    }

    [TestMethod]
    [DataRow(true, true, 0)]
    [DataRow(false, false, 0)]
    [DataRow(false, true, 1)]
    public void Reset_FinalSortOrRevisionChanged_SearchesAgain(bool isFinal, bool sort, int major)
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), FiveLines).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "rs"), cancelRunning: true);
        scheduler.RunAll();
        FzfMatchResult first = matcher.Latest;
        matcher.Reset(new FzfMatchRequest(snapshot, "rs") { IsFinal = isFinal, Sort = sort, Revision = new FzfRevision(major, 0) }, cancelRunning: true);
        scheduler.RunAll();

        Assert.AreNotSame(first, matcher.Latest);
        CollectionAssert.AreEqual(Printed(first), Printed(matcher.Latest));
        Assert.AreEqual(major, matcher.Latest.Revision.Major);
    }

    [TestMethod]
    public void Reset_NoSort_ListsMatchesInInputOrderUnsorted()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings { Sort = false }, "xa", "ya", "za", "a").Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "a"), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(new[] { "xa", "ya", "za", "a" }, Printed(matcher.Latest));
        Assert.IsFalse(matcher.Latest.IsSorted);
    }

    [TestMethod]
    [DataRow("", "a|za|ya|xa", false)]
    [DataRow("a", "a|za|ya|xa", true)]
    [DataRow("!x", "a|za|ya", false)]
    public void Reset_Tac_ReversesInputOrderAndTheIndexTiebreak(string query, string expected, bool isSorted)
    {
        // Measured under a pseudo-terminal: fzf --tac on "xa ya za a", Up then "a" accepts za, the second entry.
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings { Tac = true }, "xa", "ya", "za", "a").Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, query), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(expected.Split('|'), Printed(matcher.Latest));
        Assert.AreEqual(isSorted, matcher.Latest.IsSorted);
    }

    [TestMethod]
    public void Reset_SearchPaused_KeepsSearchingWithTheLastQuerySearched()
    {
        // fzf --disabled lists every item whatever is typed (measured: "zzz" then Enter accepts xa).
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), "xa", "ya", "za", "a").Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "zzz") { SearchPaused = true }, cancelRunning: true);
        scheduler.RunAll();
        string[] disabled = Printed(matcher.Latest);
        matcher.Reset(new FzfMatchRequest(snapshot, "z"), cancelRunning: true);
        scheduler.RunAll();
        matcher.Reset(new FzfMatchRequest(snapshot, "zzz") { SearchPaused = true }, cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(new[] { "xa", "ya", "za", "a" }, disabled);
        CollectionAssert.AreEqual(new[] { "za" }, Printed(matcher.Latest));
        Assert.AreEqual("z", matcher.Latest.QueryText);
    }

    [TestMethod]
    public void Reset_NoExtended_MatchesTheWholeQueryAsOneFuzzyTerm()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), "a b", "ab", "b a").Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings { Extended = false }, scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "a b"), cancelRunning: true);
        scheduler.RunAll();

        CollectionAssert.AreEqual(new[] { "a b" }, Printed(matcher.Latest));
    }

    [TestMethod]
    public void Reset_HeaderLines_CountsMatchedAndTotalWithoutTheHeader()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings { HeaderLines = 1 }, FiveLines).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "rs"), cancelRunning: true);
        scheduler.RunAll();
        FzfMatchResult matched = matcher.Latest;
        matcher.Reset(new FzfMatchRequest(snapshot, string.Empty), cancelRunning: true);
        scheduler.RunAll();

        Assert.AreEqual(1, matched.Count);
        Assert.AreEqual(4, matched.TotalCount);
        Assert.AreEqual(4, matcher.Latest.Count);
        Assert.AreEqual(4, matcher.Latest.TotalCount);
        Assert.IsEmpty(matcher.Latest.Items[0].Positions);
        CollectionAssert.AreEqual(new[] { 12, 13 }, matched.Items[0].Positions.Order().ToArray());
    }

    [TestMethod]
    public void Reset_NoItems_PublishesAnEmptyResult()
    {
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(new FzfItemStore(new FzfFilterSettings()).Snapshot(), "a") { IsFinal = true }, cancelRunning: true);
        scheduler.RunAll();

        List<FzfMatchResult> results = Results(Drain(matcher));
        Assert.HasCount(1, results);
        Assert.AreEqual(0, results[0].Count);
        Assert.AreEqual(0, results[0].TotalCount);
    }

    [TestMethod]
    public void Reset_RequestWaitingBehindAnother_IsReplacedByTheNewest()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(2500)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "alpha"), cancelRunning: false);
        scheduler.RunOne();
        matcher.Reset(new FzfMatchRequest(snapshot, "beta"), cancelRunning: false);
        matcher.Reset(new FzfMatchRequest(snapshot, "gamma"), cancelRunning: false);
        scheduler.RunAll();

        CollectionAssert.AreEqual(new[] { "alpha", "gamma" }, Results(Drain(matcher)).Select(result => result.QueryText).ToArray());
    }

    [TestMethod]
    public void StopAsync_WhileSearching_CancelsPublishesNothingAndCompletesTheEvents()
    {
        FzfItemSnapshot snapshot = Store(new FzfFilterSettings(), Generated(2500)).Snapshot();
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);

        matcher.Reset(new FzfMatchRequest(snapshot, "alpha"), cancelRunning: false);
        scheduler.RunOne();
        Task stopped = matcher.StopAsync();
        matcher.Reset(new FzfMatchRequest(snapshot, "beta"), cancelRunning: true);
        scheduler.RunAll();

        Assert.IsTrue(stopped.IsCompletedSuccessfully);
        Assert.IsEmpty(Drain(matcher));
        Assert.IsTrue(matcher.Events.Completion.IsCompleted);
        Assert.AreSame(FzfMatchResult.Empty, matcher.Latest);
        Assert.AreEqual(0, scheduler.PendingCount);
    }

    [TestMethod]
    public void StopAsync_Idle_CompletesTheEventsAtOnce()
    {
        FzfMatcher matcher = new(new FzfQuerySettings(), new ManualTaskScheduler());

        Task stopped = matcher.StopAsync();

        Assert.IsTrue(stopped.IsCompletedSuccessfully);
        Assert.IsTrue(matcher.Events.Completion.IsCompleted);
    }

    // Counts and processor time, never elapsed time: other programs keeping the processors busy change neither.
    // It runs alone because the processor time is the whole process's, other tests' included.
    [TestMethod]
    [DoNotParallelize]
    public async Task Reset_HundredThousandItemsAndAChangedQuery_ReadsNoItemNeedlesslyWithinFiveSecondsOfProcessorTime()
    {
        const int ItemCount = 100_000;
        FzfItemStore store = new(new FzfFilterSettings());
        string[] lines = Generated(ItemCount);
        for (int start = 0; start < lines.Length; start += 1000)
        {
            store.AppendChunk(Records(lines[start..(start + 1000)]));
        }

        FzfItemSnapshot stored = store.Snapshot();
        ReadCountingList candidates = new(stored.Candidates);
        FzfItemSnapshot snapshot = stored with { Candidates = candidates };
        FzfMatcher matcher = new(new FzfQuerySettings());
        TimeSpan processorTimeBefore = Environment.CpuUsage.TotalTime;

        matcher.Reset(new FzfMatchRequest(snapshot, "'delta") { IsFinal = true }, cancelRunning: true);
        FzfMatchResult first = await NextResultAsync(matcher);
        long firstReads = candidates.ReadCount;
        matcher.Reset(new FzfMatchRequest(snapshot, "eps 9") { IsFinal = true }, cancelRunning: true);
        FzfMatchResult changed = await NextResultAsync(matcher);
        long changedReads = candidates.ReadCount - firstReads;
        TimeSpan processorTime = Environment.CpuUsage.TotalTime - processorTimeBefore;
        await matcher.StopAsync();

        TestContext.WriteLine($"100,000 items, two queries: {firstReads} and {changedReads} item reads, {processorTime.TotalMilliseconds:F0} ms of processor time");
        Assert.AreEqual(10_000, first.Count);
        Assert.AreEqual("eps 9", changed.QueryText);
        Assert.IsGreaterThan(0, changed.Count);

        // Each query reads an item at most twice: once to match it and once to count the list's total.
        Assert.IsLessThanOrEqualTo(2L * ItemCount, firstReads);
        Assert.IsLessThanOrEqualTo(2L * ItemCount, changedReads);
        Assert.IsLessThan(TimeSpan.FromSeconds(5), processorTime);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMatcher(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMatcher(new FzfQuerySettings(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMatcher(new FzfQuerySettings()).Reset(null!, cancelRunning: true));
    }

    private static FzfMatchResult FreshSearch(FzfItemSnapshot snapshot, string query)
    {
        ManualTaskScheduler scheduler = new();
        FzfMatcher matcher = new(new FzfQuerySettings(), scheduler);
        matcher.Reset(new FzfMatchRequest(snapshot, query), cancelRunning: true);
        scheduler.RunAll();
        return matcher.Latest;
    }

    private static string[] FilterOrder(string query, FzfQuerySettings querySettings, FzfFilterSettings filterSettings)
    {
        IEnumerable<byte[]> candidates = Records(FiveLines).Skip(filterSettings.HeaderLines);
        List<FzfFilterItem> items = [.. candidates.TakeLast(filterSettings.Tail ?? FiveLines.Length)
            .Select((record, index) => FzfFilterItem.Create(index, record, filterSettings))];
        IReadOnlyList<FzfFilterItem> matches = FzfMatchOrder.Select(items, FzfQuery.Parse(query, querySettings with { WithPositions = true }), filterSettings);
        return [.. matches.Select(match => Encoding.UTF8.GetString(match.Printed))];
    }

    private static (FzfQuerySettings Query, FzfFilterSettings Filter) Settings(string options) => options switch
    {
        "" => (new FzfQuerySettings(), new FzfFilterSettings()),
        "-i" => (new FzfQuerySettings { CaseMode = FzfCaseMode.Ignore }, new FzfFilterSettings()),
        "+i" => (new FzfQuerySettings { CaseMode = FzfCaseMode.Respect }, new FzfFilterSettings()),
        "-e" => (new FzfQuerySettings { Fuzzy = false }, new FzfFilterSettings()),
        "--scheme=path" => (new FzfQuerySettings { Scheme = ScoringScheme.FromName("path")! }, new FzfFilterSettings { Tiebreak = [FzfTiebreak.Pathname, FzfTiebreak.Length] }),
        "--no-sort" => (new FzfQuerySettings(), new FzfFilterSettings { Sort = false }),
        "--tiebreak=index" => (new FzfQuerySettings(), new FzfFilterSettings { Tiebreak = [FzfTiebreak.Index] }),
        "--tac" => (new FzfQuerySettings(), new FzfFilterSettings { Tac = true }),
        "-n2" => (new FzfQuerySettings { Nth = [new FzfFieldRange(2, 2)], Delimiter = Slash }, new FzfFilterSettings { Delimiter = Slash }),
        "--with-nth=2.." => (new FzfQuerySettings(), new FzfFilterSettings { WithNth = [new FzfFieldRange(2, null)], Delimiter = Slash }),
        "--accept-nth=1" => (new FzfQuerySettings(), new FzfFilterSettings { AcceptNth = [new FzfFieldRange(1, 1)], Delimiter = Slash }),
        "--header-lines=1" => (new FzfQuerySettings(), new FzfFilterSettings { HeaderLines = 1 }),
        _ => (new FzfQuerySettings(), new FzfFilterSettings { Tail = 1 }),
    };

    /// <summary>A list that counts every item read from it, by index or by enumeration.</summary>
    private sealed class ReadCountingList(IReadOnlyList<FzfSessionItem> items) : IReadOnlyList<FzfSessionItem>
    {
        /// <summary>Gets how many times an item has been read.</summary>
        public long ReadCount { get; private set; }

        /// <inheritdoc/>
        public int Count => items.Count;

        /// <inheritdoc/>
        public FzfSessionItem this[int index]
        {
            get
            {
                ReadCount++;
                return items[index];
            }
        }

        /// <inheritdoc/>
        public IEnumerator<FzfSessionItem> GetEnumerator()
        {
            foreach (FzfSessionItem item in items)
            {
                ReadCount++;
                yield return item;
            }
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
