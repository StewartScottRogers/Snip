namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Whether a transaction is open, and its savepoints (<c>lang_transaction.html</c>, <c>lang_savepoint.html</c>). A
/// SAVEPOINT outside a transaction opens one, which RELEASE of that savepoint commits. Changes are undone through the
/// <see cref="SqlJournal"/>.
/// </summary>
internal sealed class SqlTransactionState(SqlJournal journal)
{
    private readonly List<(string Name, int Mark)> savepoints = [];
    private bool startedBySavepoint;

    /// <summary>Whether a transaction is open.</summary>
    internal bool IsActive { get; private set; }

    /// <summary>BEGIN.</summary>
    internal void Begin()
    {
        if (IsActive)
        {
            throw new SqlException("cannot start a transaction within a transaction");
        }

        Open(false);
    }

    /// <summary>COMMIT or END.</summary>
    internal void Commit()
    {
        if (!IsActive)
        {
            throw new SqlException("cannot commit - no transaction is active");
        }

        Close();
    }

    /// <summary>ROLLBACK without TO.</summary>
    internal void Rollback()
    {
        if (!IsActive)
        {
            throw new SqlException("cannot rollback - no transaction is active");
        }

        RollbackOpenTransaction();
    }

    /// <summary>Undoes every change of the open transaction and closes it, as a conflict's ROLLBACK does.</summary>
    internal void RollbackOpenTransaction()
    {
        journal.UndoTo(0);
        Close();
    }

    /// <summary>SAVEPOINT name.</summary>
    internal void Savepoint(string name)
    {
        if (!IsActive)
        {
            Open(true);
        }

        savepoints.Add((name, journal.Mark));
    }

    /// <summary>RELEASE name: forgets the savepoint and every later one, and commits a transaction it opened.</summary>
    internal void Release(string name)
    {
        int position = Find(name);
        savepoints.RemoveRange(position, savepoints.Count - position);
        if (savepoints.Count == 0 && startedBySavepoint)
        {
            Close();
        }
    }

    /// <summary>ROLLBACK TO name: undoes the changes since the savepoint, which stays; later ones go.</summary>
    internal void RollbackTo(string name)
    {
        int position = Find(name);
        journal.UndoTo(savepoints[position].Mark);
        savepoints.RemoveRange(position + 1, savepoints.Count - position - 1);
    }

    // The newest savepoint of the name, ASCII case ignored (observed: RELEASE 'quoted name' after SAVEPOINT "Quoted Name").
    private int Find(string name)
    {
        int position = savepoints.FindLastIndex(savepoint => SqlNameComparer.Instance.Equals(savepoint.Name, name));
        return position >= 0 ? position : throw new SqlException($"no such savepoint: {name}");
    }

    private void Open(bool bySavepoint)
    {
        IsActive = true;
        startedBySavepoint = bySavepoint;
    }

    private void Close()
    {
        IsActive = false;
        savepoints.Clear();
        journal.Forget();
    }
}
