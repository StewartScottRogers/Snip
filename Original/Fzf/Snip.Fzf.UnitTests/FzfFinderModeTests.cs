using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Options;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.Walk;

namespace Snip.Fzf;

/// <summary><c>snip fuzzy</c> without <c>-f</c>: what it reads, and how it ends, on a scripted terminal and a clock that stands still.</summary>
[TestClass]
public sealed class FzfFinderModeTests
{
    private static readonly FzfKeyEvent Enter = new(FzfKey.Enter, FzfKeyModifiers.None, null, []);
    private static readonly FzfKeyEvent Escape = new(FzfKey.Escape, FzfKeyModifiers.None, null, []);

    private readonly ScriptedTerminal terminal = new(new TerminalSize(40, 10));
    private readonly ScriptedProcessRunner processes = new();
    private readonly Dictionary<string, string> environment = [];
    private readonly MemoryStream output = new();
    private readonly List<TemporaryDirectory> directories = [];
    private FzfTerminalOpening opening;
    private bool isInputTerminal;
    private bool isWindows;
    private bool mayUseTerminal = true;
    private int terminalsOpened;
    private int walks;

    public FzfFinderModeTests() => opening = new FzfTerminalOpened(terminal);

    [TestMethod]
    public void Input_NotATerminal_IsRead()
    {
        environment["FZF_DEFAULT_COMMAND"] = "list";

        (int exitCode, string error) = Run("--select-1", "--query=beta");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("beta\n", Printed());
        Assert.IsEmpty(processes.Requests);
        Assert.AreEqual(0, walks);
    }

    [TestMethod]
    [DataRow(false, "/bin/bash", "/bin/bash", "-c|list")]
    [DataRow(true, null, "cmd", "")]
    public void InputATerminal_WithADefaultCommand_ReadsWhatItPrints(bool onWindows, string? shell, string program, string arguments)
    {
        isInputTerminal = true;
        isWindows = onWindows;
        environment["FZF_DEFAULT_COMMAND"] = "list";
        if (shell is not null)
        {
            environment["SHELL"] = shell;
        }

        processes.Respond(FzfProcessResult.Exited(0, "from the command\n"));

        (int exitCode, string error) = Run("--select-1");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("from the command\n", Printed());
        FzfProcessRequest request = processes.Requests.Single();
        Assert.Contains(program, request.CommandLine.Program);
        Assert.AreEqual(arguments, string.Join('|', request.CommandLine.Arguments));
        Assert.AreEqual(0, walks);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public void InputATerminal_WithoutADefaultCommand_ListsFiles(string? defaultCommand)
    {
        isInputTerminal = true;
        if (defaultCommand is not null)
        {
            environment["FZF_DEFAULT_COMMAND"] = defaultCommand;
        }

        (int exitCode, string error) = Run("--select-1", "--query=second");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("second/x\n", Printed());
        Assert.AreEqual(1, walks);
        Assert.IsEmpty(processes.Requests);
    }

    // Measured with fzf 0.76.0: files are ranked by the path scheme, unless the user chose a scheme or a tiebreak.
    [TestMethod]
    [DataRow(true, "", "zz/main\n")]
    [DataRow(true, "--tiebreak=length", "main/x\n")]
    [DataRow(true, "--scheme=default", "main/x\n")]
    [DataRow(false, "", "main/x\n")]
    public void Files_AreRankedByThePathScheme(bool inputIsTerminal, string option, string expected)
    {
        isInputTerminal = inputIsTerminal;
        environment["FZF_DEFAULT_COMMAND"] = "list";
        processes.Respond(FzfProcessResult.Exited(0, "main/x\nzz/main\n"));
        terminal.Enqueue(Enter);

        (int exitCode, string error) = Run("main/x\nzz/main\n", ["--sync", "--query=main", .. option.Split(' ', StringSplitOptions.RemoveEmptyEntries)]);

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual(expected, Printed());
    }

    [TestMethod]
    public void Files_FromAReloadOfStart_AreNotRankedAsPaths()
    {
        isInputTerminal = true;
        processes.Respond(FzfProcessResult.Exited(0, "main/x\nzz/main\n"));
        terminal.Enqueue(Enter);

        (int exitCode, string error) = Run("--sync", "--query=main", "--bind=start:reload(list)");

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("main/x\n", Printed());
    }

    [TestMethod]
    [DataRow("alpha", "alpha\n", 0)]
    [DataRow("nothing", "", 1)]
    public void Enter_ExitsAsFzf(string query, string expected, int expectedExitCode)
    {
        terminal.Enqueue(Enter);

        (int exitCode, string error) = Run("--sync", "--query=" + query);

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expected, Printed());
        Assert.AreEqual(string.Empty, error);
        Assert.IsFalse(terminal.IsRawMode);
    }

    [TestMethod]
    public void Escape_Exits130AndPrintsNothing()
    {
        terminal.Enqueue(Escape);

        (int exitCode, string error) = Run();

        Assert.AreEqual(130, exitCode);
        Assert.AreEqual(string.Empty, Printed());
        Assert.AreEqual(string.Empty, error);
        Assert.IsFalse(terminal.IsRawMode);
    }

