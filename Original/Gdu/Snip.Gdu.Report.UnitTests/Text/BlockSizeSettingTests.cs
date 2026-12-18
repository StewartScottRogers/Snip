using Snip.Gdu.Analysis;

namespace Snip.Gdu.Report.Text;

/// <summary>gdu 6.0.0's BLOCK_SIZE and BLOCKSIZE, as the pinned binary printed fixture t with <c>-npa</c> (and <c>-npaC</c>) to a pipe.</summary>
[TestClass]
public sealed class BlockSizeSettingTests
{
    private static readonly ListingOptions Apparent = new() { ShowApparentSize = true };

    private static readonly TextListingOptions ApparentText = new() { ShowApparentSize = true };

    [TestMethod]
    [DataRow("", 1L)]
    [DataRow("k", 1024L)]
    [DataRow("K", 1024L)]
    [DataRow("Ki", 1024L)]
    [DataRow("KiB", 1024L)]
    [DataRow("kB", 1000L)]
    [DataRow("M", 1048576L)]
    [DataRow("Mi", 1048576L)]
    [DataRow("MiB", 1048576L)]
    [DataRow("MB", 1000000L)]
    [DataRow("G", 1073741824L)]
    [DataRow("Gi", 1073741824L)]
    [DataRow("GiB", 1073741824L)]
    [DataRow("GB", 1000000000L)]
    [DataRow("T", 1099511627776L)]
    [DataRow("Ti", 1099511627776L)]
    [DataRow("TiB", 1099511627776L)]
    [DataRow("TB", 1000000000000L)]
    [DataRow("P", 1125899906842624L)]
    [DataRow("Pi", 1125899906842624L)]
    [DataRow("PiB", 1125899906842624L)]
    [DataRow("PB", 1000000000000000L)]
    [DataRow("E", 1152921504606846976L)]
    [DataRow("Ei", 1152921504606846976L)]
    [DataRow("EiB", 1152921504606846976L)]
    [DataRow("EB", 1000000000000000000L)]
    public void TryParse_CountAndUnit_MultipliesCountByUnitWithoutSuffix(string unit, long multiplier)
    {
        bool parsed = BlockSizeSetting.TryParse("3" + unit, out long blockSize, out string suffix);

        Assert.IsTrue(parsed);
        Assert.AreEqual(3 * multiplier, blockSize);
        Assert.AreEqual(string.Empty, suffix);
    }

    [TestMethod]
    [DataRow("k", 1024L)]
    [DataRow("kB", 1000L)]
    [DataRow("MiB", 1048576L)]
    [DataRow("EB", 1000000000000000000L)]
    public void TryParse_UnitWithoutCount_IsOneUnitWithTheUnitAsSuffix(string unit, long multiplier)
    {
        bool parsed = BlockSizeSetting.TryParse(unit, out long blockSize, out string suffix);

        Assert.IsTrue(parsed);
        Assert.AreEqual(multiplier, blockSize);
        Assert.AreEqual(unit, suffix);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("0")]
    [DataRow("0k")]
    [DataRow("x")]
    [DataRow("m")]
    [DataRow("kb")]
    [DataRow("1 k")]
    [DataRow("+1k")]
    [DataRow("-1")]
    [DataRow("1.5k")]
    [DataRow("99999999999999999999")]
    [DataRow("9E")]
    [DataRow("9223372036854775808")]
    public void TryParse_ValueGduCannotRead_ReturnsFalseAndNoBlockSize(string value)
    {
        bool parsed = BlockSizeSetting.TryParse(value, out long blockSize, out string suffix);

        Assert.IsFalse(parsed);
        Assert.AreEqual(0L, blockSize);
        Assert.AreEqual(string.Empty, suffix);
    }

