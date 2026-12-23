using System.IO.Compression;
using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>Deflate data written by the base class library, and blocks written bit by bit whose errors are those of Go's <c>compress/flate</c>.</summary>
[TestClass]
public sealed class DeflateDecoderTests
{
    private static (byte[] Bytes, string End) Read(params byte[] compressed) => CompressedBytes.ReadAll(new DeflateDecoder().DecodeStream, compressed);

    /// <summary>Packs numbers, each given with its width in bits, the lowest bit of each first.</summary>
    private static byte[] Bits(params (int Value, int Width)[] numbers)
    {
        List<byte> bytes = [];
        int count = 0;
        foreach ((int value, int width) in numbers)
        {
            for (int bit = 0; bit < width; bit++, count++)
            {
                if (count % 8 == 0)
                {
                    bytes.Add(0);
                }

                bytes[^1] |= (byte)(((value >> bit) & 1) << (count % 8));
            }
        }

        return [.. bytes];
    }

    /// <summary>The start of a block that brings its own codes: so many literal, distance and code length codes, then the lengths of the last.</summary>
    private static (int Value, int Width)[] DynamicBlock(int literals, int distances, params int[] codeLengths) =>
        [(1, 1), (2, 2), (literals - 257, 5), (distances - 1, 5), (codeLengths.Length - 4, 4), .. codeLengths.Select(length => (length, 3))];

    [TestMethod]
    [DataRow(CompressionLevel.NoCompression)]
    [DataRow(CompressionLevel.Fastest)]
    [DataRow(CompressionLevel.Optimal)]
    [DataRow(CompressionLevel.SmallestSize)]
    public void DecodeStream_DataOfEveryKind_GivesItBack(CompressionLevel level)
    {
        Random random = new(701);
        foreach (int kinds in new[] { 1, 2, 3, 20, 200, 256 })
        {
            // A skewed choice of bytes gives codes of many lengths, long ones too; the repeats give matches of every distance.
            byte[] bytes = new byte[300_000];
            for (int at = 0; at < bytes.Length; at++)
            {
                bytes[at] = at > 40_000 && at % 5000 > 3000 ? bytes[at - 1 - (at / 5000 * 500)] : (byte)(kinds * Math.Pow(random.NextDouble(), 6));
            }

            (byte[] decoded, string end) = Read(CompressedBytes.Deflate(bytes, level));

            Assert.AreEqual("end", end);
            CollectionAssert.AreEqual(bytes, decoded);
        }
    }

    [TestMethod]
    public void DecodeStream_EndsInsideTheInput_LeavesThePositionAfterIt()
    {
        byte[] data = CompressedBytes.Deflate(new byte[100_000], CompressionLevel.Optimal);
        CompressedInput input = new(new MemoryStream([.. data, 42]));

        long length = new DeflateDecoder().DecodeStream(input).Sum(segment => (long)segment.Length);

        Assert.AreEqual((100_000L, data.Length), (length, input.Position));
        Assert.AreEqual(42, input.ReadByte());
    }

    /// <summary>Whatever the place, the bytes before it are those of the whole data, and the end is noticed.</summary>
    [TestMethod]
    [DataRow(CompressionLevel.NoCompression)]
    [DataRow(CompressionLevel.Optimal)]
    public void DecodeStream_CutAnywhere_GivesEveryByteBeforeIt(CompressionLevel level)
    {
        byte[] bytes = [.. Enumerable.Range(0, 3000).SelectMany(number => System.Text.Encoding.ASCII.GetBytes($"a={number * 7919 % 1009}\n"))];
        byte[] compressed = CompressedBytes.Deflate(bytes, level);
        int before = 0;
        for (int length = 0; length < compressed.Length; length += 101)
        {
            (byte[] decoded, string end) = Read(compressed[..length]);

            Assert.AreEqual("cut short", end);
            Assert.IsGreaterThanOrEqualTo(before, decoded.Length);
            Assert.IsTrue(bytes.AsSpan().StartsWith(decoded));
            before = decoded.Length;
        }

        Assert.IsGreaterThan(bytes.Length / 2, before);
    }

    /// <summary>Damage may change the text, but the decoder always comes to an end, and never fails otherwise.</summary>
    [TestMethod]
    public void DecodeStream_DamagedAnywhere_EndsWithTextOrAnError()
    {
        byte[] bytes = [.. Enumerable.Range(0, 2000).SelectMany(number => System.Text.Encoding.ASCII.GetBytes($"a={number * 7919 % 1009}\n"))];
        byte[] compressed = CompressedBytes.Deflate(bytes, CompressionLevel.Optimal);
        Random random = new(701);
        for (int run = 0; run < 2000; run++)
        {
            byte[] damaged = [.. compressed];
            damaged[random.Next(damaged.Length)] ^= (byte)(1 << random.Next(8));

            (_, string end) = Read(damaged);

            Assert.IsTrue(end is "end" or "cut short" || end.StartsWith("flate: corrupt input before offset ", StringComparison.Ordinal), end);
        }
    }

