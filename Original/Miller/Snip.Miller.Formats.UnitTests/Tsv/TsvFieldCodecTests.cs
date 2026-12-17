namespace Snip.Miller.Formats.Tsv;

/// <summary>Each expectation was measured with mlr 6.24.0 (<c>mlr --itsv --ojson cat</c> and <c>mlr --ijson --otsv cat</c>).</summary>
[TestClass]
public sealed class TsvFieldCodecTests
{
    [TestMethod]
    public void Decode_NoBackslash_ReturnsTextUnchanged()
    {
        Assert.AreEqual("plain", TsvFieldCodec.Decode("plain"));
    }

    [TestMethod]
    public void Decode_Escapes_DecodesLeftToRightAndKeepsOtherBackslashes()
    {
        Assert.AreEqual("2\\x\r\\t", TsvFieldCodec.Decode("2\\x\\r\\\\t"));
        Assert.AreEqual("x\ty|p\nq|r\\s", TsvFieldCodec.Decode("x\\ty|p\\nq|r\\\\s"));
        Assert.AreEqual("1\\", TsvFieldCodec.Decode("1\\"));
    }

    [TestMethod]
    public void Encode_SpecialCharacters_WritesBackslashEscapes()
    {
        Assert.AreEqual("a\\\\x\\tb\\nc\\rd", TsvFieldCodec.Encode("a\\x\tb\nc\rd"));
    }
}
