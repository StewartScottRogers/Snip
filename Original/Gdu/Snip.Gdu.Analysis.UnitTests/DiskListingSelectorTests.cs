using Snip.Gdu.Scanner;

namespace Snip.Gdu.Analysis;

[TestClass]
public sealed class DiskListingSelectorTests
{
    private static readonly ListingOptions Apparent = new() { ShowApparentSize = true, DirectorySeparator = '/' };

    [TestMethod]
    public async Task Select_FixtureTDefault_ListsChildrenLargestFirstByName()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent, "t");

        Assert.AreEqual(ListingKind.DirectoryChildren, listing.Kind);
        Assert.IsFalse(listing.IsUnderVirtualTop);
        Assert.AreEqual("a 6000 1|.h 300 1|c 1 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTDiskUsage_SortsByDiskUsage()
    {
        ScannedTree tree = new ScannedTree().AddFile("/work/t/big", 10, diskUsage: 1).AddFile("/work/t/small", 1, diskUsage: 10);

        DiskListing listing = await SelectAsync(tree, Apparent with { ShowApparentSize = false }, "t");

        Assert.AreEqual("small 1 1|big 10 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTReverseSort_ListsSmallestFirst()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { ReverseSort = true }, "t");

        Assert.AreEqual("c 1 1|.h 300 1|a 6000 1", Describe(listing));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task Select_FixtureTTopAndDepthNotPositive_ListsAsWithout(int value)
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Top = value, Depth = value }, "t");

        Assert.AreEqual(ListingKind.DirectoryChildren, listing.Kind);
        Assert.AreEqual("a 6000 1|.h 300 1|c 1 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTTop2_ListsTheLargestFilesWithAbsolutePaths()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Top = 2, Depth = 2, Summarize = true }, "t");

        Assert.AreEqual(ListingKind.TopFiles, listing.Kind);
        Assert.AreEqual("/work/t/a/b/two.json 5000 3|/work/t/a/one.txt 1000 2", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTTopMoreThanFiles_ListsEveryFileLargestFirst()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Top = 9 }, "t");

        Assert.AreEqual("/work/t/a/b/two.json 5000 3|/work/t/a/one.txt 1000 2|/work/t/.h/h.txt 300 2|/work/t/c/x.yaml 1 2", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTDepth2_ListsRootThenEachDirectoryBeforeItsChildrenLargestFirst()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Depth = 2, Summarize = true }, "t");

        Assert.AreEqual(ListingKind.ItemsToDepth, listing.Kind);
        Assert.AreEqual(
            "/work/t 6301 0|/work/t/a 6000 1|/work/t/a/b 5000 2|/work/t/a/one.txt 1000 2|/work/t/.h 300 1|/work/t/.h/h.txt 300 2|/work/t/c 1 1|/work/t/c/x.yaml 1 2",
            Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTDepth1ReverseSort_ListsEachLevelSmallestFirst()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Depth = 1, ReverseSort = true }, "t");

        Assert.AreEqual("/work/t 6301 0|/work/t/c 1 1|/work/t/.h 300 1|/work/t/a 6000 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_FixtureTSummarize_GivesTheTotalWithTheRootsBaseName()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Summarize = true }, "t");

        Assert.AreEqual(ListingKind.Total, listing.Kind);
        Assert.AreEqual("t 6301 0", Describe(listing));
    }

    [TestMethod]
    [DataRow(0, 0, false)]
    [DataRow(1, 0, false)]
    [DataRow(0, 1, false)]
    [DataRow(0, 0, true)]
    public async Task Select_FileRoot_AlwaysGivesItsTotalWithItsName(int top, int depth, bool summarize)
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Top = top, Depth = depth, Summarize = summarize }, "t/a/one.txt");

        Assert.AreEqual(ListingKind.Total, listing.Kind);
        Assert.AreEqual("one.txt 1000 0", Describe(listing));
    }

    // Measured on gdu 6.0.0 (-npa --no-prefix tie): ties fall back to the name in natural order, and descending is the
    // exact reverse of ascending, so equal sizes list in reverse natural order: s10 before s2, f10 before f2, F1 last.
    [TestMethod]
    public async Task Select_TiesDefault_ListsEqualSizesInReverseNaturalNameOrder()
    {
        DiskListing listing = await SelectAsync(TieTree(), Apparent, "tie");

        Assert.AreEqual("s10 512 1|s2 512 1|g 10 1|f10 10 1|f2 10 1|d2 10 1|d1 10 1|F1 10 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_TiesReverseSort_ListsTheExactReverse()
    {
        DiskListing listing = await SelectAsync(TieTree(), Apparent with { ReverseSort = true }, "tie");

        Assert.AreEqual("F1 10 1|d1 10 1|d2 10 1|f2 10 1|f10 10 1|g 10 1|s2 512 1|s10 512 1", Describe(listing));
    }

    // Measured: gdu -npa --no-prefix -t 3 tie printed g, f10, f2: the walk meets them first and an equal file never displaces one kept.
    [TestMethod]
    public async Task Select_TiesTop3_KeepsTheFirstEqualFilesTheWalkMeets()
    {
        DiskListing listing = await SelectAsync(TieTree(), Apparent with { Top = 3 }, "tie");

        Assert.AreEqual("/work/tie/g 10 1|/work/tie/f10 10 1|/work/tie/f2 10 1", Describe(listing));
    }

    // Measured: gdu -npa --no-prefix -t 9 tie/d1 tie/d2 (either order) printed d2/same, then d1/same: the walk meets d2 first.
    [TestMethod]
    public async Task Select_TiesTopOfSameNamedFiles_KeepsTheWalksOrderLargestNameFirst()
    {
        DiskListing listing = await SelectAsync(TieTree(), Apparent with { Top = 9 }, "tie/d1", "tie/d2");

        Assert.AreEqual("/work/tie/d2/same 10 2|/work/tie/d1/same 10 2", Describe(listing));
    }

    // Measured: gdu -npa --no-prefix x/b2 y/a1 printed x/b2 before y/a1: roots tie by base name, not by path.
    [TestMethod]
    public async Task Select_SeveralRoots_ListsThemWithAbsolutePathsTiedByBaseName()
    {
        ScannedTree tree = new ScannedTree().AddFile("/work/x/b2/f", 1).AddFile("/work/y/a1/f", 1);

        DiskListing listing = await SelectAsync(tree, Apparent, "x/b2", "y/a1");

        Assert.IsTrue(listing.IsUnderVirtualTop);
        Assert.AreEqual("/work/x/b2 1 1|/work/y/a1 1 1", Describe(listing));
    }

    [TestMethod]
    public async Task Select_SeveralRootsSummarize_GivesTheTotalAsMultiple()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Summarize = true }, "t/a", "t/c");

        Assert.AreEqual("(multiple) 6001 0", Describe(listing));
    }

    [TestMethod]
    public async Task Select_SeveralRootsDepth1_ListsMultipleThenEachRootsPath()
    {
        DiskListing listing = await SelectAsync(ScannedTree.FixtureT(), Apparent with { Depth = 1 }, "t/a", "t/c");

        Assert.AreEqual("(multiple) 6001 0|/work/t/a 6000 1|/work/t/c 1 1", Describe(listing));
    }

    [TestMethod]
    [DataRow(true, "/work/r/x 10 1")]
    [DataRow(false, "/work/r/y 1 1")]
    public async Task Select_Top1RankedByShownSize_KeepsTheLargestOfTheShownSizeWhateverTheWalkOrder(bool apparent, string expected)
    {
        ScannedTree tree = new ScannedTree().AddFile("/work/r/x", 10, diskUsage: 1).AddFile("/work/r/y", 1, diskUsage: 10);

        DiskListing listing = await SelectAsync(tree, Apparent with { Top = 1, ShowApparentSize = apparent }, "r");

        Assert.AreEqual(expected, Describe(listing));
    }

    [TestMethod]
    [DataRow(99999, 5000)]
    [DataRow(3000, 3001)]
    public async Task Select_DepthOfAVeryDeepTree_NeedsNoStackForIt(int depth, int listed)
    {
        ScanOutcome outcome = await new DirectoryScanner(new NestedDirectories(5000), IncludeEverythingScanFilter.Instance, new ScanOptions()).ScanAsync(["/d"], CancellationToken.None);
        IReadOnlyList<ListingEntry> entries = [];
        Thread thread = new(() => entries = [.. DiskListingSelector.Select(outcome.Root!, Apparent with { Depth = depth }).Entries], 256 * 1024);

        thread.Start();
        thread.Join();

        Assert.HasCount(listed, entries);
        ListingEntry last = entries[^1];
        Assert.AreEqual((listed - 1, string.Concat(Enumerable.Repeat("/d", listed))), (last.Depth, last.DisplayPath));
    }

    [TestMethod]
    public async Task Select_TopCancelled_StopsLookingForTheFiles()
    {
        DiskItem root = await ScannedTree.ScanAsync(ScannedTree.FixtureT(), "t");

        Assert.ThrowsExactly<OperationCanceledException>(
            () => DiskListingSelector.Select(root, Apparent with { Top = 2 }, new CancellationToken(canceled: true)));
    }

    // Each of 40 files joins or passes a list of 7, many of them tying on size: the list is what sorting them all would give.
    [TestMethod]
    public async Task Select_TopOfManyFilesOutOfOrder_KeepsTheLargestAndLetsTheSmallestGo()
    {
        ScannedTree tree = new();
        for (int number = 0; number < 40; number++)
        {
            tree.AddFile($"/work/m/f{number}", number % 10, diskUsage: 40 - number);
        }

        DiskListing listing = await SelectAsync(tree, Apparent with { Top = 7 }, "m");

        Assert.AreEqual(
            "/work/m/f39 9 1|/work/m/f29 9 1|/work/m/f19 9 1|/work/m/f9 9 1|/work/m/f38 8 1|/work/m/f28 8 1|/work/m/f18 8 1",
            Describe(listing));
    }

    [TestMethod]
    public void Select_NullArgument_Throws()
    {
        DiskFile file = new("f", new ScanEntry("f", "/f", ScanEntryKind.RegularFile, 1, 1, DateTimeOffset.UnixEpoch));
        Assert.ThrowsExactly<ArgumentNullException>(() => DiskListingSelector.Select(null!, Apparent));
        Assert.ThrowsExactly<ArgumentNullException>(() => DiskListingSelector.Select(file, null!));
    }

    private static ScannedTree TieTree()
    {
        ScannedTree tree = new ScannedTree().AddDirectory("/work/tie/s10").AddDirectory("/work/tie/s2").AddFile("/work/tie/d1/same", 10).AddFile("/work/tie/d2/same", 10);
        foreach (string name in new[] { "f2", "f10", "F1", "g" })
        {
            tree.AddFile("/work/tie/" + name, 10);
        }

        return tree;
    }

    private static async Task<DiskListing> SelectAsync(ScannedTree tree, ListingOptions options, params string[] paths) =>
        DiskListingSelector.Select(await ScannedTree.ScanAsync(tree, paths), options);

    private static string Describe(DiskListing listing) =>
        string.Join('|', listing.Entries.Select(entry => $"{entry.DisplayPath} {entry.Item.ApparentSize} {entry.Depth}"));
}
