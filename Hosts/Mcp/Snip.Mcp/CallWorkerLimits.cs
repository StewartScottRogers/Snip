using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Snip.Mcp;

/// <summary>What ends a worker process besides its answer: running out of memory, and the end of its server.</summary>
[ExcludeFromCodeCoverage(Justification = "Limits and ends the process it runs in; Snip.Mcp.IntegrationTests runs it.")]
internal static class CallWorkerLimits
{
    /// <summary>Puts the limits on this process.</summary>
    /// <param name="serverProcessId">The server.</param>
    /// <param name="memoryLimit">The most bytes the managed heap may take.</param>
    public static void Apply(int serverProcessId, long memoryLimit)
    {
        ProcessTermination.Prepare();

        // The collector breaks at the first allocation it cannot make, as the server told it to when it started this process.
        // The handler of first chance exceptions below is not enough: the runtime allocates before it calls it, and at the limit
        // that allocation fails too, so that the process could collect for ever and never call it (ADR-0577).
        ProcessTermination.EndAtBreakpoint();

        // macOS ignores this: there the server set the limit when it started this process (ADR-0580).
        AppContext.SetData("GCHeapHardLimit", (ulong)memoryLimit);
        GC.RefreshMemoryLimit();
        AppDomain.CurrentDomain.FirstChanceException += (_, thrown) => EndWhenOutOfMemory(thrown.Exception);
        new Thread(() => EndWithServer(serverProcessId)) { IsBackground = true }.Start();
    }

    // Before any handler sees the exception, on whichever thread it is. A command that caught it could go on and answer with
    // less than it should.
    private static void EndWhenOutOfMemory(Exception exception)
    {
        if (exception is OutOfMemoryException)
        {
            ProcessTermination.End(CallWorkerProgram.OutOfMemoryExitCode);
        }
    }

    // Off Windows the runtime waits for a process that is not its child by looking ten times a second, which uses more processor
    // time than some commands that work, and the server could not tell those from one that waits (ADR-0459).
    private static void EndWithServer(int serverProcessId)
    {
        try
        {
            using Process server = Process.GetProcessById(serverProcessId);
            using ManualResetEventSlim neverSet = new();
            while (!server.HasExited)
            {
                neverSet.Wait(TimeSpan.FromSeconds(1));
            }
        }
        catch (ArgumentException)
        {
            // It has ended already.
        }

        ProcessTermination.End(0);
    }
}
