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
    [DataRow(0, "help", "--as-json")]
    [DataRow(0, "help", "--as-json", "--index", "verb")]
    [DataRow(0, "help", "verb", "cat", "--as-json")]
    [DataRow(0, "help", "function", "abs", "--as-json")]
    [DataRow(0, "help", "keyword", "all", "--as-json")]
    [DataRow(0, "help", "--as-json", "verbs")]
    [DataRow(0, "help", "--as-json", "functions")]
    [DataRow(0, "help", "--as-json", "flags")]
    [DataRow(0, "help", "--as-json", "keywords")]
    [DataRow(0, "help", "--as-json", "function", "nope", "ABS", "-", "strptime", "abs")]
    [DataRow(0, "help", "--as-json", "flag", "-c", "--csv", "--zstdin", "nope")]
    [DataRow(0, "help", "--as-json", "verb", "nope")]
    [DataRow(1, "help", "--as-json", "find", "cat")]
    [DataRow(1, "help", "--as-json", "--help")]
    [DataRow(0, "-C", "help", "--as-json", "keyword", "emit")]
    public async Task Run_HelpAsJson_MatchesMlr(int exitCode, params string[] arguments) =>
        Assert.AreEqual(exitCode, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("1", "help")]
    [DataRow("1", "help", "keyword", "all")]
    [DataRow("yes", "help", "function", "abs", "--as-json")]
    [DataRow("on", "help", "keyword", "all")]
    [DataRow("1", "-l")]
    [DataRow("1", "version")]
    public async Task Run_WithHelpJsonVariable_MatchesMlr(string value, params string[] arguments) =>
        await MillerComparer.AssertMatchesInEnvironmentAsync(TestContext, new Dictionary<string, string?> { ["MLR_HELP_JSON"] = value }, arguments);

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

    // No word here may match a file of the fixture as a wildcard: on Windows mlr itself replaces such a word by the names of the files (BL-758).
    [TestMethod]
    [DataRow("sec2gmt")]
    [DataRow("nosuch")]
    [DataRow("-f")]
    [DataRow("--icsv", "-c", "--c2m", "--y2y", "--t2m")]
    [DataRow("sort", "splitax", "ENV", "?:", ".+", "\\.", "nosuch", "sort")]
    [DataRow("nosuch", "topics", "verb", "find")]
    [DataRow("", "", " ")]
    [DataRow("SEC2GMT", "env", "--ICSV", "icsv")]
    [DataRow("s.*t", "sec2gm?", "[a-z]?", "%s", "a\"b c", "caf\u00E9")]
    [DataRow("--", "-", "-h", "--help", "--version", "--nosuch")]
    [DataRow("a-very-long-name-that-nothing-has-and-that-is-wider-than-the-column-of-names-and-than-a-terminal-of-eighty-columns")]
    public async Task Run_HelpNames_MatchesMlr(params string[] names) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, ["help", .. names])).ExitCode);

    [TestMethod]
    [DataRow(1)]
    [DataRow(0, "sec2gmtd")]
    [DataRow(0, "nosuch")]
    [DataRow(0, "icsv", "2m", "y2y", "headerless")]
    [DataRow(0, "gmt", "find", "gmt")]
    [DataRow(0, "strl", "ENV", "print", "epoch", "class=math", "topics")]
    [DataRow(0, "SEC", "s.*t", "^sec", ".+", "?:", "\\", "[", "a b")]
    [DataRow(0, "--ic", "-c", "-h", "--help")]
    public async Task Run_HelpFind_MatchesMlr(int exitCode, params string[] texts) =>
        Assert.AreEqual(exitCode, (await MillerComparer.AssertMatchesAsync(TestContext, ["help", "find", .. texts])).ExitCode);

    [TestMethod]
    [DataRow("-C", "help", "sec2gmt", "--icsv", "ENV", "nosuch")]
    [DataRow("-C", "help", "find", "sec2gmtd", "icsv", "ENV")]
    [DataRow("-C", "--help-color", "blue", "help", "strlen")]
    [DataRow("--help-color", "blue", "help", "strlen")]
    [DataRow("-n", "help", "strlen")]
    [DataRow("--help", "strlen")]
    [DataRow("sort", "--help", "strlen")]
    public async Task Run_HelpAmongOtherArguments_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
}