    [TestMethod]
    [DataRow("--listen")]
    [DataRow("--listen=6266")]
    [DataRow("--listen-unsafe")]
    [DataRow("--no-listen --listen")]
    public void Listen_IsRefused(string options)
    {
        (int exitCode, string error) = Run(options.Split(' '));

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("--listen is not supported: snip never opens a network port\n", error);
        Assert.AreEqual(0, terminalsOpened);
    }

    [TestMethod]
    public void NoListen_AfterListen_Runs()
    {
        terminal.Enqueue(Escape);

        Assert.AreEqual(130, Run("--listen", "--no-listen").ExitCode);
    }

    // Measured with fzf 0.76.0 on Linux under setsid and on Windows in a process without a console, 2026-12-22.
    [TestMethod]
    [DataRow(false, "inappropriate ioctl for device\n")]
    [DataRow(true, "The handle is invalid.\n")]
    public void NoTerminal_IsFzfsErrorOnceTheFinderHasToShow(bool onWindows, string expected)
    {
        opening = new FzfTerminalUnavailable("no /dev/tty here");
        isWindows = onWindows;

        (int exitCode, string error) = Run();

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(expected, error);
        Assert.AreEqual(string.Empty, Printed());
    }

    [TestMethod]
    [DataRow("--select-1", "alpha", "alpha\n", 0)]
    [DataRow("--exit-0", "nothing", "", 1)]
    public void NoTerminal_StillSettlesWithoutShowing(string option, string query, string expected, int expectedExitCode)
    {
        opening = new FzfTerminalUnavailable("no /dev/tty here");

        (int exitCode, string error) = Run(option, "--query=" + query);

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expected, Printed());
        Assert.AreEqual(string.Empty, error);
    }

    // The .NET API and the MCP server: nothing is opened, read or run, whatever the options ask for.
    [TestMethod]
    [DataRow("--select-1")]
    [DataRow("--preview=touch x")]
    [DataRow("--bind=start:reload(touch x)")]
    [DataRow("--bind=start:become(touch x)")]
    public void AHostThatLendsNoTerminal_IsAnsweredAsWithoutOne(string option)
    {
        mayUseTerminal = false;
        isInputTerminal = true;
        environment["FZF_DEFAULT_COMMAND"] = "list";

        (int exitCode, string error) = Run(option);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual("inappropriate ioctl for device\n", error);
        Assert.AreEqual(0, terminalsOpened);
        Assert.AreEqual(0, walks);
        Assert.IsEmpty(processes.Requests);
    }

    [TestMethod]
    public void AnUnusableHistoryFile_IsAnErrorBeforeTheFinderShows()
    {
        using TemporaryDirectory directory = new();

        (int exitCode, string error) = Run("--history=" + Path.Combine(directory.Path, "none", "history"));

        Assert.AreEqual(2, exitCode);
        StringAssert.StartsWith(error, "invalid history file: ");
        StringAssert.EndsWith(error, "\n");
        Assert.IsEmpty(terminal.Writes);
    }

    [TestMethod]
    public async Task TheStandInForNoTerminal_FailsWhateverIsAskedOfIt()
    {
        FzfMissingTerminal missing = new("none");

        await Assert.ThrowsExactlyAsync<IOException>(async () => await missing.ReadEventAsync(CancellationToken.None));
        await Assert.ThrowsExactlyAsync<IOException>(async () => await missing.WriteAsync(default, CancellationToken.None));
    }

    private string Printed() => Encoding.UTF8.GetString(output.ToArray());

    private (int ExitCode, string Error) Run(params string[] arguments) => Run("alpha\nbeta\n", arguments);

    private (int ExitCode, string Error) Run(string input, string[] arguments)
    {
        FzfFinderHost host = new()
        {
            OpenTerminal = () =>
            {
                terminalsOpened++;
                return opening;
            },
            IsInputTerminal = () => isInputTerminal,
            OpenInput = () => new MemoryStream(Encoding.UTF8.GetBytes(input)),
            OpenOutput = () => output,
            OpenError = () => new MemoryStream(),
            ReadEnvironmentVariable = name => environment.GetValueOrDefault(name),
            IsWindows = isWindows,
            ProcessRunner = processes,
            OpenWalkerSystem = Walk,
            TimeProvider = new StoppedClock(),
        };
        FzfCommand command = new(_ => null, path => throw new AssertFailedException(path), host);
        using StringReader unread = new("not read");
        using StringWriter unwritten = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments, unread, unwritten, error, CancellationToken.None) { MayUseTerminal = mayUseTerminal });
        Assert.AreEqual(string.Empty, unwritten.ToString());
        return (exitCode, error.ToString());
    }

    private FzfWalkerSystem Walk()
    {
        walks++;
        TemporaryDirectory directory = new();
        directories.Add(directory);
        foreach (string name in (string[])["first", "second"])
        {
            Directory.CreateDirectory(Path.Combine(directory.Path, name));
            File.WriteAllText(Path.Combine(directory.Path, name, "x"), string.Empty);
        }

        return new FzfWalkerSystem(new DiskWalkFileSystem(), directory.Path) { UsesForwardSlashes = true };
    }

    [TestCleanup]
    public void DeleteDirectories() => directories.ForEach(directory => directory.Dispose());

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("snip-fzf-").FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    /// <summary>A clock on which no time passes and no timer fires.</summary>
    private sealed class StoppedClock : TimeProvider
    {
        public override long GetTimestamp() => 0;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) => new Timer();

        private sealed class Timer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;

            public void Dispose()
            {
            }

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
