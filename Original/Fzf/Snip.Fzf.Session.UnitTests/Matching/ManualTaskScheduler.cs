namespace Snip.Fzf.Session.Matching;

/// <summary>A single-threaded scheduler a test steps through: nothing runs until the test calls <see cref="RunOne"/> or <see cref="RunAll"/>.</summary>
internal sealed class ManualTaskScheduler : TaskScheduler
{
    private readonly Queue<Task> queue = new();

    /// <summary>Gets how many tasks wait to run.</summary>
    public int PendingCount => queue.Count;

    /// <summary>Runs the next waiting task.</summary>
    /// <returns><see langword="true"/> when a task ran.</returns>
    public bool RunOne()
    {
        if (queue.Count == 0)
        {
            return false;
        }

        TryExecuteTask(queue.Dequeue());
        return true;
    }

    /// <summary>Runs tasks until none waits, including those the tasks queue.</summary>
    public void RunAll()
    {
        while (RunOne())
        {
        }
    }

    /// <inheritdoc/>
    protected override void QueueTask(Task task) => queue.Enqueue(task);

    /// <inheritdoc/>
    protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;

    /// <inheritdoc/>
    protected override IEnumerable<Task> GetScheduledTasks() => queue;
}
