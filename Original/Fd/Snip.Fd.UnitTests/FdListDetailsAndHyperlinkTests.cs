using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Fd.Options;
using Snip.Ignore;
using Snip.ProgramStart;
using Snip.SideEffects;
using Snip.Walk;

namespace Snip.Fd;

[TestClass]
public sealed class FdListDetailsAndHyperlinkTests
{
    private const string MissingLs = "[fd error]: 'fd --list-details' is not supported on Windows unless GNU 'ls' is installed.\n";

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-list-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Join(root, "a b.txt"), "a");
    }

    [TestCleanup]
    public void DeleteTree()
    {
        File.Delete(Path.Join(root, "a b.txt"));
        Directory.Delete(root);
    }

    [TestMethod]
    public async Task Run_WithListDetails_RunsLsOnceWithTheResultsAndPrintsNothing()
    {
        RecordingLauncher launcher = new();

        (int exitCode, string output, string error) = await RunAsync(launcher.Create, Programs(found: true), "-l");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual(string.Empty, output);
        // Without gls, macOS' own ls is run, which takes no --color.
        string listing = OperatingSystem.IsMacOS() ? "ls -l -h -d" : "ls -l -h -d --color=never";
        Assert.AreEqual(listing + " ./a b.txt", launcher.CommandLines.Single());
    }

    [TestMethod]
    public async Task Run_WithListDetailsWhereProgramsAreRefused_StartsNothing()
    {
        using SideEffectRefusalScope refusal = SideEffectGate.StartRefusing();
        using StringWriter output = new();
        using StringWriter error = new();

        await Assert.ThrowsExactlyAsync<SideEffectRefusedException>(() =>
            Search(FdSearch.LaunchProcesses, Programs(found: true)).RunAsync(Parse("-l"), root, new SnipInvocation([], TextReader.Null, output, error, CancellationToken.None)));

        Assert.AreEqual(string.Empty, output.ToString());
        Assert.AreEqual(1, Directory.GetFileSystemEntries(root).Length);
    }

    [TestMethod]
    [DataRow("-l")]
    [DataRow("-l (")]
    public async Task Run_WithListDetailsAndNoLsOnWindows_SaysSoBeforeItReadsThePattern(string commandLine)
    {
        RecordingLauncher launcher = new();

        (int exitCode, string output, string error) = await RunAsync(launcher.Create, Programs(found: false), commandLine.Split(' '));

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(MissingLs, error);
        Assert.IsEmpty(launcher.CommandLines);
    }

    [TestMethod]
    public async Task Run_WithListDetailsAndABadTime_ReportsTheTime()
    {
        (_, _, string error) = await RunAsync(new RecordingLauncher().Create, Programs(found: false), "-l", "--changed-within", "zz");

        Assert.AreEqual("[fd error]: 'zz' is not a valid date or duration. See 'fd --help'.\n", error);
    }

    [TestMethod]
    [DataRow("--hyperlink=always", true)]
    [DataRow("--hyperlink --color=always", true)]
    [DataRow("--hyperlink", false)]
    [DataRow("--hyperlink=never --color=always", false)]
    public async Task Run_WithHyperlink_LinksAsAsked(string options, bool isLinked)
    {
        (int exitCode, string output, _) = await RunAsync(new RecordingLauncher().Create, Programs(found: true), options.Split(' '));

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(isLinked, output.StartsWith("\u001b]8;;file://box", StringComparison.Ordinal), output);
        Assert.AreEqual(isLinked, output.EndsWith("\u001b]8;;\u001b\\\n", StringComparison.Ordinal), output);
        Assert.AreEqual(isLinked, output.Contains("a%20b.txt\u001b\\", StringComparison.Ordinal), output);
    }

    [TestMethod]
    public async Task Run_WithListDetailsAndNoLsElsewhere_SaysItWasNotFound()
    {
        RecordingLauncher launcher = new();

        (int exitCode, _, string error) = await RunAsync(launcher.Create, Programs(found: false, isWindows: false), "-l");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("[fd error]: Command not found: \"ls\"\n", error);
        Assert.IsEmpty(launcher.CommandLines);
    }

    private static ProgramFileSystem Programs(bool found) => Programs(found, !found || OperatingSystem.IsWindows());

    private static ProgramFileSystem Programs(bool found, bool isWindows)
    {
        string ls = isWindows ? @"C:\tools\ls.exe" : "/tools/ls";
        return new ProgramFileSystem(
            isWindows,
            _ => isWindows ? @"C:\tools" : "/tools",
            () => isWindows ? @"C:\work" : "/work",
            isWindows ? @"C:\snip" : "/snip",
            @"C:\Windows",
            path => found && path == ls ? ProgramFileKind.Executable : ProgramFileKind.Missing);
    }

    private static FdSearch Search(Func<Stream?, Stream?, bool, string?, IFdCommandLauncher> createLauncher, ProgramFileSystem programs) => new(
        new DiskWalkFileSystem(listsAsRust: true),
        new DiskIgnoreFileSystem(),
        NoGlobalIgnoreFiles.Create(),
        FdEntryInspector.ForCurrentPlatform,
        TimeProvider.System,
        _ => null,
        () => false,
        createLauncher,
        programs: programs,
        readHostName: () => "box");

    private static FdOptions Parse(params string[] arguments) => FdCommandLineParser.Parse(arguments, "fd").Options!;

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(
        Func<Stream?, Stream?, bool, string?, IFdCommandLauncher> createLauncher, ProgramFileSystem programs, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new([], TextReader.Null, output, error, CancellationToken.None);
        int exitCode = await Search(createLauncher, programs).RunAsync(Parse(arguments), root, invocation);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class RecordingLauncher : IFdCommandLauncher
    {
        private readonly List<string> launched = [];

        public IReadOnlyList<string> CommandLines => launched;

        public IFdCommandLauncher Create(Stream? output, Stream? error, bool writeEachCommandWhole, string? childDirectory) => this;

        public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken)
        {
            launched.Add(string.Join(' ', commandLine));
            return Task.FromResult(FdCommandOutcome.Exited(0));
        }
    }
}
