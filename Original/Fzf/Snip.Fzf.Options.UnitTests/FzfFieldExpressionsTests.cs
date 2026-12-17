namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfFieldExpressionsTests
{
    [TestMethod]
    [DataRow("1", 1, 1)]
    [DataRow("-1", -1, -1)]
    [DataRow("01", 1, 1)]
    [DataRow("..2", null, 2)]
    [DataRow("2..", 2, null)]
    [DataRow("..", null, null)]
    [DataRow("-2..-1", -2, -1)]
    [DataRow("3..1", 3, 1)]
    public void TryParseRanges_ValidRange_GivesBounds(string expression, int? begin, int? end)
    {
        IReadOnlyList<FzfFieldRange>? ranges = FzfFieldExpressions.TryParseRanges(expression);

        Assert.AreEqual(new FzfFieldRange(begin, end), ranges!.Single());
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("1,,2")]
    [DataRow("1, 2")]
    [DataRow("1.2")]
    [DataRow("a..")]
    [DataRow("..b")]
    [DataRow("1...")]
    [DataRow("")]
    [DataRow("+1")]
    [DataRow("-")]
    [DataRow("99999999999")]
    public void TryParseRanges_InvalidRange_GivesNull(string expression) =>
        Assert.IsNull(FzfFieldExpressions.TryParseRanges(expression));

    [TestMethod]
    [DataRow("{n}")]
    [DataRow("x{} {2}")]
    [DataRow("{1..2}y")]
    public void ParseSelection_TemplateWithPlaceholder_KeepsTheTemplate(string template)
    {
        FzfFieldSelection selection = FzfFieldExpressions.ParseSelection(template);

        Assert.AreEqual(template, selection.Expression);
        Assert.IsNull(selection.Ranges);
    }
}
