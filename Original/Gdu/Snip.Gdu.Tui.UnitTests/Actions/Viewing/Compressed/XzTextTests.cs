using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>What is said of a broken structure is gdu 6.0.0's <c>internal/xzcheck</c>; no stream footer and a large dictionary were measured.</summary>
[TestClass]
public sealed class XzTextTests
{
    private const int IndexStart = 32;
    private const int BlockHeader = 12;

    private static byte[] Whole => CompressedSamples.Xz;

    [TestMethod]
    public void Decompress_StreamsWithPadding_AreOneText()
    {
        Assert.AreEqual("one\ntwo\n", CompressedSamples.ReadAll(CompressedSamples.XzOfTwoBlocks));
        Assert.AreEqual("one\ntwo\nthree\n", CompressedSamples.ReadAll([.. Whole, 0, 0, 0, 0, .. CompressedSamples.OtherXz, 0, 0, 0, 0]));
    }

    [TestMethod]
    [DataRow("junk\n")]
    [DataRow("a text that is no xz file and longer than one\n")]
    public void Decompress_DataAfterAStream_IsRefusedBeforeAnyText(string after) =>
        Assert.AreEqual("! xz: no stream footer", CompressedSamples.ReadAll([.. Whole, .. Encoding.ASCII.GetBytes(after)]));

    [TestMethod]
    public void Decompress_CutOff_IsRefusedBeforeAnyText()
    {
        Assert.AreEqual("! xz: no stream footer", CompressedSamples.ReadAll(Whole[..^4]));
        Assert.AreEqual("! xz: truncated stream", CompressedSamples.ReadAll(Whole[..12]));

        // A stream found from the end that leaves two bytes before it.
        Assert.AreEqual("! xz: truncated file", CompressedSamples.ReadAll([.. Whole[..6], .. Whole[4..]]));
    }

    [TestMethod]
    public void Decompress_LargeDictionary_IsRefused() =>
        Assert.AreEqual("! xz: the dictionary asked for is too large: 128 MiB", CompressedSamples.ReadAll(CompressedSamples.XzWithLargeDictionary));

    [TestMethod]
    [DataRow((byte)40, "xz: the dictionary asked for is too large: 4095 MiB")]
    [DataRow((byte)41, "lzma: invalid dictionary size code")]
    public void Decompress_DictionaryCodes_AreChecked(byte code, string reason) => Assert.AreEqual($"! {reason}", ReadChanged(BlockHeader + 6, code));

    [TestMethod]
    public void Decompress_UnknownFilter_SaysWhich() =>
        Assert.AreEqual("! The compressed data uses xz filter 0x03, which is not decoded yet.", CompressedSamples.ReadAll(CompressedSamples.XzWithDeltaFilter));

    [TestMethod]
    public void Decompress_DamagedText_IsCorrupt() => Assert.AreEqual("xne\ntwo\n! xz: corrupt input", ReadChanged(BlockHeader + 19, (byte)'x'));

    [TestMethod]
    public void Decompress_BrokenIndex_IsRefused()
    {
        int index = Array.LastIndexOf(Whole, (byte)0x20) - 2;

        Assert.AreEqual("! xz: no index", ReadChanged(index, 1));
        Assert.AreEqual("! xz: invalid index", ReadChanged(index + 1, 100));
        Assert.AreEqual("! xz: invalid index record", ReadChanged(index + 1, 3));
        Assert.AreEqual("! xz: blocks out of the file", ReadChanged(index + 2, 0x7F));
        Assert.AreEqual("! xz: index out of the file", ReadChanged(Whole.Length - 8, 0x7F));
    }

    [TestMethod]
    public void Decompress_IndexNumbersTooLong_AreRefused()
    {
        Assert.AreEqual("! xz: invalid index", CompressedSamples.ReadAll(WithIndex([0, .. Enumerable.Repeat((byte)0xFF, 11)])));
        Assert.AreEqual("! xz: invalid index", CompressedSamples.ReadAll(WithIndex([0, .. Enumerable.Repeat((byte)0xFF, 9), 2, 0])));
        Assert.AreEqual("! xz: invalid index record", CompressedSamples.ReadAll(WithIndex([0, 1, .. Enumerable.Repeat((byte)0xFF, 9), 1])));
        Assert.AreEqual("! xz: invalid index record", CompressedSamples.ReadAll(WithIndex([0, 1, 4, 0xFF])));
    }

    [TestMethod]
    [DataRow(0, 0, "xz: no block header")]
    [DataRow(2, 0xFF, "xz: invalid block header")]
    [DataRow(4, 0xFF, "xz: invalid filter")]
    [DataRow(5, 0x7F, "xz: invalid filter")]
    [DataRow(5, 2, "xz: invalid LZMA2 filter")]
    public void Decompress_BrokenBlockHeader_IsRefused(int offset, int value, string reason)
    {
        byte[] damaged = Whole;
        damaged[BlockHeader + offset] = (byte)value;
        if (value == 0xFF)
        {
            damaged.AsSpan(BlockHeader + offset, 16 - offset).Fill(0xFF);
        }

        Assert.AreEqual($"! {reason}", CompressedSamples.ReadAll(damaged));
    }

    [TestMethod]
    public void Decompress_AnyByteChangedOrCutOff_GivesTextOrAReason()
    {
        for (int index = 6; index < Whole.Length; index++)
        {
            Assert.IsNotNull(ReadChanged(index, 0xFF));
            Assert.IsNotNull(ReadChanged(index, 0));
            Assert.IsNotNull(CompressedSamples.ReadAll(Whole[..index]));
        }
    }

    private static string ReadChanged(int index, byte value)
    {
        byte[] changed = Whole;
        changed[index] = value;
        return CompressedSamples.ReadAll(changed);
    }

    // A stream header, an index and a footer that gives the index's length.
    private static byte[] WithIndex(byte[] index)
    {
        byte[] padded = [.. index, .. new byte[(4 - (index.Length % 4)) % 4]];
        return [.. Whole[..BlockHeader], .. new byte[IndexStart], .. padded, 0, 0, 0, 0, (byte)((padded.Length / 4) - 1), 0, 0, 0, 0, 1, (byte)'Y', (byte)'Z'];
    }
}
