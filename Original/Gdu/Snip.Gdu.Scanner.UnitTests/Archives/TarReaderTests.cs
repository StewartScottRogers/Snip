using System.Text;

namespace Snip.Gdu.Scanner.Archives;

[TestClass]
public sealed class TarReaderTests
{
    private const string GnuMagic = "ustar  \0";

    [TestMethod]
    public void ReadNext_WholeArchive_GivesEveryEntry()
    {
        byte[] tar = ArchiveBytes.Join(
            ArchiveBytes.TarHeader("dir/", type: '5'),
            ArchiveBytes.TarFile("dir/f", new byte[513]),
            ArchiveBytes.TarHeader("link", type: '2', size: 600),
            ArchiveBytes.TarEnd);

        List<TarEntry> entries = ReadAll(tar);

        CollectionAssert.AreEqual(
            new List<TarEntry> { new('5', "dir/", 0, ArchiveBytes.Modified), new('0', "dir/f", 513, ArchiveBytes.Modified), new('2', "link", 600, ArchiveBytes.Modified) },
            entries);
        CollectionAssert.AreEqual(entries, ReadAll(tar, canSeek: false));
    }

    [TestMethod]
    public void ReadNext_ArchiveEndingWithoutTwoBlocksOfZeros_IsWhole()
    {
        byte[] file = ArchiveBytes.TarFile("f", new byte[10]);

        Assert.HasCount(1, ReadAll(file));
        Assert.HasCount(1, ReadAll(file[..600]));
        Assert.HasCount(1, ReadAll([.. file, .. new byte[512]]));
        Assert.IsEmpty(ReadAll([]));
    }

    [TestMethod]
    public void ReadNext_DamagedArchive_IsRefused()
    {
        byte[] file = ArchiveBytes.TarFile("f", new byte[600]);
        byte[] wrongChecksum = ArchiveBytes.TarHeader("f");
        wrongChecksum[0] = (byte)'g';

        AssertRefused(file[..100]);
        AssertRefused(file[..900]);
        AssertRefused(wrongChecksum);
        AssertRefused([.. new byte[512], .. ArchiveBytes.TarHeader("f")]);
        AssertRefused([.. new byte[512], .. new byte[100]]);
        AssertRefused(ArchiveBytes.TarHeader("f", change: block => ArchiveBytes.Put(block, 124, "99999999999\0")));
        AssertRefused(ArchiveBytes.TarHeader("f", change: block => ArchiveBytes.Put(block, 100, "x")));
        AssertRefused(ArchiveBytes.TarHeader("f", change: block => ArchiveBytes.Put(block, 329, "x")));
        AssertRefused(ArchiveBytes.TarHeader("f", change: block => block.AsSpan(124, 12).Fill(0xff)));
        AssertRefused(ArchiveBytes.TarHeader("f", change: block => block[148] = 0)[..148]);
    }

    [TestMethod]
    public void ReadNext_ChecksumOfSignedBytes_IsRight()
    {
        byte[] header = ArchiveBytes.TarHeader("\u00fc");
        ArchiveBytes.Put(header, 148, "        ");
        int signed = header.Sum(value => (sbyte)value);
        ArchiveBytes.Put(header, 148, Convert.ToString(signed, 8).PadLeft(6, '0') + "\0 ");

        List<TarEntry> entries = ReadAll(header);

        Assert.AreEqual("\u00fc", entries.Single().Path);
    }

    [TestMethod]
    public void ReadNext_ChecksumNotANumber_IsRefused()
    {
        byte[] header = ArchiveBytes.TarHeader("f");
        header[148] = (byte)'x';

        AssertRefused(header);
    }

