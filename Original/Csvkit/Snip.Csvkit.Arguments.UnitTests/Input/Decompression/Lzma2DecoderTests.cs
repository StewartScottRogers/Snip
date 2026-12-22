using System.Text;
using Snip.Csvkit.Arguments.Input.Decompression;

namespace Snip.Csvkit.Arguments.UnitTests.Input.Decompression;

/// <summary>LZMA2 chunks and the LZMA data in them, against files xz 5.8.4 wrote and what liblzma's <c>lzma2_decoder.c</c> refuses.</summary>
[TestClass]
public sealed class Lzma2DecoderTests
{
    /// <summary>The LZMA chunk of <see cref="CompressedFixtures.RepeatedXz"/>: its control byte, sizes, properties and 16 bytes of data.</summary>
    private static readonly byte[] RepeatedChunk = CompressedFixtures.RepeatedXz[32..54];

    private static readonly string RepeatedText = string.Concat(Enumerable.Repeat(CompressedFixtures.SmallText, 8));

    [TestMethod]
    public void Decode_FilesXzWrote_GiveTheirText()
    {
        Assert.AreEqual(CompressedFixtures.RowsText, Encoding.ASCII.GetString(CompressedFile.DecompressXz(CompressedFixtures.RowsXz)));
        Assert.AreEqual(new string('a', 2_100_000), Encoding.ASCII.GetString(CompressedFile.DecompressXz(CompressedFixtures.TwoChunksXz)));
    }

    [TestMethod]
    public void Decode_ChunkThatResetsOnlyTheState_KeepsTheProperties()
    {
        byte[] secondChunk = [0xA0, .. RepeatedChunk[1..5], .. RepeatedChunk[6..]];

        Assert.AreEqual(RepeatedText + RepeatedText, Decode([.. RepeatedChunk, .. secondChunk, 0]));
    }

    [TestMethod]
    public void Decode_UncompressedChunkAfterAnother_NeedsNoWindowReset()
    {
        Assert.AreEqual("ab", Decode([1, 0, 0, (byte)'a', 2, 0, 0, (byte)'b', 0]));
    }

    [TestMethod]
    public void Decode_BadControlByte_IsCorrupt()
    {
        AssertCorrupt([2, 0, 0, (byte)'a', 0], "The first chunk resets no window");
        AssertCorrupt([1, 0, 0, (byte)'a', 3, 0, 0, (byte)'b', 0], "3 is no control byte");
        AssertCorrupt([1, 0, 0, (byte)'a', 0xA0, .. RepeatedChunk[1..]], "No chunk has given properties");
    }

    [TestMethod]
    [DataRow(225, DisplayName = "More than any properties")]
    [DataRow(13, DisplayName = "lc 4 and lp 1")]
    public void Decode_UnsupportedProperties_AreCorrupt(int properties)
    {
        AssertCorrupt([.. RepeatedChunk[..5], (byte)properties, .. RepeatedChunk[6..], 0], "Properties");
    }

    [TestMethod]
    public void Decode_LzmaDataThatDoesNotFillItsChunk_IsCorrupt()
    {
        byte[] ChunkWith(int index, int change, params byte[] added)
        {
            byte[] chunk = [.. RepeatedChunk, .. added];
            chunk[index] = (byte)(chunk[index] + change);
            return [.. chunk, 0];
        }

        AssertCorrupt(ChunkWith(4, 1, 0), "A byte of the chunk is not read");
        AssertCorrupt(ChunkWith(4, -1), "The data goes on past the chunk");
        AssertCorrupt(ChunkWith(2, -1), "The text goes on past the chunk's size");
        AssertCorrupt(ChunkWith(6, 1), "The data does not start with a zero");
    }

    [TestMethod]
    public void Decode_MatchFartherBackThanTheWindow_IsCorrupt()
    {
        byte[] data = CompressedFixtures.RowsXz[32..];

        PythonErrorAssert.IsCorruptLzma(() => new Lzma2Decoder(new CompressedInput(data), new DecompressedOutput(100_000), windowSize: 16).Decode());
    }

    [TestMethod]
    public void Decode_MatchBeforeTheWindowsStart_IsCorrupt()
    {
        // The second chunk resets the window, so its first match finds nothing to copy although text came before it.
        byte[] secondChunk = [.. RepeatedChunk[..7], 0xC0, .. new byte[14]];

        AssertCorrupt([.. RepeatedChunk, .. secondChunk, 0], "A match before the window's start");
    }

    private static string Decode(byte[] data)
    {
        DecompressedOutput output = new(100_000);
        new Lzma2Decoder(new CompressedInput(data), output, 4096).Decode();
        return Encoding.ASCII.GetString(output.ToArray());
    }

    private static void AssertCorrupt(byte[] data, string reason)
    {
        try
        {
            PythonErrorAssert.IsCorruptLzma(() => Decode(data));
        }
        catch (AssertFailedException error)
        {
            throw new AssertFailedException(reason, error);
        }
    }
}
