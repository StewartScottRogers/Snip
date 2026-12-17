using Snip.Command.Abstractions;

namespace Snip.Mcp;

/// <summary>Tells a command that is not yet ported from one that is, by what the command answers (ADR-0006).</summary>
internal static class PortStatus
{
    /// <summary>
    /// Runs <paramref name="command"/> with <c>--version</c> and compares its whole answer with
    /// <see cref="NotYetPorted.Report"/>'s.
    /// </summary>
    /// <param name="command">The command to ask.</param>
    /// <returns><see langword="true"/> when the command answers that it is not yet ported.</returns>
    public static bool AnswersNotYetPorted(ISnipCommand command) =>
        Answer(command.Run) == Answer(invocation => NotYetPorted.Report(command, invocation));

    private static (int ExitCode, string Output, string Error) Answer(Func<SnipInvocation, int> run)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        int exitCode = run(new SnipInvocation(["--version"], TextReader.Null, output, error, CancellationToken.None));
        return (exitCode, output.ToString(), error.ToString());
    }
}
