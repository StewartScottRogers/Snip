using System.Text;
using static Snip.Decompression.UnitTests.ZstdTestFrame;

namespace Snip.Decompression.UnitTests;

/// <summary>
/// The sequences of compressed blocks. A sequence with literal length code <c>l</c> has <c>l</c> literals (below 16), match length
/// code <c>m</c> a match of <c>m</c> + 3 bytes, and offset code <c>o</c> the value 2^<c>o</c> plus <c>o</c> bits: up to 3 names one of
/// the last three offsets, at first 1, 4 and 8, and more is the offset plus 3.
/// </summary>
[TestClass]
public sealed class ZstdSequenceTests
{
    private const string Ten = "abcdefghij";

    private static (int Type, byte[] Content) TenBytes => (Raw, Encoding.ASCII.GetBytes(Ten));

    [TestMethod]
    [DataRow("X", 1, 0, 0x01, "XXXX", DisplayName = "the last offset")]
    [DataRow("", 0, 0, 0x01, "ghi", DisplayName = "no literals: the second")]
    [DataRow("X", 1, 1, 0x02, "Xhij", DisplayName = "the second")]
    [DataRow("X", 1, 1, 0x03, "Xdef", DisplayName = "the third")]
    [DataRow("", 0, 1, 0x02, "cde", DisplayName = "no literals: the third")]
    public void DecodeStream_RepeatedOffset_CopiesFromIt(string literals, int literalCode, int offsetCode, int bits, string added)
    {
        byte[] frame = Of(TenBytes, Sequences(literals, 1, (byte)literalCode, (byte)offsetCode, 0, (byte)bits));

        Assert.AreEqual(Ten + added, Text(Decode(frame)));
    }

    [TestMethod]
    [DataRow(1, 0x03, "hij", DisplayName = "no literals: one less than the last")]
    [DataRow(0, 0x01, "fff", DisplayName = "the offset before the last new one is second")]
    public void DecodeStream_AfterANewOffset_RemembersIt(int offsetCode, int bits, string added)
    {
        byte[] frame = Of(TenBytes, Sequences(string.Empty, 1, 0, 3, 0, 0x0A), Sequences(string.Empty, 1, 0, (byte)offsetCode, 0, (byte)bits));

        Assert.AreEqual(Ten + "def" + added, Text(Decode(frame)));
    }

    [TestMethod]
    public void DecodeStream_OneLessThanAnOffsetOfOne_IsCorrupt() =>
        DataErrorAssert.IsCorrupt(() => Decode(Of(TenBytes, Sequences(string.Empty, 1, 0, 1, 0, 0x03))));

    [TestMethod]
    public void DecodeStream_TablesUsedAgain_AreThoseOfTheBlockBefore()
    {
        byte[] again = [.. Literals("Y"), 1, 0xFC, 0x0A];

        Assert.AreEqual(Ten + "XefgYijX", Text(Decode(Of(TenBytes, Sequences("X", 1, 1, 3, 0, 0x0A), (Compressed, again)))));
    }

    [TestMethod]
    [DataRow(200, new byte[] { 0x80, 200 }, DisplayName = "two bytes")]
    [DataRow(32_600, new byte[] { 0xFF, 88, 0 }, DisplayName = "three bytes")]
    public void DecodeStream_LongSequenceCount_IsRead(int count, byte[] written)
    {
        byte[] block = [0, .. written, AllRunLength, 0, 0, 0, 0x01];

        Assert.HasCount(Ten.Length + (3 * count), Decode(Of(TenBytes, (Compressed, block))));
    }

    [TestMethod]
    public void DecodeStream_BlockThatGivesMoreThanABlockHolds_IsCorrupt()
    {
        byte[] block = [0, 0xFF, 0xE0, 0x2C, AllRunLength, 0, 0, 0, 0x01];

        DataErrorAssert.IsCorrupt(() => Decode(Of(TenBytes, (Compressed, block))));
    }

    /// <summary>Each row is what follows an empty literals section, after ten bytes.</summary>
    [TestMethod]
    [DataRow(new byte[0], DisplayName = "no sequences section")]
    [DataRow(new byte[] { 0, 0 }, DisplayName = "bytes after no sequences")]
    [DataRow(new byte[] { 0x80 }, DisplayName = "count cut short")]
    [DataRow(new byte[] { 1 }, DisplayName = "no modes")]
    [DataRow(new byte[] { 1, 0x55 }, DisplayName = "reserved modes bits")]
    [DataRow(new byte[] { 1, 0xFC, 0x01 }, DisplayName = "no tables to use again")]
    [DataRow(new byte[] { 1, 0x54 }, DisplayName = "no code to repeat")]
    [DataRow(new byte[] { 1, 0x54, 36, 0, 0, 0x01 }, DisplayName = "literal length code too large")]
    [DataRow(new byte[] { 1, 0x54, 0, 32, 0, 0x01 }, DisplayName = "offset code too large")]
    [DataRow(new byte[] { 1, 0x54, 0, 0, 53, 0x01 }, DisplayName = "match length code too large")]
    [DataRow(new byte[] { 1, 0x54, 0, 0, 0 }, DisplayName = "no stream")]
    [DataRow(new byte[] { 1, 0x54, 0, 0, 0, 0x00 }, DisplayName = "no end mark")]
    [DataRow(new byte[] { 1, 0x54, 0, 0, 0, 0x02 }, DisplayName = "bits left over")]
    [DataRow(new byte[] { 1, 0x54, 0, 3, 0, 0x02 }, DisplayName = "bits missing")]
    [DataRow(new byte[] { 1, 0x54, 5, 0, 0, 0x01 }, DisplayName = "more literals than there are")]
    [DataRow(new byte[] { 1, 0x54, 0, 4, 0, 0x10 }, DisplayName = "a match from before the first byte")]
    [DataRow(new byte[] { 1, 0x54, 0, 31, 0, 0x80, 0, 0, 0 }, DisplayName = "the largest offset code")]
    [DataRow(new byte[] { 1, 0x80, 0x0F }, DisplayName = "accuracy log over the limit")]
    [DataRow(new byte[] { 1, 0x80 }, DisplayName = "description past the block")]
    [DataRow(new byte[] { 1, 0x80, 0x10, 0xFE, 0xFF, 0xFF, 0xFF, 0xFF }, DisplayName = "zeros past the last code")]
    public void DecodeStream_DamagedSequences_IsCorrupt(byte[] section) =>
        DataErrorAssert.IsCorrupt(() => Decode(Of(TenBytes, (Compressed, [0, .. section]))));

    private static string Text(byte[] bytes) => Encoding.ASCII.GetString(bytes);
}
