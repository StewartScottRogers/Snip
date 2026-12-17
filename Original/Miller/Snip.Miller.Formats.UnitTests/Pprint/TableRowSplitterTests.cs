namespace Snip.Miller.Formats.Pprint;

[TestClass]
public sealed class TableRowSplitterTests
{
    [TestMethod]
    [DataRow("++")]
    [DataRow("+-+--+")]
    public void SplitBarredRow_Border_IsNotARow(string line) => Assert.IsNull(TableRowSplitter.SplitBarredRow(line));

    [TestMethod]
    [DataRow("+")]
    [DataRow("x-+")]
    [DataRow("+-x")]
    [DataRow("+-x+")]
    public void SplitBarredRow_NotABorderWithoutBars_IsNotARow(string line) => Assert.IsNull(TableRowSplitter.SplitBarredRow(line));

    [TestMethod]
    public void SplitBarredRow_Row_TrimsInnerCells() =>
        CollectionAssert.AreEqual(new[] { "a", string.Empty }, TableRowSplitter.SplitBarredRow("| a |   |")!);

    [TestMethod]
    [DataRow("|||")]
    [DataRow("| --- | - |")]
    public void SplitMarkdownRow_Separator_IsNotARow(string line) => Assert.IsNull(TableRowSplitter.SplitMarkdownRow(line));

    [TestMethod]
    public void SplitMarkdownRow_EscapedBars_UnescapesThem() =>
        CollectionAssert.AreEqual(new[] { "b|c", "d\\\\" }, TableRowSplitter.SplitMarkdownRow("a | b\\|c | d\\\\ |")!);

    [TestMethod]
    public void SplitMarkdownRow_BackslashAtEnd_KeepsIt() =>
        CollectionAssert.AreEqual(new[] { "y" }, TableRowSplitter.SplitMarkdownRow("x\\||y|z\\")!);

    [TestMethod]
    public void SplitMarkdownRow_NoBars_IsNotARow() => Assert.IsNull(TableRowSplitter.SplitMarkdownRow("plain"));
}
