namespace Snip.Mcp;

[TestClass]
public sealed class ReadyCallWorkersTests
{
    private readonly List<InProcessCallWorker> _started = [];
    private readonly SemaphoreSlim _starts = new(0);

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TakeAsync_AWorkerWaits_IsThatWorkerAndTheNextIsStarted()
    {
        ReadyCallWorkers workers = new(Start);
        workers.Prepare();
        workers.Prepare();
        await _starts.WaitAsync(TestContext.CancellationToken);

        ICallWorker first = await workers.TakeAsync(1);
        await _starts.WaitAsync(TestContext.CancellationToken);
        ICallWorker second = await workers.TakeAsync(1);
        await _starts.WaitAsync(TestContext.CancellationToken);

        Assert.AreSame(_started[0], first);
        Assert.AreSame(_started[1], second);
        Assert.HasCount(3, _started);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TakeAsync_NoneWaits_StartsOne()
    {
        ReadyCallWorkers workers = new(Start);

        ICallWorker worker = await workers.TakeAsync(1);
        await _starts.WaitAsync(TestContext.CancellationToken);

        Assert.AreSame(_started[0], worker);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TakeAsync_TheWaitingWorkerHasEnded_StartsAnother()
    {
        InProcessCallWorker ended = new((_, _) => 0) { HasEnded = true };
        InProcessCallWorker running = new((_, _) => 0);
        Queue<InProcessCallWorker> next = new([ended, running, new((_, _) => 0)]);
        ReadyCallWorkers workers = new(() =>
        {
            lock (next)
            {
                return next.Dequeue();
            }
        });
        workers.Prepare();

        ICallWorker worker = await workers.TakeAsync(1);

        Assert.AreSame(running, worker);
        Assert.IsTrue(ended.IsDisposed);
        Assert.IsFalse(running.IsDisposed);
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TakeAsync_TheWaitingWorkerCouldNotBeStarted_TriesAgain()
    {
        int starts = 0;
        InProcessCallWorker running = new((_, _) => 0);
        ReadyCallWorkers workers = new(() => Interlocked.Increment(ref starts) == 1 ? throw new IOException("no more processes") : running);
        workers.Prepare();

        Assert.AreSame(running, await workers.TakeAsync(1));
    }

    // ADR-0580: where a process can be given its limit only as it starts.
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public async Task TakeAsync_WorkersStartedWithTheirLimit_StartsOneWithTheCallsAndNoneBeforeIt()
    {
        List<long> limits = [];
        InProcessCallWorker running = new((_, _) => 0);
        ReadyCallWorkers workers = new(limit =>
        {
            limits.Add(limit);
            return running;
        });
        workers.Prepare();
        Assert.IsEmpty(limits);

        ICallWorker worker = await workers.TakeAsync(123);

        Assert.AreSame(running, worker);
        CollectionAssert.AreEqual(new long[] { 123 }, limits);
    }

    private InProcessCallWorker Start()
    {
        InProcessCallWorker worker = new((_, _) => 0);
        lock (_started)
        {
            _started.Add(worker);
        }

        _starts.Release();
        return worker;
    }
}
