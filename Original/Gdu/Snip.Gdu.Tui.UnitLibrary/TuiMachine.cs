using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Gdu.Tui.Processes;
using Snip.TerminalDevices;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui;

/// <summary>What the terminal UI needs of the machine, each through a seam tests replace.</summary>
/// <param name="OpenTerminal">Opens the terminal; an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> means there is none.</param>
/// <param name="WatchExit">
/// Calls its first argument when the process is about to end, asks the second on an interrupt whether to ignore it, and
/// gives the third each other signal that would end the process, until the result is disposed
/// (<see cref="ProcessExitWatch.Start(Action, Func{bool}, Func{PosixSignal, bool})"/>).
/// </param>
/// <param name="ReadVariable">Reads an environment variable, null when it is not set.</param>
/// <param name="IsWindows">Whether the terminal is the Windows console.</param>
/// <param name="Clock">The clock of scans and messages.</param>
/// <param name="RunBeside">Starts work on another thread.</param>
/// <param name="ChildProcesses">Starts other programs.</param>
/// <param name="ChangeWorkingDirectory">Moves the process to a directory; an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> says why it cannot.</param>
/// <param name="ReadWorkingDirectory">Gives the directory the process is in; an <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> says why it cannot.</param>
public sealed record TuiMachine(
    Func<ITerminalDevice> OpenTerminal,
    Func<Action, Func<bool>, Func<PosixSignal, bool>, IDisposable> WatchExit,
    Func<string, string?> ReadVariable,
    bool IsWindows,
    TimeProvider Clock,
    Func<Action, Task> RunBeside,
    IChildProcesses ChildProcesses,
    Action<string> ChangeWorkingDirectory,
    Func<string> ReadWorkingDirectory)
{
    /// <summary>The machine this process runs on.</summary>
    [ExcludeFromCodeCoverage(Justification = "Only names the operating system's own functions; the tests give fakes.")]
    public static TuiMachine ForThisMachine() => new(
        SystemTerminalDevice.Open,
        ProcessExitWatch.Start,
        Environment.GetEnvironmentVariable,
        OperatingSystem.IsWindows(),
        TimeProvider.System,
        Task.Run,
        new SystemChildProcesses(),
        WorkingDirectory.MoveTo,
        PathFiles.WorkingDirectory);
}
