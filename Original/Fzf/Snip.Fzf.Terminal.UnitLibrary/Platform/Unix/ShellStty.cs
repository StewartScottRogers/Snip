using System.Diagnostics.CodeAnalysis;

namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>
/// Runs the real <c>stty</c> through <c>/bin/sh</c>, which gives it <c>/dev/tty</c> as standard input: .NET cannot
/// start a process on an open file, and the option that names a terminal is <c>-F</c> on Linux but <c>-f</c> on macOS.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs the real stty on the real terminal; UnixTerminalDeviceTests use a fake.")]
internal sealed class ShellStty : IStty
{
    /// <inheritdoc/>
    public SttyResult Run(params IReadOnlyList<string> arguments) =>
        UnixCommand.Run("/bin/sh", ["-c", "exec stty \"$@\" < /dev/tty", "sh", .. arguments]);
}
