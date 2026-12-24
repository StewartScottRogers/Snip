using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;

namespace Snip.Miller;

/// <summary>
/// The commands a run starts: the DSL's <c>system</c> and <c>exec</c>, <c>hostname</c> and <c>os</c>, and <c>| command</c> redirects,
/// and the command <c>--prepipe</c> or <c>--prepipex</c> reads an input through.
/// </summary>
internal interface IMillerProcesses : IMillerSystemRunner, IDslOutputPipes
{
    /// <summary>Gets a value indicating whether the shell that runs commands is <c>cmd.exe</c>, or what <c>COMSPEC</c> names, rather than a POSIX <c>sh</c>.</summary>
    bool ShellIsCmd { get; }

    /// <summary>Starts a command through the shell to read what it writes. Its standard error is snip's own.</summary>
    /// <param name="command">The command line for the shell.</param>
    /// <param name="inputFile">The file that is the command's standard input and is never part of its command line, or <see langword="null"/> for the run's own.</param>
    /// <param name="standardInput">The run's standard input.</param>
    /// <returns>The command's standard output, given as it comes. Disposing it before its end stops the command; its exit code is ignored, as in mlr.</returns>
    /// <exception cref="IOException">The file cannot be opened or the shell cannot start, in Go's words; or commands are refused.</exception>
    Stream StartReading(string command, string? inputFile, TextReader standardInput);

    /// <summary>
    /// Closes the input of every <c>| command</c> and <c>tee -p</c> that a run which failed or was cancelled left open, and waits for the
    /// commands to end, so that none outlives the run.
    /// </summary>
    /// <param name="cancellation">The run's cancellation: once it comes, a command that does not end by itself soon is stopped.</param>
    void EndCommands(CancellationToken cancellation);
}
