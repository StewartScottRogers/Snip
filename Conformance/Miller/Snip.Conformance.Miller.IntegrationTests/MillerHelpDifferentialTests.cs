namespace Snip.Conformance.Miller;

/// <summary>
/// Compares Miller's help flags and <c>help</c> topics with the pinned mlr 6.24.0. <c>-g</c>,
/// <c>help file-formats</c> and the flag sections left out here are compared by unit tests only, until every format and
/// flag they describe is ported (ADR-0269).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerHelpDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-l")]
    [DataRow("-L")]
    [DataRow("-f")]
    [DataRow("-F")]
    [DataRow("-k")]
    [DataRow("-K")]
    public async Task Run_ShorthandWhereverItStands_MatchesMlr(string flag)
    {
        string[][] commandLines = [[flag], [flag, flag], [flag, "extra"], [flag, "--nosuch"], ["-n", flag], ["--icsv", "--ojson", flag]];
        foreach (string[] arguments in commandLines)
        {
            Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
        }
    }

    [TestMethod]
    [DataRow("--list-color-codes")]
    [DataRow("--list-color-names")]
    [DataRow("--list-color-names", "extra")]
    public async Task Run_InformationFlag_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("topics")]
    [DataRow("topics", "extra")]
    [DataRow("basic-examples")]
    [DataRow("mlrrc")]
    [DataRow("mlrrc", "x", "y")]
    [DataRow("type-arithmetic-info")]
    [DataRow("type-arithmetic-info-extended")]
    [DataRow("list-verbs")]
    [DataRow("list-verbs", "x")]
    [DataRow("usage-verbs")]
    [DataRow("usage-verbs", "x")]
    [DataRow("verb")]
    [DataRow("verb", "nosuch", "cat")]
    [DataRow("list-functions")]
    [DataRow("list-function-classes")]
    [DataRow("list-functions-in-class")]
    [DataRow("list-functions-in-class", "math", "nosuch", "higher-order-functions")]
    [DataRow("usage-functions")]
    [DataRow("usage-functions-by-class")]
    [DataRow("function")]
    [DataRow("function", "strptime", "nosuch", "+", "?:")]
    [DataRow("flags", "x")]
    [DataRow("comments-in-data-flags")]
    [DataRow("comments-in-data-flags", "x")]
    [DataRow("dkvp-only-flags")]
    [DataRow("flatten-unflatten-flags")]
    [DataRow("format-conversion-keystroke-saver-flags")]
    [DataRow("json-only-flags")]
    [DataRow("legacy-flags")]
    [DataRow("markdown-only-flags")]
    [DataRow("pprint-only-flags")]
    [DataRow("separator-flags")]
    [DataRow("list-separator-aliases")]
    [DataRow("list-separator-aliases", "x")]
    [DataRow("list-separator-regex-aliases")]
    [DataRow("flag")]
    [DataRow("flag", "--icsv", "nosuch", "icsv", "-c", "--implicit-tsv-header", "--fixed", "--c2p", "--c2c", "-p", "")]
    [DataRow("flag", "--a-very-long-name-that-no-flag-has-and-that-is-wider-than-the-column-of-names-and-than-a-terminal-of-eighty-columns")]
    [DataRow("list-keywords")]
    [DataRow("usage-keywords")]
    [DataRow("keyword")]
    [DataRow("keyword", "emit", "nosuch", "ENV")]
    public async Task Run_HelpTopic_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["help", .. arguments])).ExitCode);
}
