namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on <c>--color</c>, <c>--colors</c>, <c>--pretty</c>,
/// <c>--hyperlink-format</c> and <c>--hostname-bin</c> (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepColourDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-n", "--column", "alpha", "data/a.txt")]
    [DataRow("--colors", "match:fg:green", "--colors", "highlight:bg:yellow", "alpha", "data")]
    [DataRow("--colors", "path:none", "--colors", "line:style:bold", "-n", "alpha", "data")]
    [DataRow("--colors", "match:none", "alpha", "data")]
    [DataRow("--colors", "match:none", "--colors", "highlight:bg:yellow", "alpha", "data")]
    [DataRow("--heading", "-n", "alpha", "data")]
    [DataRow("-n", "-A1", "beta", "data")]
    [DataRow("-n", "-b", "alpha", "data")]
    [DataRow("-v", "alpha", "data")]
    [DataRow("-v", "-n", "--column", "alpha", "data")]
    [DataRow("-o", "a\\w+", "data")]
    [DataRow("-r", "X", "alpha", "data")]
    [DataRow("--vimgrep", "alpha", "data")]
    [DataRow("--trim", "hello", "src")]
    [DataRow("-M", "20", "alpha", "data")]
    [DataRow("-M", "20", "--max-columns-preview", "alpha", "data")]
    [DataRow("-0", "alpha", "data")]
    [DataRow("-I", "alpha", "data")]
    [DataRow("--path-separator=@", "alpha", "data")]
    [DataRow("--passthru", "beta", "data")]
    [DataRow("-c", "alpha", "data")]
    [DataRow("--count-matches", "alpha", "data")]
    [DataRow("-l", "alpha", "data")]
    [DataRow("-l", "-0", "alpha", "data")]
    [DataRow("--files-without-match", "alpha", ".")]
    [DataRow("--files", "data")]
    [DataRow("--files", "-0", "data")]
    [DataRow("--json", "alpha", "data")]
    [DataRow("--stats", "-n", "alpha", "data")]
    [DataRow("--stats", "-c", "alpha", "data")]
    [DataRow("--stats", "--heading", "alpha", "data")]
    [DataRow("-H", "hel", "bin.dat")]
    [DataRow("--stats", "-H", "hel", "bin.dat")]
    [DataRow("alpha", "late.bin")]
    public async Task ColourAlways_ColoursTheOutput_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, ["--color=always", "--sort", "path", .. arguments]);

    [TestMethod]
    [DataRow("--color=ansi", "alpha", "data")]
    [DataRow("--color=auto", "alpha", "data")]
    [DataRow("--pretty", "alpha", "data")]
    [DataRow("--colors", "match:fg:green", "alpha", "data")]
    [DataRow("--hyperlink-format", "vscode", "alpha", "data")]
    public async Task ColourChoice_DecidesWhetherOutputIsColoured_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, ["--sort", "path", .. arguments]);

    [TestMethod]
    [DataRow("--hyperlink-format", "vscode", "-n", "alpha", "data/a.txt", "-H")]
    [DataRow("--hyperlink-format", "vscode", "--column", "alpha", "data/a.txt", "-H")]
    [DataRow("--hyperlink-format", "vscode", "--heading", "-n", "alpha", "data")]
    [DataRow("--hyperlink-format", "default", "--heading", "-n", "alpha", "data")]
    [DataRow("--hyperlink-format", "default", "-l", "alpha", "data")]
    [DataRow("--hyperlink-format", "vscode", "-c", "alpha", "data")]
    [DataRow("--hyperlink-format", "default", "--files", "data")]
    [DataRow("--hyperlink-format", "vscode", "--files", "data")]
    [DataRow("--hyperlink-format", "vscode", "hel", "-H", "bin.dat")]
    [DataRow("--hyperlink-format", "x://{host}{path}", "alpha", "data")]
    [DataRow("--hostname-bin", "hostname", "--hyperlink-format", "x://{host}{path}", "alpha", "data")]
    [DataRow("--hostname-bin", "snip-no-such-program", "--hyperlink-format", "x://{host}{path}", "alpha", "data")]
    public async Task HyperlinkFormat_LinksEachPath_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, ["--color=always", "--sort", "path", .. arguments]);

    [TestMethod]
    [DataRow("--colors", "nope", "alpha")]
    [DataRow("--colors", "match:fg:nope", "alpha")]
    [DataRow("--colors", "nope:fg:red", "alpha")]
    [DataRow("--colors", "match:style:nope", "alpha")]
    [DataRow("--hyperlink-format", "nope", "alpha")]
    [DataRow("--hyperlink-format", "x://{nope}", "alpha")]
    [DataRow("--hyperlink-format", "x://{path}:{column}", "alpha")]
    public async Task InvalidValue_WritesTheMessageAndExitsTwo_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 2, arguments);
}
