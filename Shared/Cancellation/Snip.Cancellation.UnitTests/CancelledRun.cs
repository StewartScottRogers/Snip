namespace Snip.Cancellation;

/// <summary>Cancels work once it says that it has reached the place where it waits, and expects it to end as cancelled.</summary>
internal static class CancelledRun
{
    /// <summary>How long anything may take on the busiest computer. Nothing here depends on it unless it fails.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    public static async Task AssertStopsAsync(Action<CancellableCalls> work, Task reached)
    {
        using CancellationTokenSource source = new();
        using CancellableCalls calls = new(source.Token);
        Task run = Task.Factory.StartNew(() => work(calls), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await reached.WaitAsync(Limit, CancellationToken.None);
        Assert.IsFalse(run.IsCompleted);
        await source.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => run.WaitAsync(Limit, CancellationToken.None));
    }
}
