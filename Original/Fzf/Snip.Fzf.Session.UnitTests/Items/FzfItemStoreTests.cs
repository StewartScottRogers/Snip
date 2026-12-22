using System.Text;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;

namespace Snip.Fzf.Session.Items;

// Indices, header lines and --tail measured with the pinned fzf 0.76.0 in --filter mode on 2026-12-18, input
// "h1", "a b", "c d", "e f": --accept-nth '{n}' prints each item's index.
[TestClass]
public sealed class FzfItemStoreTests
{
    private static readonly string[] FourLines = ["h1", "a b", "c d", "e f"];

    [TestMethod]
    public void AppendChunk_Records_NumbersItemsInInputOrderFromZero()
    {
        FzfItemStore store = new(new FzfFilterSettings());

        int readCount = store.AppendChunk(Records("h1", "a b"));
        store.AppendChunk(Records("c d", "e f"));
        FzfItemSnapshot snapshot = store.Snapshot();

        Assert.AreEqual(2, readCount);
        Assert.AreEqual(4, snapshot.ReadCount);
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, snapshot.Candidates.Select(item => item.Index).ToArray());
        CollectionAssert.AreEqual(FourLines, snapshot.Candidates.Select(item => item.MatchText).ToArray());
        Assert.IsEmpty(snapshot.Header);
    }

    [TestMethod]
    public void AppendChunk_HeaderLines_KeepsTheFirstRecordsApartAndIndexesCandidatesAfterThem()
    {
        // fzf -f '' --header-lines=1 --accept-nth '{n}:{2}' prints 1:b, 2:d, 3:f.
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 1 });

        store.AppendChunk(Records(FourLines));
        FzfItemSnapshot snapshot = store.Snapshot();

        CollectionAssert.AreEqual(new[] { "h1" }, snapshot.Header.Select(item => item.MatchText).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, snapshot.Candidates.Select(item => item.Index).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, snapshot.ListedWithoutQuery().Select(item => item.Index).ToArray());
    }

    [TestMethod]
    public void AppendChunk_HeaderLongerThanTheInput_HasNoCandidates()
    {
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 9 });

        store.AppendChunk(Records(FourLines));
        FzfItemSnapshot snapshot = store.Snapshot();

        Assert.HasCount(4, snapshot.Header);
        Assert.IsEmpty(snapshot.Candidates);
    }

    [TestMethod]
    public void AppendChunk_Tail_KeepsOnlyTheLastRecords()
    {
        // fzf -f '' --tail=2 --accept-nth '{n}' prints 2 and 3.
        FzfItemStore store = new(new FzfFilterSettings { Tail = 2 });

        store.AppendChunk(Records(FourLines));
        FzfItemSnapshot snapshot = store.Snapshot();

        CollectionAssert.AreEqual(new[] { 2, 3 }, snapshot.Candidates.Select(item => item.Index).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3 }, snapshot.ListedWithoutQuery().Select(item => item.Index).ToArray());
    }

    [TestMethod]
    public void ListedWithoutQuery_HeaderLinesAndTail_SkipsTheHeaderCountFromTheKeptRecords()
    {
        // fzf -f '' --header-lines=1 --tail=1 prints nothing (exit 1); fzf -f e with the same options prints "e f", {n} 3.
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 1, Tail = 1 });

        store.AppendChunk(Records(FourLines));
        FzfItemSnapshot snapshot = store.Snapshot();

        CollectionAssert.AreEqual(new[] { 3 }, snapshot.Candidates.Select(item => item.Index).ToArray());
        Assert.IsEmpty(snapshot.ListedWithoutQuery());
    }

    [TestMethod]
    public void ListedWithoutQuery_Tac_ListsTheInputReversed()
    {
        FzfItemStore store = new(new FzfFilterSettings { Tac = true, HeaderLines = 1 });

        store.AppendChunk(Records(FourLines));

        CollectionAssert.AreEqual(new[] { 3, 2, 1 }, store.Snapshot().ListedWithoutQuery().Select(item => item.Index).ToArray());
    }

    [TestMethod]
    public void AppendChunk_TailOverManyChunks_DropsOldRecordsWithoutChangingEarlierSnapshots()
    {
        FzfItemStore store = new(new FzfFilterSettings { Tail = 3 });
        store.AppendChunk(Records("0", "1", "2"));
        FzfItemSnapshot early = store.Snapshot();

        for (int chunk = 1; chunk <= 20; chunk++)
        {
            store.AppendChunk(Records($"{chunk * 3}", $"{(chunk * 3) + 1}", $"{(chunk * 3) + 2}"));
        }

        FzfItemSnapshot late = store.Snapshot();

        CollectionAssert.AreEqual(new[] { "0", "1", "2" }, early.Candidates.Select(item => item.MatchText).ToArray());
        CollectionAssert.AreEqual(new[] { "60", "61", "62" }, late.Candidates.Select(item => item.MatchText).ToArray());
        Assert.AreEqual(63, late.ReadCount);
    }

    [TestMethod]
    public void Change_HeaderLines_SplitsTheItemsReadAgain()
    {
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 1 });
        store.AppendChunk(Records(FourLines));
        FzfItemSnapshot before = store.Snapshot();

        store.Change(new FzfFilterSettings { HeaderLines = 2 });
        store.AppendChunk(Records("g h"));
        FzfItemSnapshot after = store.Snapshot();

        CollectionAssert.AreEqual(new[] { "h1", "a b" }, after.Header.Select(item => item.MatchText).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3, 4 }, after.Candidates.Select(item => item.Index).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 3, 4 }, after.ListedWithoutQuery().Select(item => item.Index).ToArray());
        Assert.HasCount(1, before.Header);
        Assert.HasCount(3, before.Candidates);
    }

    [TestMethod]
    public void Change_WithNth_ShowsOtherTextAndPrintsTheRecordAsRead()
    {
        byte[] record = [(byte)'a', (byte)' ', 0xff];
        FzfFilterSettings settings = new() { WithNth = [new FzfFieldRange(1, 1)], Tail = 1 };
        FzfItemStore store = new(settings);
        store.AppendChunk([[(byte)'z'], record]);

        store.Change(settings with { WithNth = [], WithNthTemplate = FzfFieldTemplate.Parse("<{1}>") });
        FzfSessionItem item = store.Snapshot().Candidates.Single();

        Assert.AreEqual("<a>", item.MatchText);
        Assert.AreEqual(1, item.Index);
        CollectionAssert.AreEqual(record, item.Printed.ToArray());
        Assert.ThrowsExactly<ArgumentNullException>(() => store.Change(null!));
    }

    [TestMethod]
    public void Snapshot_TakenBeforeAnAppend_DoesNotSeeIt()
    {
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 1 });
        store.AppendChunk(Records("h1", "a b"));

        FzfItemSnapshot before = store.Snapshot();
        for (int chunk = 0; chunk < 10; chunk++)
        {
            store.AppendChunk(Records("c d", "e f"));
        }

        Assert.AreEqual(2, before.ReadCount);
        CollectionAssert.AreEqual(new[] { "a b" }, before.Candidates.Select(item => item.MatchText).ToArray());
        Assert.HasCount(1, before.Header);
        Assert.HasCount(21, store.Snapshot().Candidates);
    }

    [TestMethod]
    public void Snapshot_EmptyStore_HasNothing()
    {
        FzfItemSnapshot snapshot = new FzfItemStore(new FzfFilterSettings()).Snapshot();

        Assert.AreEqual(0, snapshot.ReadCount);
        Assert.IsEmpty(snapshot.Candidates);
        Assert.IsEmpty(snapshot.ListedWithoutQuery());
    }

    [TestMethod]
    public void AppendChunk_ANullRecord_ThrowsAndAddsNoneOfTheChunk()
    {
        FzfItemStore store = new(new FzfFilterSettings());

        Assert.ThrowsExactly<ArgumentNullException>(() => store.AppendChunk([Encoding.UTF8.GetBytes("a"), null!]));

        Assert.AreEqual(0, store.Snapshot().ReadCount);
        Assert.IsEmpty(store.Snapshot().Candidates);
    }

    [TestMethod]
    public void Constructor_And_AppendChunk_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfItemStore(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfItemStore(new FzfFilterSettings()).AppendChunk(null!));
    }

    [TestMethod]
    public async Task Snapshot_WhileAnotherTaskAppends_NeverSeesATornChunk()
    {
        const int ChunkSize = 100;
        const int ChunkCount = 300;
        FzfItemStore store = new(new FzfFilterSettings { HeaderLines = 1 });
        byte[][] chunk = [.. Enumerable.Range(0, ChunkSize).Select(line => Encoding.UTF8.GetBytes($"line {line}"))];

        Task appending = Task.Run(() =>
        {
            for (int count = 0; count < ChunkCount; count++)
            {
                store.AppendChunk(chunk);
            }
        });
        int snapshots = 0;
        List<string> torn = [];
        do
        {
            FzfItemSnapshot snapshot = store.Snapshot();
            snapshots++;
            torn.AddRange(Tears(snapshot, ChunkSize));
        }
        while (!appending.IsCompleted);
        await appending;

        Assert.IsEmpty(torn, string.Join("; ", torn.Take(5)));
        Assert.IsGreaterThan(0, snapshots);
        Assert.AreEqual(ChunkSize * ChunkCount, store.Snapshot().ReadCount);
        Assert.IsEmpty(Tears(store.Snapshot(), ChunkSize));
    }

    // What makes a snapshot torn: a read count that is not whole chunks, or items that do not run 1, 2, ... in order.
    private static IEnumerable<string> Tears(FzfItemSnapshot snapshot, int chunkSize)
    {
        if (snapshot.ReadCount % chunkSize != 0)
        {
            yield return $"read count {snapshot.ReadCount}";
        }

        if (snapshot.Candidates.Count != Math.Max(0, snapshot.ReadCount - 1))
        {
            yield return $"{snapshot.Candidates.Count} candidates of {snapshot.ReadCount} read";
        }

        for (int position = 0; position < snapshot.Candidates.Count; position++)
        {
            FzfSessionItem item = snapshot.Candidates[position];
            if (item.Index != position + 1 || item.MatchText != $"line {(position + 1) % chunkSize}")
            {
                yield return $"item {item.Index} at {position}";
                yield break;
            }
        }
    }

    private static byte[][] Records(params string[] lines) => [.. lines.Select(Encoding.UTF8.GetBytes)];
}
