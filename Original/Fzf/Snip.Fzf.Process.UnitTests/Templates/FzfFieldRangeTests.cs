namespace Snip.Fzf.Process.Templates;

/// <summary>fzf 0.76.0's <c>ParseRange</c> and <c>splitNth</c>, read from <c>src/tokenizer.go</c> and <c>src/options.go</c>.</summary>
[TestClass]
public sealed class FzfFieldRangeTests
{
    [TestMethod]
    [DataRow("..", 0L, 0L)]
    [DataRow("..3", 0L, 3L)]
    [DataRow("..-1", 0L, 0L)]
    [DataRow("2..", 2L, 0L)]
    [DataRow("1..", 0L, 0L)]
    [DataRow("2..4", 2L, 4L)]
    [DataRow("1..4", 0L, 4L)]
    [DataRow("1..1", 1L, 1L)]
    [DataRow("-3..-2", -3L, -2L)]
    [DataRow("2..-1", 2L, 0L)]
    [DataRow("1", 1L, 1L)]
    [DataRow("-1", -1L, 0L)]
    [DataRow("+2", 2L, 2L)]
    public void Parse_ValidExpression_ReturnsTheRange(string text, long begin, long end)
    {
        Assert.AreEqual(new FzfFieldRange(begin, end), FzfFieldRange.Parse(text));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("0")]
    [DataRow("..0")]
    [DataRow("0..")]
    [DataRow("..x")]
    [DataRow("x..")]
    [DataRow("1..0")]
    [DataRow("0..2")]
    [DataRow("1..x")]
    [DataRow("-1..2")]
    [DataRow("1..2..3")]
    [DataRow("...")]
    [DataRow("99999999999999999999")]
    public void Parse_InvalidExpression_ReturnsNull(string text)
    {
        Assert.IsNull(FzfFieldRange.Parse(text));
    }

    [TestMethod]
    public void ParseList_CommaSeparated_ReturnsEachRange()
    {
        IReadOnlyList<FzfFieldRange>? ranges = FzfFieldRange.ParseList("1,3..");

        Assert.IsNotNull(ranges);
        CollectionAssert.AreEqual(new[] { new FzfFieldRange(1, 1), new FzfFieldRange(3, 0) }, ranges.ToArray());
    }

    [TestMethod]
    public void ParseList_OneInvalid_ReturnsNull()
    {
        Assert.IsNull(FzfFieldRange.ParseList("1,"));
    }
}
