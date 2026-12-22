using System.Diagnostics.CodeAnalysis;
using Snip.Fzf.Terminal.Platform.Unix;
using Snip.Fzf.Terminal.Platform.Windows;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>Opens the process's controlling terminal: <c>/dev/tty</c> on Unix, <c>CONIN$</c> and <c>CONOUT$</c> on Windows.</summary>
[ExcludeFromCodeCoverage(Justification = "Only connects the real operating system calls, which need a terminal, to ControllingTerminal; ControllingTerminalTests cover the opening with fakes.")]
public static class FzfTerminalFactory
{
    /// <summary>
    /// Opens the controlling terminal, whatever standard input and output are. Raw mode, with input as VT sequences, starts
    /// with <see cref="Model.IFzfTerminal.EnterRawMode"/>. The mode is restored when the result is disposed, or when the process exits or is ended by a
    /// signal it can catch.
    /// </summary>
    /// <returns><see cref="FzfTerminalOpened"/>, or <see cref="FzfTerminalUnavailable"/> when there is no terminal to open.</returns>
    public static FzfTerminalOpening Open() =>
        ControllingTerminal.Open(OpenDevice, ProcessExitWatch.Start, ColourDepth, Environment.GetEnvironmentVariable, TimeProvider.System);

    private static ITerminalDevice OpenDevice() => OperatingSystem.IsWindows()
        ? new WindowsTerminalDevice(new Kernel32Console(), TimeProvider.System)
        : new UnixTerminalDevice(new ShellStty(), () => new DevTty(), WindowSizeSignal.Watch);

    private static Model.TerminalColourDepth ColourDepth() => OperatingSystem.IsWindows()
        ? TerminalColourSupport.OnWindows(Environment.GetEnvironmentVariable)
        : TerminalColourSupport.OnUnix(Environment.GetEnvironmentVariable, UnixCommand.TputColours);
}
