using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>xz streams, block headers and indexes, against files xz 5.8.4 wrote and liblzma's own error for each bad field.</summary>
[TestClass]
public sealed class XzStreamTests
{
    [TestMethod]
    public void Decode_EachIntegrityCheck_GivesTheText()
    {
        foreach (byte[] file in SmallFiles)
        {
            Assert.AreEqual(CompressedFixtures.SmallText, Text(file));
        }
    }

    [TestMethod]
    public void Decode_WrongIntegrityCheck_IsCorrupt()
    {
        foreach (byte[] file in SmallFiles[1..])
        {
            // The check is just before the 8 byte index and the 12 byte footer.
            byte[] changed = [.. file];
            changed[^21] ^= 1;
            PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(changed));
        }
    }

    [TestMethod]
    [DataRow(2, 4)]
    [DataRow(5, 8)]
    [DataRow(7, 16)]
    [DataRow(11, 32)]
    [DataRow(15, 64)]
    public void Decode_ReservedIntegrityCheck_IsNotVerified(int id, int size)
    {
        XzTestStream stream = new() { HeaderFlags = [0, (byte)id], FooterFlags = [0, (byte)id], Check = new byte[size] };

        Assert.AreEqual("a", Text(stream.ToBytes()));
    }

    [TestMethod]
    public void Decode_LaterBytesOfTheHeaderMagicWrong_IsUnsupportedFormat()
    {
        byte[] file = [.. CompressedFixtures.SmallXzWithCrc64];
        file[3] ^= 1;

        PythonErrorAssert.IsUnsupportedLzmaFormat(() => CompressedFile.DecompressXz(file));
    }

    [TestMethod]
    [DataRow(8, DisplayName = "The stream header's CRC")]
    [DataRow(20, DisplayName = "The block header's CRC")]
    [DataRow(-13, DisplayName = "The index's CRC")]
    [DataRow(-12, DisplayName = "The footer's CRC")]
    [DataRow(-1, DisplayName = "The footer's magic number")]
    public void Decode_WrongCrcOrFooterMagic_IsCorrupt(int index)
    {
        byte[] file = [.. CompressedFixtures.SmallXzWithCrc64];
        file[index < 0 ? file.Length + index : index] ^= 1;

        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(file));
    }

    [TestMethod]
    public void Decode_ReservedStreamFlags_AreUnsupportedOptions()
    {
        AssertUnsupportedOptions(
            new() { HeaderFlags = [1, 0] },
            new() { HeaderFlags = [0, 0x10] },
            new() { FooterFlags = [1, 0] });
    }

    [TestMethod]
    public void Decode_SizesInTheBlockHeader_MustMatch()
    {
        byte[] Fields(int compressed, int uncompressed) => [0xC0, (byte)compressed, (byte)uncompressed, 0x21, 0x01, 0x00, 0x00];

        Assert.AreEqual("a", Text(new XzTestStream { BlockFields = Fields(5, 1) }.ToBytes()));
        AssertCorrupt(new() { BlockFields = Fields(6, 1) }, new() { BlockFields = Fields(5, 2) });
    }

    [TestMethod]
    public void Decode_UnsupportedBlockFields_AreUnsupportedOptions()
    {
        AssertUnsupportedOptions(
            new() { BlockFields = [0x04, 0x21, 0x01, 0x00] },
            new() { BlockFields = [0x00, 0x02, 0x01, 0x00] },
            new() { BlockFields = [0x00, 0x21, 0x00, 0x00] },
            new() { BlockFields = [0x00, 0x21, 0x01, 41] },
            new() { BlockFields = [0x01, 0x21, 0x01, 0x00, 0x21, 0x01, 0x00] },
            new() { BlockFields = [0x01, 0x02, 0x01, 0x00, 0x21, 0x01, 0x00] },
            new() { BlockFields = [0x00, 0x21, 0x01, 0x00, 0x00, 0x00, 0x01] });
    }

    [TestMethod]
    public void Decode_MalformedBlockFields_AreCorrupt()
    {
        AssertCorrupt(
            new() { BlockFields = [0x40, 0x85, 0x00, 0x21, 0x01, 0x00, 0x00] },
            new() { BlockFields = [0x40, 0x85, 0x80] },
            new() { BlockFields = [0x40, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x01] },
            new() { BlockFields = [0x00, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x40, 0x00] },
            new() { BlockFields = [0x00, 0x21, 0x02] });
    }

    [TestMethod]
    [DataRow(40)]
    [DataRow(39)]
    public void Decode_LargestWindows_TakeNoMemoryUntilUsed(int size)
    {
        Assert.AreEqual("a", Text(new XzTestStream { BlockFields = [0x00, 0x21, 0x01, (byte)size] }.ToBytes()));
    }

    [TestMethod]
    public void Decode_DeltaOrBranchFilter_IsNotImplementedYet()
    {
        PythonErrorAssert.Raises("NotImplementedError", "snip csv cannot read .xz files that use filter 0x03 yet", () => CompressedFile.DecompressXz(CompressedFixtures.SmallXzWithDelta));
        PythonErrorAssert.Raises("NotImplementedError", "snip csv cannot read .xz files that use filter 0x04 yet", () => CompressedFile.DecompressXz(CompressedFixtures.SmallXzWithX86));
        PythonErrorAssert.Raises(
            "NotImplementedError",
            "snip csv cannot read .xz files that use filter 0x04 yet",
            () => CompressedFile.DecompressXz(new XzTestStream { BlockFields = [0x02, 0x03, 0x01, 0x00, 0x04, 0x00, 0x21, 0x01, 0x00, 0x00] }.ToBytes()));
    }

    [TestMethod]
    public void Decode_IndexOrFooterThatDisagreesWithTheBlocks_IsCorrupt()
    {
        AssertCorrupt(
            new() { Padding = 1 },
            new() { IndexCount = 2 },
            new() { IndexSizeError = 1 },
            new() { IndexTextLengthError = 1 },
            new() { Data = [0x01, 0x00, 0x03, .. "aaaa"u8, 0x00], TextLength = 4, IndexPadding = 1, BlockFields = [.. XzTestStream.PlainBlockFields, .. new byte[120]] },
            new() { FooterIndexSizeError = 1 },
            new() { FooterFlags = [0, 1] });
    }

    [TestMethod]
    public void Decode_AnyTruncation_IsEofError()
    {
        for (int length = 0; length < CompressedFixtures.SmallXzWithCrc64.Length; length++)
        {
            byte[] truncated = CompressedFixtures.SmallXzWithCrc64[..length];
            PythonErrorAssert.IsTruncated(() => CompressedFile.DecompressXz(truncated));
        }
    }

    [TestMethod]
    public void Decode_AnyByteChanged_IsAPythonError()
    {
        for (int index = 0; index < CompressedFixtures.RowsXz.Length; index++)
        {
            byte[] changed = [.. CompressedFixtures.RowsXz];
            changed[index] ^= (byte)(1 << (index % 8));

            PythonException error = Assert.ThrowsExactly<PythonException>(() => CompressedFile.DecompressXz(changed));

            Assert.IsTrue(error.TypeName is "_lzma.LZMAError" or "EOFError", error.TypeName);
        }
    }

    [TestMethod]
    public void Compute_CheckString_IsEachCrc()
    {
        Assert.AreEqual(0xCBF43926UL, ReflectedCrc.Crc32.Compute("123456789"u8));
        Assert.AreEqual(0x995DC9BBDF1939FAUL, ReflectedCrc.Crc64.Compute("123456789"u8));
    }

    private static byte[][] SmallFiles =>
    [
        CompressedFixtures.SmallXzWithoutCheck,
        CompressedFixtures.SmallXzWithCrc32,
        CompressedFixtures.SmallXzWithCrc64,
        CompressedFixtures.SmallXzWithSha256,
    ];

    private static void AssertCorrupt(params XzTestStream[] streams)
    {
        foreach (XzTestStream stream in streams)
        {
            PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(stream.ToBytes()));
        }
    }

    private static void AssertUnsupportedOptions(params XzTestStream[] streams)
    {
        foreach (XzTestStream stream in streams)
        {
            PythonErrorAssert.IsUnsupportedLzmaOptions(() => CompressedFile.DecompressXz(stream.ToBytes()));
        }
    }

    private static string Text(byte[] file) => Encoding.ASCII.GetString(CompressedFile.DecompressXz(file));
}
