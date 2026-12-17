using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins ContentInspector to the content types bat 0.27.0 showed for measured fixtures.</summary>
[TestClass]
public sealed class ContentInspectorTests
{
    [TestMethod]
    public void Inspect_EmptyInput_ReturnsNull()
    {
        Assert.IsNull(ContentInspector.Inspect([]));
    }

    [TestMethod]
    [DataRow("a\tb\n", ContentType.Utf8)]
    [DataRow("\u00EF\u00BB\u00BFa\tb\n", ContentType.Utf8Bom)]
    [DataRow("\u00FF\u00FEa\u0000\n\u0000", ContentType.Utf16LittleEndian)]
    [DataRow("\u00FE\u00FF\u0000a\u0000\n", ContentType.Utf16BigEndian)]
    [DataRow("\u00FF\u00FE\u0000\u0000a\u0000\u0000\u0000", ContentType.Utf32LittleEndian)]
    [DataRow("\u0000\u0000\u00FE\u00FF\u0000\u0000\u0000a", ContentType.Utf32BigEndian)]
    [DataRow("x\u0000y\nz\n", ContentType.Binary)]
    [DataRow("%PDF-1\nx\n", ContentType.Binary)]
    [DataRow("PK\u0003\u0004abc\n", ContentType.Binary)]
    [DataRow("PK\u0005\u0006abc\n", ContentType.Binary)]
    [DataRow("PK\u0007\u0008abc\n", ContentType.Binary)]
    [DataRow("PK\u0003abc\n", ContentType.Utf8)]
    public void Inspect_MeasuredStart_ReturnsBatsContentType(string content, ContentType expected)
    {
        Assert.AreEqual(expected, ContentInspector.Inspect(Latin1.Bytes(content)));
    }

    [TestMethod]
    [DataRow(1023, ContentType.Binary)]
    [DataRow(1024, ContentType.Utf8)]
    public void Inspect_NulAfterLetters_IsBinaryOnlyWithinFirst1024Bytes(int letters, ContentType expected)
    {
        byte[] content = Latin1.Bytes(new string('a', letters) + "\u0000\n");

        ContentType? actual = ContentInspector.Inspect(content);

        Assert.AreEqual(expected, actual);
    }
}
