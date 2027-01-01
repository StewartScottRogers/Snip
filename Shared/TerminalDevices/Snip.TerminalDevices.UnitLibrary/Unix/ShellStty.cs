using System.Diagnostics.CodeAnalysis;
using Snip.ProgramStart;

namespace Snip.TerminalDevices.Unix;

/// <summary>
/// Runs the real <c>stty</c> through <c>/bin/sh</c>, which gives it the terminal device as standard input: .NET cannot
/// start a process on an open file, and the option that names a terminal is <c>-F</c> on Linux but <c>-f</c> on macOS.
/// A file called <c>stty</c> in the current directory is never run, whatever <c>PATH</c> says (ADR-0380).
/// The device's name is an argument of the shell, never part of its command.
/// </summary>
/// <param name="terminal">The terminal device.</param>
[ExcludeFromCodeCoverage(Justification = "Runs the real stty on the real terminal; UnixTerminalDeviceTests use a fake.")]
internal sealed class ShellStty(string terminal) : IStty
{
    /// <inheritdoc/>
    public SttyResult Run(params IReadOnlyList<string> arguments) =>
        ProgramFileSystem.OfThisProcess.FindInFullPathDirectories("stty") is string stty
            ? UnixCommand.Run("/bin/sh", ["-c", "t=$1; shift; exec \"$0\" \"$@\" < \"$t\"", stty, terminal, .. arguments])
            : new SttyResult(127, string.Empty, "stty: not found in PATH");
}
