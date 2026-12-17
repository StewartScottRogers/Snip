using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins LineDecoder to bat 0.27.0's decode_line, measured through --sanitize=always and decorated output.</summary>
[TestClass]
public sealed class LineDecoderTests
{
    [TestMethod]
    [DataRow(ContentType.Utf16LittleEndian, 1, "\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000", "a\tb\n")]
    [DataRow(ContentType.Utf16LittleEndian, 2, "c\u0000\n\u0000", "c\n")]
    [DataRow(ContentType.Utf16BigEndian, 1, "\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n", "a\tb\n")]
    [DataRow(ContentType.Utf16BigEndian, 2, "\u0000c\u0000\n", "c\n")]
    [DataRow(ContentType.Utf8Bom, 1, "\u00EF\u00BB\u00BFa\tb\n", "a\tb\n")]
    [DataRow(ContentType.Utf8, 2, "\u00EF\u00BB\u00BFa\n", "\uFEFFa\n")]
    [DataRow(ContentType.Utf8, 1, "q\u00FF\u00C3\u00A9\n", "q\uFFFD\u00E9\n")]
    [DataRow(ContentType.Utf32LittleEndian, 1, "\u00FF\u00FE\u0000\u0000a\u0000\u0000\u0000\n", "\uFFFD\uFFFD\u0000\u0000a\u0000\u0000\u0000\n")]
    public void Decode_Line_ReturnsBatsText(ContentType contentType, int lineNumber, string line, string expected)
    {
        Assert.AreEqual(expected, LineDecoder.Decode(contentType, lineNumber, Latin1.Bytes(line)));
    }

    [TestMethod]
    public void Decode_NoContentType_ReadsUtf8()
    {
        Assert.AreEqual("x\u0000y\n", LineDecoder.Decode(null, 1, Latin1.Bytes("x\u0000y\n")));
    }
}
