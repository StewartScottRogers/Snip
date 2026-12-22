namespace Snip.Fzf.Options;

/// <summary>
/// <c>--hscroll</c> turns horizontal scrolling back on after <c>--no-hscroll</c>. Measured on the pinned fzf 0.76.0:
/// with <c>--filter a</c> it exits 0, and <c>--hscroll=1</c> fails with the message below, exit 2; on screen the last
/// of <c>--hscroll</c> and <c>--no-hscroll</c> wins, so the parser keeps both in the order given.
/// </summary>
[TestClass]
public sealed class FzfHorizontalScrollTests
{
    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);

    [TestMethod]
    [DataRow("no-hscroll", "hscroll")]
    [DataRow("hscroll", "no-hscroll")]
    public void Parse_BothForms_AreKeptInOrder(string first, string second)
    {
        FzfOptionsParseResult result = Parse($"--{first}", $"--{second}");

        Assert.IsNull(result.ErrorMessage);
        CollectionAssert.AreEqual(new[] { first, second }, result.Options!.InteractiveOrder.Select(option => option.Key).ToArray());
    }

    [TestMethod]
    public void Parse_HscrollWithAValue_GivesFzfsMessage() =>
        Assert.AreEqual("unexpected value for --hscroll: 1", Parse("--hscroll=1").ErrorMessage);
}
