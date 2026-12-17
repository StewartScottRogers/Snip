using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins PlainLineRenderer to bat 0.27.0's undecorated output, measured from the binary.</summary>
[TestClass]
public sealed class PlainLineRendererTests
{
    [TestMethod]
    [DataRow("x\u0000y\n", "x\u0000y\n")]
    [DataRow("\u001B[31mred\u001B[0m\tz\n", "\u001B[31mred\u001B[0m\tz\n")]
    [DataRow("\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000", "\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000")]
    public void Render_NoOptions_WritesTheBytesAsTheyAre(string line, string expected)
    {
        byte[] actual = PlainLineRenderer.Render(Latin1.Bytes(line), 1, ContentType.Utf8, new ContentOptions());

        Assert.AreEqual(Convert.ToHexString(Latin1.Bytes(expected)), Convert.ToHexString(actual));
    }

    [TestMethod]
    public void Render_ShowAllCaret_DrawsEveryByte()
    {
        ContentOptions options = new(ShowNonprintable: true, Notation: NonprintableNotation.Caret, Sanitize: true);

        byte[] actual = PlainLineRenderer.Render("a\tb\u0001\n"u8, 1, ContentType.Utf8, options);

        CollectionAssert.AreEqual("a├─┤b^A^J\n"u8.ToArray(), actual);
    }

    [TestMethod]
    public void Render_SanitizeUtf16_DecodesAndSanitizes()
    {
        ContentOptions options = new(Sanitize: true);

        byte[] actual = PlainLineRenderer.Render(Latin1.Bytes("\u00FF\u00FEa\u0000\u0007\u0000\n\u0000"), 1, ContentType.Utf16LittleEndian, options);

        CollectionAssert.AreEqual("a\uFFFD\n"u8.ToArray(), actual);
    }

    [TestMethod]
    public void Render_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => PlainLineRenderer.Render("a"u8, 1, ContentType.Utf8, null!));
    }
}
