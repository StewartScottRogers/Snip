namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>How far a deletion of one or more items has come. The work tells it, and the UI's thread reads it meanwhile.</summary>
/// <param name="names">The items' names, in the order they are deleted; at least one.</param>
internal sealed class DeletionProgress(IReadOnlyList<string> names)
{
    private int finished;

    /// <summary>Gets how many items are not deleted yet.</summary>
    public int RemainingItems => names.Count - Volatile.Read(ref finished);

    /// <summary>Gets the name of the item being deleted, the last one once all are.</summary>
    public string CurrentName => names[Math.Min(Volatile.Read(ref finished), names.Count - 1)];

    /// <summary>Notes that an item is deleted and the next one begins.</summary>
    public void FinishItem() => Interlocked.Increment(ref finished);
}
