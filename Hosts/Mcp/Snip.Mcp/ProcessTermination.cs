using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Mcp;

/// <summary>
/// Ends this process through the operating system, without allocating. <see cref="Environment.Exit"/> allocates, which a
/// process whose heap is full cannot (ADR-0353).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Ends the process it runs in; Snip.Mcp.IntegrationTests runs it.")]
internal static unsafe class ProcessTermination
{
    private const nint CurrentProcess = -1;

    // Found before they are needed, because finding them allocates.
    private static readonly delegate* unmanaged<nint, uint, int> s_terminateProcess =
        OperatingSystem.IsWindows() ? (delegate* unmanaged<nint, uint, int>)NativeLibrary.GetExport(NativeLibrary.Load("kernel32"), "TerminateProcess") : null;

    private static readonly delegate* unmanaged<int, void> s_exit =
        OperatingSystem.IsWindows() ? null : (delegate* unmanaged<int, void>)NativeLibrary.GetExport(NativeLibrary.GetMainProgramHandle(), "_exit");

    // The same number on Linux and macOS.
    private const int BreakpointSignal = 5;

    // SEM_FAILCRITICALERRORS and SEM_NOGPFAULTERRORBOX.
    private const uint NoErrorReporting = 3;

    private static readonly delegate* unmanaged<int, nint, nint> s_signal =
        OperatingSystem.IsWindows() ? null : (delegate* unmanaged<int, nint, nint>)NativeLibrary.GetExport(NativeLibrary.GetMainProgramHandle(), "signal");

    private static readonly delegate* unmanaged<uint, uint> s_setErrorMode =
        OperatingSystem.IsWindows() ? (delegate* unmanaged<uint, uint>)NativeLibrary.GetExport(NativeLibrary.Load("kernel32"), "SetErrorMode") : null;

    /// <summary>
    /// Has a breakpoint end this process at once, writing nothing (ADR-0577). On Windows the breakpoint's own status is then the
    /// exit code, and neither error reporting nor a debugger is started for it. Elsewhere the handler is the operating system's
    /// <c>_exit</c> itself, so the signal's number is the exit code, no core is dumped and no managed code runs.
    /// </summary>
    public static void EndAtBreakpoint()
    {
        if (OperatingSystem.IsWindows())
        {
            _ = s_setErrorMode(NoErrorReporting);
        }
        else
        {
            _ = s_signal(BreakpointSignal, (nint)s_exit);
        }
    }

    /// <summary>Finds what <see cref="End"/> needs. Call it once while memory is free.</summary>
    /// <exception cref="EntryPointNotFoundException">The operating system has no such function.</exception>
    public static void Prepare() => System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(ProcessTermination).TypeHandle);

    /// <summary>Ends this process at once. Nothing still buffered is written, and no other thread runs on.</summary>
    /// <param name="exitCode">Its exit code.</param>
    public static void End(int exitCode)
    {
        if (OperatingSystem.IsWindows())
        {
            _ = s_terminateProcess(CurrentProcess, (uint)exitCode);
        }
        else
        {
            s_exit(exitCode);
        }
    }
}
