using Snip.Command.Abstractions;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza;

/// <summary>What <c>snip list</c> reads from outside its arguments: the environment, the terminal, the clock and the disk.</summary>
/// <param name="ReadEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
/// <param name="InputIsTerminal">Whether the invocation's standard input is a terminal; eza reads file names from it when it is not.</param>
/// <param name="OutputIsTerminal">Whether the invocation's standard output is a terminal, for <c>auto</c> colours, icons and the grid.</param>
/// <param name="TerminalWidth">The terminal's width in columns, or <see langword="null"/> when the output is not a terminal.</param>
/// <param name="Time">The clock and time zone the date columns are formatted against.</param>
/// <param name="Metadata">Reads each entry's metadata.</param>
/// <param name="Windows">Whether eza's Windows rules apply: hidden entries, attributes for permissions, OS error codes, no <c>--sort=inode</c>.</param>
internal sealed record EzaHost(
    Func<string, string?> ReadEnvironmentVariable,
    Func<SnipInvocation, bool> InputIsTerminal,
    Func<SnipInvocation, bool> OutputIsTerminal,
    Func<SnipInvocation, ulong?> TerminalWidth,
    TimeProvider Time,
    IEntryMetadataReader Metadata,
    bool Windows)
{
    /// <summary>Gets the host of the running process: its environment, console, clock and file system.</summary>
    public static EzaHost Process { get; } = new(
        Environment.GetEnvironmentVariable,
        EzaConsole.InputIsTerminal,
        EzaConsole.OutputIsTerminal,
        EzaConsole.TerminalWidth,
        TimeProvider.System,
        new SystemEntryMetadataReader(),
        OperatingSystem.IsWindows());
}
