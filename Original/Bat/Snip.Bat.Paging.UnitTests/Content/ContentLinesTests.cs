using Snip.Bat.Paging.Content;

namespace Snip.Bat.Paging.Tests.Content;

/// <summary>Pins ContentLines to the lines bat 0.27.0's InputReader reads.</summary>
[TestClass]
public sealed class ContentLinesTests
{
    [TestMethod]
    public void Split_EmptyInput_ReturnsNoLines()
    {
        Assert.IsEmpty(ContentLines.Split([], null));
    }

    [TestMethod]
    [DataRow("a\nb\tc", ContentType.Utf8, new[] { "a\n", "b\tc" })]
    [DataRow("x\u0000y\nz\n", ContentType.Binary, new[] { "x\u0000y\n", "z\n" })]
    [DataRow("\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000c\u0000\n\u0000", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FEa\u0000\t\u0000b\u0000\n\u0000", "c\u0000\n\u0000" })]
    [DataRow("\u00FF\u00FE\n\u0000a", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FE\n\u0000", "a" })]
    [DataRow("\u00FF\u00FEa\u0000", ContentType.Utf16LittleEndian, new[] { "\u00FF\u00FEa\u0000" })]
    [DataRow("\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n\u0000c\u0000\n", ContentType.Utf16BigEndian, new[] { "\u00FE\u00FF\u0000a\u0000\t\u0000b\u0000\n", "\u0000c\u0000\n" })]
    [DataRow("\u00FE\u00FFN\n\u0000\n\u0000c", ContentType.Utf16BigEndian, new[] { "\u00FE\u00FFN\n\u0000\n", "\u0000c" })]
    public void Split_Content_ReturnsBatsLines(string content, ContentType contentType, string[] expected)
    {
        IReadOnlyList<byte[]> lines = ContentLines.Split(Latin1.Bytes(content), contentType);

        CollectionAssert.AreEqual(expected.Select(Latin1.Bytes).Select(Convert.ToHexString).ToArray(), lines.Select(Convert.ToHexString).ToArray());
    }
}
