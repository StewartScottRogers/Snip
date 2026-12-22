namespace Snip.Fzf.Options;

/// <summary>
/// <c>--wrap-word</c>, <c>--no-wrap-word</c> and <c>--no-gap-line</c> are switches. Measured on the pinned fzf 0.76.0:
/// each exits 0 with <c>--filter a</c>, and with <c>=1</c> fails with the message below, exit 2; on screen each acts on
/// what the options before it left, so the parser keeps them in the order given.
/// </summary>
[TestClass]
public sealed class FzfWordWrapAndGapLineTests
{
    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);

    [TestMethod]
    [DataRow("wrap-word")]
    [DataRow("no-wrap-word")]
    [DataRow("no-gap-line")]
    public void Parse_Switch_IsStoredWithoutAValueAndTakesNone(string name)
    {
        FzfOptionsParseResult result = Parse($"--{name}", "--filter", "a");

        Assert.IsNull(result.ErrorMessage);
        CollectionAssert.AreEqual(new[] { KeyValuePair.Create(name, (string?)null) }, result.Options!.InteractiveOrder.ToArray());
        Assert.AreEqual($"unexpected value for --{name}: 1", Parse($"--{name}=1", "--filter", "a").ErrorMessage);
    }

    [TestMethod]
    [DataRow("wrap-word", "no-wrap-word")]
    [DataRow("no-wrap", "wrap-word")]
    [DataRow("gap-line", "no-gap-line")]
    [DataRow("no-gap-line", "gap-line")]
    public void Parse_OppositeForms_AreKeptInOrder(string first, string second) =>
        CollectionAssert.AreEqual(
            new[] { first, second },
            Parse($"--{first}", $"--{second}").Options!.InteractiveOrder.Select(option => option.Key).ToArray());
}