    [TestMethod]
    public void TryParse_LargestCountThatFits_ReadsIt()
    {
        bool parsed = BlockSizeSetting.TryParse("9223372036854775807", out long blockSize, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(long.MaxValue, blockSize);
    }

    [TestMethod]
    public void TryParse_LeadingZeros_ReadsCount()
    {
        bool parsed = BlockSizeSetting.TryParse("007k", out long blockSize, out _);

        Assert.IsTrue(parsed);
        Assert.AreEqual(7168L, blockSize);
    }

    [TestMethod]
    public void TryParse_NullValue_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BlockSizeSetting.TryParse(null!, out _, out _));
    }

    [TestMethod]
    public void ApplyFromEnvironment_NeitherSet_ReturnsOptionsUnchanged()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables());

        Assert.AreEqual(ApparentText, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_HumanReadable_ReturnsOptionsUnchanged()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "human-readable", blocksize: "k"));

        Assert.AreEqual(ApparentText, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_Si_TurnsOnSIPrefix()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "si"));

        Assert.AreEqual(ApparentText with { UseSIPrefix = true }, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_InvalidBlockSize_IsIgnoredWithoutReadingBlocksize()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "x", blocksize: "k"));

        Assert.AreEqual(ApparentText, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_EmptyBlockSize_IsIgnoredWithoutReadingBlocksize()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: string.Empty, blocksize: "k"));

        Assert.AreEqual(ApparentText, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_BothSet_BlockSizeWins()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "2k", blocksize: "kB"));

        Assert.AreEqual(ApparentText with { BlockSize = 2048 }, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_OnlyBlocksize_ReadsBlocksize()
    {
        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blocksize: "k"));

        Assert.AreEqual(ApparentText with { BlockSize = 1024, BlockSuffix = "k" }, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_FixedUnit_ReadsNothing()
    {
        TextListingOptions kilo = ApparentText with { FixedUnit = FixedSizeUnit.Kilo };

        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(kilo, Variables(blockSize: "kB"));

        Assert.AreEqual(kilo, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_NoPrefix_ReadsNothing()
    {
        TextListingOptions noPrefix = ApparentText with { NoPrefix = true };

        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(noPrefix, Variables(blockSize: "kB"));

        Assert.AreEqual(noPrefix, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_SIPrefix_ReadsNothing()
    {
        TextListingOptions si = ApparentText with { UseSIPrefix = true };

        TextListingOptions applied = BlockSizeSetting.ApplyFromEnvironment(si, Variables(blockSize: "kB"));

        Assert.AreEqual(si, applied);
    }

    [TestMethod]
    public void ApplyFromEnvironment_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BlockSizeSetting.ApplyFromEnvironment(null!, Variables()));
        Assert.ThrowsExactly<ArgumentNullException>(() => BlockSizeSetting.ApplyFromEnvironment(ApparentText, null!));
    }

    [TestMethod]
    public async Task ApplyFromEnvironment_KiloBytesUnit_ListsBlockCountsWithUnit()
    {
        TextListingOptions text = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "kB"));

        string listing = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, text, "t");

        Assert.AreEqual("        6kB /a\n        1kB /.h\n        1kB /c\n", listing);
    }

    [TestMethod]
    public async Task ApplyFromEnvironment_KiloBytesUnitSummarized_ListsBlockCountWithUnit()
    {
        TextListingOptions text = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "kB"));

        string listing = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent with { Summarize = true }, text, "t");

        Assert.AreEqual("      7kB t\n", listing);
    }

    [TestMethod]
    public async Task ApplyFromEnvironment_CountWithItemCount_ListsBareBlockCounts()
    {
        TextListingOptions text = BlockSizeSetting.ApplyFromEnvironment(ApparentText with { ShowItemCount = true }, Variables(blockSize: "1000"));

        string listing = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, text, "t");

        Assert.AreEqual("          6           3 /a\n          1           1 /.h\n          1           1 /c\n", listing);
    }

    [TestMethod]
    public async Task ApplyFromEnvironment_Si_ListsDecimalPrefixes()
    {
        TextListingOptions text = BlockSizeSetting.ApplyFromEnvironment(ApparentText, Variables(blockSize: "si"));

        string listing = await InMemoryScanTree.FormatAsync(InMemoryScanTree.FixtureT(), Apparent, text, "t");

        Assert.AreEqual("     6.0 kB /a\n      300 B /.h\n        1 B /c\n", listing);
    }

    private static Func<string, string?> Variables(string? blockSize = null, string? blocksize = null) =>
        name => name switch
        {
            "BLOCK_SIZE" => blockSize,
            "BLOCKSIZE" => blocksize,
            _ => throw new AssertFailedException("Read an unexpected variable: " + name),
        };
}
