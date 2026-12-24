using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace Snip.Mcp;

/// <summary>What the computer is doing when a wait is given up, to tell a server that waits for ever from a computer too busy to run it.</summary>
internal static class ComputerState
{
    private const int BusiestShown = 8;

    /// <summary>Describes the memory in use, the processes that may answer calls and the processes that used the most processor time.</summary>
    /// <param name="server">
    /// The server. Every process of the same program that started after it is described: its call processes, and those of tests that run beside it.
    /// </param>
    /// <returns>Sentences for a failure message.</returns>
    public static string DescribeAround(Process server)
    {
        GCMemoryInfo memory = GC.GetGCMemoryInfo(GCKind.Any);
        List<(TimeSpan ProcessorTime, bool MayAnswerCalls, string Description)> processes = [];
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    bool mayAnswerCalls = !server.HasExited && process.ProcessName == server.ProcessName && process.StartTime > server.StartTime;
                    processes.Add((process.TotalProcessorTime, mayAnswerCalls, $"{process.ProcessName} {process.Id} started {process.StartTime:HH:mm:ss}, {Describe(process)}"));
                }
                catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or NotSupportedException)
                {
                    // It has ended, or belongs to the system.
                }
            }
        }

        IEnumerable<string> callProcesses = processes.Where(process => process.MayAnswerCalls).Select(process => process.Description);
        IEnumerable<string> busiest = processes.OrderByDescending(process => process.ProcessorTime).Take(BusiestShown).Select(process => process.Description);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"The computer at {DateTime.Now:HH:mm:ss}: {Environment.ProcessorCount} processors, {Megabytes(memory.MemoryLoadBytes)} of {Megabytes(memory.TotalAvailableMemoryBytes)} MB of memory in use at this process's last collection. Processes that may answer calls: {string.Join("; ", callProcesses)}. Those with the most processor time: {string.Join("; ", busiest)}.");
    }

    /// <summary>Describes one process. Only Windows says what its threads wait for.</summary>
    /// <param name="process">The process.</param>
    /// <returns>Its processor time, its memory and how many of its threads are in each state.</returns>
    public static string Describe(Process process)
    {
        string threads = OperatingSystem.IsWindows()
            ? string.Join(", ", process.Threads.Cast<ProcessThread>().CountBy(StateOf).Select(state => $"{state.Value} {state.Key}"))
            : "not known";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{process.TotalProcessorTime.TotalSeconds:F1} s of processor time, {Megabytes(process.WorkingSet64)} MB, threads: {threads}");
    }

    private static string StateOf(ProcessThread thread) =>
        thread.ThreadState == System.Diagnostics.ThreadState.Wait ? thread.WaitReason.ToString() : thread.ThreadState.ToString();

    private static long Megabytes(long bytes) => bytes / (1024 * 1024);
}
