namespace Snip.Fzf.Process.Running;

/// <summary>One child process for an <see cref="IFzfProcessRunner"/> to run.</summary>
/// <param name="CommandLine">The program and its arguments, usually from <see cref="FzfShell.CommandLineFor"/>.</param>
public sealed record FzfProcessRequest(FzfCommandLine CommandLine)
{
    /// <summary>
    /// Variables set in the child on top of the finder's own environment, in order (a later one
    /// replaces an earlier one of the same name), as <see cref="FzfChildEnvironment.For"/> returns them.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Environment { get; init; } = [];

    /// <summary>What the child reads as its standard input.</summary>
    public FzfInputMode StandardInputMode { get; init; } = FzfInputMode.None;

    /// <summary>The bytes the child reads when <see cref="StandardInputMode"/> is <see cref="FzfInputMode.Bytes"/>.</summary>
    public ReadOnlyMemory<byte> StandardInput { get; init; }

    /// <summary>Where the child's standard output goes.</summary>
    public FzfOutputMode StandardOutput { get; init; } = FzfOutputMode.Capture;

    /// <summary>Where the child's standard error goes.</summary>
    public FzfOutputMode StandardError { get; init; } = FzfOutputMode.Capture;

    /// <summary>
    /// Gets a value indicating whether the command takes the finder's place (<c>become</c>): on Linux and macOS it then sees the path it
    /// was found at as its own name, where every other command sees its program's name as given.
    /// </summary>
    public bool ReplacesFinder { get; init; }

    /// <summary>
    /// Reads the child's standard output as it arrives when <see cref="StandardOutput"/> is
    /// <see cref="FzfOutputMode.Stream"/>; the run waits for it to return before the child's exit is reported.
    /// It must end when its token is cancelled: a cancelled run can wait for it, and can also end before it has returned.
    /// </summary>
    public Func<Stream, CancellationToken, Task>? StandardOutputReader { get; init; }
}
