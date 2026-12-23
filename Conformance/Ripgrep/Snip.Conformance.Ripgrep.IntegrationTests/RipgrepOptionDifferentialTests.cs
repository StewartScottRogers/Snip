namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on the options snip has ported, beyond the rows
/// Documentation/Product/Upstreams/Ripgrep.md measures (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepOptionDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-e", "alpha", "-e", "beta", "data")]
    [DataRow("-f", "patterns.txt", "data")]
    [DataRow("-F", "42 a", "data")]
    [DataRow("-i", "alpha", "data")]
    [DataRow("-S", "alpha", "data")]
    [DataRow("-w", "alpha", "data")]
    [DataRow("-x", "gamma three", "data")]
    [DataRow("-v", "alpha", "data")]
    [DataRow("-P", "alpha(?! one)", "data")]
    [DataRow("--engine=auto", "(?=l)last", "data")]
    [DataRow("--no-unicode", "-o", "\\w+", "data")]
    [DataRow("--no-unicode", "--pcre2-unicode", "-o", "\\w+", "data")]
    [DataRow("--no-pcre2-unicode", "--unicode", "-P", "-o", "\\w+", "data/b.txt")]
    [DataRow("--unicode", "--no-pcre2-unicode", "-o", "\\w+", "data")]
    [DataRow("-m1", "alpha", "data")]
    [DataRow("--stop-on-nonmatch", "alpha", "data")]
    [DataRow("--max-bytes", "5", "alpha", "data")]
    [DataRow("-E", "latin1", "caf\u00e9", "data/latin1.txt")]
    [DataRow("-E", "utf-16", "alpha", "utf16.txt")]
    [DataRow("alpha", "utf16.txt")]
    [DataRow("--crlf", "alpha$", "data")]
    [DataRow("alpha$", "data")]
    [DataRow("--in", "paths.txt", "alpha")]
    [DataRow("alpha", "late.bin")]
    [DataRow("--no-mmap", "hi", "short.bin")]
    [DataRow("--mmap", "hi", "short.bin")]
    [DataRow("-g", "short.bin", "hi")]
    [DataRow("--no-mmap", "-n", "-C1", "delta", "gap.bin", "data")]
    [DataRow("--no-mmap", "-C1", "--heading", "delta", "gap.bin")]
    public async Task Search_SelectsLines_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(arguments);

    [TestMethod]
    [DataRow("-g", "*.txt", "alpha", ".")]
    [DataRow("-g", "!a.txt", "alpha", "data")]
    [DataRow("--iglob", "*.TXT", "alpha", ".")]
    [DataRow("-g", "*.rs", "hello", "ignored")]
    [DataRow("-T", "rust", "--files")]
    [DataRow("--type-add", "foo:*.dat", "-t", "foo", "-a", "hel", ".")]
    [DataRow("--type-add", "foo:*.foo", "--type-list")]
    [DataRow("--hidden", "hello", ".")]
    [DataRow("--no-ignore", "hello", ".")]
    [DataRow("--no-ignore-vcs", "hello", ".")]
    [DataRow("--ignore-file", ".gitignore", "hello", ".")]
    [DataRow("--no-ignore", "--ignore-vcs", "--files")]
    [DataRow("-u", "--ignore-vcs", "hello", ".")]
    [DataRow("-uuu", "--no-hidden", "--no-binary", "hel", ".")]
    [DataRow("--files", "-uuu")]
    [DataRow("--files", "-d", "1")]
    [DataRow("--files", "--max-filesize", "10")]
    [DataRow("--files", "--sortr", "path")]
    public async Task Filter_SelectsFiles_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(arguments);

    [TestMethod]
    [DataRow("-n", "alpha", "data")]
    [DataRow("-b", "alpha", "data")]
    [DataRow("--column", "alpha", "data")]
    [DataRow("--heading", "-n", "alpha", "data")]
    [DataRow("-C1", "beta", "data")]
    [DataRow("-n", "-B1", "-A2", "gamma", "data")]
    [DataRow("--context-separator=XX", "-C0", "alpha", "data")]
    [DataRow("--no-context-separator", "-C0", "alpha", "data")]
    [DataRow("--field-match-separator=\\t", "-n", "alpha", "data")]
    [DataRow("--field-context-separator=@", "-n", "-A1", "alpha", "data")]
    [DataRow("--passthru", "beta", "data")]
    [DataRow("-o", "a\\w+", "data")]
    [DataRow("-o", "", "data/a.txt")]
    [DataRow("-o", "-b", "alpha", "data")]
    [DataRow("--vimgrep", "-A1", "alpha", "data")]
    [DataRow("-r", "X", "alpha", "data")]
    [DataRow("-r", "[$0]$$", "-o", "alpha", "data")]
    [DataRow("-M", "20", "alpha", "data")]
    [DataRow("-M", "20", "--max-columns-preview", "alpha", "data")]
    [DataRow("--trim", "hello", "src")]
    [DataRow("-0", "alpha", "data")]
    [DataRow("-I", "alpha", "data")]
    [DataRow("-H", "alpha", "data/a.txt")]
    [DataRow("--path-separator=@", "alpha", "data")]
    [DataRow("--no-messages", "--color=never", "alpha", "data")]
    public async Task Output_PrintsLines_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(arguments);

    [TestMethod]
    [DataRow("one\\nbeta", "data/a.txt")]
    [DataRow("-n", "\\w+\\n\\w", "data")]
    [DataRow("-c", "\\w+\\n\\w", "data")]
    [DataRow("--count-matches", "\\s+", "data")]
    [DataRow("-o", "-b", "\\w+\\n\\w", "data")]
    [DataRow("-r", "[$0]", "two\\ng", "data")]
    [DataRow("--vimgrep", "\\w+\\n\\w", "data")]
    [DataRow("--json", "\\w+\\n\\w", "data")]
    [DataRow("--color=always", "\\w\\n\\w", "data")]
    [DataRow("-C1", "-n", "two\\ng", "data")]
    [DataRow("-v", "-n", "two\\ng", "data")]
    [DataRow("-m1", "-A1", "\\w\\n\\w", "data")]
    [DataRow("--multiline-dotall", "-c", "alpha.*beta", "data")]
    [DataRow("-P", "-o", "two(?=\\ngamma)", "data")]
    [DataRow("alpha\\s+\\w", "data/crlf.txt")]
    [DataRow("\\w\\n", "late.bin")]
    public async Task Multiline_MatchesAcrossLines_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(["-U", .. arguments]);

    [TestMethod]
    [DataRow("alpha", "late.bin")]
    [DataRow("-c", "alpha", "data")]
    [DataRow("-n", "-o", "alpha", "data", "late.bin")]
    [DataRow("--heading", "-n", "-o", "alpha", "data")]
    [DataRow("--json", "alpha", "data/a.txt")]
    [DataRow("-l", "alpha", "data")]
    [DataRow("-U", "alpha\\s+\\w", "data")]
    public async Task NullData_SearchesRecords_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(["--null-data", .. arguments]);

    [TestMethod]
    [DataRow("-c", "alpha", "data")]
    [DataRow("-c", "-v", "alpha", "data")]
    [DataRow("-c", "--include-zero", "alpha", "data")]
    [DataRow("--count-matches", "a", "data")]
    [DataRow("-l", "-0", "alpha", "data")]
    [DataRow("--files-without-match", "alpha", ".")]
    [DataRow("--json", "alpha", "data")]
    [DataRow("--json", "-A1", "beta", "data")]
    [DataRow("--json", "-r", "X", "alpha", "data")]
    [DataRow("--json", "-c", "alpha", "data")]
    [DataRow("--stats", "alpha", "data")]
    [DataRow("--stats", "-c", "alpha", "data")]
    [DataRow("--stats", "-q", "hello", "src")]
    public async Task OutputMode_SummarisesFiles_MatchesRg(params string[] arguments) => await AssertFindsInPathOrderAsync(arguments);

    [TestMethod]
    [DataRow("-m0", "alpha", "data")]
    [DataRow("-f", "empty.txt", "data")]
    [DataRow("-F", "a.b", "data")]
    [DataRow("-S", "Alpha", "data")]
    public async Task Search_FindsNothing_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 1, arguments);

    [TestMethod]
    [DataRow("man")]
    [DataRow("complete-bash")]
    [DataRow("complete-zsh")]
    [DataRow("complete-fish")]
    [DataRow("complete-powershell")]
    [DataRow("complete-nushell")]
    public async Task Generate_PrintsTheText_MatchesRg(string kind) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, "--generate", kind);

    private async Task AssertFindsInPathOrderAsync(string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, ["--sort", "path", .. arguments]);
}
