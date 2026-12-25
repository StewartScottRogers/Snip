namespace Snip.Conformance.Miller;

/// <summary>
/// Gives this project's tests enough pool threads. On Windows .NET reads a child process's output and error by blocking a pool thread for each, and each case waits
/// for child processes, as many cases at once as there are processors. The pool starts with one thread for each processor and adds few in a second, so the cases
/// waited for threads, and that counts against their time limit, unlike the wait for their turn. Measured with 300 cases of four processes each on 22 processors: the
/// end of a process was seen 93 ms late in the median and 964 ms at the 95th percentile, and with enough threads 6 ms and 38 ms (BL-822).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public static class ThreadPoolForChildProcesses
{
    /// <summary>The case itself, its two reads, its input and what goes on once one of them has ended.</summary>
    private const int ThreadsForEachCase = 5;

    [AssemblyInitialize]
    public static void AddThreads(TestContext context)
    {
        ThreadPool.GetMinThreads(out int workers, out int completionPorts);
        ThreadPool.SetMinThreads(Math.Max(workers, ThreadsForEachCase * Environment.ProcessorCount), completionPorts);
    }
}
