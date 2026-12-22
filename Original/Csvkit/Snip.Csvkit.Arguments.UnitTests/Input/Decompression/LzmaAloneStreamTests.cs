using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>The older <c>.lzma</c> format, which <c>lzma.open</c> also reads (liblzma's <c>alone_decoder.c</c>).</summary>
[TestClass]
public sealed class LzmaAloneStreamTests
{
    [TestMethod]
    public void Decode_FilesXzWrote_GiveTheirText()
    {
        Assert.AreEqual(CompressedFixtures.SmallText, Text(CompressedFixtures.SmallLzma));
        Assert.AreEqual(CompressedFixtures.RowsText, Text(CompressedFixtures.RowsLzma));
    }

    [TestMethod]
    public void Decode_KnownSizeAndAnEndMarker_GivesTheText()
    {
        Assert.AreEqual(CompressedFixtures.SmallText, Text(WithSize(CompressedFixtures.SmallLzma, 8)));
    }

    [TestMethod]
    public void Decode_KnownSizeWithoutAnEndMarker_GivesTheText()
    {
        // The data of an LZMA2 chunk is LZMA data without an end marker.
        byte[] chunk = CompressedFixtures.RepeatedXz[32..54];
        byte[] file = [chunk[5], 0, 0, 1, 0, 64, 0, 0, 0, 0, 0, 0, 0, .. chunk[6..]];

        Assert.AreEqual(string.Concat(Enumerable.Repeat(CompressedFixtures.SmallText, 8)), Text(file));
    }

    [TestMethod]
    [DataRow(9, DisplayName = "The end marker comes too early")]
    [DataRow(7, DisplayName = "A literal follows the last byte")]
    public void Decode_WrongKnownSize_IsCorrupt(int size)
    {
        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(WithSize(CompressedFixtures.SmallLzma, (ulong)size)));
    }

    [TestMethod]
    public void Decode_WrongByteAfterTheEndMarker_IsCorrupt()
    {
        byte[] file = [.. CompressedFixtures.SmallLzma];
        file[^1] ^= 1;

        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.DecompressXz(file));
    }

    [TestMethod]
    [DataRow(0u, true)]
    [DataRow(0x10000u, true)]
    [DataRow(0x18000u, true)]
    [DataRow(uint.MaxValue, true)]
    [DataRow(0x14000u, false)]
    [DataRow(0x1C000u, false)]
    public void Decode_WindowSize_MustBeAUsualOne(uint size, bool isUsual)
    {
        byte[] file = [.. CompressedFixtures.SmallLzma];
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(1), size);

        if (isUsual)
        {
            Assert.AreEqual(CompressedFixtures.SmallText, Text(file));
        }
        else
        {
            PythonErrorAssert.IsUnsupportedLzmaFormat(() => CompressedFile.DecompressXz(file));
        }
    }

    [TestMethod]
    public void Decode_SizeOf256GiB_IsUnsupportedFormat()
    {
        PythonErrorAssert.IsUnsupportedLzmaFormat(() => CompressedFile.DecompressXz(WithSize(CompressedFixtures.SmallLzma, 1UL << 38)));
    }

    [TestMethod]
    public void Decode_TextThatIsNotCompressed_IsUnsupportedFormat()
    {
        PythonErrorAssert.IsUnsupportedLzmaFormat(() => CompressedFile.DecompressXz(CompressedFixtures.SmallBytes));
    }

    private static byte[] WithSize(byte[] file, ulong size)
    {
        byte[] changed = [.. file];
        BinaryPrimitives.WriteUInt64LittleEndian(changed.AsSpan(5), size);
        return changed;
    }

    private static string Text(byte[] file) => Encoding.ASCII.GetString(CompressedFile.DecompressXz(file));
}
