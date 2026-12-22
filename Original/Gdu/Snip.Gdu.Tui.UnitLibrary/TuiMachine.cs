using System.Diagnostics.CodeAnalysis;
using Snip.TerminalDevices;

namespace Snip.Gdu.Tui;

/// <summary>What the terminal UI needs of the machine, each through a seam tests replace.</summary>
/// <param name="OpenTerminal">Opens the terminal; an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> means there is none.</param>
/// <param name="WatchExit">Calls its first argument when the process is about to end, until the result is disposed (<see cref="ProcessExitWatch.Start"/>).</param>
/// <param name="ReadVariable">Reads an environment variable, null when it is not set.</param>
/// <param name="IsWindows">Whether the terminal is the Windows console.</param>
/// <param name="Clock">The clock of scans and messages.</param>
public sealed record TuiMachine(
    Func<ITerminalDevice> OpenTerminal,
    Func<Action, Func<bool>, IDisposable> WatchExit,
    Func<string, string?> ReadVariable,
    bool IsWindows,
    TimeProvider Clock)
{
    /// <summary>The machine this process runs on.</summary>
    [ExcludeFromCodeCoverage(Justification = "Only names the operating system's own functions; the tests give fakes.")]
    public static TuiMachine ForThisMachine() =>
        new(SystemTerminalDevice.Open, ProcessExitWatch.Start, Environment.GetEnvironmentVariable, OperatingSystem.IsWindows(), TimeProvider.System);
}
