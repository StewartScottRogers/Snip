using System.Buffers.Binary;

namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class ZipCentralDirectoryTests
{
    [TestMethod]
    public void ReadEntries_WholeArchive_GivesEveryEntryInOrder()
    {
        byte[] zip = ArchiveBytes.Zip(ArchiveBytes.ZipEntry("a/ü.txt", 100, 60, comment: "note"), ArchiveBytes.ZipEntry("b/"));

        List<ZipEntry> entries = Read(zip);

        CollectionAssert.AreEqual(
            new List<ZipEntry> { new("a/ü.txt", false, 100, 60, ArchiveBytes.Modified), new("b/", true, 0, 0, ArchiveBytes.Modified) },
            entries);
    }

    [TestMethod]
    [DataRow(0, 0x10u, true)]
    [DataRow(11, 0x10u, true)]
    [DataRow(14, 0x10u, true)]
    [DataRow(0, 0x41ed0000u, false)]
    [DataRow(3, 0x41ed0000u, true)]
    [DataRow(19, 0x41ed0000u, true)]
    [DataRow(3, 0x81a40010u, false)]
    [DataRow(7, 0x41ed0010u, false)]
    public void ReadEntries_Attributes_MeanWhatTheSystemTheyComeFromSays(int system, uint attributes, bool isDirectory)
    {
        byte[] zip = ArchiveBytes.Zip(ArchiveBytes.ZipEntry("d", system: (byte)system, attributes: attributes));

        Assert.AreEqual(isDirectory, Read(zip).Single().IsDirectory);
    }

    [TestMethod]
    public void ReadEntries_DataBeforeTheZipData_IsPassedOver()
    {
        byte[] zip = [.. new byte[700], .. ArchiveBytes.Zip(ArchiveBytes.ZipEntry("f"))];

        Assert.AreEqual("f", Read(zip).Single().Path);
    }

    [TestMethod]
    public void ReadEntries_EndRecordWrongAboutTheSize_ReadsFromTheOffsetWhenAnEntryIsThere()
    {
        byte[] entry = ArchiveBytes.ZipEntry("f");
        byte[] zip = [.. entry, .. ArchiveBytes.ZipEnd(1, (uint)entry.Length - 5)];

        Assert.AreEqual("f", Read(zip).Single().Path);
    }

    [TestMethod]
    public void ReadEntries_CommentAfterTheEnd_IsPassedOver()
    {
        byte[] entry = ArchiveBytes.ZipEntry("f");

        Assert.HasCount(1, Read([.. entry, .. ArchiveBytes.ZipEnd(1, (uint)entry.Length, comment: "hello")]));
        Assert.HasCount(1, Read([.. entry, .. ArchiveBytes.ZipEnd(1, (uint)entry.Length, comment: new string('c', 5000))]));
    }

    [TestMethod]
    public void ReadEntries_DamagedArchive_IsRefused()
    {
        byte[] entry = ArchiveBytes.ZipEntry("name");
        uint length = (uint)entry.Length;

        AssertRefused([]);
        AssertRefused("PK\u0005\u0006"u8.ToArray());
        AssertRefused(new byte[70_000]);
        AssertRefused([.. entry, .. ArchiveBytes.ZipEnd(1, length, commentLength: 3)]);
        AssertRefused([.. entry, .. ArchiveBytes.ZipEnd(2, length)]);
        AssertRefused([.. entry, .. ArchiveBytes.ZipEnd(1, length + 1)]);
        AssertRefused([.. entry[..^2], .. ArchiveBytes.ZipEnd(1, 20, directoryOffset: 9)]);
    }

    [TestMethod]
    public void ReadEntries_EntryCutOffByTheEndOfTheFile_IsNotAnEntry()
    {
        byte[] cutInTheName = ArchiveBytes.ZipEntry(new string('n', 200))[..60];

        AssertRefused([.. cutInTheName, .. ArchiveBytes.ZipEnd(1, 60)]);
    }

    [TestMethod]
    public void ReadEntries_CountOver16Bits_IsComparedByItsLowBits()
    {
        byte[] entry = ArchiveBytes.ZipEntry("f");
        byte[] entries = [.. Enumerable.Repeat(entry, 65_537).SelectMany(bytes => bytes)];

        Assert.HasCount(65_537, Read([.. entries, .. ArchiveBytes.ZipEnd(1, (uint)entries.Length)]));
    }

    [TestMethod]
    public void ReadEntries_Zip64_ReadsItsOwnEndRecord()
    {
        byte[] entry = ArchiveBytes.ZipEntry("f");

        Assert.AreEqual("f", Read(Zip64(entry)).Single().Path);
        Assert.HasCount(1, Read([.. entry, .. ArchiveBytes.ZipEnd(1, (uint)entry.Length)]));
        AssertRefused(Zip64(entry, signature: "PKxx"));
        AssertRefused(Zip64(entry, size: ulong.MaxValue));
        AssertRefused(Zip64(entry, offset: ulong.MaxValue));
        AssertRefused(Zip64(entry, position: 100_000));
    }

    [TestMethod]
    public void ReadEntries_FullEndRecordWithoutAZip64One_IsTakenAsItIs()
    {
        byte[] entry = ArchiveBytes.ZipEntry("f");

        AssertRefused(ArchiveBytes.ZipEnd(0xffff, 0));
        AssertRefused([.. entry, .. ArchiveBytes.ZipEnd(0xffff, (uint)entry.Length)]);
        AssertRefused([.. entry, .. ArchiveBytes.ZipEnd(1, uint.MaxValue)]);
        Assert.HasCount(1, Read([.. entry, .. ArchiveBytes.ZipEnd(1, (uint)entry.Length, directoryOffset: uint.MaxValue)]));
        AssertRefused(Zip64(entry, firstDisk: 1));
        AssertRefused(Zip64(entry, disks: 2));
        AssertRefused(Zip64(entry, position: -1));
    }

    [TestMethod]
    public void ReadEntries_SizesFromZip64_FitALong()
    {
        byte[] sizes = [.. BitConverter.GetBytes(5_000_000_000), .. BitConverter.GetBytes(ulong.MaxValue), .. new byte[8]];
        byte[] entry = ArchiveBytes.ZipEntry("f", uint.MaxValue, uint.MaxValue, ArchiveBytes.ExtraField(1, sizes), offset: uint.MaxValue);

        ZipEntry read = Read(ArchiveBytes.Zip(entry)).Single();

        Assert.AreEqual(5_000_000_000, read.Size);
        Assert.AreEqual(long.MaxValue, read.CompressedSize);
        AssertRefused(ArchiveBytes.Zip(ArchiveBytes.ZipEntry("f", uint.MaxValue, 0, ArchiveBytes.ExtraField(1, 1, 2, 3))));
    }

    [TestMethod]
    [DataRow("0d00 0800 00000000 05000000", 5L)]
    [DataRow("5558 0800 00000000 05000000", 5L)]
    [DataRow("5554 0500 01 05000000", 5L)]
    [DataRow("5554 0500 01 ffffffff", 4294967295L)]
    [DataRow("0a00 2000 00000000 0100 1800 00803ed5deb19d01 0000000000000000 0000000000000000", 0L)]
    [DataRow("9999 0100 00 5554 0500 01 05000000", 5L)]
    [DataRow("0d00 0400 00000000", null)]
    [DataRow("5554 0000", null)]
    [DataRow("5554 0100 01", null)]
    [DataRow("5554 0500 02 05000000", null)]
    [DataRow("5554 0900 01 05000000", null)]
    [DataRow("0a00 0200 0000", null)]
    [DataRow("0a00 0a00 00000000 0100 0200 0000", null)]
    [DataRow("0a00 0800 00000000 0200 0000", null)]
    [DataRow("0100 0000", null)]
    [DataRow("000000", null)]
    public void ReadEntries_ExtraTimes_WinOverTheMsDosTime(string extra, long? unixSeconds)
    {
        byte[] fields = Convert.FromHexString(extra.Replace(" ", string.Empty, StringComparison.Ordinal));

        ZipEntry entry = Read(ArchiveBytes.Zip(ArchiveBytes.ZipEntry("f", extra: fields))).Single();

        Assert.AreEqual(unixSeconds ?? ArchiveBytes.Modified.ToUnixTimeSeconds(), entry.ModificationTime.ToUnixTimeSeconds());
    }

    private static byte[] Zip64(byte[] entry, string signature = "PK\u0006\u0006", ulong? size = null, ulong offset = 0, long? position = null, uint firstDisk = 0, uint disks = 1)
    {
        byte[] end = new byte[56];
        ArchiveBytes.Put(end, 0, signature);
        BinaryPrimitives.WriteUInt64LittleEndian(end.AsSpan(32), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(end.AsSpan(40), size ?? (ulong)entry.Length);
        BinaryPrimitives.WriteUInt64LittleEndian(end.AsSpan(48), offset);
        byte[] locator = new byte[20];
        ArchiveBytes.Put(locator, 0, "PK\u0006\u0007");
        BinaryPrimitives.WriteUInt32LittleEndian(locator.AsSpan(4), firstDisk);
        BinaryPrimitives.WriteInt64LittleEndian(locator.AsSpan(8), position ?? entry.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(locator.AsSpan(16), disks);
        return [.. entry, .. end, .. locator, .. ArchiveBytes.ZipEnd(0xffff, uint.MaxValue, uint.MaxValue)];
    }

    private static void AssertRefused(byte[] zip) => Assert.ThrowsExactly<UnreadableArchiveException>(() => Read(zip));

    private static List<ZipEntry> Read(byte[] zip)
    {
        using MemoryStream stream = new(zip);
        return [.. ZipCentralDirectory.ReadEntries(stream)];
    }
}
