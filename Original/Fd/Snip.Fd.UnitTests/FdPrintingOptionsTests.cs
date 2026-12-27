using System.Collections.Concurrent;
using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with <c>--format</c>, <c>--path-separator</c> and <c>--strip-cwd-prefix</c>, alone and beside <c>-0</c>, <c>-a</c>,
/// <c>--color always</c>, <c>-x</c> and <c>-X</c>. What it prints was measured on fd 10.5.2; <c>|</c> stands for the platform's separator.
/// </summary>
[TestClass]
public sealed class FdPrintingOptionsTests
{
    private const string EveryPlaceholder = "{} {/} {//} {.} {/.}";

    private readonly ConcurrentQueue<string> launched = new();
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-printing-").FullName;
        Directory.CreateDirectory(Path.Join(root, "sub", "deep"));
        File.WriteAllText(Path.Join(root, "sub", "b.rs"), "x");
        File.WriteAllText(Path.Join(root, "-dash.txt"), "x");
        File.WriteAllText(Path.Join(root, "n{}m{.}.txt"), "x");

        // macOS reaches its temporary directory through a link, which -a resolves.
        root = OperatingSystem.IsWindows() ? root : FdPathFiles.RealUnixPath(root)!;
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("sub sub . sub sub\nsub|b.rs b.rs sub sub|b b\n", new[] { "--format", EveryPlaceholder, "b" })]
    [DataRow("./sub sub . sub sub\0./sub|b.rs b.rs ./sub sub|b b\0", new[] { "--format", EveryPlaceholder, "b", "-0" })]
    [DataRow("sub|b.rs b.rs sub sub|b b\n", new[] { "--format", EveryPlaceholder, "b", "sub" })]
    [DataRow("sub\nsub|b.rs\n", new[] { "--format", "{}", "b", "--color", "always" })]
    [DataRow("./-dash.txt -dash\n", new[] { "--format", "{} {.}", "dash" })]
    [DataRow("n{}m{.}.txt n{}m{.}\n", new[] { "--format", "{} {/.}", "^n" })]
    [DataRow("\n\n", new[] { "--format", "", "b" })]
    [DataRow("a\\n{}\na\\n{}\n", new[] { "--format", "a\\n{{}}", "b" })]
    public void Run_Format_PrintsEachResultThroughTheTemplate(string expected, string[] arguments) => AssertPrints(expected, arguments);

    [TestMethod]
    public void Run_FormatWithAbsolutePaths_PrintsThemWhole() =>
        AssertPrints($"{root}|sub|b.rs {root}|sub\n", "-a", "--format", "{} {//}", "^b");

    [TestMethod]
    [DataRow("sub+\nsub+b.rs\n", new[] { "--path-separator", "+", "b" })]
    [DataRow("sub\nsubb.rs\n", new[] { "--path-separator", "", "b" })]
    [DataRow("sub+b.rs sub sub+b\n", new[] { "--path-separator", "+", "^b", "--format", "{} {//} {.}" })]
    [DataRow(".+sub+b.rs .+sub sub+b\0", new[] { "--path-separator", "+", "^b", "-0", "--format", "{} {//} {.}" })]
    [DataRow("|/+\n", new[] { "--path-separator", "+", "deep", "--format", "|/+" })]
    [DataRow("sub+deep+..+b.rs\n", new[] { "--path-separator", "+", "^b", "sub/./deep//..", "--format", "{}" })]
    [DataRow("\e[38;5;81msub+\e[0m\e[38;5;48mb.rs\e[0m\n", new[] { "--path-separator", "+", "^b", "--color", "always" })]
    [DataRow("\e[38;5;81msub\e[0m\e[38;5;81m+\e[0m\n", new[] { "--path-separator", "+", "^sub", "--color", "always" })]
    public void Run_PathSeparator_IsWrittenInPlaceOfThePlatformsOwn(string expected, string[] arguments) => AssertPrints(expected, arguments);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_PathSeparatorOnWindows_LeavesASlashThatIsPrintedWithoutATemplate() =>
        AssertPrints("./sub+b.rs\0", "--path-separator", "+", "^b", "-0");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_PathSeparatorElsewhere_ReplacesEverySlashAndMayBeLong()
    {
        AssertPrints(".+sub+b.rs\0", "--path-separator", "+", "^b", "-0");
        AssertPrints("sub::b.rs\n", "--path-separator", "::", "^b");
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(new[] { "[" })]
    [DataRow(new[] { "b", "--changed-within", "zz" })]
    [DataRow(new[] { "b", "--format", "{}" })]
    [DataRow(new[] { "b", "-x", "echo" })]
    public void Run_LongPathSeparatorOnWindows_IsRefusedBeforeTheTimeAndThePattern(string[] arguments)
    {
        (int exitCode, string output, string error) = Run(null, ["--path-separator", "//", .. arguments]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(FdPathSeparator.DescribeRefusal("//", isWindows: true), error);
        Assert.IsEmpty(launched);
    }

    [TestMethod]
    public void Run_LongPathSeparatorAndNoSearchPath_ReportsThePath()
    {
        (int exitCode, _, string error) = Run(null, "b", "nodir", "--path-separator", "//");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("[fd error]: Search path \"nodir\" is not a directory.\n[fd error]: No valid search paths given.\n", error);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(null, "sub\\b.rs\n")]
    [DataRow("", "sub\\b.rs\n")]
    [DataRow("MINGW64", "sub/b.rs\n")]
    public void Run_MsystemOnWindows_PrintsSlashesWhenItIsNotEmpty(string? msystem, string expected)
    {
        Assert.AreEqual(expected, Run(msystem, "^b").Output);
        Assert.AreEqual(expected, Run(msystem, "^b", "--format", "{}").Output);
        Assert.AreEqual("sub\\b.rs\n", Run(msystem, "^b", "--path-separator", "\\").Output);
    }

    [TestMethod]
    [DataRow("sub|b.rs\0", new[] { "--strip-cwd-prefix", "^b", "-0" })]
    [DataRow("./-dash.txt\0", new[] { "--strip-cwd-prefix", "dash", "-0" })]
    [DataRow("./sub|b.rs\0", new[] { "--strip-cwd-prefix=auto", "^b", "-0" })]
    [DataRow("sub|b.rs\n", new[] { "--strip-cwd-prefix=auto", "^b" })]
    [DataRow("./sub|b.rs\n", new[] { "--strip-cwd-prefix=never", "^b" })]
    [DataRow("./sub|b.rs ./sub sub|b\n", new[] { "--strip-cwd-prefix=never", "^b", "--format", "{} {//} {.}" })]
    public void Run_StripCwdPrefix_SaysWhetherTheLeadingDotSlashGoes(string expected, string[] arguments) => AssertPrints(expected, arguments);

    [TestMethod]
    [DataRow("echo ./sub|b.rs", new[] { "^b", "-x", "echo" })]
    [DataRow("echo sub|b.rs", new[] { "--strip-cwd-prefix", "^b", "-x", "echo" })]
    [DataRow("echo sub|b.rs", new[] { "--strip-cwd-prefix", "^b", "-X", "echo" })]
    [DataRow("echo ./-dash.txt", new[] { "--strip-cwd-prefix", "dash", "-x", "echo" })]
    [DataRow("echo ./sub|b.rs", new[] { "--strip-cwd-prefix=never", "^b", "-X", "echo" })]
    [DataRow("echo .+sub+b.rs .+sub sub+b", new[] { "--path-separator", "+", "^b", "-x", "echo", "{}", "{//}", "{.}" })]
    [DataRow("echo .+sub+b.rs", new[] { "--path-separator", "+", "^b", "-X", "echo" })]
    [DataRow("echo ./sub|b.rs", new[] { "--format", "never read", "^b", "-x", "echo" })]
    [DataRow("echo ./sub|b.rs", new[] { "--format", "never read", "^b", "-X", "echo" })]
    [DataRow("echo ./n{}m{.}.txt n{}m{.}", new[] { "^n", "-x", "echo", "{}", "{.}" })]
    public void Run_BesideACommand_ChangesThePathsItGets(string expected, string[] arguments)
    {
        (int exitCode, string output, string error) = Run(null, arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        CollectionAssert.AreEqual(new[] { Native(expected) }, launched.ToArray());
    }

    [TestMethod]
    [DataRow("a value is required for '--format <fmt>' but none was supplied", new[] { "b", "--format" })]
    [DataRow("a value is required for '--path-separator <separator>' but none was supplied", new[] { "b", "--path-separator" })]
    [DataRow("a value is required for '--strip-cwd-prefix[=<when>]' but none was supplied\n  [possible values: auto, always, never]", new[] { "--strip-cwd-prefix=", "b" })]
    [DataRow("invalid value 'zz' for '--strip-cwd-prefix[=<when>]'\n  [possible values: auto, always, never]", new[] { "--strip-cwd-prefix=zz", "b" })]
    [DataRow("invalid value 'nev' for '--strip-cwd-prefix[=<when>]'\n  [possible values: auto, always, never]\n\n  tip: a similar value exists: 'never'", new[] { "--strip-cwd-prefix=nev", "b" })]
    [DataRow("the argument '--strip-cwd-prefix[=<when>]' cannot be used with '[path]...'\n\nUsage: PROGRAM --strip-cwd-prefix[=<when>] <pattern> [path]...", new[] { "--strip-cwd-prefix", "b", "sub" })]
    public void Run_InvalidValue_PrintsFdsErrorAndExitsTwo(string message, string[] arguments)
    {
        (int exitCode, string output, string error) = Run(null, arguments);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("error: " + message.Replace("PROGRAM", FdCommand.ProgramName, StringComparison.Ordinal) + "\n\nFor more information, try '--help'.\n", error);
    }

    [TestMethod]
    public void AiHelp_ListsTheThreeOptionsAsPorted()
    {
        string help = new FdCommand().AiHelp;

        Assert.Contains("- `--format <fmt>`:", help);
        Assert.Contains("- `--path-separator <separator>`:", help);
        Assert.Contains("- `--strip-cwd-prefix[=auto|always|never]`:", help);
    }

    private static string Native(string text) => text.StartsWith('|') ? text : text.Replace('|', Path.DirectorySeparatorChar);

    private void AssertPrints(string expected, params string[] arguments)
    {
        (int exitCode, string output, string error) = Run(null, arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(Native(expected), output);
        Assert.AreEqual(0, exitCode);
    }

    private (int ExitCode, string Output, string Error) Run(string? msystem, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            new DiskWalkFileSystem(listsAsRust: true),
            new DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            TimeProvider.System,
            name => name == "MSYSTEM" ? msystem : null,
            () => false,
            (_, _, _, _) => new RecordingLauncher(launched));
        int exitCode = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }

    /// <summary>Records each command line it is asked to run, its arguments joined by spaces, and answers that it succeeded.</summary>
    private sealed class RecordingLauncher(ConcurrentQueue<string> launched) : IFdCommandLauncher
    {
        public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
        {
            launched.Enqueue(string.Join(' ', commandLine));
            return Task.FromResult(FdCommandOutcome.Exited(0));
        }
    }
}
