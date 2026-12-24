using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>What the viewer says of an xz file. The check of its structure has its own tests, <c>XzDictionaryCheckTests</c>.</summary>
[TestClass]
public sealed class XzTextTests
{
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
    public void Decompress_UnknownFilter_SaysWhich() =>
        Assert.AreEqual("! The compressed data uses xz filter 0x03, which is not decoded yet.", CompressedSamples.ReadAll(CompressedSamples.XzWithDeltaFilter));

    [TestMethod]
    public void Decompress_DamagedText_IsCorrupt() => Assert.AreEqual("xne\ntwo\n! xz: corrupt input", ReadChanged(BlockHeader + 19, (byte)'x'));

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
}
