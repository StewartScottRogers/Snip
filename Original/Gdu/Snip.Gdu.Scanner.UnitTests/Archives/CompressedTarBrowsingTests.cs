using Snip.Decompression;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>Browsing tar files compressed with bzip2 and xz. Which stay a file was measured with gdu 6.0.0, but for the limits Snip adds.</summary>
[TestClass]
public sealed class CompressedTarBrowsingTests
{
    private const string Bzip2Listing = "folder[big] hard soft up abs[p] C:[drive] \u001b[31m\n";

    private static readonly byte[] End = ArchiveBytes.TarEnd;
    private static readonly byte[] Entry = ArchiveBytes.TarFile("d/f", new byte[70]);

    [TestMethod]
    public void TryBrowse_Bzip2_ShowsWhatItHolds()
    {
        byte[] whole = CompressedTars.Bzip2;
        byte[] streams = CompressedTars.Bzip2InTwoStreams;

        Assert.AreEqual(Bzip2Listing, Browse(whole, ArchiveKind.Bzip2Tar));
        Assert.AreEqual(Bzip2Listing, Browse(streams, ArchiveKind.Bzip2Tar));

        // Nothing after the end of the tar file is read.
        Assert.AreEqual(Bzip2Listing, Browse([.. whole, 1, 2, 3], ArchiveKind.Bzip2Tar));
        Assert.AreEqual(Bzip2Listing, Browse(whole[..^4], ArchiveKind.Bzip2Tar));
    }

    [TestMethod]
    public void TryBrowse_DamagedBzip2_IsNull()
    {
        byte[] streams = CompressedTars.Bzip2InTwoStreams;
        byte[] wrongChecksum = [.. streams];
        wrongChecksum[10] ^= 1;

        Assert.IsNull(Browse(streams[..^4], ArchiveKind.Bzip2Tar));
        Assert.IsNull(Browse([.. streams, 1, 2, 3], ArchiveKind.Bzip2Tar));
        Assert.IsNull(Browse(wrongChecksum, ArchiveKind.Bzip2Tar));
        Assert.IsNull(Browse("BZh"u8.ToArray(), ArchiveKind.Bzip2Tar));
        Assert.IsNull(Browse([], ArchiveKind.Bzip2Tar));
    }

    [TestMethod]
    public void TryBrowse_Xz_ShowsWhatItHolds()
    {
        byte[] tar = [.. Entry, .. End];

        Assert.AreEqual("d[f]", Browse(CompressedTars.Xz(tar), ArchiveKind.XzTar));
        Assert.AreEqual("d[f]", Browse(CompressedTars.Xz((tar[..700], 0), (tar[700..], 5)), ArchiveKind.XzTar));
        Assert.AreEqual("d[f]", Browse([.. CompressedTars.Xz(Entry[..300]), .. new byte[8], .. CompressedTars.Xz(Entry[300..]), .. new byte[4]], ArchiveKind.XzTar));
    }

    [TestMethod]
    public void TryBrowse_DamagedXz_IsNull()
    {
        byte[] whole = CompressedTars.Xz([.. Entry, .. End]);
        byte[] wrongHeaderChecksum = [.. whole];
        wrongHeaderChecksum[8] ^= 1;
        byte[] withoutEnd = CompressedTars.Xz(Entry);
        withoutEnd[^20] ^= 1;

        Assert.IsNull(Browse(whole[..^1], ArchiveKind.XzTar));
        Assert.IsNull(Browse([.. whole, 1, 2, 3, 4], ArchiveKind.XzTar));
        Assert.IsNull(Browse([.. whole, 0, 0], ArchiveKind.XzTar));
        Assert.IsNull(Browse([0, 0, 0, 0, .. whole], ArchiveKind.XzTar));
        Assert.IsNull(Browse(new byte[8], ArchiveKind.XzTar));
        Assert.IsNull(Browse(wrongHeaderChecksum, ArchiveKind.XzTar));
        Assert.IsNull(Browse(withoutEnd, ArchiveKind.XzTar));
        Assert.IsNull(Browse([], ArchiveKind.XzTar));
    }

