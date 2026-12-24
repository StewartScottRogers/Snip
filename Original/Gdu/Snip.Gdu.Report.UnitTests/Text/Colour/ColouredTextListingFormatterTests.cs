using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Text.Colour;

/// <summary>gdu 6.0.0's terminal listing, measured from the pinned Linux release on a pseudo-terminal (util-linux <c>script</c> with <c>stty -onlcr</c>, <c>TERM=xterm-256color</c>, an empty <c>--config-file</c>, <c>-npa</c>) on Gdu.md's fixtures, the absolute paths rewritten under /work.</summary>
[TestClass]
public sealed class ColouredTextListingFormatterTests
{
    private static readonly ListingOptions Apparent = new() { ShowApparentSize = true };

    private static readonly TextListingOptions ApparentText = new() { ShowApparentSize = true };

    [TestMethod]
    public async Task Format_DirectoryChildren_PaintsSizeNumbersAndSlashedDirectoryNames()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "    \u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/a\u001b[0;22m\n      \u001b[33;1m300\u001b[0;22m B \u001b[34;1m/.h\u001b[0;22m\n        \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_ItemCount_PaintsCountNumbersInRed()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { ShowItemCount = true }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "    \u001b[33;1m5.9\u001b[0;22m KiB           \u001b[31;1m3\u001b[0;22m \u001b[34;1m/a\u001b[0;22m\n      \u001b[33;1m300\u001b[0;22m B           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/.h\u001b[0;22m\n        \u001b[33;1m1\u001b[0;22m B           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_ItemCountWithNoPrefix_PaintsRawSizesWhole()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { ShowItemCount = true, NoPrefix = true }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "       \u001b[33;1m6000\u001b[0;22m           \u001b[31;1m3\u001b[0;22m \u001b[34;1m/a\u001b[0;22m\n        \u001b[33;1m300\u001b[0;22m           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/.h\u001b[0;22m\n          \u001b[33;1m1\u001b[0;22m           \u001b[31;1m1\u001b[0;22m \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_NoPrefix_PaintsRawByteCounts()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { NoPrefix = true }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "       \u001b[33;1m6000\u001b[0;22m \u001b[34;1m/a\u001b[0;22m\n        \u001b[33;1m300\u001b[0;22m \u001b[34;1m/.h\u001b[0;22m\n          \u001b[33;1m1\u001b[0;22m \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_ManyItems_PaintsCountNumberBeforeKiloSuffix()
    {
        InMemoryScanTree tree = new();
        for (int index = 1; index <= 1250; index++)
        {
            tree.AddFile($"/work/w/many/f{index}", 0);
        }

        string text = await FormatAsync(tree, Apparent, ApparentText with { ShowItemCount = true }, BoldColourText.Escaped, "w");

        Assert.AreEqual("        \u001b[33;1m0\u001b[0;22m B        \u001b[31;1m1.2\u001b[0;22mk \u001b[34;1m/many\u001b[0;22m\n", text);
    }

    [TestMethod]
    public async Task Format_TopTwo_PrintsPaintedSizeAndPlainFilePaths()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Top = 2 }, ApparentText, BoldColourText.Escaped, "t");

        Assert.AreEqual("\u001b[33;1m4.9\u001b[0;22m KiB /work/t/a/b/two.json\n\u001b[33;1m1000\u001b[0;22m B /work/t/a/one.txt\n", text);
    }

    [TestMethod]
    public async Task Format_DepthTwo_PaintsDirectoryPathsInBlue()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Depth = 2 }, ApparentText, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "\u001b[33;1m6.2\u001b[0;22m KiB \u001b[34;1m/work/t\u001b[0;22m\n\u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/work/t/a\u001b[0;22m\n\u001b[33;1m4.9\u001b[0;22m KiB \u001b[34;1m/work/t/a/b\u001b[0;22m\n"
            + "\u001b[33;1m1000\u001b[0;22m B /work/t/a/one.txt\n \u001b[33;1m300\u001b[0;22m B \u001b[34;1m/work/t/.h\u001b[0;22m\n \u001b[33;1m300\u001b[0;22m B /work/t/.h/h.txt\n"
            + "   \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/work/t/c\u001b[0;22m\n   \u001b[33;1m1\u001b[0;22m B /work/t/c/x.yaml\n",
            text);
    }

    [TestMethod]
    public async Task Format_Summarize_PrintsPaintedTotalAndPlainName()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Summarize = true }, ApparentText, BoldColourText.Escaped, "t");

        Assert.AreEqual("\u001b[33;1m6.2\u001b[0;22m KiB t\n", text);
    }

    [TestMethod]
    public async Task Format_FileRoot_PrintsPaintedSizeAndName()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText, BoldColourText.Escaped, "t/a/one.txt");

        Assert.AreEqual("\u001b[33;1m1000\u001b[0;22m B one.txt\n", text);
    }

    [TestMethod]
    public async Task Format_DirectoryRootWithOneFile_PrintsTheFileUnpainted()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText, BoldColourText.Escaped, "t/c");

        Assert.AreEqual("        \u001b[33;1m1\u001b[0;22m B x.yaml\n", text);
    }

    [TestMethod]
    public async Task Format_TwoRoots_PaintsAbsolutePathsWithoutSlash()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText, BoldColourText.Escaped, "t/a", "t/c");

        Assert.AreEqual("    \u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/work/t/a\u001b[0;22m\n        \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/work/t/c\u001b[0;22m\n", text);
    }

    [TestMethod]
    public async Task Format_SI_PaintsDecimalNumbers()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { UseSIPrefix = true }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "     \u001b[33;1m6.0\u001b[0;22m kB \u001b[34;1m/a\u001b[0;22m\n      \u001b[33;1m300\u001b[0;22m B \u001b[34;1m/.h\u001b[0;22m\n        \u001b[33;1m1\u001b[0;22m B \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_FixedKilo_PaintsNumberBeforeKiB()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { FixedUnit = FixedSizeUnit.Kilo }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "    \u001b[33;1m5.9\u001b[0;22m KiB \u001b[34;1m/a\u001b[0;22m\n    \u001b[33;1m0.3\u001b[0;22m KiB \u001b[34;1m/.h\u001b[0;22m\n    \u001b[33;1m0.0\u001b[0;22m KiB \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_Units_PaintsFilesSizesAndLeavesFileNamesPlain()
    {
        InMemoryScanTree tree = new InMemoryScanTree()
            .AddFile("/work/u/f1048576", 1048576)
            .AddFile("/work/u/f1536", 1536)
            .AddFile("/work/u/f1024", 1024)
            .AddFile("/work/u/f1023", 1023);

        string text = await FormatAsync(tree, Apparent, ApparentText, BoldColourText.Escaped, "u");

        Assert.AreEqual(
            "    \u001b[33;1m1.0\u001b[0;22m MiB f1048576\n    \u001b[33;1m1.5\u001b[0;22m KiB f1536\n    \u001b[33;1m1.0\u001b[0;22m KiB f1024\n     \u001b[33;1m1023\u001b[0;22m B f1023\n",
            text);
    }

    [TestMethod]
    public async Task Format_FilesWithItemCount_PaintsEachFileCountAsOne()
    {
        InMemoryScanTree tree = new InMemoryScanTree()
            .AddFile("/work/u/f1048576", 1048576)
            .AddFile("/work/u/f1536", 1536)
            .AddFile("/work/u/f1024", 1024)
            .AddFile("/work/u/f1023", 1023);

        string text = await FormatAsync(tree, Apparent, ApparentText with { ShowItemCount = true, NoPrefix = true }, BoldColourText.Escaped, "u");

        Assert.AreEqual(
            "    \u001b[33;1m1048576\u001b[0;22m           \u001b[31;1m1\u001b[0;22m f1048576\n       \u001b[33;1m1536\u001b[0;22m           \u001b[31;1m1\u001b[0;22m f1536\n"
            + "       \u001b[33;1m1024\u001b[0;22m           \u001b[31;1m1\u001b[0;22m f1024\n       \u001b[33;1m1023\u001b[0;22m           \u001b[31;1m1\u001b[0;22m f1023\n",
            text);
    }

    [TestMethod]
    public async Task Format_BlockSizeUnitWithoutNumber_PaintsCountAndUnitWhole()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { BlockSize = 1000, BlockSuffix = "kB" }, BoldColourText.Escaped, "t");

        Assert.AreEqual(
            "        \u001b[33;1m6kB\u001b[0;22m \u001b[34;1m/a\u001b[0;22m\n        \u001b[33;1m1kB\u001b[0;22m \u001b[34;1m/.h\u001b[0;22m\n        \u001b[33;1m1kB\u001b[0;22m \u001b[34;1m/c\u001b[0;22m\n",
            text);
    }

    [TestMethod]
    public async Task Format_PlainItemCount_KeepsTheWideColumnsWithoutEscapes()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent, ApparentText with { ShowItemCount = true }, BoldColourText.Plain, "t");

        Assert.AreEqual(
            "                  5.9 KiB                         3 /a\n                    300 B                         1 /.h\n                      1 B                         1 /c\n",
            text);
    }

    [TestMethod]
    public async Task Format_PlainDepthOne_KeepsTheWidePathColumn()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Depth = 1 }, ApparentText, BoldColourText.Plain, "t");

        Assert.AreEqual("             6.2 KiB /work/t\n             5.9 KiB /work/t/a\n               300 B /work/t/.h\n                 1 B /work/t/c\n", text);
    }

    [TestMethod]
    public async Task Format_PlainSummarize_KeepsTheWidePathColumn()
    {
        string text = await FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Summarize = true }, ApparentText, BoldColourText.Plain, "t");

        Assert.AreEqual("             6.2 KiB t\n", text);
    }

    [TestMethod]
    public async Task Format_DiskUsage_PrintsDiskUsageWithoutApparentSize()
    {
        InMemoryScanTree tree = new InMemoryScanTree().AddFile("/work/d/one.txt", 1000);

        string text = await FormatAsync(tree, new ListingOptions(), new TextListingOptions(), BoldColourText.Escaped, "d");

        Assert.AreEqual("     \u001b[33;1m1000\u001b[0;22m B one.txt\n", text);
    }

    [TestMethod]
    public void FormatLines_NullListing_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredTextListingFormatter.FormatLines(null!, new TextListingOptions(), BoldColourText.Escaped));
    }

    [TestMethod]
    public void FormatLines_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredTextListingFormatter.FormatLines(EmptyTotal(), null!, BoldColourText.Escaped));
    }

    [TestMethod]
    public void FormatLines_NullColours_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => ColouredTextListingFormatter.FormatLines(EmptyTotal(), new TextListingOptions(), null!));
    }

    private static DiskListing EmptyTotal() => new(ListingKind.Total, [], false);

    private static async Task<string> FormatAsync(InMemoryScanTree tree, ListingOptions listingOptions, TextListingOptions textOptions, BoldColourText colours, params string[] paths)
    {
        ScanOutcome outcome = await new DirectoryScanner(tree, IncludeEverythingScanFilter.Instance, new ScanOptions { Sequential = true }).ScanAsync(paths, CancellationToken.None);
        DiskListing listing = DiskListingSelector.Select(outcome.Root!, listingOptions with { DirectorySeparator = '/' });
        return string.Concat(ColouredTextListingFormatter.FormatLines(listing, textOptions, colours));
    }
}