    [TestMethod]
    public void DecodeStream_UncompressedBlocks_GivesTheirBytes()
    {
        Assert.AreEqual((0, "end"), (Read(1, 0, 0, 0xFF, 0xFF).Bytes.Length, Read(1, 0, 0, 0xFF, 0xFF).End));
        CollectionAssert.AreEqual("abc"u8.ToArray(), Read([0, 2, 0, 0xFD, 0xFF, .. "ab"u8, 1, 1, 0, 0xFE, 0xFF, .. "c"u8]).Bytes);
    }

    [TestMethod]
    public void DecodeStream_BadBlockStart_NamesTheOffset()
    {
        Assert.AreEqual("flate: corrupt input before offset 1", Read(7, 0, 0).End);
        Assert.AreEqual("flate: corrupt input before offset 5", Read(1, 4, 0, 0, 0, 65).End);
    }

    [TestMethod]
    public void DecodeStream_FixedCodesThatStandForNothing_AreCorrupt()
    {
        // Symbols 286 and 287 are 11000110 and 11000111, first bit first; distances 30 and 31 are 11110 and 11111.
        (int, int)[] block = [(1, 1), (1, 2)];

        Assert.AreEqual("flate: corrupt input before offset 2", Read(Bits([.. block, (0b01100011, 8)])).End);
        Assert.AreEqual("flate: corrupt input before offset 2", Read(Bits([.. block, (0b1000000, 7), (0b01111, 5)])).End);
    }

    [TestMethod]
    public void DecodeStream_DistanceBeforeTheStart_IsCorruptAfterTheBytesBeforeIt()
    {
        // The literal 'a' (0x30 + 0x61 = 10010001), then length 3 at distance 2.
        (byte[] bytes, string end) = Read(Bits((1, 1), (1, 2), (0b10001001, 8), (0b1000000, 7), (0b10000, 5)));

        CollectionAssert.AreEqual("a"u8.ToArray(), bytes);
        Assert.AreEqual("flate: corrupt input before offset 3", end);
    }

    [TestMethod]
    [DataRow(287, 1)]
    [DataRow(257, 31)]
    public void DecodeStream_TooManyCodes_IsCorrupt(int literals, int distances) =>
        Assert.StartsWith("flate: corrupt input", Read(Bits([.. DynamicBlock(literals, distances, 0, 0, 0, 0), (0, 32)])).End);

    [TestMethod]
    [DataRow(new[] { 0, 0, 0, 0 }, DisplayName = "no codes at all")]
    [DataRow(new[] { 1, 1, 1, 0 }, DisplayName = "more codes than there are")]
    [DataRow(new[] { 2, 2, 0, 0 }, DisplayName = "bits that are no code")]
    [DataRow(new[] { 2, 0, 0, 0 }, DisplayName = "one code of two bits")]
    [DataRow(new[] { 1, 0, 0, 0 }, DisplayName = "a repeat with nothing before it")]
    public void DecodeStream_BadCodeLengths_AreCorrupt(int[] codeLengths) =>
        Assert.StartsWith("flate: corrupt input", Read(Bits([.. DynamicBlock(257, 1, codeLengths), (0, 32)])).End);

    [TestMethod]
    public void DecodeStream_MoreCodeLengthsThanSymbols_IsCorrupt()
    {
        // The one code repeats 138 zeros at a time, which goes past 258.
        Assert.StartsWith("flate: corrupt input", Read(Bits([.. DynamicBlock(257, 1, 0, 0, 1, 0), (0, 1), (127, 7), (0, 1), (127, 7), (0, 32)])).End);
    }

    [TestMethod]
    public void DecodeStream_IncompleteLiteralCodes_AreCorrupt()
    {
        // Code lengths 0 and 2 have a code each: every literal is absent but the last two, which leaves half the bits without a code.
        (int, int)[] block = [.. DynamicBlock(257, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1), (0, 0)];

        Assert.StartsWith("flate: corrupt input", Read(Bits([.. block, (1, 1), (127, 7), (1, 1), (108, 7), (0, 32)])).End);
    }

    [TestMethod]
    public void DecodeStream_StreamsInTurn_DoNotSeeEachOthersBytes()
    {
        DeflateDecoder decoder = new();
        CollectionAssert.AreEqual("abc"u8.ToArray(), CompressedBytes.ReadAll(decoder.DecodeStream, CompressedBytes.Deflate("abc"u8.ToArray(), CompressionLevel.Optimal)).Bytes);

        (byte[] bytes, string end) = CompressedBytes.ReadAll(decoder.DecodeStream, Bits((1, 1), (1, 2), (0b1000000, 7), (0, 5)));

        Assert.IsEmpty(bytes);
        Assert.AreEqual("flate: corrupt input before offset 2", end);
    }

    /// <summary>A GiB of zeros is about a megabyte: only what is asked for may be decoded.</summary>
    [TestMethod]
    public void DecodeStream_FirstSegment_DecodesOneWindowOnly()
    {
        byte[] compressed = CompressedBytes.Deflate(new byte[10_000_000], CompressionLevel.Optimal);
        CompressedInput input = new(new MemoryStream(compressed));

        ReadOnlyMemory<byte> first = new DeflateDecoder().DecodeStream(input).First();

        Assert.IsLessThanOrEqualTo(64 * 1024, first.Length);
        Assert.IsLessThan(1000L, input.Position);
    }
}