    [TestMethod]
    [DataRow("\0\0\0\0\0\0\0\0", "", "name")]
    [DataRow("ustar\000", "", "up/name")]
    [DataRow("ustar\000", "tar\0", "up/name")]
    [DataRow(GnuMagic, "", "up/name")]
    public void ReadNext_Prefix_IsReadInTheFormatsThatHaveOne(string magic, string trailer, string expected)
    {
        byte[] header = ArchiveBytes.TarHeader("name", magic: magic, change: block =>
        {
            ArchiveBytes.Put(block, 345, "up");
            ArchiveBytes.Put(block, 508, trailer);
        });

        Assert.AreEqual(expected, ReadAll(header).Single().Path);
    }

    [TestMethod]
    [DataRow("00000000017\000000000017\0", "name")]
    [DataRow("00000000017\0not a time", "00000000017/name")]
    [DataRow("\u00fc\u00fc", "name")]
    public void ReadNext_GnuTimesThatAreNoNumbers_AreAPrefixWhenAscii(string times, string expected)
    {
        byte[] header = ArchiveBytes.TarHeader("name", magic: GnuMagic, change: block => ArchiveBytes.Put(block, 345, times));

        Assert.AreEqual(expected, ReadAll(header).Single().Path);
    }

    [TestMethod]
    public void ReadNext_StarTimesThatAreNoNumbers_AreRefused()
    {
        AssertRefused(ArchiveBytes.TarHeader("name", change: block =>
        {
            ArchiveBytes.Put(block, 476, "x");
            ArchiveBytes.Put(block, 508, "tar\0");
        }));
    }

    [TestMethod]
    public void ReadNext_OldRegularFile_IsADirectoryWhenItsPathEndsInASlash()
    {
        List<TarEntry> entries = ReadAll(ArchiveBytes.Join(ArchiveBytes.TarHeader("d/", type: '\0', size: 9), ArchiveBytes.TarFile("f", new byte[9], type: '\0')));

        CollectionAssert.AreEqual(new[] { '5', '0' }, entries.Select(entry => entry.Type).ToArray());
    }

    [TestMethod]
    public void ReadNext_PaxRecords_ReplaceTheNextEntrysHeaderOnly()
    {
        byte[] tar = ArchiveBytes.Join(
            ArchiveBytes.Pax("path=long/name", "size=3", "mtime=5"),
            ArchiveBytes.TarHeader("short", size: 0),
            [.. "abc"u8, .. new byte[509]],
            ArchiveBytes.TarHeader("next"));

        List<TarEntry> entries = ReadAll(tar);

        Assert.AreEqual(new TarEntry('0', "long/name", 3, DateTimeOffset.UnixEpoch.AddSeconds(5)), entries[0]);
        Assert.AreEqual("next", entries[1].Path);
    }

    [TestMethod]
    public void ReadNext_GlobalPaxRecords_AreAnEntryAndChangeNoOther()
    {
        byte[] records = Encoding.UTF8.GetBytes(ArchiveBytes.PaxRecord("path=never"));

        List<TarEntry> entries = ReadAll(ArchiveBytes.Join(ArchiveBytes.TarFile("g", records, 'g'), ArchiveBytes.TarHeader("f")));

        CollectionAssert.AreEqual(new[] { "g", "f" }, entries.Select(entry => entry.Path).ToArray());
    }

    [TestMethod]
    public void ReadNext_GnuLongPath_WinsOverTheHeaderAndTheLinkTargetIsPassedOver()
    {
        byte[] tar = ArchiveBytes.Join(
            ArchiveBytes.TarFile("././@LongLink", "very/long\0"u8.ToArray(), 'L', GnuMagic),
            ArchiveBytes.TarFile("././@LongLink", "target\0"u8.ToArray(), 'K', GnuMagic),
            ArchiveBytes.TarHeader("very", type: '2', magic: GnuMagic));

        Assert.AreEqual("very/long", ReadAll(tar).Single().Path);
    }

    [TestMethod]
    public void ReadNext_MetadataOverTheLimitOrCutOff_IsRefused()
    {
        AssertRefused(ArchiveBytes.TarHeader("x", size: TarReader.MaximumMetadataLength + 1, type: 'x'));
        AssertRefused(ArchiveBytes.TarHeader("x", size: 100, type: 'L'));
    }

