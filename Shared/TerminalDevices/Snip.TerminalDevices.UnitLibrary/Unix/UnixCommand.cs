using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Snip.ProgramStart;

namespace Snip.TerminalDevices.Unix;

/// <summary>Runs a short Unix command and collects its output.</summary>
[ExcludeFromCodeCoverage(Justification = "Starts real child processes that exist only on Unix.")]
internal static class UnixCommand
{
    /// <summary>The colours <c>tput colors</c> says the terminal has, or null when it does not say.</summary>
    public static int? TputColours() =>
        ProgramFileSystem.OfThisProcess.FindInFullPathDirectories("tput") is string tput
        && int.TryParse(Run(tput, ["colors"]).Output, NumberStyles.Integer, CultureInfo.InvariantCulture, out int colours) ? colours : null;

    /// <summary>Runs a command and waits for it; one that cannot be started gives exit code 127 and the reason.</summary>
    /// <param name="fileName">The program's full path: .NET looks for a name in the current directory before <c>PATH</c>.</param>
    /// <param name="arguments">Its arguments.</param>
    public static SttyResult Run(string fileName, IEnumerable<string> arguments)
    {
        // All three streams are redirected: otherwise .NET takes the child for one that uses the terminal, and
        // changes the terminal's settings itself around it.
        ProcessStartInfo start = new(fileName, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        if (ChildExitSignal.FindWaitRefusal(fileName) is string refusal)
        {
            return new SttyResult(127, string.Empty, refusal);
        }

        try
        {
            using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start)!;
            process.StandardInput.Close();

            // One after the other cannot block: stty and tput write far less to standard error than a pipe holds.
            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            return new SttyResult(process.ExitCode, output, error);
        }
        catch (Win32Exception exception)
        {
            return new SttyResult(127, string.Empty, exception.Message);
        }
    }
}
