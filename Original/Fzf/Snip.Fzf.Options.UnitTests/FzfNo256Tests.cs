using Snip.Fzf.Options.Typed.Theme;

namespace Snip.Fzf.Options;

/// <summary>
/// <c>--no-256</c> is the long form of <c>+2</c>. Measured on the pinned fzf 0.76.0 with <c>--filter a</c> on the
/// input <c>a</c>: <c>--no-256</c> and <c>+2</c> print <c>a</c> and exit 0, while <c>--no-256=1</c>, <c>--256</c>
/// and <c>--+2</c> fail with the messages below and exit 2.
/// </summary>
[TestClass]
public sealed class FzfNo256Tests
{
    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), _ => false);

    [TestMethod]
    public void Parse_No256WithFilter_HasNoError()
    {
        FzfOptionsParseResult result = Parse("--no-256", "--filter", "a");

        Assert.IsNull(result.ErrorMessage);
        Assert.AreEqual("a", result.Options!.Filter);
    }

    [TestMethod]
    [DataRow("--no-256")]
    [DataRow("+2")]
    public void ThemeFrom_No256OrPlus2_IsDefault16(string argument)
    {
        FzfTheme theme = FzfTheme.From(Parse("--color=fg:1", argument).Options!, _ => null);

        Assert.AreSame(FzfColorTheme.Default16, theme.Theme);
    }

    [TestMethod]
    [DataRow("--no-256=1", "unexpected value for --no-256: 1")]
    [DataRow("--256", "unknown option: --256")]
    [DataRow("--+2", "unknown option: --+2")]
    public void Parse_FormFzfRejects_GivesFzfsMessage(string argument, string message) =>
        Assert.AreEqual(message, Parse(argument, "--filter", "a").ErrorMessage);
}
