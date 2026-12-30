using Snip.Cli;
using Snip.Command.Abstractions;
using Snip.UnixPaths;

namespace Snip.Api;

/// <summary>Runs Snip command lines in-process.</summary>
/// <param name="commands">The commands the client can run.</param>
/// <remarks>A run that is cancelled ends with <see cref="OperationCanceledException"/>, whatever the command (ADR-0587).</remarks>
public sealed class SnipClient(IReadOnlyList<ISnipCommand> commands)
{
    /// <summary>Gets whether the process runs on Windows, whose names are text.</summary>
    internal bool Windows { get; init; } = OperatingSystem.IsWindows();

    /// <summary>Gets what gives the working directory's path by its bytes.</summary>
    internal Func<string> WorkingDirectory { get; init; } = PathFiles.WorkingDirectory;

    /// <summary>Gets what makes the reader of a standard input the caller gave.</summary>
    internal Func<string, TextReader> ReadPipedText { get; init; } = text => new PipedTextReader(text);

    /// <summary>Runs one command line, such as <c>["find", "-e", "json"]</c>, on the calling thread, and returns when it has ended.</summary>
    /// <remarks>
    /// On Linux and macOS, in a process that ignores <c>SIGCHLD</c>, a command does not start a program it would have to wait for
    /// with <c>System.Diagnostics.Process</c>, which would never return: it answers as for a program that cannot be started. The
    /// setting is left as it is (ADR-0480).
    /// <para>
    /// On Linux and macOS a command that opens its files by text is not run, and ends with exit code 2, when the process's working
    /// folder has a path that is not UTF-8, or an argument holds such a byte as a lone surrogate: a relative path would reach a file
    /// of another folder. <c>disk</c>, <c>duplicates</c>, <c>find</c>, <c>list</c> and <c>search</c> open by bytes and run (ADR-0491).
    /// </para>
    /// <para>
    /// The calling process's own standard input is never read. <paramref name="standardInput"/> decides what the command
    /// gets in its place (ADR-0581).
    /// </para>
    /// </remarks>
    /// <param name="arguments">The arguments after <c>snip</c>.</param>
    /// <param name="standardInput">
    /// <para>
    /// A text, which the command takes as input piped to it at the command line. <c>""</c> is empty piped input: a
    /// <c>search</c> without a path searches it, finds nothing and ends with exit code 1.
    /// </para>
    /// <para>
    /// <see langword="null"/>, which omitting the argument gives, is no standard input: a <c>search</c> without a path searches
    /// the working folder, a <c>list</c> without a file lists it, <c>fuzzy -f</c> matches the files in it, and a <c>csv</c> tool
    /// without a file answers as at a terminal where nothing is typed. A command that reads standard input all the same
    /// reads nothing from it. As at a terminal, <c>fuzzy -f</c> then runs <c>FZF_DEFAULT_COMMAND</c> in place of walking, when the
    /// process has it set.
    /// </para>
    /// </param>
    /// <param name="cancellationToken">
    /// <para>
    /// Cancels the run, from another thread. A token cancelled before the call runs no command. A token cancelled while the
    /// command runs ends the call with <see cref="OperationCanceledException"/> too, also when the command went on to its end.
    /// </para>
    /// <para>
    /// How soon a command stops differs. <c>data</c>, <c>disk</c>, <c>find</c>, <c>fuzzy</c>, <c>json</c>, <c>search</c> and
    /// <c>view</c> look at the token while they work. <c>csv</c> stops while it reads standard input, and otherwise finishes its
    /// work first. <c>duplicates</c> stops between the names and files it looks at and while it reads them. <c>list</c> stops
    /// while it reads standard input and between entries, but not while <c>--code</c> counts.
    /// </para>
    /// <para>What the command had written to files stays. A file it was rewriting is not left half written.</para>
    /// </param>
    /// <returns>The exit code and both output streams.</returns>
    /// <exception cref="OperationCanceledException">The command was cancelled. There is no exit code then, and what it had written to standard output is lost.</exception>
    public Task<SnipResult> RunAsync(IReadOnlyList<string> arguments, string? standardInput = null, CancellationToken cancellationToken = default)
    {
        using TextReader input = standardInput is null ? new NoStandardInputReader() : ReadPipedText(standardInput);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = RunUnlessCancelled(new SnipInvocation(arguments, input, output, error, cancellationToken));
        return Task.FromResult(new SnipResult(exitCode, output.ToString(), error.ToString()));
    }

    // A cancelled run has no exit code, however it ended (ADR-0381, ADR-0587).
    private int RunUnlessCancelled(SnipInvocation invocation)
    {
        CancellationToken cancellation = invocation.Cancellation;
        cancellation.ThrowIfCancellationRequested();
        try
        {
            int exitCode = RunUnlessRefused(invocation);
            cancellation.ThrowIfCancellationRequested();
            return exitCode;
        }
        catch (Exception exception) when (cancellation.IsCancellationRequested && exception is not OperationCanceledException)
        {
            throw new OperationCanceledException("The run was cancelled.", exception, cancellation);
        }
    }

    private int RunUnlessRefused(SnipInvocation invocation)
    {
        string? refusal = invocation.Arguments is [string name, ..] && commands.Any(command => command.Name == name)
            ? UnreadableNameRefusal.Of(name, [.. invocation.Arguments.Skip(1)], Windows, WorkingDirectory)
            : null;
        if (refusal is null)
        {
            return SnipCli.Run(commands, invocation);
        }

        invocation.Error.WriteLine(refusal);
        return SnipExitCodes.UsageError;
    }
}
