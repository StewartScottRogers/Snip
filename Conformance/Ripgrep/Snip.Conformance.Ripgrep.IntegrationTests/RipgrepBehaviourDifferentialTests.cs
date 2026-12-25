using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Compares <c>snip search</c> with the pinned rg 16.0.0 on every row of the measured-behaviour, exit-code and
/// environment tables in Documentation/Product/Upstreams/Ripgrep.md (<see cref="RipgrepComparer" />).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepBehaviourDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("hello")]
    [DataRow("-c", "hello")]
    [DataRow("-l", "hello")]
    [DataRow("--files", "--sort", "path")]
    [DataRow("-q", "hello")]
    [DataRow("-t", "rust", "hello")]
    [DataRow("--vimgrep", "hello")]
    [DataRow("-A1", "Readme", "docs")]
    [DataRow("-uu", "--sort", "path", "hello")]
    [DataRow("--sort", "path", "hel")]
    [DataRow("--binary", "--sort", "path", "hel")]
    [DataRow("-a", "--sort", "path", "hel")]
    [DataRow("--json", "hello", "src")]
    [DataRow("-P", "hel(?=lo)", "src")]
    [DataRow("--type-list")]
    public async Task Search_FindsOrLists_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, arguments);

    // The drive's current folder, which is not its root: rg writes C:src\main.rs.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("--files", "--sort", "path")]
    [DataRow("-l", "--sort", "path", "hello")]
    public async Task BareDrive_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, [.. arguments, Path.GetTempPath()[..2]]);

    [TestMethod]
    [DataRow("zzz")]
    [DataRow("-q", "zzz")]
    [DataRow("--stats", "zzz", "one")]
    public async Task Search_FindsNothing_MatchesRg(params string[] arguments) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 1, arguments);

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public async Task Help_PrintsTheOptions_MatchesRg(string option) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, option);

    // Both tell how the binary was built, and --version the instructions of an x64 processor, which snip prints everywhere.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.OSX)]
    [DataRow("--version")]
    [DataRow("--pcre2-version")]
    public async Task Version_PrintsTheBuild_MatchesRg(string option) =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, option);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task WorkingDirectory_PrintsBackslashPaths_MatchesRg() =>
        await AssertPrintsAsync("src\\main.rs:    println!(\"hello\");\n", new RipgrepRun("hello"));

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task WorkingDirectory_PrintsSlashPaths_MatchesRg() =>
        await AssertPrintsAsync("src/main.rs:    println!(\"hello\");\n", new RipgrepRun("hello"));

    [TestMethod]
    public async Task PipedInput_WithoutPath_IsSearched_MatchesRg() =>
        await AssertPrintsAsync("hello piped\n", new RipgrepRun("hello") { StandardInput = "first\nhello piped\n" });

    [TestMethod]
    public async Task EmptyPipedInput_WithoutPath_IsSearchedInsteadOfTheWorkingDirectory_MatchesRg() =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 1, new RipgrepRun("hello") { StandardInput = string.Empty });

    [TestMethod]
    public async Task ConfigFile_MakesThePatternLiteral_MatchesRg() =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 1, WithConfigFile("ripgreprc", "hel.o", "src"));

    [TestMethod]
    public async Task NoConfig_IgnoresTheConfigFile_MatchesRg() =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, WithConfigFile("ripgreprc", "--no-config", "hel.o", "src"));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task MissingConfigFile_IsReportedAndTheSearchGoesOn_MatchesRgOnWindows() =>
        await AssertMissingConfigFileAsync("The system cannot find the file specified.");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task MissingConfigFile_IsReportedAndTheSearchGoesOn_MatchesRgOnUnix() =>
        await AssertMissingConfigFileAsync("No such file or directory");

    [TestMethod]
    public async Task ThreadsVariable_IsAccepted_MatchesRg() =>
        await RipgrepComparer.AssertMatchesAsync(TestContext, 0, new RipgrepRun("hello") { Environment = new Dictionary<string, string> { ["RIPGREP_THREADS"] = "1" } });

    // The rules above a search path name its real folders (BL-959). The bad line, for which rg exits with 2, shows how each file is named, and how often it is read.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("work/SUB")]
    [DataRow("WORK/Sub/")]
    [DataRow("work/SUB/IN")]
    [DataRow("work/SUB", "work/sub")]
    [DataRow("--no-ignore-parent", "work/SUB")]
    public async Task SearchPathInAnotherLetterCase_MatchesRg(params string[] arguments) => await AssertBelowRulesAsync(arguments, withLinks: false);

    [TestMethod]
    [DataRow("work/link")]
    [DataRow("work/link/in")]
    [DataRow("work/up")]
    [DataRow("work/up/in")]
    [DataRow("work/up", "other", "work/link")]
    [DataRow("--no-ignore-parent", "work/up/in")]
    public async Task SearchPathThroughALink_MatchesRg(params string[] arguments) => await AssertBelowRulesAsync(arguments, withLinks: true);

    private async Task AssertBelowRulesAsync(string[] arguments, bool withLinks)
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder()
            .AddFile(".ignore", "/work/sub/a\n/work/link/b\n/other/in/c\n{\n")
            .AddFile("work/.ignore", "/sub/d\n/link/e\n/sub/in/f\n")
            .AddFile("work/sub/.ignore", "/g\n")
            .AddFile("other/.gitignore", "/in/h\n[\n")
            .AddDirectory("other/.git");
        foreach (string directory in new[] { "work/sub/", "work/sub/in/", "other/in/" })
        {
            foreach (char name in "abcdefghi")
            {
                fixture.AddFile(directory + name, "x");
            }
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-ripgrep-real-");
        try
        {
            string tree = Path.Join(temporary.FullName, "tree");
            fixture.WriteTo(tree);
            if (withLinks)
            {
                Directory.CreateSymbolicLink(Path.Join(tree, "work", "link"), "sub");
                Directory.CreateSymbolicLink(Path.Join(tree, "work", "up"), Path.Join("..", "other"));
            }

            string[] full = [.. arguments.Select(argument => argument.StartsWith('-') ? argument : Path.Join(tree, argument))];
            await RipgrepComparer.AssertMatchesAsync(TestContext, 2, ["--files", "--sort", "path", .. full]);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    private static RipgrepRun WithConfigFile(string path, params string[] arguments) =>
        new(arguments) { Environment = new Dictionary<string, string> { ["RIPGREP_CONFIG_PATH"] = path } };

    private async Task AssertMissingConfigFileAsync(string systemError)
    {
        ProcessResult rg = await RipgrepComparer.AssertMatchesAsync(TestContext, 0, WithConfigFile("nosuch", "hello", "src"));

        Assert.AreEqual(
            $"rg: failed to read the file specified in RIPGREP_CONFIG_PATH: nosuch: {systemError} (os error 2)\n",
            Encoding.UTF8.GetString(rg.StandardError.Span));
    }

    private async Task AssertPrintsAsync(string expectedOutput, RipgrepRun run)
    {
        ProcessResult rg = await RipgrepComparer.AssertMatchesAsync(TestContext, 0, run);

        Assert.AreEqual(expectedOutput, Encoding.UTF8.GetString(rg.StandardOutput.Span));
    }
}
