using Snip.Cli;
using Snip.Command.Abstractions;

namespace Snip.Api;

/// <summary>Runs Snip command lines in-process.</summary>
/// <param name="commands">The commands the client can run.</param>
public sealed class SnipClient(IReadOnlyList<ISnipCommand> commands)
{
    /// <summary>Runs one command line, such as <c>["find", "-e", "json"]</c>.</summary>
    /// <param name="arguments">The arguments after <c>snip</c>.</param>
    /// <param name="standardInput">Text given to the command as standard input.</param>
    /// <param name="cancellationToken">Cancels a long-running command.</param>
    /// <returns>The exit code and both output streams.</returns>
    public Task<SnipResult> RunAsync(IReadOnlyList<string> arguments, string standardInput = "", CancellationToken cancellationToken = default)
    {
        using StringReader input = new(standardInput);
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = SnipCli.Run(commands, new SnipInvocation(arguments, input, output, error, cancellationToken));
        return Task.FromResult(new SnipResult(exitCode, output.ToString(), error.ToString()));
    }
}
