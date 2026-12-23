using System.Text;
using Snip.Csvkit.Arguments.Input.Decompression;
using Snip.Decompression;
using Snip.Decompression.UnitTests;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>How a file's streams follow one another (CPython 3.14.11 <c>Lib/compression/_common/_streams.py</c> lines 67-112), and snip's limit on the result.</summary>
[TestClass]
public sealed class CompressedFileTests
{
    private static readonly byte[] SmallXz = CompressedFixtures.SmallXzWithCrc64;

    [TestMethod]
    public void Decompress_SeveralStreams_AreJoined()
    {
        Assert.AreEqual(CompressedFixtures.SmallText + CompressedFixtures.SmallText, Bzip2([.. CompressedFixtures.SmallBzip2, .. CompressedFixtures.SmallBzip2]));
        Assert.AreEqual(CompressedFixtures.SmallText + CompressedFixtures.SmallText, Xz([.. SmallXz, .. SmallXz]));
        Assert.AreEqual(CompressedFixtures.SmallText + CompressedFixtures.SmallText, Xz([.. SmallXz, .. CompressedFixtures.SmallLzma]));
    }

    [TestMethod]
    public void Decompress_DataAfterAStreamThatIsNoStream_IsIgnored()
    {
        Assert.AreEqual(CompressedFixtures.SmallText, Bzip2([.. CompressedFixtures.SmallBzip2, .. "BZip"u8]));
        Assert.AreEqual(CompressedFixtures.SmallText, Bzip2([.. CompressedFixtures.SmallBzip2, .. "BZhello"u8]));
        Assert.AreEqual(CompressedFixtures.SmallText, Xz([.. SmallXz, .. CompressedFixtures.SmallBytes]));
    }

    [TestMethod]
    public void Decompress_TrailingLzmaDataThatGoesBadAfterSomeText_LosesThatText()
    {
        Assert.AreEqual(CompressedFixtures.SmallText, Xz([.. SmallXz, .. CompressedFixtures.SmallLzma[..^1], 1]));
    }

    [TestMethod]
    public void Decompress_DamagedLaterStream_IsAnError()
    {
        PythonErrorAssert.IsInvalidBzip2(() => Bzip2([.. CompressedFixtures.SmallBzip2, .. "BZh9 is not a block"u8]));
        PythonErrorAssert.IsCorruptLzma(() => Xz([.. SmallXz, .. SmallXz[..8], .. new byte[4]]));
    }

    [TestMethod]
    public void Decompress_TruncatedLaterStream_IsEofError()
    {
        PythonErrorAssert.IsTruncated(() => Bzip2([.. CompressedFixtures.SmallBzip2, .. "BZh"u8]));
        PythonErrorAssert.IsTruncated(() => Xz([.. SmallXz, .. SmallXz[..^1]]));
    }

    [TestMethod]
    public void Decompress_LaterStreamBadAfterPythonsFirstChunk_IsAnError()
    {
        // Python has given out 8,192 bytes of the stream by the time it meets the error, so it is no trailing data.
        PlannedDecoder decoder = new(CompressedFile.PythonChunkSize, 1);

        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.Decompress(new byte[2], decoder, 100_000));
    }

    [TestMethod]
    public void Decompress_LaterStreamBadAfterPythonsFirstRead_IsAnError()
    {
        PlannedDecoder bad = new(0, CompressedFile.PythonReadSize);
        PlannedDecoder ignored = new(0, CompressedFile.PythonReadSize - 1);

        PythonErrorAssert.IsCorruptLzma(() => CompressedFile.Decompress(new byte[CompressedFile.PythonReadSize + 1], bad, 100_000));
        Assert.HasCount(1, CompressedFile.Decompress(new byte[CompressedFile.PythonReadSize], ignored, 100_000));
    }

    [TestMethod]
    public void Decompress_XzStreamPadding_IsReadAsLzmaStreamsAsPythonDoes()
    {
        // 18 zero bytes are an empty .lzma stream, so any other number of them ends in a truncated one.
        Assert.AreEqual(CompressedFixtures.SmallText, Xz([.. SmallXz, .. new byte[36]]));
        PythonErrorAssert.IsTruncated(() => Xz([.. SmallXz, .. new byte[4]]));
    }

    [TestMethod]
    public void Decompress_MoreThanTheMaximum_IsMemoryErrorBeforeTheMemoryIsTaken()
    {
        const string Message = "the decompressed file is longer than 1000 bytes";

        PythonErrorAssert.Raises("MemoryError", Message, () => CompressedFile.Decompress(CompressedFixtures.RandomisedBzip2, new Bzip2StreamDecoder(), 1000));
        PythonErrorAssert.Raises("MemoryError", Message, () => CompressedFile.Decompress(CompressedFixtures.TwoChunksXz, new LzmaAutoStreamDecoder(), 1000));
        PythonErrorAssert.Raises("MemoryError", Message, () => CompressedFile.Decompress([.. SmallXz, .. CompressedFixtures.RowsLzma], new LzmaAutoStreamDecoder(), 1000));
        Assert.HasCount(8, CompressedFile.Decompress(SmallXz, new LzmaAutoStreamDecoder(), 8));
    }

    private static string Bzip2(byte[] file) => Encoding.ASCII.GetString(CompressedFile.DecompressBzip2(file));

    private static string Xz(byte[] file) => Encoding.ASCII.GetString(CompressedFile.DecompressXz(file));

    /// <summary>A first stream of one byte, then a stream that is bad after giving and reading as much as planned.</summary>
    private sealed class PlannedDecoder(int bytesWritten, int bytesRead) : ICompressedStreamDecoder
    {
        private bool isLater;

        public string DataErrorTypeName => CompressedDataErrors.LzmaTypeName;

        public bool StartsWithMagic(ReadOnlySpan<byte> bytes) => false;

        public void DecodeStream(CompressedInput input, DecompressedOutput output)
        {
            if (isLater)
            {
                input.ReadBytes(bytesRead);
                output.WriteRepeated(0, bytesWritten);
                throw CompressedDataErrors.CorruptLzmaData();
            }

            isLater = true;
            output.Write(input.ReadByte());
        }
    }
}
