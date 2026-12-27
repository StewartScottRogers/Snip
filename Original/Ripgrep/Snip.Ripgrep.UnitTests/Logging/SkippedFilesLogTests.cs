namespace Snip.Ripgrep.Logging;

/// <summary>
/// Pins what <c>--debug</c> tells of each file that is skipped or kept by a rule. The words were measured on rg 16.0.0 on
/// Windows and on Linux, with one rule of each kind at a time.
/// </summary>
[TestClass]
public sealed class SkippedFilesLogTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow(".rgignore")]
    [DataRow(".ignore")]
    [DataRow(".gitignore")]
    [DataRow(".git/info/exclude")]
    public void Debug_IgnoreFile_NamesTheFileAndItsLine(string file)
    {
        fixture.Write("tree/" + file, "/build/\n*.log\n!keep.log\n");
        fixture.Write("tree/build/a", "hello\n");
        fixture.Write("tree/a.log", "hello\n");
        fixture.Write("tree/keep.log", "hello\n");

        string log = WalkLines("--files --no-ignore-parent -g !.*", Path.Join(fixture.Root, "tree"));
        log = string.Concat(log.Split('\n').Where(line => line.Length > 0 && !line.Contains("Override(", StringComparison.Ordinal)).Select(line => line + "\n"));

        Assert.AreEqual(
            LogLines.Opened("./" + file)
            + LogLines.Ignoring("./a.log", LogLines.Gitignore("./" + file, "*.log", "**/*.log"))
            + LogLines.Ignoring("./build", LogLines.Gitignore("./" + file, "/build/", "build", isOnlyDirectory: true))
            + LogLines.Whitelisting("./keep.log", LogLines.Gitignore("./" + file, "!keep.log", "**/keep.log", isWhitelist: true)),
            log);
    }

    [TestMethod]
    public void Debug_FileNamedByIgnoreFile_IsNamedAsGiven()
    {
        fixture.Write("extra", "readme.*\n");

        RunResult result = fixture.Run("--files --trace -j1 --ignore-file extra docs");

        string rule = "Gitignore(Glob { from: Some(\"extra\"), original: \"readme.*\", actual: \"**/readme.*\", is_whitelist: false, is_only_dir: false })";
        StringAssert.Contains(result.Error, LogLines.Of("TRACE", "ignore::walk", "crates/ignore/src/walk.rs", 1111, "automatically discovered CWD: " + fixture.Root) + LogLines.Opened("extra"));
        StringAssert.Contains(result.Error, LogLines.Walk(2145, $"ignoring {RipgrepFixture.Native("docs/readme.md")}: Ignore(IgnoreMatch({rule}))"));
        Assert.AreEqual(1, result.ExitCode);
    }

    [TestMethod]
    public void Debug_GlobalExcludes_AreNamedAndTheirBadLinesReported()
    {
        fixture.Variables["GIT_CONFIG_GLOBAL"] = fixture.Write("config", "[core]\n\texcludesFile = global\n");
        string global = fixture.Write("global", "{x\nreadme.*\n");
        string bad = Path.DirectorySeparatorChar == '\\' ? global.Replace("\\", "\\\\", StringComparison.Ordinal) : global;

        string log = fixture.Run("--files --debug -j1 docs").Error;

        StringAssert.Contains(
            log,
            LogLines.Opened(global)
            + LogLines.Of("DEBUG", "ignore::dir", "crates/ignore/src/dir.rs", 877, $"{global}: line 1: error parsing glob '{{x': unclosed alternate group; missing '}}' (maybe escape '{{' with '[{{]'?)"));
        StringAssert.Contains(log, $"Ignore(IgnoreMatch(Gitignore(Glob {{ from: Some(\"{bad}\"), original: \"readme.*\"");
        Assert.AreEqual(2, log.Split(global + "\n").Length + log.Split(global + ": line").Length - 2);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "There is none")]
    [DataRow("*.md\n", DisplayName = "It has no problem")]
    [DataRow("\u00ff\n", DisplayName = "Its only problem is a line that is not UTF-8")]
    public void Debug_GlobalExcludesWithoutProblems_AreNotReported(string? content)
    {
        fixture.Variables["GIT_CONFIG_GLOBAL"] = fixture.Write("config", "[core]\n\texcludesFile = global\n");
        if (content is not null)
        {
            fixture.Write("global", content);
        }

        string log = fixture.Run("--files --debug -j1 src").Error;

        Assert.IsFalse(log.Contains("dir.rs", StringComparison.Ordinal));
        Assert.AreEqual(content is not null, log.Contains(LogLines.Opened(Path.Join(fixture.Root, "global")), StringComparison.Ordinal));
    }

    [TestMethod]
    public void Debug_HiddenFile_IsSkippedAsHidden() =>
        Assert.AreEqual(
            LogLines.Opened("./.gitignore")
            + LogLines.Ignoring("./.git", "Hidden")
            + LogLines.Ignoring("./.gitignore", "Hidden")
            + LogLines.Ignoring("./.hid.rs", "Hidden")
            + LogLines.Ignoring("./.hidden", "Hidden")
            + LogLines.Ignoring("./ignored", LogLines.Gitignore("./.gitignore", "ignored/", "**/ignored", isOnlyDirectory: true)),
            WalkLines("--files"));

    [TestMethod]
    public void Debug_HiddenFilesWanted_AreNotMentioned() =>
        Assert.AreEqual(
            LogLines.Opened("./.gitignore") + LogLines.Ignoring("./ignored", LogLines.Gitignore("./.gitignore", "ignored/", "**/ignored", isOnlyDirectory: true)),
            WalkLines("--files --hidden"));

    [TestMethod]
    public void Debug_SeveralBadLinesOfTheGlobalExcludes_AreOneMessage()
    {
        fixture.Variables["GIT_CONFIG_GLOBAL"] = fixture.Write("config", "[core]\n\texcludesFile = global\n");
        string global = fixture.Write("global", "{x\n{y\n");

        string log = fixture.Run("--files --debug -j1 docs").Error;

        const string Problem = "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)";
        StringAssert.Contains(
            log,
            LogLines.Of("DEBUG", "ignore::dir", "crates/ignore/src/dir.rs", 877, $"{global}: line 1: error parsing glob '{{x': {Problem}\n{global}: line 2: error parsing glob '{{y': {Problem}"));
    }

    [TestMethod]
    public void Debug_TypeFilters_NameTheTypeAndItsGlobs()
    {
        string log = WalkLines("--files -trust -Tmdx --type-add mdx:*.md --type-add rust:*.x --no-ignore");

        string rust = "Types(Glob(Matched { def: FileTypeDef { name: \"rust\", globs: [\"*.rs\", \"*.x\"] } }))";
        StringAssert.Contains(log, LogLines.Whitelisting("./src/main.rs", rust));
        StringAssert.Contains(log, LogLines.Whitelisting("./.hid.rs", rust));
        StringAssert.Contains(log, LogLines.Ignoring("./docs/readme.md", "Types(Glob(Matched { def: FileTypeDef { name: \"mdx\", globs: [\"*.md\"] } }))"));
        StringAssert.Contains(log, LogLines.Ignoring("./bin.dat", "Types(Glob(UnmatchedIgnore))"));
        StringAssert.Contains(log, LogLines.Ignoring("./.git", "Hidden"));
    }

    [TestMethod]
    public void Debug_GlobFilters_NameTheGlob()
    {
        string log = WalkLines("--files -g *.rs -g !/src/sub/ -g !main*");

        StringAssert.Contains(log, LogLines.Whitelisting("./.hid.rs", "Override(Glob(Matched(Glob { from: None, original: \"*.rs\", actual: \"**/*.rs\", is_whitelist: false, is_only_dir: false })))"));
        StringAssert.Contains(log, LogLines.Ignoring("./src/sub", "Override(Glob(Matched(Glob { from: None, original: \"!/src/sub/\", actual: \"src/sub\", is_whitelist: true, is_only_dir: true })))"));
        StringAssert.Contains(log, LogLines.Ignoring("./src/main.rs", "Override(Glob(Matched(Glob { from: None, original: \"!main*\", actual: \"**/main*\", is_whitelist: true, is_only_dir: false })))"));
        StringAssert.Contains(log, LogLines.Ignoring("./bin.dat", "Override(Glob(UnmatchedIgnore))"));
    }

    [TestMethod]
    public void Debug_MaxFilesize_TellsTheLength()
    {
        string log = WalkLines("--files --max-filesize 6");

        StringAssert.Contains(log, LogLines.Walk(2132, "ignoring ./bin.dat: 7 bytes"));
        Assert.IsFalse(log.Contains("deep.txt", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("hel", "grep_printer::standard", "standard.rs", 839)]
    [DataRow("-c hel", "grep_printer::summary", "summary.rs", 695)]
    [DataRow("-l zzz", "grep_printer::summary", "summary.rs", 695)]
    [DataRow("-q zzz", "grep_printer::summary", "summary.rs", 695)]
    [DataRow("--json hel", "grep_printer::json", "json.rs", 824)]
    public void Debug_BinaryFile_TellsWhereTheNulByteIs(string arguments, string target, string file, int line)
    {
        string expected = LogLines.Of("DEBUG", target, "crates/printer/src/" + file, line, "ignoring bin.dat: found binary data at offset 3");

        StringAssert.Contains(fixture.Run("--debug -j1 " + arguments).Error, expected);
        Assert.IsFalse(fixture.Run($"--debug {arguments} bin.dat").Error.Contains("found binary data", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Debug_FilesAboveARoot_AreReadOnceWhileRgHoldsThem()
    {
        fixture.Write("tree/.ignore", "x\n");
        fixture.Write("tree/one/x", "hello\n");
        fixture.Write("tree/two/x", "hello\n");
        string above = (OperatingSystem.IsWindows() ? @"\\?\" : string.Empty) + Path.Join(fixture.RealRoot, "tree", ".ignore");

        string log = fixture.Run("--files --debug -j1 tree/one tree/two docs tree/one src/main.rs tree/one nosuch tree/one").Error;

        Assert.HasCount(5, log.Split(LogLines.Opened(above)));
        StringAssert.Contains(log, $"ignoring tree/one{Path.DirectorySeparatorChar}x: Ignore(IgnoreMatch(Gitignore(Glob {{ from: Some(\"{above.Replace("\\", "\\\\", StringComparison.Ordinal)}\"), original: \"x\"");
        Assert.HasCount(2, fixture.Run("--files --debug -j3 tree/one tree/two docs").Error.Split(LogLines.Opened(above)));
    }

    [TestMethod]
    [DataRow("--no-ignore-parent", true)]
    [DataRow("--no-ignore-vcs", true)]
    [DataRow("--no-ignore-parent --no-ignore-vcs", false)]
    [DataRow("--no-ignore-parent --no-ignore-vcs -L", true)]
    public void Run_FilesAboveARoot_AreNotReadWhenNoOptionNeedsThem(string options, bool isRead)
    {
        fixture.Write("tree/.ignore", "{x\n");
        fixture.Write("tree/one/x", "hello\n");

        RunResult result = fixture.Run($"--files {options} tree/one");

        Assert.AreEqual(isRead ? 2 : 0, result.ExitCode);
        Assert.AreEqual(isRead, result.Error.Length > 0);
    }

    [TestMethod]
    public void Debug_LinkedWorktree_NamesTheMainRepositorysExclude()
    {
        string git = Path.Join(fixture.Root, "main", ".git", "worktrees", "w");
        fixture.Write("main/.git/worktrees/w/commondir", "../..\n");
        fixture.Write("main/.git/info/exclude", "*.q\n{x\n");
        fixture.Write("w/.git", $"gitdir: {git}\n");
        fixture.Write("w/s/a.q", "hello\n");
        string exclude = $"{git}{Path.DirectorySeparatorChar}../..{Path.DirectorySeparatorChar}info/exclude";

        RunResult inside = fixture.Run("--files --debug -j1 w");
        RunResult below = fixture.Run("--files --debug -j1 w/s w/s");

        string problem = $"rg: {exclude}: line 2: error parsing glob";
        StringAssert.Contains(inside.Error, LogLines.Opened(exclude) + problem);
        StringAssert.Contains(inside.Error, $"from: Some(\"{exclude.Replace("\\", "\\\\", StringComparison.Ordinal)}\"), original: \"*.q\"");
        Assert.HasCount(2, below.Error.Split(LogLines.Opened(exclude) + problem));
        Assert.AreEqual((1, 2), (inside.ExitCode, below.ExitCode));
    }

    // The lines about the walk, from the ignore files on.
    private string WalkLines(string arguments, string? directory = null)
    {
        fixture.Environment = fixture.Environment with { WorkingDirectory = directory ?? fixture.Root };
        string log = fixture.Run(arguments + " --debug --sort path").Error;
        return string.Concat(log.Split('\n').SkipLast(1).SkipWhile(line => !line.Contains("|ignore::", StringComparison.Ordinal)).Where(line => !line.Contains(@"\\?\", StringComparison.Ordinal) && !IsAbove(line)).Select(line => line + "\n"));
    }

    private static bool IsAbove(string line) => line.Contains("opened gitignore file: /", StringComparison.Ordinal);
}
