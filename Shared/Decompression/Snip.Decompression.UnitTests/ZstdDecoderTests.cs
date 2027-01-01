using System.Security.Cryptography;
using System.Text;
using static Snip.Decompression.UnitTests.ZstdTestFrame;

namespace Snip.Decompression.UnitTests;

/// <summary>Frames, blocks and literals of Zstandard. The bit streams written by hand hold extra bits alone, below an end mark.</summary>
[TestClass]
public sealed class ZstdDecoderTests
{
    private const string Ten = "abcdefghij";

    /// <summary><c>a=1\na=2\n</c> with a checksum, as Node's zlib writes it.</summary>
    private static readonly byte[] Checked = Convert.FromBase64String("KLUv/SQIQQAAYT0xCmE9MgpoYoS/");

    private static (int Type, byte[] Content) TenBytes => (Raw, Encoding.ASCII.GetBytes(Ten));

    [TestMethod]
    public void DecodeStream_FramesMadeByZstd_GiveTheirText()
    {
        foreach ((byte[] frame, string sha256) in new[]
        {
            (ZstdFixtures.Flushed, ZstdFixtures.FlushedSha256),
            (ZstdFixtures.Rows100, ZstdFixtures.Rows100Sha256),
            (ZstdFixtures.Rows300, ZstdFixtures.Rows300Sha256),
            (ZstdFixtures.Skewed300, ZstdFixtures.Skewed300Sha256),
            (ZstdFixtures.Rows5000, ZstdFixtures.Rows5000Sha256),
            (ZstdFixtures.Periodic140000, ZstdFixtures.Periodic140000Sha256),
            (ZstdFixtures.Same700000, ZstdFixtures.Same700000Sha256),
        })
        {
            Assert.AreEqual(sha256, Convert.ToHexStringLower(SHA256.HashData(Decode(frame))));
        }
    }

    [TestMethod]
    public void DecodeStream_RawAndRunLengthBlocks_GiveTheirBytes()
    {
        byte[] frame = [.. Magic, 0, LargestBlockWindow, .. Block(Raw, 2, false), (byte)'a', (byte)'b', .. Block(RunLength, 5, false), (byte)'z', .. Block(RunLength, 0, true), 0];

        Assert.AreEqual("abzzzzz", Text(Decode(frame)));
    }

    [TestMethod]
    [DataRow(new byte[] { 0x20, 2 }, 2, DisplayName = "one byte")]
    [DataRow(new byte[] { 0x60, 44, 0 }, 300, DisplayName = "two bytes, from 256")]
    [DataRow(new byte[] { 0x40, 0x38, 44, 0 }, 300, DisplayName = "two bytes and a window")]
    [DataRow(new byte[] { 0xA0, 2, 0, 0, 0 }, 2, DisplayName = "four bytes")]
    [DataRow(new byte[] { 0xE0, 2, 0, 0, 0, 0, 0, 0, 0 }, 2, DisplayName = "eight bytes")]
    [DataRow(new byte[] { 0x21, 0, 2 }, 2, DisplayName = "dictionary 0")]
    [DataRow(new byte[] { 0x10, 0x38 }, 2, DisplayName = "the unused bit")]
    public void DecodeStream_HeaderFields_AreRead(byte[] header, int size)
    {
        byte[] frame = [.. Magic, .. header, .. Block(RunLength, size, true), (byte)'a'];

        Assert.AreEqual(size, Decode(frame).Length);
    }

    [TestMethod]
    [DataRow(new byte[] { 0x21, 7, 2 })]
    [DataRow(new byte[] { 0x22, 0, 1, 2 })]
    [DataRow(new byte[] { 0x23, 0, 0, 0, 1, 2 })]
    public void DecodeStream_FrameThatNamesADictionary_IsRefused(byte[] header) =>
        DataErrorAssert.Is(CompressedDataError.UnknownDictionary, () => Decode([.. Magic, .. header]));

