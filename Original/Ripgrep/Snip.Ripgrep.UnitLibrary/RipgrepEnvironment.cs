using Snip.Command.Abstractions;
using Snip.Ignore;
using Snip.Ripgrep.Searcher.Preprocessing;
using Snip.Ripgrep.Searcher.Search;
using Snip.UnixPaths;
using Snip.UserSettings;
using Snip.Walk;

namespace Snip.Ripgrep;

/// <summary>What <c>snip search</c> reads from the machine, each through a seam tests replace.</summary>
/// <param name="WorkingDirectory">The full path that relative paths start from.</param>
/// <param name="ReadVariable">Reads an environment variable, null when it is not set.</param>
/// <param name="IsWindows">Whether paths, error numbers and the home directory are Windows'.</param>
/// <param name="ProcessorCount">The machine's processor count, which decides the number of threads.</param>
/// <param name="Clock">Times the search for <c>--stats</c> and <c>--json</c>.</param>
/// <param name="OutputIsTerminal">Whether a run's standard output is an interactive terminal.</param>
/// <param name="InputIsReadable">Whether a run's standard input is a file or pipe, so that a search without a path reads it.</param>
/// <param name="FindOutputFile">Finds the file a run's standard output is redirected to; null when there is none.</param>
/// <param name="IsRegularFile">Whether a path leads to a regular file.</param>
/// <param name="Disk">The file system walked.</param>
/// <param name="IgnoreFiles">Where ignore files and git's configuration are read.</param>
/// <param name="Programs">Finds the programs of <c>--pre</c>, <c>-z</c> and <c>--hostname-bin</c>.</param>
/// <param name="ProgramStarter">Starts them.</param>
internal sealed record RipgrepEnvironment(
    string WorkingDirectory,
    Func<string, string?> ReadVariable,
    bool IsWindows,
    int ProcessorCount,
    TimeProvider Clock,
    Func<SnipInvocation, bool> OutputIsTerminal,
    Func<SnipInvocation, bool> InputIsReadable,
    Func<SnipInvocation, FileIdentity?> FindOutputFile,
    Func<string, bool> IsRegularFile,
    IWalkFileSystem Disk,
    IIgnoreFileSystem IgnoreFiles,
    ExecutableResolver Programs,
    IChildProcessStarter ProgramStarter)
{
    /// <summary>Whether a run's standard error is a terminal, whatever its standard output is.</summary>
    public Func<SnipInvocation, bool> ErrorIsTerminal { get; init; } = invocation => IsTerminal(invocation.Error, Console.Error, Console.IsErrorRedirected);

    /// <summary>The longest one search of a text may take where .NET can only backtrack (ADR-0301).</summary>
    public TimeSpan BacktrackingLimit { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>The most bytes of a file that are searched as one text under <c>-U</c> (ADR-0301).</summary>
    public int WholeTextLimit { get; init; } = SearcherOptions.LongestText;

    /// <summary>Reads the arguments again by their bytes, which need not be UTF-8 on Linux and macOS (ADR-0473).</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = ProcessArguments.WithBytesKept;

    /// <summary>Finds the home directory of the user's account, for when no variable names one; null when there is none.</summary>
    public Func<string?> FindAccountHome { get; init; } = AccountHomeDirectory.Find;

    /// <summary>Gives the error the system has for a path that it reaches nothing by.</summary>
    public Func<string, IOException> FailureOfPath { get; init; } = RipgrepPathFiles.FailureOf;

    /// <summary>The real machine this process runs on.</summary>
    public static RipgrepEnvironment ForThisMachine() => new(
        PathFiles.WorkingDirectory(),
        UserSettingsGate.ReadVariable,
        OperatingSystem.IsWindows(),
        Environment.ProcessorCount,
        TimeProvider.System,
        invocation => IsTerminal(invocation.Output, Console.Out, Console.IsOutputRedirected),
        invocation => IsReadable(invocation.Input, Console.In, ProcessFiles.StandardInputIsReadable),
        invocation => invocation.Output is StreamWriter ? ProcessFiles.FindStandardOutputFile() : null,
        ProcessFiles.IsRegularFile,
        RipgrepPathFiles.WalkedDisk,
        RipgrepPathFiles.IgnoreFiles,
        ExecutableResolver.ForCurrentProcess(),
        new SystemChildProcessStarter(RipgrepPathFiles.Programs));

    /// <summary>Whether <paramref name="output"/> is the console's own standard output or error and that is not redirected.</summary>
    /// <param name="output">The run's standard output or error.</param>
    /// <param name="consoleOutput">The process's console writer for that stream.</param>
    /// <param name="consoleIsRedirected">Whether the process's stream is redirected.</param>
    internal static bool IsTerminal(TextWriter output, TextWriter consoleOutput, bool consoleIsRedirected) =>
        ReferenceEquals(output, consoleOutput) && !consoleIsRedirected;

    /// <summary>
    /// Whether a search without a path reads <paramref name="input"/>. The <c>snip</c> executable passes a
    /// <see cref="StreamReader"/> over the process's redirected standard input; the .NET API and the MCP server pass a
    /// text. A <see cref="PipedTextReader"/>, which the .NET API gives for a text its caller passed, counts even when it
    /// is empty, as an empty pipe does; any other text counts when it is not empty.
    /// </summary>
    /// <param name="input">The run's standard input.</param>
    /// <param name="consoleInput">The process's console input, which is never read.</param>
    /// <param name="processInputIsReadable">Whether the process's standard input is a file or pipe.</param>
    internal static bool IsReadable(TextReader input, TextReader consoleInput, Func<bool> processInputIsReadable) =>
        input is StreamReader && !ReferenceEquals(input, TextReader.Null)
            ? processInputIsReadable()
            : !ReferenceEquals(input, consoleInput) && (input is PipedTextReader || input.Peek() >= 0);
}
