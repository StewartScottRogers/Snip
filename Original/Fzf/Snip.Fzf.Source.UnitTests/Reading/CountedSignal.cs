namespace Snip.Fzf.Source.Reading;

/// <summary>A count that tests can wait on: <see cref="WhenReachedAsync"/> completes once it reaches a number.</summary>
internal sealed class CountedSignal
{
    private readonly Lock gate = new();
    private readonly List<(int Count, TaskCompletionSource Reached)> waiters = [];
    private int count;

    public void Increment()
    {
        List<TaskCompletionSource> reached;
        lock (gate)
        {
            count++;
            reached = [.. waiters.Where(waiter => waiter.Count <= count).Select(waiter => waiter.Reached)];
            waiters.RemoveAll(waiter => waiter.Count <= count);
        }

        foreach (TaskCompletionSource waiter in reached)
        {
            waiter.TrySetResult();
        }
    }

    public Task WhenReachedAsync(int target)
    {
        lock (gate)
        {
            if (count >= target)
            {
                return Task.CompletedTask;
            }

            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((target, reached));
            return reached.Task;
        }
    }
}
