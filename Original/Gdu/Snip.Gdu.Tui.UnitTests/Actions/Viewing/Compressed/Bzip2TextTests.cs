using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>The messages were measured from gdu 6.0.0 for files like these, but for the one of damaged data, where gdu says more.</summary>
[TestClass]
public sealed class Bzip2TextTests
{
    private const string Text = "hello\nworld\n";

    private static byte[] Whole => CompressedSamples.Bzip2;

    [TestMethod]
    public void Decompress_SeveralStreams_AreOneText() => Assert.AreEqual(Text + Text, CompressedSamples.ReadAll([.. Whole, .. Whole]));

    [TestMethod]
    [DataRow("junkjunk", "bad magic value in continuation file")]
    [DataRow("BZ0", "non-Huffman entropy encoding")]
    [DataRow("BZhx", "invalid compression level")]
    public void Decompress_DataAfterAStream_IsRefusedAsGoDoes(string after, string reason) =>
        Assert.AreEqual($"{Text}! bzip2 data invalid: {reason}", CompressedSamples.ReadAll([.. Whole, .. Encoding.ASCII.GetBytes(after)]));

    [TestMethod]
    public void Decompress_ATextThatStartsAsBzip2_IsRefusedAsGduDoes() =>
        Assert.AreEqual("! bzip2 data invalid: invalid compression level", CompressedSamples.ReadAll(Encoding.ASCII.GetBytes("BZhello there\n")));

    [TestMethod]
    public void Decompress_CutOff_IsAnUnexpectedEnd()
    {
        Assert.AreEqual("! unexpected EOF", CompressedSamples.ReadAll(Whole[..30]));
        Assert.AreEqual("! unexpected EOF", CompressedSamples.ReadAll(Whole[..3]));
    }

    [TestMethod]
    public void Decompress_WrongChecksum_IsAfterTheText()
    {
        byte[] damaged = Whole;
        damaged[12] ^= 1;

        Assert.AreEqual($"{Text}! bzip2 data invalid", CompressedSamples.ReadAll(damaged));
    }
}
