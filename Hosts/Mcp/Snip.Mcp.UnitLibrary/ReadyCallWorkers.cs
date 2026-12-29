namespace Snip.Mcp;

/// <summary>
/// Keeps one worker process started and waiting, so that a call does not wait for a process to start unless calls come faster
/// than that takes (ADR-0353). A worker is used for one call. Any thread may take one. Where a process can be given its memory
/// limit only as it starts, none waits: each is started for its call (ADR-0580).
/// </summary>
public sealed class ReadyCallWorkers
{
    // One of the two is set.
    private readonly Func<ICallWorker>? _start;
    private readonly Func<long, ICallWorker>? _startWithLimit;

    private Task<ICallWorker>? _ready;

    /// <summary>Keeps a worker waiting, which takes its memory limit from its call.</summary>
    /// <param name="start">Starts a worker process.</param>
    public ReadyCallWorkers(Func<ICallWorker> start) => _start = start;

    /// <summary>Starts each worker when its call has come, with the call's memory limit.</summary>
    /// <param name="startWithLimit">Starts a worker process whose managed heap takes at most the bytes given.</param>
    public ReadyCallWorkers(Func<long, ICallWorker> startWithLimit) => _startWithLimit = startWithLimit;

    /// <summary>Starts the waiting worker, on another thread, unless there is one or none is to wait.</summary>
    public void Prepare()
    {
        if (_start is null)
        {
            return;
        }

        Task<ICallWorker> starting = new(_start);
        if (Interlocked.CompareExchange(ref _ready, starting, null) is null)
        {
            starting.Start(TaskScheduler.Default);
        }
    }

    /// <summary>Takes the waiting worker, or starts one when there is none, and has the next one started.</summary>
    /// <param name="memoryLimit">The most bytes the call's managed heap may take.</param>
    /// <returns>A worker that has had no call.</returns>
    public async Task<ICallWorker> TakeAsync(long memoryLimit)
    {
        if (_start is null)
        {
            return _startWithLimit!(memoryLimit);
        }

        Task<ICallWorker>? ready = Interlocked.Exchange(ref _ready, null);
        ICallWorker worker = ready is null ? _start() : await UseOrReplaceAsync(ready);
        Prepare();
        return worker;
    }

    private async Task<ICallWorker> UseOrReplaceAsync(Task<ICallWorker> ready)
    {
        await Task.WhenAny(ready);
        if (!ready.IsCompletedSuccessfully)
        {
            // It could not be started then. What stopped it may be over, and otherwise this says what it is.
            return _start!();
        }

        ICallWorker worker = await ready;
        if (!worker.HasEnded)
        {
            return worker;
        }

        worker.Dispose();
        return _start!();
    }
}
