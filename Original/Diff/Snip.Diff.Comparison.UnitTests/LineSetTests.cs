namespace Snip.Diff.Comparison;

[TestClass]
public sealed class LineSetTests
{
    [TestMethod]
    [DataRow("", 0)]
    [DataRow("a", 1)]
    [DataRow("a\n", 1)]
    [DataRow("a\r\n\nb", 3)]
    public void Split_CountsTheLines(string content, int expected) =>
        Assert.AreEqual(expected, LineSet.Split(System.Text.Encoding.ASCII.GetBytes(content)).Count);

    [TestMethod]
    public void Split_KeepsEachLinesBytes()
    {
        LineSet lines = LineSet.Split("a\r\nb"u8.ToArray());

        CollectionAssert.AreEqual("a\r\n"u8.ToArray(), lines[0].ToArray());
        Assert.IsTrue(lines.EndsWithNewline(0));
        Assert.IsFalse(lines.EndsWithNewline(1));
    }
}
