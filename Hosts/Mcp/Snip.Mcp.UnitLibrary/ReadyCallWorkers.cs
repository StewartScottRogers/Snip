namespace Snip.Mcp;

/// <summary>
/// Keeps one worker process started and waiting, so that a call does not wait for a process to start unless calls come faster
/// than that takes (ADR-0353). A worker is used for one call. Any thread may take one.
/// </summary>
/// <param name="start">Starts a worker process.</param>
public sealed class ReadyCallWorkers(Func<ICallWorker> start)
{
    private Task<ICallWorker>? _ready;

    /// <summary>Starts the waiting worker, on another thread, unless there is one.</summary>
    public void Prepare()
    {
        Task<ICallWorker> starting = new(start);
        if (Interlocked.CompareExchange(ref _ready, starting, null) is null)
        {
            starting.Start(TaskScheduler.Default);
        }
    }

    /// <summary>Takes the waiting worker, or starts one when there is none, and has the next one started.</summary>
    /// <returns>A worker that has had no call.</returns>
    public async Task<ICallWorker> TakeAsync()
    {
        Task<ICallWorker>? ready = Interlocked.Exchange(ref _ready, null);
        ICallWorker worker = ready is null ? start() : await UseOrReplaceAsync(ready);
        Prepare();
        return worker;
    }

    private async Task<ICallWorker> UseOrReplaceAsync(Task<ICallWorker> ready)
    {
        await Task.WhenAny(ready);
        if (!ready.IsCompletedSuccessfully)
        {
            // It could not be started then. What stopped it may be over, and otherwise this says what it is.
            return start();
        }

        ICallWorker worker = await ready;
        if (!worker.HasEnded)
        {
            return worker;
        }

        worker.Dispose();
        return start();
    }
}
