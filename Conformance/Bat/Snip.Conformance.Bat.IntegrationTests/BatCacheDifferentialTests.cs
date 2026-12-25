namespace Snip.Conformance.Bat;

/// <summary>
/// Builds, uses and clears a cache of custom syntaxes and themes with <c>snip view</c> and with the pinned bat 0.27.0, each in a
/// directory of its own, and compares every step's exit code, standard output and standard error. Only the cache files' names differ:
/// Snip keeps one, <c>snip-assets.bin</c>, where bat keeps three (ADR-0355).
/// Both read themes in the order the disk gives (ADR-0355), so the two directories are filled in the same order.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class BatCacheDifferentialTests
{
    private const string Foo = "%YAML 1.2\n---\nname: Foo\nfile_extensions: [foo]\nfirst_line_match: '^#!foo'\nscope: source.foo\nvariables:\n  word: '[a-z]+'\ncontexts:\n  main:\n"
        + "    - match: \\bif\\b\n      scope: keyword.foo\n    - match: '\"'\n      push: string\n    - match: '<{{word}}>'\n      scope: constant.foo\n"
        + "  string:\n    - meta_scope: string.foo\n    - match: '\"'\n      pop: true\n";

    private const string Unresolved = "name: Bar\nfile_extensions: [bar]\nscope: source.bar\ncontexts:\n  main:\n    - match: a\n      push: nope\n    - match: b\n      push: scope:a.b#c\n    - match: c\n      set: Nothing.sublime-syntax\n";

    private const string Mine = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<plist version=\"1.0\"><dict><key>name</key><string>Other</string><key>settings</key><array>"
        + "<dict><key>settings</key><dict><key>foreground</key><string>#FFFFFF</string></dict></dict>"
        + "<dict><key>scope</key><string>keyword</string><key>settings</key><dict><key>foreground</key><string>#010203</string></dict></dict>"
        + "<dict><key>scope</key><string>string</string><key>settings</key><dict><key>foreground</key><string>#A0B0C0</string></dict></dict></array></dict></plist>";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("cache --build|-f a.foo|-f --theme=Mine a.foo|-f --theme=Mine -l foo a.txt|-f --theme=Mine script|-l Foo a.txt|cache --clear|-l Foo a.txt", DisplayName = "build and use")]
    [DataRow("cache --build --blank|--list-themes|--list-languages|-f --theme=Mine a.foo|-f --theme=Mine -m *.foo:Rust a.foo|-A a.foo|-l Rust a.txt", DisplayName = "blank")]
    [DataRow("-f --theme=Mine a.foo|-f --theme=Mine a.foo", DisplayName = "a build by itself")]
    [DataRow("--no-custom-assets -l Foo a.txt|--no-custom-assets -f --theme=Mine a.foo", DisplayName = "no custom assets")]
    [DataRow("cache --build --source elsewhere --target deep/target|-l Foo a.txt", DisplayName = "source and target")]
    [DataRow("cache --build --source none", DisplayName = "no sources")]
    [DataRow("cache --clear|cache --build|cache --clear|cache -c", DisplayName = "clear")]
    [DataRow("cache --build --source unresolved", DisplayName = "unresolved references")]
    [DataRow("cache --build --source badtheme|--list-themes", DisplayName = "a bad theme")]
    [DataRow("cache --build --source badtheme --blank|--list-themes", DisplayName = "a bad theme, blank")]
    [DataRow("cache --build --source badthemefirst --blank|--list-themes", DisplayName = "a bad theme made before a good one")]
    [DataRow("cache --build --source sametheme --blank|-f --theme=Same a.foo", DisplayName = "two themes of one name")]
    [DataRow("cache --build --target a.txt", DisplayName = "a target that is a file")]
    [DataRow("cache --build --clear", DisplayName = "build and clear")]
    public async Task Steps_MatchBat(string steps)
    {
        string? bat = UpstreamEnvironment.Find("bat", Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        string[] commandLines = steps.Split('|').Select(step => step.Trim()).ToArray();
        IReadOnlyList<ProcessResult> expected = await RunAsync(bat, [], commandLines);
        IReadOnlyList<ProcessResult> actual = await RunAsync(SnipExecutablePath, ["view"], commandLines);

        for (int step = 0; step < commandLines.Length; step++)
        {
            string differences = ProcessResultComparer.DescribeDifferences(WithSnipsNames(expected[step]), actual[step]);
            Assert.AreEqual(string.Empty, differences, $"bat {commandLines[step]}: {differences}");
        }
    }

    private static ProcessResult WithSnipsNames(ProcessResult result) => result with
    {
        StandardOutput = WithSnipsNames(result.StandardOutput),
        StandardError = WithSnipsNames(result.StandardError),
    };

    // DarkNeon is the one theme Snip leaves out (ADR-0271).
    private static byte[] WithSnipsNames(ReadOnlyMemory<byte> output) => System.Text.Encoding.Latin1.GetBytes(System.Text.Encoding.Latin1.GetString(output.Span)
        .Replace("themes.bin", "snip-assets.bin", StringComparison.Ordinal)
        .Replace("syntaxes.bin", "snip-assets.bin", StringComparison.Ordinal)
        .Replace("DarkNeon\n", string.Empty, StringComparison.Ordinal));

    private async Task<IReadOnlyList<ProcessResult>> RunAsync(string program, string[] prefix, string[] commandLines)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-cache-");
        try
        {
            using FixtureTree tree = new FixtureTreeBuilder()
                .AddFile("empty.conf", string.Empty)
                .AddFile("a.txt", "if \"a\" b\n")
                .AddFile("a.foo", "if \"a\" <b> if\n\"x\ny\" if\n")
                .AddFile("script", "#!foo\nif\n")
                .AddFile("config/syntaxes/sub/Foo.sublime-syntax", Foo)
                .AddFile("config/themes/Mine.tmTheme", Mine)
                .AddFile("elsewhere/syntaxes/Foo.sublime-syntax", Foo)
                .AddFile("unresolved/syntaxes/Bar.sublime-syntax", Unresolved)
                .AddFile("badtheme/themes/a.tmTheme", Mine)
                .AddFile("badtheme/themes/b.tmTheme", "not a theme")
                .AddFile("badthemefirst/themes/a.tmTheme", "not a theme")
                .AddFile("badthemefirst/themes/b.tmTheme", Mine)
                .AddFile("sametheme/syntaxes/Foo.sublime-syntax", Foo)
                .AddFile("sametheme/themes/one/Same.tmTheme", Mine)
                .AddFile("sametheme/themes/two/Same.tmTheme", Mine.Replace("#010203", "#030201", StringComparison.Ordinal))
                .WriteTo(Path.Combine(temporary.FullName, "fixture"));
            List<ProcessResult> results = [];
            foreach (string commandLine in commandLines)
            {
                ProcessCommand command = new(program, [.. prefix, .. commandLine.Split(' ')], tree.RootPath) { Environment = BatEnvironment() };
                results.Add(await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken));
            }

            return results;
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // The cache directory is not called cache: with a file of that name beside it, bat takes "cache" for a file to print.
    private static Dictionary<string, string?> BatEnvironment() => new()
    {
        ["BAT_CONFIG_PATH"] = "empty.conf",
        ["BAT_CONFIG_DIR"] = "config",
        ["BAT_CACHE_PATH"] = "kept",
        ["BAT_OPTS"] = null,
        ["BAT_PAGER"] = null,
        ["BAT_PAGING"] = null,
        ["BAT_STYLE"] = null,
        ["BAT_TABS"] = null,
        ["BAT_THEME"] = "TwoDark",
        ["BAT_THEME_DARK"] = null,
        ["BAT_THEME_LIGHT"] = null,
        ["BAT_WIDTH"] = "60",
        ["COLORTERM"] = "truecolor",
        ["NO_COLOR"] = null,
        ["PAGER"] = null,
    };
}
