using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins DecoratedLineContent to bat 0.27.0's decorated output (--decorations=always --style=plain), measured from the binary.</summary>
[TestClass]
public sealed class DecoratedLineContentTests
{
    private static readonly byte[] AnsiLine = "\u001B[31mred\u001B[0m\tz\n"u8.ToArray();

    [TestMethod]
    public void Prepare_ShowAll_DrawsEvenBinaryContent()
    {
        string? actual = DecoratedLineContent.Prepare("x\0y\n"u8, 1, ContentType.Binary, new ContentOptions(ShowNonprintable: true), stripAnsi: true, stripOverstrike: false);

        Assert.AreEqual("x␀y␊\n", actual);
    }

    [TestMethod]
    [DataRow(ContentType.Binary)]
    [DataRow(null)]
    public void Prepare_BinaryNoPrinting_PrintsNothing(ContentType? contentType)
    {
        Assert.IsNull(DecoratedLineContent.Prepare("x\0y\n"u8, 1, contentType, new ContentOptions(), stripAnsi: false, stripOverstrike: false));
    }

    [TestMethod]
    public void Prepare_BinaryAsText_PrintsTheDecodedLine()
    {
        string? actual = DecoratedLineContent.Prepare("x\0y\n"u8, 1, ContentType.Binary, new ContentOptions(Binary: BinaryBehavior.AsText), stripAnsi: false, stripOverstrike: false);

        Assert.AreEqual("x\0y\n", actual);
    }

    [TestMethod]
    public void Prepare_Utf16BigEndian_DecodesWithoutTheMark()
    {
        string? actual = DecoratedLineContent.Prepare(Latin1.Bytes("\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n"), 1, ContentType.Utf16BigEndian, new ContentOptions(), stripAnsi: false, stripOverstrike: false);

        Assert.AreEqual("a\tb\n", actual);
    }

    [TestMethod]
    [DataRow(false, false, "\u001B[31mred\u001B[0m\tz\n")]
    [DataRow(false, true, "red\tz\n")]
    [DataRow(true, true, "\uFFFD[31mred\uFFFD[0m\tz\n")]
    public void Prepare_SanitizeAndStrip_SanitizeWins(bool sanitize, bool stripAnsi, string expected)
    {
        string? actual = DecoratedLineContent.Prepare(AnsiLine, 1, ContentType.Utf8, new ContentOptions(Sanitize: sanitize), stripAnsi, stripOverstrike: false);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void Prepare_StripOverstrike_RemovesBackspacesBeforeEscapes()
    {
        string? actual = DecoratedLineContent.Prepare("_\ba\u001B[1mb\u001B[0m\n"u8, 1, ContentType.Utf8, new ContentOptions(), stripAnsi: true, stripOverstrike: true);

        Assert.AreEqual("ab\n", actual);
    }

    [TestMethod]
    public void Prepare_NullOptions_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => DecoratedLineContent.Prepare("a"u8, 1, ContentType.Utf8, null!, stripAnsi: false, stripOverstrike: false));
    }
}
