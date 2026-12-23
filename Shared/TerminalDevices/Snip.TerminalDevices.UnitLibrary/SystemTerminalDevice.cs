using System.Diagnostics.CodeAnalysis;
using Snip.SideEffects;
using Snip.TerminalDevices.Unix;
using Snip.TerminalDevices.Windows;

namespace Snip.TerminalDevices;

/// <summary>Opens the process's controlling terminal: <c>/dev/tty</c> on Unix, <c>CONIN$</c> and <c>CONOUT$</c> on Windows.</summary>
[ExcludeFromCodeCoverage(Justification = "Only connects the real operating system calls, which need a terminal, to the devices; UnixTerminalDeviceTests and WindowsTerminalDeviceTests cover those with fakes.")]
public static class SystemTerminalDevice
{
    /// <summary>Opens the controlling terminal, whatever standard input and output are, in the mode it has.</summary>
    /// <returns>The device; dispose it to close the terminal.</returns>
    /// <exception cref="IOException">There is no terminal to open, or the terminal is refused here (ADR-0213).</exception>
    /// <exception cref="UnauthorizedAccessException">The terminal may not be opened.</exception>
    public static ITerminalDevice Open()
    {
        SideEffectGate.ThrowIfTerminalRefused();
        return OperatingSystem.IsWindows()
            ? new WindowsTerminalDevice(new Kernel32Console(), TimeProvider.System)
            : new UnixTerminalDevice(new ShellStty(), () => new DevTty(), WindowSizeSignal.Watch);
    }

    /// <summary>Asks <c>tput colors</c> how many colours a Unix terminal has.</summary>
    /// <returns>The number, or <see langword="null"/> when it does not say or programs are refused here (ADR-0213).</returns>
    public static int? TputColours() => SideEffectGate.IsRefusing ? null : UnixCommand.TputColours();
}
