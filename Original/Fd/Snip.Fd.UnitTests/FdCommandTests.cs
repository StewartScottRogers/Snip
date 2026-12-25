using Snip.Command.Abstractions;
using Snip.Fd.Filters;
using Snip.Fd.Options;
using Snip.Ignore;
using Snip.StandardStreams;
using Snip.Walk;

namespace Snip.Fd;

[TestClass]
public sealed class FdCommandTests
{
    private static readonly char Separator = Path.DirectorySeparatorChar;

    private static readonly DateTimeOffset Now = new(2024, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(root, "a", "b"));
        Directory.CreateDirectory(Path.Join(root, ".h"));
        File.WriteAllText(Path.Join(root, "a", "one.cs"), "x");
        File.WriteAllText(Path.Join(root, "a", "b", "two.cs"), "x");
        File.WriteAllText(Path.Join(root, ".h", "h.cs"), "x");
        File.WriteAllText(Path.Join(root, "top.txt"), string.Empty);
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        FdCommand command = new();

        Assert.AreEqual("find", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("fd", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/sharkdp/fd"), command.Upstream.Repository);
    }

    [TestMethod]
    public void Command_IsPortedAndDescribesItsOptionsAndExitCodes()
    {
        ISnipCommand command = new FdCommand();

        Assert.IsTrue(command.IsPorted);
        StringAssert.Contains(command.AiHelp, "## snip find");
        StringAssert.Contains(command.AiHelp, "`-e`, `--extension <ext>`");
        StringAssert.Contains(command.AiHelp, "Exit codes:");
    }

    [TestMethod]
    public void ProgramName_IsFdWithTheRunningExecutablesExtension()
    {
        Assert.AreEqual("fd" + Path.GetExtension(Environment.ProcessPath), FdCommand.ProgramName);
    }

    [TestMethod]
    public void Run_WithNoArguments_ListsEveryVisibleEntryInNameOrderWithoutDotPrefix()
    {
        (int exitCode, string output, string error) = Run();

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"a{Separator}\na{Separator}b{Separator}\na{Separator}b{Separator}two.cs\na{Separator}one.cs\ntop.txt\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_WithExtension_ListsOnlyMatchingFiles()
    {
        (int exitCode, string output, _) = Run("-e", "cs");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"a{Separator}b{Separator}two.cs\na{Separator}one.cs\n", output);
    }

    [TestMethod]
    public void Run_WithPatternAndSearchPath_JoinsNamesOntoThePathAsGiven()
    {
        (_, string output, _) = Run("one", "a/");

        Assert.AreEqual("a/one.cs\n", output);
    }

    [TestMethod]
    public void Run_WithNamesStartingWithADash_KeepsTheirDotSlash()
    {
        AddDashNames();

        (int exitCode, string output, string error) = Run("^-|^q$");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"./-{Separator}\n./-{Separator}q\n./-d{Separator}\n./-d{Separator}q\n./-f\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_WithPrint0AndNamesStartingWithADash_KeepsTheirDotSlash()
    {
        AddDashNames();

        (_, string output, _) = Run("-0", "^-f$");

        Assert.AreEqual("./-f\0", output);
    }

    [TestMethod]
    [DataRow("\n")]
    [DataRow("\0", "-0")]
    public void Run_WithTheSearchPathDash_WalksItAsADotTheNativeSeparatorAndTheDash(string terminator, params string[] options)
    {
        AddDashNames();

        (int exitCode, string output, string error) = Run([".", "-", .. options]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($".{Separator}-{Separator}q{terminator}", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_WithAnotherSearchPathStartingWithADash_PrintsItAsGivenAsFdDoes()
    {
        AddDashNames();

        (_, string output, _) = Run(".", "--", "-d");

        Assert.AreEqual($"-d{Separator}q\n", output);
    }

    [TestMethod]
    public void Run_WithAnEmptySearchPath_GivesClapsErrorAndSearchesNothing()
    {
        (int exitCode, string output, string error) = Run("one", "");

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("error: a value is required for '[path]...' but none was supplied\n\nFor more information, try '--help'.\n", error);
    }

    private void AddDashNames()
    {
        Directory.CreateDirectory(Path.Join(root, "-"));
        Directory.CreateDirectory(Path.Join(root, "-d"));
        File.WriteAllText(Path.Join(root, "-", "q"), string.Empty);
        File.WriteAllText(Path.Join(root, "-d", "q"), string.Empty);
        File.WriteAllText(Path.Join(root, "-f"), string.Empty);
    }

    [TestMethod]
    public void Run_WithGlob_MatchesNamesAgainstTheGlob()
    {
        (_, string output, _) = Run("-g", "*.txt");

        Assert.AreEqual("top.txt\n", output);
    }

    [TestMethod]
    public void Run_WithHiddenAndMaxDepth_ListsHiddenEntriesOneLevelDown()
    {
        (_, string output, _) = Run("-H", "-d", "1");

        Assert.AreEqual($".h{Separator}\na{Separator}\ntop.txt\n", output);
    }

    [TestMethod]
    public void Run_WithAHugeMaxDepth_WalksEveryLevel()
    {
        (_, string output, _) = Run("two", "-d", "99999999999");

        Assert.AreEqual($"a{Separator}b{Separator}two.cs\n", output);
    }

    [TestMethod]
    public void Run_WithTypes_ListsOnlyThoseTypes()
    {
        Assert.AreEqual($"a{Separator}\na{Separator}b{Separator}\n", Run("-t", "d").Output);
        Assert.AreEqual("top.txt\n", Run("-t", "e").Output);
    }

    [TestMethod]
    public void Run_WithPrintZero_KeepsTheDotPrefixAndEndsWithNul()
    {
        (_, string output, _) = Run("-0", "one");

        Assert.AreEqual($"./a{Separator}one.cs\0", output);
    }

    [TestMethod]
    public void Run_WithAbsolutePath_PrintsFullPaths()
    {
        (_, string output, _) = Run("-a", "two");

        Assert.AreEqual(Path.Join(root, "a", "b", "two.cs") + "\n", output);
    }

    [TestMethod]
    public void Run_HonoursIgnoreFilesUnlessNoIgnore()
    {
        File.WriteAllText(Path.Join(root, ".fdignore"), "one.cs\n");

        Assert.AreEqual($"a{Separator}b{Separator}two.cs\n", Run("-e", "cs").Output);
        Assert.AreEqual($"a{Separator}b{Separator}two.cs\na{Separator}one.cs\n", Run("-I", "-e", "cs").Output);
    }

    [TestMethod]
    public void Run_WithAMissingSearchPath_ReportsItAndSearchesTheOthers()
    {
        (int exitCode, string output, string error) = Run("one", "nosuch", "a");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual($"a{Separator}one.cs\n", output);
        Assert.AreEqual("[fd error]: Search path \"nosuch\" is not a directory.\n", error);
    }

    [TestMethod]
    public void Run_WithNoValidSearchPath_ExitsOne()
    {
        (int exitCode, string output, string error) = Run("one", "nosuch");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("[fd error]: Search path \"nosuch\" is not a directory.\n[fd error]: No valid search paths given.\n", error);
    }

    [TestMethod]
    public void Run_WithAnInvalidRegex_ExitsOneWithAnFdError()
    {
        (int exitCode, string output, string error) = Run("(");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.IsTrue(error.StartsWith("[fd error]: ", StringComparison.Ordinal), error);
    }

    [TestMethod]
    public void Run_WithAnUnknownOption_ReportsTheParsersErrorAndExitCode()
    {
        (int exitCode, _, string error) = Run("--no-such-option");

        Assert.AreEqual(2, exitCode);
        StringAssert.Contains(error, "--no-such-option");
    }

    [TestMethod]
    public void Run_OnTheRealDisk_ReadsTheProcessWorkingDirectory()
    {
        using StringWriter error = new();
        SnipInvocation invocation = new(["zzz", "snip-no-such-directory-" + Guid.NewGuid().ToString("N")], TextReader.Null, TextWriter.Null, error, CancellationToken.None);

        int exitCode = new FdCommand().Run(invocation);

        Assert.AreEqual(1, exitCode);
        StringAssert.Contains(error.ToString(), "No valid search paths given.");
    }

    [TestMethod]
    public void Run_WithNullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FdCommand().Run(null!));
    }

    [TestMethod]
    public void ToEntryTypes_MapsEveryFdFileTypeToTheFlagOfTheSameName()
    {
        EntryTypes all = FdFilterBuilder.ToEntryTypes(Enum.GetValues<FdFileType>());

        Assert.AreEqual(Enum.GetValues<EntryTypes>().Aggregate(EntryTypes.None, (sum, type) => sum | type), all);
    }

    [TestMethod]
    public void Describe_ReadsExecuteBitsOnlyWhereFilesCarryThem()
    {
        WalkEntry file = new("x", Path.Join(root, "top.txt"), "x", 1, FileAttributes.Normal, false, false);

        Assert.IsTrue(new FdEntryInspector(true, _ => UnixFileMode.UserExecute).Describe(file, true).IsExecutable);
        Assert.IsFalse(new FdEntryInspector(true, _ => UnixFileMode.UserRead).Describe(file, true).IsExecutable);
        Assert.IsFalse(new FdEntryInspector(false, _ => UnixFileMode.UserExecute).Describe(file, true).IsExecutable);
        Assert.IsFalse(new FdEntryInspector(true, _ => UnixFileMode.UserExecute).Describe(file, false).IsExecutable);
    }

    [TestMethod]
    public void Describe_TellsLinksDirectoriesAndFilesApart()
    {
        FdEntryInspector inspector = new(true, _ => UnixFileMode.UserExecute);
        WalkEntry link = new("l", Path.Join(root, "l"), "l", 1, FileAttributes.ReparsePoint, false, true);
        WalkEntry directory = new("a", Path.Join(root, "a"), "a", 1, FileAttributes.Directory, true, false);

        Assert.AreEqual(EntryKind.Symlink, inspector.Describe(link, true).Kind);
        Assert.IsFalse(inspector.Describe(link, true).IsExecutable);
        Assert.AreEqual(EntryKind.Directory, inspector.Describe(directory, true).Kind);
        Assert.IsFalse(inspector.Describe(directory, true).IsEmpty);
    }

    [TestMethod]
    public void IsEmpty_IsFalseForOtherKindsAndUnreadablePaths()
    {
        Assert.IsFalse(FdEntryInspector.IsEmpty(Path.Join(root, "top.txt"), EntryKind.Symlink));
        Assert.IsFalse(FdEntryInspector.IsEmpty(Path.Join(root, "missing"), EntryKind.File));
        Assert.IsTrue(FdEntryInspector.IsEmpty(Path.Join(root, "top.txt"), EntryKind.File));
    }

    [TestMethod]
    public void ReadUnixMode_ReadsAFilesPermissionBits()
    {
        UnixFileMode mode = FdEntryInspector.ReadUnixMode(Path.Join(root, "top.txt"));

        Assert.IsTrue(OperatingSystem.IsWindows() || mode.HasFlag(UnixFileMode.UserRead), mode.ToString());
    }

    [TestMethod]
    public void Visitor_ReportsAWalkProblemAndDropsAnIgnoreFileProblem()
    {
        List<WalkEntry> reported = [];
        List<WalkProblem> problems = [];
        FdResultVisitor visitor = new(
            new EntryFilter(), FdEntryInspector.ForCurrentPlatform, new(false, false, false, false, root), 1, (entry, _) => reported.Add(entry), problems.Add);
        WalkProblem problem = new("p", 1, WalkProblemKind.Unreadable, new IOException(), null);

        visitor.VisitProblem(problem);
        visitor.VisitIgnoreFileError(new IgnoreFileError("p", null, null, new IOException()));

        Assert.IsEmpty(reported);
        CollectionAssert.AreEqual(new[] { problem }, problems);
    }

    [TestMethod]
    public void Run_WithChangedWithin_KeepsOnlyEntriesModifiedSinceThen()
    {
        SetModificationTimes();

        (int exitCode, string output, string error) = Run("--changed-within", "1d");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual($"a{Separator}one.cs\n", output);
    }

    [TestMethod]
    public void Run_WithChangedBeforeAlias_KeepsOnlyEntriesModifiedBeforeThen()
    {
        SetModificationTimes();

        (int exitCode, string output, string error) = Run("--older", "2021-01-01", "-e", "txt");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("top.txt\n", output);
    }

    [TestMethod]
    public void Run_WithTwoChangedWithin_UsesTheLastAndIgnoresAnInvalidEarlierOne()
    {
        SetModificationTimes();

        (int exitCode, string output, string error) = Run("--changed-within", "nonsense", "--newer", "@1717113600", "-e", "cs");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual($"a{Separator}one.cs\n", output);
    }

    [TestMethod]
    public void Run_WithInvalidTimeValue_FailsAsFdDoesBeforeReadingThePattern()
    {
        (int exitCode, string output, string error) = Run("--changed-within", "1s", "--change-older-than", "x", "(");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("[fd error]: 'x' is not a valid date or duration. See 'fd --help'.\n", error);
    }

    [TestMethod]
    public void Run_WithBothTimeValuesInvalid_ReportsChangedWithinFirst()
    {
        (int exitCode, _, string error) = Run("--changed-before", "x", "--changed-within", "y");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("[fd error]: 'y' is not a valid date or duration. See 'fd --help'.\n", error);
    }

    [TestMethod]
    public void Run_WithInvalidTimeValueAndNoValidSearchPath_ReportsTheSearchPathsFirst()
    {
        (int exitCode, _, string error) = Run("--changed-within", "nonsense", "x", "snip-no-such-directory");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("[fd error]: Search path \"snip-no-such-directory\" is not a directory.\n[fd error]: No valid search paths given.\n", error);
    }

    [TestMethod]
    public void Describe_ReadsTheLastWriteTimeOnlyWhenAsked()
    {
        DateTimeOffset written = new(2022, 3, 4, 5, 6, 7, TimeSpan.Zero);
        File.SetLastWriteTimeUtc(Path.Join(root, "top.txt"), written.UtcDateTime);
        WalkEntry file = new("top.txt", Path.Join(root, "top.txt"), "top.txt", 1, FileAttributes.Normal, false, false);

        Assert.AreEqual(written, FdEntryInspector.ForCurrentPlatform.Describe(file, false, true).LastWriteTime);
        Assert.AreEqual(default, FdEntryInspector.ForCurrentPlatform.Describe(file, false).LastWriteTime);
    }

    private void SetModificationTimes()
    {
        DateTime old = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (string file in new[] { Path.Join("a", "b", "two.cs"), Path.Join(".h", "h.cs"), "top.txt" })
        {
            File.SetLastWriteTimeUtc(Path.Join(root, file), old);
        }

        foreach (string directory in new[] { Path.Join("a", "b"), "a", ".h" })
        {
            Directory.SetLastWriteTimeUtc(Path.Join(root, directory), old);
        }

        File.SetLastWriteTimeUtc(Path.Join(root, "a", "one.cs"), Now.UtcDateTime.AddHours(-12));
    }

    [TestMethod]
    public void Run_ColorAlwaysWithoutLsColors_PrintsAFileInFdsDefaultColour()
    {
        (int exitCode, string output, _) = RunWithEnvironment(null, false, "--color", "always", "top");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\e[38;5;185mtop.txt\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorAlwaysWithoutLsColors_PrintsADirectoryAndItsSeparatorInFdsDefaultColour()
    {
        (_, string output, _) = RunWithEnvironment(null, false, "--color", "always", "^a$");

        Assert.AreEqual($"\e[38;5;81ma\e[0m\e[38;5;81m{Separator}\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorAlwaysWithLsColors_PrintsAFileInItsExtensionsColour()
    {
        (_, string output, _) = RunWithEnvironment(new() { ["LS_COLORS"] = "di=01;34:*.txt=31:fi=32" }, false, "--color", "always", "top");

        Assert.AreEqual("\e[31mtop.txt\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorAlwaysWithLsColors_PrintsADirectoryInTheDiColour()
    {
        (_, string output, _) = RunWithEnvironment(new() { ["LS_COLORS"] = "di=01;34:*.txt=31:fi=32" }, false, "--color", "always", "^a$");

        Assert.AreEqual($"\e[1;34ma\e[0m\e[1;34m{Separator}\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorAlwaysWithNoColorSet_StillColours()
    {
        (_, string output, _) = RunWithEnvironment(new() { ["NO_COLOR"] = "1" }, false, "--color", "always", "top");

        Assert.AreEqual("\e[38;5;185mtop.txt\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorNeverOnATerminal_PrintsNoEscapeBytes()
    {
        (_, string output, _) = RunWithEnvironment(null, true, "--color", "never", "top");

        Assert.AreEqual("top.txt\n", output);
    }

    [TestMethod]
    public void Run_ColorAutoWithRedirectedOutput_PrintsNoEscapeBytes()
    {
        (_, string output, _) = RunWithEnvironment(null, false, "--color", "auto", "^a$");

        Assert.AreEqual($"a{Separator}\n", output);
    }

    [TestMethod]
    public void Run_ColorAutoOnATerminal_Colours()
    {
        (_, string output, _) = RunWithEnvironment(null, true, "top");

        Assert.AreEqual("\e[38;5;185mtop.txt\e[0m\n", output);
    }

    [TestMethod]
    public void Run_ColorAutoOnATerminalWithNoColorSet_PrintsNoEscapeBytes()
    {
        (_, string output, _) = RunWithEnvironment(new() { ["NO_COLOR"] = "1" }, true, "top");

        Assert.AreEqual("top.txt\n", output);
    }

    [TestMethod]
    public void Run_ColorAutoOnATerminalWithNoColorEmpty_Colours()
    {
        (_, string output, _) = RunWithEnvironment(new() { ["NO_COLOR"] = string.Empty }, true, "top");

        Assert.AreEqual("\e[38;5;185mtop.txt\e[0m\n", output);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_ColorAlwaysOnUnix_PrintsAnExecutableInTheExColour()
    {
        string executable = Path.Join(root, "run");
        File.WriteAllText(executable, "x");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        (_, string output, _) = RunWithEnvironment(new() { ["LS_COLORS"] = "ex=01;32" }, false, "--color", "always", "^run$");

        Assert.AreEqual("\e[1;32mrun\e[0m\n", output);
    }

    private (int ExitCode, string Output, string Error) RunWithEnvironment(Dictionary<string, string>? environment, bool outputIsTerminal, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        Dictionary<string, string> variables = environment ?? [];
        FdSearch search = new(
            new DiskWalkFileSystem(listsAsRust: true),
            new DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            new FixedClock(Now),
            name => variables.GetValueOrDefault(name),
            () => outputIsTerminal,
            FdSearch.LaunchProcesses);
        FdCommand command = new(search, () => root);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    private (int ExitCode, string Output, string Error) Run(params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdCommand command = new(new FdSearch(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, new FixedClock(Now)), () => root);
        int exitCode = command.Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    [TestMethod]
    [DataRow(".")]
    [DataRow("-j1 .")]
    public void Run_ReaderOfTheOutputIsGone_ExitsOneAndSaysNothing(string arguments)
    {
        using OutputWithoutReader output = new();
        using StringWriter error = new();
        FdCommand command = new(new FdSearch(new DiskWalkFileSystem(listsAsRust: true), new DiskIgnoreFileSystem(), NoGlobalIgnoreFiles.Create(), FdEntryInspector.ForCurrentPlatform, new FixedClock(Now)), () => root);

        int exitCode = command.Run(new SnipInvocation(arguments.Split(' '), TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    /// <summary>Standard output once the program reading it has gone.</summary>
    private sealed class OutputWithoutReader : StringWriter
    {
        public override void Write(char value) => throw new OutputReaderGoneException();

        public override void Write(string? value) => throw new OutputReaderGoneException();
    }
}
