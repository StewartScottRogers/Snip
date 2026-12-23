using System.Text;
using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>Every message, and which bytes come before it, is measured from mlr 6.24.0, whose JSON and XTAB readers print the messages.</summary>
[TestClass]
public sealed class GzipDecoderTests
{
    private const string Text = "a=1\na=2\n";

    private static (string Text, string End) Read(params byte[] compressed) => CompressedBytes.ReadText(GzipDecoder.Decode, compressed);

    private static byte[] AfterHeader(string text) => CompressedBytes.Gzip(text)[10..];

    private static byte[] Letters(int count) => [.. Enumerable.Repeat((byte)'x', count)];

    [TestMethod]
    public void Decode_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => GzipDecoder.Decode(null!));

    [TestMethod]
    public void Decode_SeveralMembers_GivesTheTextOfAll() =>
        Assert.AreEqual(("one two ", "end"), Read([.. CompressedBytes.Gzip("one "), .. CompressedBytes.Gzip(string.Empty), .. CompressedBytes.Gzip("two ")]));

    [TestMethod]
    public void Decode_VeryManyEmptyMembers_ReadsThemInTurn()
    {
        byte[] empty = CompressedBytes.Gzip(string.Empty);
        byte[] members = new byte[empty.Length * 100_000];
        for (int at = 0; at < members.Length; at += empty.Length)
        {
            empty.CopyTo(members, at);
        }

        Assert.AreEqual((Text, "end"), Read([.. members, .. CompressedBytes.Gzip(Text)]));
    }

    [TestMethod]
    [DataRow("rubbish that is long", "gzip: invalid header")]
    [DataRow("short", "cut short")]
    public void Decode_RubbishAfterTheData_IsAnErrorAfterTheText(string rubbish, string end) =>
        Assert.AreEqual((Text, end), Read([.. CompressedBytes.Gzip(Text), .. Encoding.ASCII.GetBytes(rubbish)]));

    [TestMethod]
    public void Decode_EveryHeaderField_IsSkipped()
    {
        byte[] header = [.. CompressedBytes.GzipHeader(2 | 4 | 8 | 16), 3, 0, .. "abc"u8, .. "name\0"u8, .. "comment\0"u8];
        uint checksum = Crc32.Append(0, header);

        Assert.AreEqual((Text, "end"), Read([.. header, (byte)checksum, (byte)(checksum >> 8), .. AfterHeader(Text)]));
        Assert.AreEqual((string.Empty, "gzip: invalid header"), Read([.. header, (byte)~checksum, (byte)(checksum >> 8), .. AfterHeader(Text)]));
        Assert.AreEqual((string.Empty, "cut short"), Read([.. header, (byte)checksum]));
    }

    [TestMethod]
    [DataRow((byte)8)]
    [DataRow((byte)16)]
    public void Decode_NameOrComment_HoldsAtMost511Bytes(byte field)
    {
        byte[] header = CompressedBytes.GzipHeader(field);

        Assert.AreEqual((Text, "end"), Read([.. header, .. Letters(511), 0, .. AfterHeader(Text)]));
        Assert.AreEqual((string.Empty, "gzip: invalid header"), Read([.. header, .. Letters(512), 0, .. AfterHeader(Text)]));
        Assert.AreEqual((string.Empty, "gzip: invalid header"), Read([.. header, .. Letters(100_000)]));
        Assert.AreEqual((string.Empty, "cut short"), Read([.. header, .. Letters(100)]));
    }

    [TestMethod]
    public void Decode_LongestExtraField_IsSkippedAndMayBeCutShort()
    {
        byte[] header = [.. CompressedBytes.GzipHeader(4), 0xFF, 0xFF];

        Assert.AreEqual((Text, "end"), Read([.. header, .. Letters(65535), .. AfterHeader(Text)]));
        Assert.AreEqual((string.Empty, "cut short"), Read([.. header, .. Letters(100)]));
        Assert.AreEqual((string.Empty, "cut short"), Read(header[..11]));
    }

    [TestMethod]
    [DataRow(0, "EOF")]
    [DataRow(1, "cut short")]
    [DataRow(9, "cut short")]
    [DataRow(10, "cut short")]
    public void Decode_CutInTheHeader_SaysSo(int length, string end) => Assert.AreEqual((string.Empty, end), Read(CompressedBytes.Gzip(Text)[..length]));

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public void Decode_WrongMagicOrMethod_IsAnInvalidHeader(int at)
    {
        byte[] compressed = CompressedBytes.Gzip(Text);
        compressed[at] ^= 1;

        Assert.AreEqual((string.Empty, "gzip: invalid header"), Read(compressed));
    }

    [TestMethod]
    [DataRow(8)]
    [DataRow(1)]
    public void Decode_WrongChecksumOrLength_IsAnErrorAfterTheText(int fromEnd)
    {
        byte[] compressed = CompressedBytes.Gzip(Text);
        compressed[^fromEnd] ^= 1;

        Assert.AreEqual((Text, "gzip: invalid checksum"), Read([.. compressed, .. CompressedBytes.Gzip(Text)]));
    }

    [TestMethod]
    public void Decode_CutInTheChecksum_IsAnErrorAfterTheText() => Assert.AreEqual((Text, "cut short"), Read(CompressedBytes.Gzip(Text)[..^1]));

    [TestMethod]
    public void Decode_HeaderOnly_IsReadBeforeTheFirstSegment() =>
        Assert.ThrowsExactly<IOException>(() => GzipDecoder.Decode(new CompressedInput(new MemoryStream("not gzip data"u8.ToArray()))));
}
