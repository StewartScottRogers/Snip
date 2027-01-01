using Snip.Command.Abstractions;
using Snip.Fzf.Process.Running;
using Snip.Fzf.Source.Walking;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Platform;
using Snip.Walk;

namespace Snip.Fzf;

/// <summary>A machine for the finder: a scripted terminal or none, scripted commands, a stopped clock and a directory of the test's own.</summary>
internal sealed class ScriptedFinderSystem
{
    public ScriptedTerminal Terminal { get; } = new(new TerminalSize(40, 10));

    /// <summary>Gets a value indicating whether there is a terminal.</summary>
    public bool HasTerminal { get; init; } = true;

    /// <summary>Gets a value indicating whether standard input is that terminal.</summary>
    public bool InputIsTerminal { get; init; }

    public bool IsWindows { get; init; }

    public Dictionary<string, string> Variables { get; } = [];

    public ScriptedProcessRunner Commands { get; } = new();

    /// <summary>Gets the directory the walker lists.</summary>
    public string Directory { get; init; } = Path.GetTempPath();

    /// <summary>Gets how often the terminal was opened.</summary>
    public int Openings { get; private set; }

    /// <summary>Gets the clock; stopped unless the test gives one that moves.</summary>
    public TimeProvider Clock { get; init; } = new StoppedClock();

    /// <summary>Gets the devices the openings asked for.</summary>
    public List<string> TtyDevices { get; } = [];

    public FzfFinderSystem ToSystem() => new(
        (_, ttyDevice) => Open(ttyDevice),
        () => TerminalColourDepth.Extended256,
        _ => InputIsTerminal,
        name => Variables.GetValueOrDefault(name),
        IsWindows,
        Commands,
        Clock,
        () => new FzfWalkerSystem(new DiskWalkFileSystem(), Directory));

    /// <summary>Runs <c>snip fuzzy</c> on this machine.</summary>
    public (int ExitCode, string Output, string Error) Run(string input, params string[] arguments) => Run(input, CancellationToken.None, arguments);

    public (int ExitCode, string Output, string Error) Run(string input, CancellationToken cancellation, params string[] arguments)
    {
        FzfCommand command = new(_ => null, path => throw new AssertFailedException(path), ToSystem());
        using StringReader reader = new(input);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = command.Run(new SnipInvocation(arguments, reader, output, error, cancellation));
        return (exitCode, output.ToString(), error.ToString());
    }

    private FzfTerminalOpening Open(string ttyDevice)
    {
        TtyDevices.Add(ttyDevice);
        Openings++;

        // The clock never ends the wait for the startup queries' answers, so they are there from the start.
        Terminal.Enqueue(new FzfCursorPositionEvent(0, 0), new FzfCursorPositionEvent(0, 0));
        return HasTerminal ? new FzfTerminalOpened(Terminal) : new FzfTerminalUnavailable("No terminal.");
    }
}