    [TestMethod]
    public void DecodeStream_ReservedHeaderBit_IsUnsupportedOptions() => DataErrorAssert.IsUnsupportedOptions(() => Decode([.. Magic, 0x08, 0]));

    [TestMethod]
    [DataRow(new byte[] { 0, 0x99 }, DisplayName = "576 MiB window")]
    [DataRow(new byte[] { 0xA0, 1, 0, 0, 0x20 }, DisplayName = "a single segment of 512 MiB and a byte")]
    [DataRow(new byte[] { 0xE0, 0, 0, 0, 0, 0, 0, 0, 0x80 }, DisplayName = "a single segment of 2^63 bytes")]
    public void DecodeStream_WindowOverTheLimit_IsRefused(byte[] header) =>
        DataErrorAssert.Is(CompressedDataError.WindowTooLarge, () => Decode([.. Magic, .. header]));

    [TestMethod]
    public void DecodeStream_LargestWindowWithLittleData_TakesNoMemoryOfThatSize()
    {
        byte[] frame = [.. Magic, 0, 0x98, .. Block(RunLength, 5, true), (byte)'a'];
        Decode(frame);
        long before = GC.GetAllocatedBytesForCurrentThread();

        Assert.AreEqual("aaaaa", Text(Decode(frame)));
        Assert.IsLessThan(512 * 1024, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void DecodeStream_SeveralAndSkippableFrames_AreReadInTurn()
    {
        byte[] skippable = [0x5F, 0x2A, 0x4D, 0x18, 0x70, 0x11, 0x01, 0, .. new byte[70_000]];

        Assert.AreEqual("a=1\na=2\nabcdefghij", Text(Decode([.. skippable, .. Checked, .. skippable, .. Of(TenBytes)])));
        Assert.IsEmpty(Decode(skippable));
        DataErrorAssert.IsTruncated(() => Decode(skippable[..100]));
    }

    [TestMethod]
    public void DecodeStream_NotAFrame_IsUnsupportedFormat() => DataErrorAssert.IsUnsupportedFormat(() => Decode(Encoding.ASCII.GetBytes("a=1\n")));

    [TestMethod]
    public void DecodeStream_EveryPrefix_IsTruncated()
    {
        for (int length = 0; length < ZstdFixtures.Flushed.Length; length++)
        {
            byte[] prefix = ZstdFixtures.Flushed[..length];
            DataErrorAssert.IsTruncated(() => Decode(prefix));
        }
    }

    [TestMethod]
    public void DecodeStream_WrongChecksum_GivesTheBytesThenThrows()
    {
        byte[] frame = [.. Checked];
        frame[^1] ^= 1;

        Assert.AreEqual(("a=1\na=2\n", CompressedDataError.WrongChecksum), Partly(frame));
    }

    [TestMethod]
    public void DecodeStream_ChecksumCutShort_GivesNoneOfTheLastBlock() =>
        Assert.AreEqual((string.Empty, CompressedDataError.Truncated), Partly(Checked[..^2]));

    [TestMethod]
    public void DecodeStream_DeclaredSizeThatIsWrong_GivesTheBytesThenThrows()
    {
        byte[] tooMany = [.. Magic, 0x20, 7, .. Block(Raw, 8, true), .. "abcdefgh"u8];
        byte[] tooFew = [.. Magic, 0x20, 9, .. Block(Raw, 8, true), .. "abcdefgh"u8];

        Assert.AreEqual(("abcdefgh", CompressedDataError.ContentSizeExceeded), Partly(tooMany));
        Assert.AreEqual(("abcdefgh", CompressedDataError.ContentSizeNotReached), Partly(tooFew));
    }

    [TestMethod]
    public void DecodeStream_BlockOfTheReservedType_IsRefused() =>
        DataErrorAssert.Is(CompressedDataError.ReservedBlockType, () => Decode(Of((3, []))));

    [TestMethod]
    public void DecodeStream_BlockLargerThanTheWindow_IsCorrupt() =>
        DataErrorAssert.IsCorrupt(() => Decode([.. Magic, 0, 0, .. Block(Raw, 1025, true), .. new byte[1025]]));

    [TestMethod]
    [DataRow(new byte[] { 0x10, (byte)'a', (byte)'b', 0 }, "ab", DisplayName = "raw, one byte of header")]
    [DataRow(new byte[] { 0x24, 0, (byte)'a', (byte)'b', 0 }, "ab", DisplayName = "raw, two bytes")]
    [DataRow(new byte[] { 0x2C, 0, 0, (byte)'a', (byte)'b', 0 }, "ab", DisplayName = "raw, three bytes")]
    [DataRow(new byte[] { 0x19, (byte)'q', 0 }, "qqq", DisplayName = "repeated, one byte of header")]
    [DataRow(new byte[] { 0x35, 0, (byte)'q', 0 }, "qqq", DisplayName = "repeated, two bytes")]
    [DataRow(new byte[] { 0x3D, 0, 0, (byte)'q', 0 }, "qqq", DisplayName = "repeated, three bytes")]
    public void DecodeStream_PlainLiterals_GiveTheirBytes(byte[] block, string expected) =>
        Assert.AreEqual(expected, Text(Decode(Of((Compressed, block)))));

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void DecodeStream_HuffmanLiterals_EachHeaderAndTheTableAgain(int format)
    {
        byte[] literals = format == 0 ? [0, 1, 1, 0] : [0, 1, 1, 0, 1, 0, 0, 1];
        byte[] streams = format == 0 ? [0x16] : [1, 0, 1, 0, 1, 0, 0x05, 0x06, 0x06, 0x05];
        byte[] described = [.. HuffmanHeader(2, format, literals.Length, streams.Length + 2), 128, 0x10, .. streams, 0];
        byte[] again = [.. HuffmanHeader(3, format, literals.Length, streams.Length), .. streams, 0];

        CollectionAssert.AreEqual((byte[])[.. literals, .. literals], Decode(Of((Compressed, described), (Compressed, again))));
    }

    [TestMethod]
    [DataRow(new byte[0], DisplayName = "no literals section")]
    [DataRow(new byte[] { 0x24 }, DisplayName = "header cut short")]
    [DataRow(new byte[] { 0x50, (byte)'a' }, DisplayName = "raw literals past the block")]
    [DataRow(new byte[] { 0x0D, 0x00, 0x21, (byte)'a', 0 }, DisplayName = "more repeats than a block holds")]
    [DataRow(new byte[] { 0x42, 0x00, 0x04 }, DisplayName = "compressed literals past the block")]
    [DataRow(new byte[] { 0x0E, 0x00, 0x20, 0, 0 }, DisplayName = "more compressed literals than a block holds")]
    [DataRow(new byte[] { 0x43, 0x40, 0x00, 0x16, 0 }, DisplayName = "no table to use again")]
    [DataRow(new byte[] { 0x42, 0x00, 0x00, 0 }, DisplayName = "no table description")]
    [DataRow(new byte[] { 0x46, 0x00, 0x01, 128, 0x10, 1, 0, 0 }, DisplayName = "no jump table")]
    [DataRow(new byte[] { 0x56, 0x00, 0x03, 128, 0x10, 1, 0, 1, 0, 1, 0, 5, 6, 6, 5, 0 }, DisplayName = "five literals in four streams")]
    [DataRow(new byte[] { 0x86, 0x00, 0x03, 128, 0x10, 9, 0, 1, 0, 1, 0, 5, 6, 6, 5, 0 }, DisplayName = "a stream past the block")]
    [DataRow(new byte[] { 0x42, 0xC0, 0x00, 128, 0x10, 0x00, 0 }, DisplayName = "stream without an end mark")]
    [DataRow(new byte[] { 0x42, 0xC0, 0x00, 128, 0x10, 0x2C, 0 }, DisplayName = "bits left over")]
    public void DecodeStream_DamagedLiterals_IsCorrupt(byte[] block) => DataErrorAssert.IsCorrupt(() => Decode(Of((Compressed, block))));

    /// <summary>Each row is a Huffman table's description.</summary>
    [TestMethod]
    [DataRow(new byte[] { 5, 0 }, DisplayName = "compressed weights past the literals")]
    [DataRow(new byte[] { 131 }, DisplayName = "weights past the literals")]
    [DataRow(new byte[] { 128, 0x00 }, DisplayName = "every weight zero")]
    [DataRow(new byte[] { 128, 0xC0 }, DisplayName = "weight over 11")]
    [DataRow(new byte[] { 129, 0x31 }, DisplayName = "weights that no last one completes")]
    [DataRow(new byte[] { 129, 0xBB }, DisplayName = "codes longer than 11 bits")]
    [DataRow(new byte[] { 4, 0xF0, 0x03, 0x00, 0x04 }, DisplayName = "compressed weights that never end")]
    [DataRow(new byte[] { 1, 0x0F }, DisplayName = "accuracy log over 6")]
    public void DecodeStream_DamagedHuffmanTable_IsCorrupt(byte[] table)
    {
        byte[] block = [.. HuffmanHeader(2, 0, 4, table.Length), .. table];

        DataErrorAssert.IsCorrupt(() => Decode(Of((Compressed, block))));
    }

    [TestMethod]
    public void Digest_PublishedHashes_Match()
    {
        Zstd.XxHash64 empty = new();
        Zstd.XxHash64 inPieces = new();
        inPieces.Append("a"u8);
        inPieces.Append("bc"u8);

        Assert.AreEqual((0xEF46DB3751D8E999UL, 0x44BC2CF5AD770999UL), (empty.Digest(), inPieces.Digest()));
    }

    /// <summary>Damaged frames end as whole ones do or with a <see cref="CompressedDataException"/>, never otherwise.</summary>
    [TestMethod]
    public void DecodeStream_BytesChangedAtRandom_GivesTextOrADataError()
    {
        byte[][] frames =
        [
            ZstdFixtures.Flushed, ZstdFixtures.Rows100, ZstdFixtures.Rows300, ZstdFixtures.Skewed300, ZstdFixtures.Rows5000,
            Checked, Of(TenBytes, Sequences("X", 1, 1, 3, 0, 0x0A)),
        ];
        Random random = new(708);
        int refused = 0;
        for (int round = 0; round < 8_000; round++)
        {
            byte[] changed = [.. frames[round % frames.Length]];
            for (int change = random.Next(1, 5); change > 0; change--)
            {
                changed[random.Next(changed.Length)] ^= (byte)(1 << random.Next(8));
            }

            try
            {
                Decode(changed);
            }
            catch (CompressedDataException)
            {
                refused++;
            }
        }

        Assert.IsGreaterThan(2_000, refused);
    }

    /// <summary>The header of Huffman literals: type, format, how many literals, and how many bytes hold them.</summary>
    private static byte[] HuffmanHeader(int type, int format, int count, int compressedSize)
    {
        int size = Math.Max(3, format + 2);
        ulong header = (uint)(type | (format << 2) | (count << 4)) | ((ulong)(uint)compressedSize << (4 + (size * 4) - 2));
        return [.. BitConverter.GetBytes(header).Take(size)];
    }

    private static (string Text, CompressedDataError Error) Partly(byte[] frame)
    {
        using MemoryStream text = new();
        CompressedDataException error = Assert.ThrowsExactly<CompressedDataException>(() =>
        {
            foreach (ReadOnlyMemory<byte> segment in ZstdDecoder.DecodeStream(Decompressed.Input(frame)))
            {
                text.Write(segment.Span);
            }
        });
        return (Text(text.ToArray()), error.Error);
    }

    private static string Text(byte[] bytes) => Encoding.ASCII.GetString(bytes);
}
