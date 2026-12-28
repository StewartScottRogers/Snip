namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class EntrySizeFormatterTests
{
    [TestMethod]
    [DataRow(0L, "0")]
    [DataRow(1L, "1")]
    [DataRow(999L, "999")]
    [DataRow(1000L, "1.0k")]
    [DataRow(1023L, "1.0k")]
    [DataRow(1049L, "1.0k")]
    [DataRow(1050L, "1.1k")]
    [DataRow(1250L, "1.2k")]
    [DataRow(1280L, "1.3k")]
    [DataRow(1750L, "1.8k")]
    [DataRow(1949L, "1.9k")]
    [DataRow(1950L, "1.9k")]
    [DataRow(9950L, "9.9k")]
    [DataRow(9999L, "10.0k")]
    [DataRow(10000L, "10k")]
    [DataRow(98500L, "99k")]
    [DataRow(99499L, "99k")]
    [DataRow(99500L, "100k")]
    [DataRow(999499L, "999k")]
    [DataRow(999500L, "1,000k")]
    [DataRow(1000000L, "1.0M")]
    [DataRow(1500000L, "1.5M")]
    [DataRow(99500000L, "100M")]
    [DataRow(123456789L, "123M")]
    [DataRow(1000000000L, "1.0G")]
    [DataRow(long.MaxValue, "9.2E")]
    public void FormatBytes_Decimal_MatchesEza(long bytes, string expected)
    {
        string text = EntrySizeFormatter.FormatBytes(bytes, SizeFormat.Decimal, groupsDigits: true);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(999L, "999")]
    [DataRow(1000L, "1,000")]
    [DataRow(1023L, "1,023")]
    [DataRow(1024L, "1.0Ki")]
    [DataRow(1099L, "1.1Ki")]
    [DataRow(1280L, "1.2Ki")]
    [DataRow(1792L, "1.8Ki")]
    [DataRow(2560L, "2.5Ki")]
    [DataRow(9949L, "9.7Ki")]
    [DataRow(9999L, "9.8Ki")]
    [DataRow(10239L, "10.0Ki")]
    [DataRow(10240L, "10Ki")]
    [DataRow(99499L, "97Ki")]
    [DataRow(100864L, "99Ki")]
    [DataRow(999499L, "976Ki")]
    [DataRow(1048576L, "1.0Mi")]
    [DataRow(1500000L, "1.4Mi")]
    [DataRow(10000000L, "9.5Mi")]
    [DataRow(123456789L, "118Mi")]
    [DataRow(1000000000L, "954Mi")]
    [DataRow(long.MaxValue, "8.0Ei")]
    public void FormatBytes_Binary_MatchesEza(long bytes, string expected)
    {
        string text = EntrySizeFormatter.FormatBytes(bytes, SizeFormat.Binary, groupsDigits: true);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(6L, "6")]
    [DataRow(1000L, "1,000")]
    [DataRow(1048576L, "1,048,576")]
    [DataRow(1000000000L, "1,000,000,000")]
    public void FormatBytes_Bytes_GroupsThousands(long bytes, string expected)
    {
        string text = EntrySizeFormatter.FormatBytes(bytes, SizeFormat.Bytes, groupsDigits: true);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(5063L, SizeFormat.Bytes, "5063")]
    [DataRow(1234567L, SizeFormat.Bytes, "1234567")]
    [DataRow(long.MaxValue, SizeFormat.Bytes, "9223372036854775807")]
    [DataRow(999500L, SizeFormat.Decimal, "1000k")]
    [DataRow(999500000L, SizeFormat.Decimal, "1000M")]
    [DataRow(1000L, SizeFormat.Binary, "1000")]
    [DataRow(1047552L, SizeFormat.Binary, "1023Ki")]
    [DataRow(1060000000L, SizeFormat.Binary, "1011Mi")]
    public void FormatBytes_WithoutDigitGrouping_MatchesEzaOnLinux(long bytes, SizeFormat format, string expected)
    {
        string text = EntrySizeFormatter.FormatBytes(bytes, format, groupsDigits: false);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    [DataRow(true, "5,063", "8,192")]
    [DataRow(false, "5063", "8192")]
    public void FormatSizeAndBlocks_Bytes_GroupDigitsOnlyWhenAsked(bool groupsDigits, string size, string blocks)
    {
        EntryMetadata entry = new(EntryKind.File, 5063) { AllocatedBytes = 8192 };

        Assert.AreEqual(size, EntrySizeFormatter.FormatSize(entry, SizeFormat.Bytes, groupsDigits));
        Assert.AreEqual(blocks, EntrySizeFormatter.FormatBlocks(entry, SizeFormat.Bytes, groupsDigits));
    }

    [TestMethod]
    public void FormatSize_File_FormatsLength()
    {
        EntryMetadata entry = new(EntryKind.File, 2000);

        string text = EntrySizeFormatter.FormatSize(entry, SizeFormat.Decimal, groupsDigits: true);

        Assert.AreEqual("2.0k", text);
    }

    [TestMethod]
    [DataRow(EntryKind.Directory)]
    [DataRow(EntryKind.Symlink)]
    [DataRow(EntryKind.Pipe)]
    [DataRow(EntryKind.Socket)]
    public void FormatSize_NotAFileOrDevice_IsHyphen(EntryKind kind)
    {
        EntryMetadata entry = new(kind, 4096);

        string text = EntrySizeFormatter.FormatSize(entry, SizeFormat.Bytes, groupsDigits: true);

        Assert.AreEqual("-", text);
    }

    [TestMethod]
    [DataRow(EntryKind.CharacterDevice, 1, 3, "1,3")]
    [DataRow(EntryKind.BlockDevice, 7, 0, "7,0")]
    public void FormatSize_Device_IsMajorCommaMinor(EntryKind kind, int major, int minor, string expected)
    {
        EntryMetadata entry = new(kind, 0) { DeviceMajor = major, DeviceMinor = minor };

        string text = EntrySizeFormatter.FormatSize(entry, SizeFormat.Decimal, groupsDigits: true);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void FormatBlocks_FileWithAllocation_FormatsAllocatedBytes()
    {
        EntryMetadata entry = new(EntryKind.File, 2000) { AllocatedBytes = 4096 };

        Assert.AreEqual("4.1k", EntrySizeFormatter.FormatBlocks(entry, SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("4.0Ki", EntrySizeFormatter.FormatBlocks(entry, SizeFormat.Binary, groupsDigits: true));
    }

    [TestMethod]
    public void FormatBlocks_DirectoryOrNoAllocation_IsHyphen()
    {
        EntryMetadata directory = new(EntryKind.Directory, 4096) { AllocatedBytes = 4096 };
        EntryMetadata windowsFile = new(EntryKind.File, 6);

        Assert.AreEqual("-", EntrySizeFormatter.FormatBlocks(directory, SizeFormat.Decimal, groupsDigits: true));
        Assert.AreEqual("-", EntrySizeFormatter.FormatBlocks(windowsFile, SizeFormat.Decimal, groupsDigits: true));
    }

    [TestMethod]
    public void FormatSizeAndBlocks_NullEntry_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => EntrySizeFormatter.FormatSize(null!, SizeFormat.Decimal, groupsDigits: true));
        Assert.ThrowsExactly<ArgumentNullException>(() => EntrySizeFormatter.FormatBlocks(null!, SizeFormat.Decimal, groupsDigits: true));
    }
}
