namespace Snip.Fzf.Finder.Loop;

/// <summary>Runs the finder's searches on the thread pool, or once held only when a test says so.</summary>
internal sealed class HeldSearches : TaskScheduler
{
    private readonly Lock gate = new();
    private readonly Queue<Task> held = new();
    private bool isHolding;

    /// <summary>Holds back every step of a search from now on.</summary>
    public void Hold()
    {
        lock (gate)
        {
            isHolding = true;
        }
    }

    /// <summary>Runs the next step on the caller's thread: the first one takes the request and matches one chunk of items.</summary>
    /// <returns>Whether there was one.</returns>
    public bool RunStep()
    {
        Task? step;
        lock (gate)
        {
            held.TryDequeue(out step);
        }

        return step is not null && TryExecuteTask(step);
    }

    /// <summary>Runs steps on the caller's thread until none is left, so that the results of every search asked for are on their way to the loop.</summary>
    public void Finish()
    {
        while (RunStep())
        {
        }
    }

    /// <summary>Finishes the held steps and holds nothing back any more.</summary>
    public void Release()
    {
        lock (gate)
        {
            isHolding = false;
        }

        Finish();
    }

    protected override void QueueTask(Task task)
    {
        lock (gate)
        {
            if (isHolding)
            {
                held.Enqueue(task);
                return;
            }
        }

        ThreadPool.QueueUserWorkItem(_ => TryExecuteTask(task));
    }

    protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

    protected override IEnumerable<Task> GetScheduledTasks()
    {
        lock (gate)
        {
            return [.. held];
        }
    }
}
