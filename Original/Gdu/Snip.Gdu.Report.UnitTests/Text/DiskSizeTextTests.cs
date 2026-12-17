namespace Snip.Gdu.Report.Text;

/// <summary>gdu 6.0.0's size column, measured with -npa on files of these sizes.</summary>
[TestClass]
public sealed class DiskSizeTextTests
{
    [TestMethod]
    [DataRow(0L, "0 B")]
    [DataRow(1023L, "1023 B")]
    [DataRow(1024L, "1.0 KiB")]
    [DataRow(1126L, "1.1 KiB")]
    [DataRow(1152L, "1.1 KiB")]
    [DataRow(1250L, "1.2 KiB")]
    [DataRow(1280L, "1.2 KiB")]
    [DataRow(1536L, "1.5 KiB")]
    [DataRow(3584L, "3.5 KiB")]
    [DataRow(1048576L, "1.0 MiB")]
    [DataRow(1L << 30, "1.0 GiB")]
    [DataRow(1L << 40, "1.0 TiB")]
    [DataRow(1L << 50, "1.0 PiB")]
    [DataRow(1L << 60, "1.0 EiB")]
    public void Format_BinaryPrefix_PrintsLargestPrefixWithOneDecimal(long size, string expected)
    {
        Assert.AreEqual(expected, DiskSizeText.Format(size, new TextListingOptions()));
    }

    [TestMethod]
    [DataRow(999L, "999 B")]
    [DataRow(1023L, "1.0 kB")]
    [DataRow(1126L, "1.1 kB")]
    [DataRow(1150L, "1.1 kB")]
    [DataRow(1152L, "1.2 kB")]
    [DataRow(1250L, "1.2 kB")]
    [DataRow(1280L, "1.3 kB")]
    [DataRow(1350L, "1.4 kB")]
    [DataRow(2650L, "2.6 kB")]
    [DataRow(3584L, "3.6 kB")]
    [DataRow(1048576L, "1.0 MB")]
    [DataRow(1_000_000_000L, "1.0 GB")]
    [DataRow(1_000_000_000_000L, "1.0 TB")]
    [DataRow(1_000_000_000_000_000L, "1.0 PB")]
    [DataRow(1_000_000_000_000_000_000L, "1.0 EB")]
    public void Format_SIPrefix_PrintsLargestDecimalPrefixWithOneDecimal(long size, string expected)
    {
        Assert.AreEqual(expected, DiskSizeText.Format(size, new TextListingOptions { UseSIPrefix = true }));
    }

    [TestMethod]
    [DataRow(999L, FixedSizeUnit.Kilo, false, "1.0 KiB")]
    [DataRow(1L, FixedSizeUnit.Kilo, false, "0.0 KiB")]
    [DataRow(999L, FixedSizeUnit.Kilo, true, "1.0 kB")]
    [DataRow(1280L, FixedSizeUnit.Kilo, true, "1.3 kB")]
    [DataRow(1048576L, FixedSizeUnit.Mega, false, "1.0 MiB")]
    [DataRow(1048576L, FixedSizeUnit.Mega, true, "1.0 MB")]
    [DataRow(1048576L, FixedSizeUnit.Giga, false, "0.0 GiB")]
    [DataRow(1_500_000_000L, FixedSizeUnit.Giga, true, "1.5 GB")]
    public void Format_FixedUnit_PrintsEverySizeInThatUnit(long size, FixedSizeUnit unit, bool useSI, string expected)
    {
        Assert.AreEqual(expected, DiskSizeText.Format(size, new TextListingOptions { FixedUnit = unit, UseSIPrefix = useSI }));
    }

    [TestMethod]
    public void Format_NoPrefix_PrintsRawNumberWhateverElseIsSet()
    {
        Assert.AreEqual("1048576", DiskSizeText.Format(1048576, new TextListingOptions { NoPrefix = true, UseSIPrefix = true, FixedUnit = FixedSizeUnit.Kilo }));
    }

    [TestMethod]
    [DataRow(0L, 1000L, "", "0")]
    [DataRow(1L, 1000L, "", "1")]
    [DataRow(1000L, 1000L, "", "1")]
    [DataRow(6000L, 1000L, "kB", "6kB")]
    [DataRow(6372L, 1000L, "kB", "7kB")]
    public void Format_BlockSize_PrintsRoundedUpBlockCountAndSuffix(long size, long blockSize, string suffix, string expected)
    {
        Assert.AreEqual(expected, DiskSizeText.Format(size, new TextListingOptions { BlockSize = blockSize, BlockSuffix = suffix }));
    }

    [TestMethod]
    public void Format_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DiskSizeText.Format(1, null!));
    }
}
