namespace Snip.Fzf.Actions.Suspend;

/// <summary>Counts how often it is asked to suspend.</summary>
internal sealed class FakeSuspension : IFzfSuspension
{
    public int Count { get; private set; }

    public ValueTask SuspendAsync(CancellationToken cancellationToken)
    {
        Count++;
        return ValueTask.CompletedTask;
    }
}
