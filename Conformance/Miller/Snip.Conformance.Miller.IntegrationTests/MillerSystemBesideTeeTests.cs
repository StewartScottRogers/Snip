using System.Diagnostics;
using Snip.Api;

namespace Snip.Conformance.Miller;

/// <summary>
/// <c>snip data</c> in the .NET API on Windows: <c>tee -p</c> to a command that has gone, while other runs of the same process start
/// commands with <c>system</c>, in a process with many handles, as a server has. mlr has nothing to compare with.
/// <para>
/// A <c>system</c> command gets every handle that is inheritable when it starts, so one that got the pipe of a <c>tee -p</c> would hold
/// that run up until it ends, half a minute later (ADR-0453). Every <c>tee -p</c> command must also start, whatever numbers its handles
/// have (ADR-0471).
/// </para>
/// The test changes this process's environment, which other tests' programs get, so it runs alone.
/// </summary>
[TestClass]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[TestCategory("Integration")]
public sealed class MillerSystemBesideTeeTests
{
    private const int TeeThreads = 4;

    private const int RunsOnEachTeeThread = 30;

    /// <summary>So that the handles of a command have numbers far up in the handle table.</summary>
    private const int HandlesHeld = 8000;

    /// <summary>How long a <c>tee -p</c> run may take. By itself it takes about a second; one that waits for a <c>system</c> command takes about 30.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan BetweenSystemStarts = TimeSpan.FromMilliseconds(150);

    [TestMethod]
    public async Task Run_SystemStartsCommandsMeanwhile_TeeStartsItsCommandAndDoesNotWaitForThem()
    {
        string? msystem = Environment.GetEnvironmentVariable("MSYSTEM");

        // In Git Bash the commands would run through its sh, whose ping and nul are not these.
        Environment.SetEnvironmentVariable("MSYSTEM", null);
        ManualResetEvent[] held = [.. Enumerable.Range(0, HandlesHeld).Select(_ => new ManualResetEvent(initialState: false))];
        using CancellationTokenSource stopping = new();
        List<Task> systemRuns = [];
        try
        {
            Task<TimeSpan>[] teeThreads = [.. Enumerable.Range(0, TeeThreads).Select(_ => OnItsOwnThread(TeeRunsAsync))];
            Task<TimeSpan[]> longest = Task.WhenAll(teeThreads);
            while (!longest.IsCompleted)
            {
                systemRuns.Add(OnItsOwnThread(() => RunAsync(stopping.Token, "-n", "put", "end{system(\"ping -n 31 127.0.0.1 > nul\")}")));
                await Task.Delay(BetweenSystemStarts, CancellationToken.None);
            }

            Assert.IsLessThan(Limit, (await longest).Max(), "A tee -p run waited for a command that system had started.");
        }
        finally
        {
            await stopping.CancelAsync();
            await Task.WhenAll(systemRuns).ContinueWith(_ => { }, TaskScheduler.Default);
            Array.ForEach(held, one => one.Dispose());
            Environment.SetEnvironmentVariable("MSYSTEM", msystem);
        }
    }

    /// <summary>Runs <c>tee -p</c> again and again, until a run has taken too long, and gives the longest time.</summary>
    private static async Task<TimeSpan> TeeRunsAsync()
    {
        TimeSpan longest = TimeSpan.Zero;
        for (int run = 0; run < RunsOnEachTeeThread && longest < Limit; run++)
        {
            Stopwatch taken = Stopwatch.StartNew();
            SnipResult result = await RunAsync(CancellationToken.None, "seqgen", "--start", "1", "--stop", "3000", "then", "tee", "-p", "exit 0", "then", "nothing");

            // The command has gone, so the run fails with mlr's error for that. Which words go before it depends on when the write failed.
            Assert.AreEqual(1, result.ExitCode, result.StandardError);
            Assert.Contains("The pipe is being closed.", result.StandardError);
            longest = taken.Elapsed > longest ? taken.Elapsed : longest;
        }

        return longest;
    }

    private static Task<SnipResult> RunAsync(CancellationToken cancellation, params string[] arguments) =>
        SnipClients.CreateDefault().RunAsync(["data", .. arguments], cancellationToken: cancellation);

    private static Task<T> OnItsOwnThread<T>(Func<Task<T>> run) =>
        Task.Factory.StartNew(run, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();
}
