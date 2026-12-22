namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// What undoes each change since the transaction (or, outside one, the statement) began, newest last. A statement that
/// fails undoes back to where it began, ROLLBACK TO back to its savepoint, ROLLBACK to the start (<c>lang_transaction.html</c>,
/// <c>lang_conflict.html</c>).
/// </summary>
internal sealed class SqlJournal
{
    private readonly List<Action> undoActions = [];

    /// <summary>The position a later <see cref="UndoTo"/> returns to.</summary>
    internal int Mark => undoActions.Count;

    /// <summary>Another number after each change made or undone.</summary>
    internal long Version { get; private set; }

    /// <summary>Records what undoes the change just made.</summary>
    internal void Record(Action undo)
    {
        undoActions.Add(undo);
        Version++;
    }

    /// <summary>Undoes every change after <paramref name="mark"/>, newest first.</summary>
    internal void UndoTo(int mark)
    {
        for (int index = undoActions.Count - 1; index >= mark; index--)
        {
            undoActions[index]();
            undoActions.RemoveAt(index);
            Version++;
        }
    }

    /// <summary>Keeps every change: the transaction committed.</summary>
    internal void Forget() => undoActions.Clear();
}
