using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs a program with a pseudo-terminal as its standard output and error, through util-linux's <c>script</c>, so on Linux only.
/// The result's standard output holds the bytes written to both; the terminal does not turn <c>\n</c> into <c>\r\n</c>.
/// </summary>
/// <param name="runner">Runs <c>script</c>.</param>
/// <param name="scriptPath">The absolute path of <c>script</c>.</param>
internal sealed class PseudoTerminalRunner(IProcessRunner runner, string scriptPath) : IProcessRunner
{
    /// <inheritdoc />
    public Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(command);
        StringBuilder shellCommand = new("stty -onlcr; exec");
        foreach (string word in command.Arguments.Prepend(command.ExecutablePath))
        {
            shellCommand.Append(" '").Append(word.Replace("'", @"'\''", StringComparison.Ordinal)).Append('\'');
        }

        // -q: no start and end messages; -e: exit with the program's exit code; /dev/null: keep no typescript.
        return runner.RunAsync(
            command with { ExecutablePath = scriptPath, Arguments = ["-q", "-e", "-c", shellCommand.ToString(), "/dev/null"] },
            cancellation);
    }
}
