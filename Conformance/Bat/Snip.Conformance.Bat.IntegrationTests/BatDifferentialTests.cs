using System.Text;

namespace Snip.Conformance.Bat;

/// <summary>
/// Runs <c>snip view</c> and the pinned bat 0.27.0 on the same fixture, one case per row of the Plain output,
/// Decorations and Errors tables in Documentation/Product/Upstreams/Bat.md, and compares exit code, standard output
/// and standard error byte for byte.
/// </summary>
/// <remarks>
/// Output goes to a pipe, so bat runs as scripts run it: no pager, decorations and colour off unless asked for.
/// <c>BAT_CONFIG_PATH</c> points both programs at an empty config file and every other variable bat reads for its
/// options is removed, so the developer's own settings do not leak in; <c>COLORTERM</c> is set, and every decorated
/// case passes <c>--terminal-width</c>, so nothing depends on the console. The rows whose stderr carries the
/// operating system's error text were compared on Windows and on Linux and run on those two only: macOS is unmeasured.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class BatDifferentialTests
{
    private const string EmptyConfigFile = "empty-config";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    // Bat.md's fixtures, a directory for the error row, and an empty config file.
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile(EmptyConfigFile, string.Empty)
        .AddFile("a.txt", "a\nb\n")
        .AddFile("s.txt", "a\n\n\n\nb\tc\n")
        .AddFile("b.bin", "x\0y")
        .AddFile("a.rs", "// sum\nfn main() {\n    println!(\"{}\", 1 + 2);\n}\n")
        .AddFile("a.ksh", "if true; then echo \"$x\"; fi\n")
        .AddFile("home/.config/containers/a.conf", "a = \"b\"\n")
        .AddFile("xdg/containers/sub/a.conf", "a = \"b\"\n")
        .AddFile("escapes.txt", "\u001b[1;31mred\u001b[22m thin\nstill\u001b[0m a \u001b]8;;http://x.y/\u001b\\link over the edge\u001b]8;;\u001b\\ b \u001b(0lqk\u001b(B\n")
        .AddDirectory("dd");

    private static readonly Dictionary<string, string?> Environment = new()
    {
        ["BAT_CONFIG_PATH"] = EmptyConfigFile,
        ["BAT_CONFIG_DIR"] = "no-config",
        ["BAT_CACHE_PATH"] = "no-cache",
        ["BAT_OPTS"] = null,
        ["BAT_PAGER"] = null,
        ["BAT_PAGING"] = null,
        ["BAT_STYLE"] = null,
        ["BAT_TABS"] = null,
        ["BAT_THEME"] = null,
        ["BAT_THEME_DARK"] = null,
        ["BAT_THEME_LIGHT"] = null,
        ["BAT_WIDTH"] = null,
        ["COLORTERM"] = "truecolor",
        ["NO_COLOR"] = null,
        ["HOME"] = "no-home",
        ["PAGER"] = null,
        ["PARU_CONF"] = null,
        ["XDG_CONFIG_HOME"] = "no-xdg",
    };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("--color=never a.txt")]
    [DataRow("-p a.txt")]
    [DataRow("-pp a.txt")]
    [DataRow("-P a.txt")]
    [DataRow("-u a.txt")]
    [DataRow("-E a.txt")]
    [DataRow("--pager=builtin a.txt")]
    [DataRow("-n --color=never a.txt")]
    [DataRow("b.bin")]
    [DataRow("-s s.txt")]
    [DataRow("-A s.txt")]
    [DataRow("-r 1:1 -r 5 s.txt")]
    [DataRow("-r 2: a.txt")]
    [DataRow("-H 1 a.txt")]
    public async Task PlainOutput_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ')));

    [TestMethod]
    [DataRow("")]
    [DataRow("- a.txt")]
    public async Task PlainOutput_ReadsStandardInput_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            StandardInput = Encoding.UTF8.GetBytes("q"),
        });

    [TestMethod]
    [DataRow("a.txt")]
    [DataRow("--style=numbers,header a.txt")]
    [DataRow("--style=plain a.txt")]
    [DataRow("--style=header a.txt a.txt")]
    [DataRow("--style=header b.bin")]
    [DataRow("--style=plain --tabs=2 s.txt")]
    [DataRow("-n -r 1:1 -r 5 s.txt")]
    [DataRow("--style=snip,numbers -r 1 -r 5 s.txt")]
    public async Task Decorations_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], ["--decorations=always", "--color=never", "--terminal-width=40", .. commandLine.Split(' ')]));

    [TestMethod]
    [DataRow("--color=never --style=plain --wrap=never")]
    [DataRow("--color=never --style=numbers,grid --wrap=character")]
    [DataRow("--color=always --style=numbers --wrap=word -H 2")]
    [DataRow("--color=always --style=plain --wrap=never -H 2")]
    [DataRow("--color=always --style=plain --theme=ansi -H 1:2")]
    public async Task EscapeSequencesKept_MatchesBat(string options) =>
        await AssertMatchesBatAsync(new(["view"], ["--decorations=always", "--strip-ansi=never", "--terminal-width=20", .. options.Split(' '), "escapes.txt"]));

    [TestMethod]
    public async Task Decorations_StyleFromBatStyle_MatchesBat() =>
        await AssertMatchesBatAsync(new(["view"], ["--decorations=always", "--color=never", "--terminal-width=40", "a.txt"])
        {
            Environment = new Dictionary<string, string?>(Environment) { ["BAT_STYLE"] = "numbers" },
        });

    [TestMethod]
    [DataRow("-f a.txt")]
    [DataRow("-f a.rs")]
    [DataRow("-f -H 2 a.rs")]
    [DataRow("-f -H 1 --theme=ansi a.rs")]
    [DataRow("-f --theme=GitHub --wrap=word --terminal-width=20 a.rs")]
    [DataRow("-f --style=plain -l rust a.txt")]
    [DataRow("-f --theme=nosuch a.txt")]
    [DataRow("--paging=never --color=always --help")]
    public async Task Colour_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ')));

    // The first four languages: Snip leaves out the fifth, ARM Assembly, for want of a licence (ADR-0044).
    [TestMethod]
    [DataRow("-n --terminal-width=80 -r 1:6")]
    [DataRow("--decorations=always --terminal-width=40 -r 1:19")]
    [DataRow("--decorations=always --terminal-width=27 --wrap=word -r 1:20")]
    [DataRow("--decorations=always --terminal-width=1 -r 1:24")]
    [DataRow("-f --terminal-width=80 -r 1:6")]
    [DataRow("-f --terminal-width=1 -r 1:24")]
    public async Task LanguageTable_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], ["--list-languages", .. commandLine.Split(' ')]));

    [TestMethod]
    [DataRow("-f --style=plain a.ksh")]
    [DataRow("-f --style=plain home/.config/containers/a.conf")]
    [DataRow("-f --style=plain xdg/containers/sub/a.conf")]
    public async Task BuiltinMapping_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ')));

    // The variables' values are globs that find the fixture wherever it is; neither program looks for a file in them.
    [TestMethod]
    [DataRow("**/home", null, "home/.config/containers/a.conf")]
    [DataRow("**/home", null, "xdg/containers/sub/a.conf")]
    [DataRow(null, "**/xdg", "xdg/containers/sub/a.conf")]
    [DataRow("a[", "**/xdg", "home/.config/containers/a.conf")]
    [DataRow("a[", "**/xdg", "xdg/containers/sub/a.conf")]
    public async Task BuiltinMapping_OfAVariablesFolder_MatchesBat(string? home, string? xdgConfigHome, string file) =>
        await AssertMatchesBatAsync(new(["view"], ["-f", "--style=plain", file])
        {
            Environment = new Dictionary<string, string?>(Environment) { ["HOME"] = home, ["XDG_CONFIG_HOME"] = xdgConfigHome },
        });

    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("/etc/os-release")]
    [DataRow("/etc/profile")]
    public async Task BuiltinMapping_OfASystemFile_MatchesBat(string file) =>
        await AssertMatchesBatAsync(new(["view"], ["-f", "--style=plain", file]));

    // Snip bundles no INI syntax, for want of a licence (ADR-0044), so both programs get this test's own from their config directory.
    // Only a build of bat for Linux maps *.service to it. The build's own output names other cache files (BatCacheDifferentialTests).
    [TestMethod]
    public async Task BuiltinMapping_OfASystemdUnitWithAnIniSyntaxOfTheUsers_MatchesBat()
    {
        string bat = FindBatOrEndInconclusive();
        ProcessResult expected = await ViewUnitAsync(bat, []);
        ProcessResult actual = await ViewUnitAsync(SnipExecutablePath, ["view"]);

        Assert.AreEqual(string.Empty, ProcessResultComparer.DescribeDifferences(expected, actual));
        string coloursOfTheUnit = Encoding.UTF8.GetString(actual.StandardOutput.Span);
        Assert.AreEqual(OperatingSystem.IsLinux(), coloursOfTheUnit.Contains("\u001b[0m\u001b[", StringComparison.Ordinal), coloursOfTheUnit);
    }

    [TestMethod]
    [DataRow("--theme nosuch a.txt")]
    [DataRow("-l nosuchlang a.txt")]
    [DataRow("-r x a.txt")]
    [DataRow("--bogus")]
    [DataRow("--wrap bad a.txt")]
    [DataRow("--style bad a.txt")]
    public async Task Errors_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ')));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("missing.txt")]
    [DataRow("a.txt missing.txt s.txt")]
    [DataRow("dd")]
    public async Task Errors_WithTheOperatingSystemsText_MatchesBat(string commandLine) =>
        await AssertMatchesBatAsync(new(["view"], commandLine.Split(' ')));

    [TestMethod]
    [DataRow("a.txt", "")]
    [DataRow("", "--wrap=bad")]
    [DataRow("", "--bogus")]
    [DataRow("--file-name=", "a.txt")]
    [DataRow("--wrap=", "a.txt")]
    public async Task EmptyValue_MatchesBat(string first, string second) =>
        await AssertMatchesBatAsync(new(["view"], [first, second]));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(" ")]
    [DataRow("a.txt ")]
    [DataRow("a.txt.")]
    [DataRow("a.txt::$DATA")]
    [DataRow("a:b:c")]
    public async Task NameThatWindowsTreatsSpecially_MatchesBat(string name) =>
        await AssertMatchesBatAsync(new(["view"], ["--decorations=always", "--terminal-width=40", "--style=full", name, "a.txt"]));

    // Only the user's file: a test never writes the one for every user.
    [TestMethod]
    [DataRow("\uFEFF--decorations=always\r\n--style=numbers\r\n", "utf-8", DisplayName = "byte order mark and CR LF")]
    [DataRow("\uFEFF", "utf-8", DisplayName = "byte order mark only")]
    [DataRow("\uFEFF\uFEFF-n", "utf-8", DisplayName = "two byte order marks")]
    [DataRow("\uFEFF-n", "utf-16", DisplayName = "UTF-16")]
    [DataRow("-n\n# \u00FF", "latin1", DisplayName = "not UTF-8")]
    [DataRow("--bogus", "utf-8", DisplayName = "bad option")]
    [DataRow("-n\n\0\nx\0y", "utf-8", DisplayName = "NUL in file names")]
    [DataRow("-f\n--file-name=x\0y.rs", "utf-8", DisplayName = "NUL in --file-name")]
    [DataRow("--paging=always\n--pager=\"more a\0b\"", "utf-8", DisplayName = "NUL in an argument of the pager")]
    public async Task ConfigFile_MatchesBat(string text, string encoding) =>
        await AssertMatchesBatAsync(
            new(["view"], ["--terminal-width=40", "a.txt"])
            {
                Environment = new Dictionary<string, string?>(Environment) { ["BAT_CONFIG_PATH"] = "options" },
            },
            new FixtureTreeBuilder().AddFile("a.txt", "a\nb\n").AddFile("options", Encoding.GetEncoding(encoding).GetBytes(text)));

    [TestMethod]
    [DataRow("BAT_CONFIG_PATH", "-n", "a.txt s.txt crlf.txt")]
    [DataRow("BAT_CONFIG_PATH", "-b", "a.txt s.txt crlf.txt")]
    [DataRow("BAT_OPTS", "-n", "s.txt")]
    [DataRow("BAT_OPTS", "-b", "s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "-n s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-b", "-n s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "-b s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "-n -p s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "--style=numbers s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "--decorations=always s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "--color=always s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "-A s.txt")]
    [DataRow("BAT_CONFIG_PATH", "-n", "-")]
    public async Task NumberOptionOutsideTheCommandLine_MatchesBat(string source, string option, string commandLine) =>
        await AssertMatchesBatAsync(
            new(["view"], ["--terminal-width=40", .. commandLine.Split(' ')])
            {
                Environment = new Dictionary<string, string?>(Environment) { [source] = source == "BAT_OPTS" ? option : "options" },
                StandardInput = "q\r\n\nz"u8.ToArray(),
            },
            new FixtureTreeBuilder().AddFile("a.txt", "a\nb\n").AddFile("s.txt", "a\n\n\n\nb\tc\n").AddFile("crlf.txt", "a\r\n\r\nb").AddFile("options", option));

    private async Task AssertMatchesBatAsync(DifferentialCase differentialCase, FixtureTreeBuilder? fixture = null)
    {
        string bat = FindBatOrEndInconclusive();
        if (differentialCase.Environment.Count == 0)
        {
            differentialCase = differentialCase with { Environment = Environment };
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-");
        try
        {
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), bat, SnipExecutablePath)
                .RunAsync(differentialCase, fixture ?? Fixture, Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);
            Assert.IsTrue(outcome.IsMatch, $"bat {string.Join(' ', differentialCase.Arguments)}{System.Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static string FindBatOrEndInconclusive()
    {
        string? bat = UpstreamEnvironment.Find("bat", System.Environment.GetEnvironmentVariable);
        if (bat is null)
        {
            Assert.Inconclusive($"bat is not installed: set {UpstreamEnvironment.VariableName("bat")} with Set-DifferentialEnvironment.ps1.");
        }

        return bat;
    }

    private async Task<ProcessResult> ViewUnitAsync(string program, string[] prefix)
    {
        const string ini = "%YAML 1.2\n---\nname: INI\nfile_extensions: [ini]\nscope: source.ini\ncontexts:\n  main:\n"
            + "    - match: '^\\[.*\\]'\n      scope: entity.name.section.ini\n    - match: '^\\w+'\n      scope: keyword.other.ini\n";
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-bat-");
        try
        {
            using FixtureTree tree = new FixtureTreeBuilder()
                .AddFile(EmptyConfigFile, string.Empty)
                .AddFile("a.service", "[Unit]\nDescription=x\n")
                .AddFile("config/syntaxes/INI.sublime-syntax", ini)
                .WriteTo(Path.Combine(temporary.FullName, "fixture"));
            Dictionary<string, string?> environment = new(Environment) { ["BAT_CONFIG_DIR"] = "config", ["BAT_CACHE_PATH"] = "kept" };
            ProcessResult build = await RunAsync("cache", "--build");
            Assert.AreEqual(0, build.ExitCode, Encoding.UTF8.GetString(build.StandardError.Span));
            return await RunAsync("-f", "--style=plain", "a.service");

            Task<ProcessResult> RunAsync(params string[] arguments) => new ChildProcessRunner().RunAsync(
                new ProcessCommand(program, [.. prefix, .. arguments], tree.RootPath) { Environment = environment }, TestContext.CancellationToken);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
