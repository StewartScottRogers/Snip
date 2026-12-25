using Snip.Cli;
using Snip.Command.Abstractions;

namespace Snip.Api;

/// <summary>Runs Snip command lines in-process.</summary>
/// <param name="commands">The commands the client can run.</param>
public sealed class SnipClient(IReadOnlyList<ISnipCommand> commands)
{
    /// <summary>Runs one command line, such as <c>["find", "-e", "json"]</c>, on the calling thread, and returns when it has ended.</summary>
    /// <param name="arguments">The arguments after <c>snip</c>.</param>
    /// <param name="standardInput">Text given to the command as standard input.</param>
    /// <param name="cancellationToken">
    /// Cancels a long-running command, from another thread. Not every command looks at it: <c>data</c>, <c>find</c>, <c>search</c>,
    /// <c>disk</c>, <c>view</c> and <c>json</c> do. What the command had written to files stays, except where that would leave a file it was rewriting broken.
    /// </param>
    /// <returns>The exit code and both output streams.</returns>
    /// <exception cref="OperationCanceledException">The command was cancelled. There is no exit code then, and what it had written to standard output is lost.</exception>
    public Task<SnipResult> RunAsync(IReadOnlyList<string> arguments, string standardInput = "", CancellationToken cancellationToken = default)
    {
        using StringReader input = new(standardInput);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = SnipCli.Run(commands, new SnipInvocation(arguments, input, output, error, cancellationToken));
        return Task.FromResult(new SnipResult(exitCode, output.ToString(), error.ToString()));
    }
}
