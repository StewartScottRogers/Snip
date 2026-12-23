namespace Snip.Decompression.UnitTests;

/// <summary>Small files that decompress to far more: the decoders hold a bounded part of the text however long it is, and decode no more than is read.</summary>
// Not beside other tests: each garbage collection they cause adds about 6 KB to a thread's count of allocated bytes.
[TestClass]
[DoNotParallelize]
public sealed class DecompressionBombTests
{
    private const int BombChunks = 64;

    [TestMethod]
    public void Bzip2_StreamsOf30MillionBytes_TakeLittleMemory()
    {
        const int Streams = 100;
        CompressedInput input = new(new RepeatedBytesStream(CompressedFixtures.RandomisedBzip2, Streams));
        Bzip2Decoder decoder = new();
        long length = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();

        while (!input.IsAtEnd)
        {
            length += LengthOf(decoder.DecodeStream(input));
        }

        Assert.AreEqual(300_000L * Streams, length);
        Assert.IsLessThan(8_000_000L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void Xz_BlockOfOver125MillionBytes_TakesLittleMemory()
    {
        CompressedInput input = Decompressed.Input(XzBomb(out int textLength));
        long before = GC.GetAllocatedBytesForCurrentThread();

        long length = LengthOf(new XzDecoder().DecodeStream(input));

        Assert.AreEqual(textLength, length);
        Assert.IsGreaterThan(125_000_000L, length);
        Assert.IsLessThan(1_000_000L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [TestMethod]
    public void Xz_ReadOnlyInPart_IsDecodedOnlyThatFar()
    {
        byte[] bomb = XzBomb(out _);
        CompressedInput input = Decompressed.Input(bomb);
        using DecompressedStream stream = new(new XzDecoder().DecodeStream(input));

        Assert.AreEqual('a', stream.ReadByte());

        Assert.IsLessThan(bomb.Length / BombChunks, input.Position);
    }

    private static long LengthOf(IEnumerable<ReadOnlyMemory<byte>> segments)
    {
        long length = 0;
        foreach (ReadOnlyMemory<byte> segment in segments)
        {
            length += segment.Length;
        }

        return length;
    }

    /// <summary>The first LZMA2 chunk of <see cref="CompressedFixtures.TwoChunksXz"/>, almost 2 MiB of <c>a</c>, over and over.</summary>
    private static byte[] XzBomb(out int textLength)
    {
        byte[] file = CompressedFixtures.TwoChunksXz;
        int start = 12 + ((file[12] + 1) * 4);
        int compressedSize = ((file[start + 3] << 8) | file[start + 4]) + 1;
        byte[] chunk = file[start..(start + 6 + compressedSize)];
        textLength = BombChunks * (((chunk[0] & 0x1F) << 16) + ((chunk[1] << 8) | chunk[2]) + 1);
        XzTestStream stream = new()
        {
            Data = [.. Enumerable.Repeat(chunk, BombChunks).SelectMany(bytes => bytes), 0],
            TextLength = textLength,
        };
        return stream.ToBytes();
    }
}
