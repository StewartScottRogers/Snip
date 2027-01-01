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
    public static ITerminalDevice Open() => Open(UnixTtyChoice.DevTty);

    /// <summary>Opens the terminal as <see cref="Open()"/> does, but off Windows the one <paramref name="ttyDevice"/> leads to.</summary>
    /// <param name="ttyDevice">
    /// A terminal device, or empty for the terminal standard error is on. A name that is no terminal leads to that one too, and then
    /// to <c>/dev/tty</c> (<see cref="UnixTtyChoice"/>). Windows ignores it.
    /// </param>
    /// <returns>The device; dispose it to close the terminal.</returns>
    /// <exception cref="IOException">There is no terminal to open, or the terminal is refused here (ADR-0213).</exception>
    /// <exception cref="UnauthorizedAccessException">The terminal may not be opened.</exception>
    public static ITerminalDevice Open(string ttyDevice)
    {
        SideEffectGate.ThrowIfTerminalRefused();
        if (OperatingSystem.IsWindows())
        {
            return new WindowsTerminalDevice(new Kernel32Console(), TimeProvider.System);
        }

        string path = UnixTtyChoice.Choose(ttyDevice, TtyNames.IsTerminal, TtyNames.OfStandardError);
        return new UnixTerminalDevice(new ShellStty(path), () => new DevTty(path), WindowSizeSignal.Watch);
    }

    /// <summary>Asks <c>tput colors</c> how many colours a Unix terminal has.</summary>
    /// <returns>The number, or <see langword="null"/> when it does not say or programs are refused here (ADR-0213).</returns>
    public static int? TputColours() => SideEffectGate.IsRefusing ? null : UnixCommand.TputColours();
}
