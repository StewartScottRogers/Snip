using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs a program with a pseudo-terminal as its standard output and error, through <c>script</c>: util-linux's on Linux, the BSD
/// one on macOS. The result's standard output holds the bytes written to both; the terminal does not turn <c>\n</c> into <c>\r\n</c>.
/// </summary>
/// <param name="runner">Runs <c>script</c>, on macOS through <c>/bin/sh</c>.</param>
/// <param name="scriptPath">The absolute path of <c>script</c>.</param>
/// <param name="isBsdScript">Whether <c>script</c> is the BSD one, which takes the command as the arguments after its file.</param>
internal sealed class PseudoTerminalRunner(IProcessRunner runner, string scriptPath, bool isBsdScript) : IProcessRunner
{
    /// <inheritdoc />
    public async Task<ProcessResult> RunAsync(ProcessCommand command, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(command);
        StringBuilder shellCommand = new("stty -onlcr; exec");
        foreach (string word in command.Arguments.Prepend(command.ExecutablePath))
        {
            shellCommand.Append(" '").Append(word.Replace("'", @"'\''", StringComparison.Ordinal)).Append('\'');
        }

        if (!isBsdScript)
        {
            // -q: no start and end messages; -e: exit with the program's exit code; /dev/null: keep no typescript.
            return await runner.RunAsync(
                command with { ExecutablePath = scriptPath, Arguments = ["-q", "-e", "-c", shellCommand.ToString(), "/dev/null"] },
                cancellation).ConfigureAwait(false);
        }

        // The BSD script types an end-of-file character into the terminal when its own standard input ends, and the terminal may
        // echo it into the output. So its input must not end before it does. It refuses a socket, which is what a FIFO is on macOS, so
        // its input is the pipe from a `cat` that reads the FIFO: script holds the only writer, and writes nothing (ADR-0570).
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-script-input-");
        try
        {
            string[] arguments =
            [
                "-c", "mkfifo \"$0\" && cat \"$0\" | \"$@\" 3>\"$0\"", Path.Combine(temporary.FullName, "input"),
                scriptPath, "-q", "/dev/null", "/bin/sh", "-c", shellCommand.ToString(),
            ];
            return await runner.RunAsync(command with { ExecutablePath = "/bin/sh", Arguments = arguments }, cancellation)
                .ConfigureAwait(false);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
