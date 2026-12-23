namespace Snip.Miller.Decompression;

/// <summary>Every message, and which bytes come before it, is measured from mlr 6.24.0, whose JSON and XTAB readers print the messages.</summary>
[TestClass]
public sealed class ZlibDecoderTests
{
    private const string Text = "a=1\na=2\n";

    private static (string Text, string End) Read(params byte[] compressed) => CompressedBytes.ReadText(ZlibDecoder.Decode, compressed);

    [TestMethod]
    public void Decode_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => ZlibDecoder.Decode(null!));

    [TestMethod]
    public void Decode_DataAfterTheStream_IsNotRead() => Assert.AreEqual((Text, "end"), Read([.. CompressedBytes.Zlib(Text), .. CompressedBytes.Zlib(Text), 1]));

    [TestMethod]
    [DataRow(new byte[] { }, "cut short")]
    [DataRow(new byte[] { 0x78 }, "cut short")]
    [DataRow(new byte[] { 0x78, 0x9D }, "zlib: invalid header", DisplayName = "check bits")]
    [DataRow(new byte[] { 0x88, 0x1C }, "zlib: invalid header", DisplayName = "window of 64 KiB")]
    [DataRow(new byte[] { 0x79, 0x18 }, "zlib: invalid header", DisplayName = "not deflate")]
    [DataRow(new byte[] { 0x78, 0xBB, 0 }, "cut short", DisplayName = "in the dictionary's checksum")]
    [DataRow(new byte[] { 0x78, 0xBB, 0, 0, 0, 5 }, "zlib: invalid dictionary")]
    public void Decode_BadHeader_IsAnError(byte[] compressed, string end) => Assert.AreEqual((string.Empty, end), Read(compressed));

    [TestMethod]
    public void Decode_EmptyDictionary_IsRead() => Assert.AreEqual((Text, "end"), Read([0x78, 0xBB, 0, 0, 0, 1, .. CompressedBytes.Zlib(Text)[2..]]));

    [TestMethod]
    public void Decode_WrongOrCutChecksum_IsAnErrorAfterTheText()
    {
        byte[] wrong = CompressedBytes.Zlib(Text);
        wrong[^1] ^= 1;

        Assert.AreEqual((Text, "zlib: invalid checksum"), Read(wrong));
        Assert.AreEqual((Text, "cut short"), Read(wrong[..^1]));
    }

    /// <summary>The sums grow fastest with bytes of 255, over more than one run between reductions.</summary>
    [TestMethod]
    public void Decode_ChecksumOfLargeBytes_DoesNotOverflow()
    {
        string text = new('\u00FF', 100_000);

        Assert.AreEqual((text, "end"), Read(CompressedBytes.Zlib(text)));
    }
}