    [TestMethod]
    [DataRow(28, 28, true)]
    [DataRow(29, 0, false)]
    [DataRow(0, 29, false)]
    [DataRow(40, 0, false)]
    [DataRow(0, 40, false)]
    public void TryBrowse_XzDictionary_MayBe64MebibytesInAnyBlock(int first, int second, bool browses)
    {
        byte[] file = CompressedTars.Xz(([.. Entry, .. End], (byte)first), (Entry, (byte)second));
        long before = GC.GetAllocatedBytesForCurrentThread();

        string? listing = Browse(file, ArchiveKind.XzTar);

        Assert.AreEqual(browses ? "d[f]" : null, listing);
        Assert.IsLessThan(8L << 20, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void DecodeXz_IndexThatNamesOtherBlocks_StillRefusesTheLargeDictionary()
    {
        // The index gives both blocks as one, so the check, which goes by the index, never sees the header of the second.
        const int BlocksEnd = 12 + (2 * 1016);
        byte[] twoBlocks = CompressedTars.Xz((new byte[1000], 0), (new byte[1000], 40));
        byte[] oneBlock = CompressedTars.Xz(new byte[2016]);
        byte[] file = [.. twoBlocks[..BlocksEnd], .. oneBlock[BlocksEnd..]];

        CompressedDataException refusal = Assert.ThrowsExactly<CompressedDataException>(() => Decode(file));

        Assert.AreEqual(CompressedDataError.WindowTooLarge, refusal.Error);
    }

    [TestMethod]
    public void TryBrowse_HugeEntryInASmallFile_IsPassedOverABlockAtATime()
    {
        long before = GC.GetAllocatedBytesForCurrentThread();

        Assert.AreEqual("huge after", Browse(CompressedTars.HugeBzip2, ArchiveKind.Bzip2Tar));

        Assert.IsLessThan(32L << 20, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void TryBrowse_MoreThanAnArchiveMayAskFor_IsNull()
    {
        byte[] deep = ArchiveBytes.Join(ArchiveBytes.Pax("path=" + string.Concat(Enumerable.Repeat("a/", 1500)) + "f"), Entry, End);
        byte[] many = ArchiveBytes.Join([.. Enumerable.Repeat(ArchiveBytes.TarHeader("f"), 11), End]);
        byte[] beyondTheEnd = ArchiveBytes.Join(ArchiveBytes.TarHeader("f", size: 0x1FFFFFFFF), End);
        byte[] longName = ArchiveBytes.Join(ArchiveBytes.Pax("path=" + new string('n', 5000)), Entry, End);

        Assert.IsNull(Browse(CompressedTars.Xz(deep), ArchiveKind.XzTar));
        Assert.IsNull(Browse(CompressedTars.Xz(many), ArchiveKind.XzTar, new ArchiveLimits { Entries = 10 }));
        Assert.IsNull(Browse(CompressedTars.Xz(beyondTheEnd), ArchiveKind.XzTar));
        Assert.IsNull(Browse(CompressedTars.Xz(longName), ArchiveKind.XzTar, new ArchiveLimits { PathCharacters = 5000 }));
        Assert.AreEqual(new string('n', 5000), Browse(CompressedTars.Xz(longName), ArchiveKind.XzTar));
    }

    [TestMethod]
    public void TryBrowse_AnyByteChangedOrCutOff_BrowsesOrIsNull()
    {
        foreach ((byte[] whole, ArchiveKind kind) in new[] { (CompressedTars.Bzip2InTwoStreams, ArchiveKind.Bzip2Tar), (CompressedTars.Xz(([.. Entry], 0), (End, 0)), ArchiveKind.XzTar) })
        {
            for (int index = 0; index < whole.Length; index++)
            {
                byte[] changed = [.. whole];
                changed[index] ^= 0xff;

                // Any exception but the ones that keep an archive a file fails the test.
                Browse(changed, kind);
                Browse(whole[..index], kind);
            }
        }
    }

    // What an archive holds, or null when it stays a file.
    private static string? Browse(byte[] bytes, ArchiveKind kind, ArchiveLimits? limits = null)
    {
        InMemoryScanFileSystem disk = new InMemoryScanFileSystem().AddDirectory("/t").AddFile("/t/a", bytes);
        ArchiveBrowser browser = new(disk, disk.OpenFile, 1, limits ?? new ArchiveLimits());
        DiskDirectory? browsed = browser.TryBrowse(new DiskFile("a", disk.GetEntry("/t/a")!), kind, CancellationToken.None);
        return browsed is null ? null : TextOf(browsed);
    }

    private static string TextOf(DiskDirectory directory) =>
        string.Join(' ', directory.Children.Select(child => child is DiskDirectory inner ? $"{child.Name}[{TextOf(inner)}]" : child.Name));

    private static void Decode(byte[] file)
    {
        foreach (ReadOnlyMemory<byte> segment in CompressedStreams.DecodeXz(new MemoryStream(file)))
        {
            Assert.IsFalse(segment.IsEmpty);
        }
    }
}
