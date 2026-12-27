using Snip.Command.Abstractions;
using Snip.Fd.Exec;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>Which of a command's streams are this process's own, so that it sees a terminal where fd's does (ADR-0506).</summary>
[TestClass]
public sealed class FdExecHandoverTests
{
    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Path.Join(Path.GetTempPath(), "snip-fd-handover-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Join(root, "a.txt"), "a");
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("-j1", "-x", true, true)]
    [DataRow("-j1", "-X", true, true)]
    [DataRow("-j4", "-X", true, true)]
    [DataRow("-j4", "-x", false, false)]
    public void Run_WhereBothWritersAreTheProcesssOwn_GivesTheCommandTheProcesssStreamsUnlessWrittenWhole(string threads, string option, bool output, bool error)
    {
        (bool Output, bool Error) given = Run(_ => true, threads, "-e", "txt", option, "echo");

        Assert.AreEqual((output, error), given);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Run_WhereOneWriterIsTheProcesssOwn_GivesTheCommandThatStreamAlone(bool isStandardOutput)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        TextWriter own = isStandardOutput ? output : error;

        (bool Output, bool Error) given = Run(writer => ReferenceEquals(writer, own), output, error, "-j1", "-e", "txt", "-x", "echo");

        Assert.AreEqual((isStandardOutput, !isStandardOutput), given);
    }

    [TestMethod]
    public void Run_WithACallersOwnWriters_GivesTheCommandNeitherOfTheProcesssStreams()
    {
        (bool Output, bool Error) given = Run(null, "-j1", "-e", "txt", "-X", "echo");

        Assert.AreEqual((false, false), given);
    }

    private (bool Output, bool Error) Run(Func<TextWriter, bool>? tryHandToProgram, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        return Run(tryHandToProgram, output, error, arguments);
    }

    private (bool Output, bool Error) Run(Func<TextWriter, bool>? tryHandToProgram, TextWriter output, TextWriter error, params string[] arguments)
    {
        Launcher launcher = new();
        FdSearch search = new(
            new DiskWalkFileSystem(listsAsRust: true),
            new DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            TimeProvider.System,
            _ => null,
            () => false,
            launcher.Create,
            tryHandToProgram: tryHandToProgram);
        _ = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));
        return launcher.Given;
    }

    private sealed class Launcher : IFdCommandLauncher
    {
        public (bool Output, bool Error) Given { get; private set; }

        public IFdCommandLauncher Create(Stream? output, Stream? error, bool writeEachCommandWhole, string? childDirectory)
        {
            Given = (output is null, error is null);
            return this;
        }

        public Task<FdCommandOutcome> LaunchAsync(IReadOnlyList<string> commandLine, CancellationToken cancellationToken) =>
            Task.FromResult(FdCommandOutcome.Exited(0));
    }
}
