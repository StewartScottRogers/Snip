using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Report.Text;

/// <summary>Each row of Gdu.md's Listing table, as gdu 6.0.0 printed it to a pipe on fixture t (under /work here; gdu printed C:\... paths for the absolute ones).</summary>
[TestClass]
public sealed class TextListingFormatterTests
{
    private static readonly ListingOptions Apparent = new() { ShowApparentSize = true };

    private static readonly TextListingOptions ApparentText = new() { ShowApparentSize = true };

    [TestMethod]
    public async Task Format_DirectoryChildren_PrintsFlagRightAlignedSizeAndSlashedDirectoryNames()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), new ListingOptions(), new TextListingOptions(), "t");

        Assert.AreEqual("    5.9 KiB /a\n      300 B /.h\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_NoPrefix_PrintsRawByteCounts()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { NoPrefix = true }, "t");

        Assert.AreEqual("       6000 /a\n        300 /.h\n          1 /c\n", text);
    }

    [TestMethod]
    public async Task Format_Summarize_PrintsTotalAndPathAsGiven()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Summarize = true }, ApparentText, "t");

        Assert.AreEqual("  6.2 KiB t\n", text);
    }

    [TestMethod]
    public async Task Format_SummarizeWithSI_PrintsDecimalTotal()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Summarize = true }, ApparentText with { UseSIPrefix = true }, "t");

        Assert.AreEqual("   6.3 kB t\n", text);
    }

    [TestMethod]
    public async Task Format_TopTwo_PrintsLargestFilesWithAbsolutePaths()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Top = 2 }, ApparentText, "t");

        Assert.AreEqual("  4.9 KiB /work/t/a/b/two.json\n   1000 B /work/t/a/one.txt\n", text);
    }

    [TestMethod]
    public async Task Format_TopZero_PrintsAsWithoutTop()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Top = 0 }, ApparentText, "t");

        Assert.AreEqual("    5.9 KiB /a\n      300 B /.h\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_ItemCount_PrintsCountColumnWithoutTheDirectoryItself()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { ShowItemCount = true }, "t");

        Assert.AreEqual("    5.9 KiB           3 /a\n      300 B           1 /.h\n        1 B           1 /c\n", text);
    }

    [TestMethod]
    public async Task Format_ItemCountWithNoPrefix_PrintsRawSizesAndCounts()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { ShowItemCount = true, NoPrefix = true }, "t");

        Assert.AreEqual("       6000           3 /a\n        300           1 /.h\n          1           1 /c\n", text);
    }

    [TestMethod]
    public async Task Format_EmptyDirectory_PrintsTheEFlagBeforeIt()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddDirectory("/work/w/e").AddFile("/work/w/many/z1", 0).AddFile("/work/w/many/z2", 0);

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText, "w");

        Assert.AreEqual("e     512 B /e\n        0 B /many\n", text);
    }

    [TestMethod]
    public async Task Format_EmptyDirectoryWithItemCount_PrintsTheEFlagAndNoItems()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddDirectory("/work/w/e");

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText with { ShowItemCount = true }, "w");

        Assert.AreEqual("e     512 B           0 /e\n", text);
    }

    [TestMethod]
    public async Task Format_HiddenDirectoryLeftOut_PrintsTheOthers()
    {
        InMemoryScanTree tree = new InMemoryScanTree()
            .AddFile("/work/t/a/one.txt", 1000)
            .AddFile("/work/t/a/b/two.json", 5000)
            .AddFile("/work/t/c/x.yaml", 1);

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText, "t");

        Assert.AreEqual("    5.9 KiB /a\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_SI_PrintsDecimalPrefixes()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { UseSIPrefix = true }, "t");

        Assert.AreEqual("     6.0 kB /a\n      300 B /.h\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_FixedKilo_PrintsEverySizeInKiB()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { FixedUnit = FixedSizeUnit.Kilo }, "t");

        Assert.AreEqual("    5.9 KiB /a\n    0.3 KiB /.h\n    0.0 KiB /c\n", text);
    }

    [TestMethod]
    public async Task Format_ReverseSort_PrintsSmallestFirst()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { ReverseSort = true }, ApparentText, "t");

        Assert.AreEqual("        1 B /c\n      300 B /.h\n    5.9 KiB /a\n", text);
    }

    [TestMethod]
    public async Task Format_DepthTwo_PrintsEveryItemToDepthWithAbsolutePaths()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Depth = 2 }, ApparentText, "t");

        Assert.AreEqual(
            "  6.2 KiB /work/t\n  5.9 KiB /work/t/a\n  4.9 KiB /work/t/a/b\n   1000 B /work/t/a/one.txt\n"
            + "    300 B /work/t/.h\n    300 B /work/t/.h/h.txt\n      1 B /work/t/c\n      1 B /work/t/c/x.yaml\n",
            text);
    }

    [TestMethod]
    public async Task Format_OnlyJsonCounted_PrintsEmptyDirectoriesAt512Bytes()
    {
        FileTypeFilter onlyJson = new(["json"], []);

        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), onlyJson, Apparent, ApparentText, "t");

        Assert.AreEqual("    4.9 KiB /a\n      512 B /c\n      512 B /.h\n", text);
    }

    [TestMethod]
    public async Task Format_TxtExcluded_PrintsWhatIsLeft()
    {
        FileTypeFilter txtExcluded = new([], ["txt"]);

        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), txtExcluded, Apparent, ApparentText, "t");

        Assert.AreEqual("    4.9 KiB /a\n      512 B /.h\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_MinimumSize500_PrintsOnlyTheLargeDirectory()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddFile("/work/t/a/one.txt", 1000).AddFile("/work/t/a/b/two.json", 5000);

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText, "t");

        Assert.AreEqual("    5.9 KiB /a\n", text);
    }

    [TestMethod]
    public async Task Format_FileRoot_PrintsItsSizeAndName()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), new ListingOptions(), new TextListingOptions(), "t/a/one.txt");

        Assert.AreEqual("   1000 B one.txt\n", text);
    }

    [TestMethod]
    public async Task Format_DirectoryRootWithOneFile_PrintsTheFileWithoutSlash()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), new ListingOptions(), new TextListingOptions(), "t/c");

        Assert.AreEqual("        1 B x.yaml\n", text);
    }

    [TestMethod]
    public async Task Format_TwoRoots_PrintsEachAbsolutePathWithoutSlashLargestFirst()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), new ListingOptions(), new TextListingOptions(), "t/a", "t/c");

        Assert.AreEqual("    5.9 KiB /work/t/a\n        1 B /work/t/c\n", text);
    }

    [TestMethod]
    public async Task Format_IgnoredDirectoryLeftOut_PrintsTheOthers()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddFile("/work/t/c/x.yaml", 1).AddFile("/work/t/.h/h.txt", 300);

        string text = await InMemoryScanTree.FormatAsync(tree, new ListingOptions(), new TextListingOptions(), "t");

        Assert.AreEqual("      300 B /.h\n        1 B /c\n", text);
    }

    [TestMethod]
    public async Task Format_FilesWithItemCount_CountsEachFileAsOne()
    {
        string text = await InMemoryScanTree.FormatAsync(UnitsFixture(), Apparent, ApparentText with { ShowItemCount = true, NoPrefix = true }, "u");

        Assert.AreEqual("    1048576           1 f1048576\n       1536           1 f1536\n       1024           1 f1024\n       1023           1 f1023\n", text);
    }

    [TestMethod]
    public async Task Format_Units_PrintsBinaryPrefixesWithOneDecimalAndBytesBelow1024()
    {
        string text = await InMemoryScanTree.FormatAsync(UnitsFixture(), Apparent, ApparentText, "u");

        Assert.AreEqual("    1.0 MiB f1048576\n    1.5 KiB f1536\n    1.0 KiB f1024\n     1023 B f1023\n", text);
    }

    [TestMethod]
    public async Task Format_UnitsWithSI_Prints1023BytesAsOneKilobyte()
    {
        string text = await InMemoryScanTree.FormatAsync(UnitsFixture(), Apparent, ApparentText with { UseSIPrefix = true }, "u");

        Assert.AreEqual("     1.0 MB f1048576\n     1.5 kB f1536\n     1.0 kB f1024\n     1.0 kB f1023\n", text);
    }

    [TestMethod]
    public async Task Format_BlockSizeUnitWithoutNumber_PrintsRoundedUpBlocksAndUnit()
    {
        string text = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { BlockSize = 1000, BlockSuffix = "kB" }, "t");

        Assert.AreEqual("        6kB /a\n        1kB /.h\n        1kB /c\n", text);
    }

    [TestMethod]
    public async Task Format_ManyItems_PrintsCountWithKiloSuffix()
    {
        InMemoryScanTree tree = new();
        for (int index = 1; index <= 1250; index++)
        {
            tree.AddFile($"/work/w/many/f{index}", 0);
        }

        string text = await InMemoryScanTree.FormatAsync(tree, Apparent, ApparentText with { ShowItemCount = true }, "w");

        Assert.AreEqual("        0 B        1.2k /many\n", text);
    }

    [TestMethod]
    public void FormatLines_NullListing_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => TextListingFormatter.FormatLines(null!, new TextListingOptions()));
    }

    [TestMethod]
    public void FormatLines_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => TextListingFormatter.FormatLines(new DiskListing(ListingKind.Total, [], false), null!));
    }

    private static InMemoryScanTree UnitsFixture() => new InMemoryScanTree()
        .AddFile("/work/u/f1048576", 1048576)
        .AddFile("/work/u/f1536", 1536)
        .AddFile("/work/u/f1024", 1024)
        .AddFile("/work/u/f1023", 1023);
}