    [TestMethod]
    public void ReadNext_GnuSparseFile_HasItsRealSizeAndItsMapIsPassedOver()
    {
        byte[] header = ArchiveBytes.TarHeader("holes", 5, 'S', GnuMagic, block =>
        {
            ArchiveBytes.Put(block, 483, "00000010000\0");
            block[482] = 1;
        });
        byte[] middle = new byte[512];
        middle[504] = 1;
        byte[] tar = ArchiveBytes.Join(header, middle, new byte[512], new byte[512], ArchiveBytes.TarHeader("next"));

        List<TarEntry> entries = ReadAll(tar);

        Assert.AreEqual(new TarEntry('S', "holes", 4096, ArchiveBytes.Modified), entries[0]);
        Assert.AreEqual("next", entries[1].Path);
        AssertRefused(ArchiveBytes.TarHeader("holes", 5, 'S'));
        AssertRefused(header);
    }

    [TestMethod]
    public void TextIn_BytesWithOrWithoutANul_IsWhatComesBeforeIt()
    {
        Assert.AreEqual("ab", TarHeader.TextIn("ab"u8));
        Assert.AreEqual("a", TarHeader.TextIn("a\0b"u8));
    }

    [TestMethod]
    public void ReadNext_GnuSparseMapWithoutEnd_IsRefused()
    {
        byte[] header = ArchiveBytes.TarHeader("holes", 0, 'S', GnuMagic, block => block[482] = 1);
        byte[] extension = new byte[512];
        extension[504] = 1;

        AssertRefused([.. header, .. Enumerable.Repeat(extension, (TarReader.MaximumMetadataLength / 512) + 1).SelectMany(block => block)]);
    }

    [TestMethod]
    public void ReadNext_PaxSparseFile_HasItsRealPathAndSize()
    {
        byte[] real = ArchiveBytes.Join(ArchiveBytes.Pax("GNU.sparse.major=1", "GNU.sparse.minor=0", "GNU.sparse.name=holes", "GNU.sparse.realsize=4096"), ArchiveBytes.TarFile("GNUSparseFile.0/holes", new byte[5]));
        byte[] bare = ArchiveBytes.Join(ArchiveBytes.Pax("GNU.sparse.map=0,5"), ArchiveBytes.TarFile("holes", new byte[5]));

        Assert.AreEqual(new TarEntry('0', "holes", 4096, ArchiveBytes.Modified), ReadAll(real).Single());
        Assert.AreEqual(new TarEntry('0', "holes", 5, ArchiveBytes.Modified), ReadAll(bare).Single());
        AssertRefused(ArchiveBytes.Join(ArchiveBytes.Pax("GNU.sparse.map=0,5"), ArchiveBytes.TarHeader("d", type: '5')));
    }

    [TestMethod]
    public void ReadNext_Stopped_Throws()
    {
        TarReader reader = new(new MemoryStream(ArchiveBytes.TarHeader("f")), new CancellationToken(canceled: true));

        Assert.ThrowsExactly<OperationCanceledException>(reader.ReadNext);
    }

    private static void AssertRefused(byte[] tar)
    {
        Assert.ThrowsExactly<UnreadableArchiveException>(() => ReadAll(tar));
        Assert.ThrowsExactly<UnreadableArchiveException>(() => ReadAll(tar, canSeek: false));
    }

    private static List<TarEntry> ReadAll(byte[] tar, bool canSeek = true)
    {
        using MemoryStream bytes = new(tar);
        using ForwardOnlyStream forward = new(bytes);
        TarReader reader = new(canSeek ? bytes : forward, CancellationToken.None);
        List<TarEntry> entries = [];
        while (reader.ReadNext() is TarEntry entry)
        {
            entries.Add(entry);
        }

        return entries;
    }
}
