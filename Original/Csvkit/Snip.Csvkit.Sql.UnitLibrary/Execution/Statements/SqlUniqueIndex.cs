using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The rows' keys under a UNIQUE or non-INTEGER PRIMARY KEY constraint, or a UNIQUE index, hashed so a conflict is found
/// without a scan. Keys are equal as <see cref="SqlValueComparer"/> finds them under each term's collation; a key with a
/// NULL term, or of a row a partial index's WHERE leaves out, is not kept and conflicts with nothing
/// (<c>lang_createtable.html</c> 3.6, <c>partialindex.html</c>).
/// </summary>
/// <remarks>
/// A row's key is computed only when another key is first compared with it: an expression in a database file may be slow or
/// fail for a row, and reading or deleting rows needs no key (ADR-0172).
/// </remarks>
/// <param name="label">What <c>UNIQUE constraint failed: label</c> names it by.</param>
/// <param name="collations">Each term's collation.</param>
/// <param name="onConflict">The constraint's own ON CONFLICT, or null.</param>
/// <param name="keyOf">A row's key from its rowid and values, or null when it has none.</param>
/// <param name="columnsRead">The columns a key depends on, asked for only when an UPDATE needs them.</param>
internal sealed class SqlUniqueIndex(
    string label,
    IReadOnlyList<SqlCollation> collations,
    SqlConflictResolution? onConflict,
    Func<long, SqlValue[], SqlValue[]?> keyOf,
    Func<IReadOnlySet<int>> columnsRead)
{
    private readonly Dictionary<long, SqlValue[]> keysByRowId = [];
    private readonly Dictionary<SqlValue[], SortedSet<long>> rowIdsByKey = new(new SqlUniqueKeyComparer(collations));

    // The rows whose keys are not computed yet. A row is never here and in the others at once.
    private Dictionary<long, SqlValue[]> rowsWithoutKeys = [];

    /// <summary>What <c>UNIQUE constraint failed: label</c> names it by.</summary>
    internal string Label { get; } = label;

    /// <summary>
    /// The key's terms when each is a column that is stored and every row without a NULL among them has a key, so that a WHERE can find
    /// rows by it; null for a partial index and one with an expression or a VIRTUAL column.
    /// </summary>
    internal IReadOnlyList<SqlRowKeyTerm>? Terms { get; init; }

    /// <summary>The columns a key depends on.</summary>
    internal IReadOnlySet<int> ColumnsRead => columnsRead();

    /// <summary>The constraint's own ON CONFLICT, or null.</summary>
    internal SqlConflictResolution? OnConflict { get; } = onConflict;

    /// <summary>A row's key, or null when it has none.</summary>
    internal SqlValue[]? KeyOf(long rowId, SqlValue[] row) => keyOf(rowId, row);

    /// <summary>
    /// The largest rowid of another row with an equal key, or null. Only a database file can hold two such rows; which of them
    /// SQLite finds depends on its index's pages, so this is Snip's own choice (ADR-0172). Unless the key is null, this
    /// computes the keys of the rows that have not needed one yet.
    /// </summary>
    /// <exception cref="SqlException">
    /// The key of one of those rows cannot be computed, so whether it is equal is not known. The index is as it was.
    /// </exception>
    internal long? FindConflict(SqlValue[]? key, long? exceptRowId)
    {
        if (key is null)
        {
            return null;
        }

        ComputeMissingKeys();
        if (!rowIdsByKey.TryGetValue(key, out SortedSet<long>? candidates))
        {
            return null;
        }

        foreach (long candidate in candidates.Reverse())
        {
            if (candidate != exceptRowId)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>The rowids of every row with this key, which has no NULL; only a database file can hold more than one.</summary>
    /// <exception cref="SqlException">The key of a row cannot be computed.</exception>
    internal IEnumerable<long> FindAll(SqlValue[] key)
    {
        ComputeMissingKeys();
        return rowIdsByKey.TryGetValue(key, out SortedSet<long>? rowIds) ? rowIds : [];
    }

    /// <summary>Holds later rows to the key of a row it does not have, without computing the key yet.</summary>
    internal void Add(long rowId, SqlValue[] row) => rowsWithoutKeys.Add(rowId, row);

    /// <summary>Forgets a row's key, computed or not.</summary>
    internal void Remove(long rowId)
    {
        if (rowsWithoutKeys.Remove(rowId) || !keysByRowId.Remove(rowId, out SqlValue[]? key))
        {
            return;
        }

        SortedSet<long> rowIds = rowIdsByKey[key];
        rowIds.Remove(rowId);
        if (rowIds.Count == 0)
        {
            rowIdsByKey.Remove(key);
        }
    }

    private void ComputeMissingKeys()
    {
        if (rowsWithoutKeys.Count == 0)
        {
            return;
        }

        // All before any is kept: when one fails, every row still waits for its key.
        (long RowId, SqlValue[]? Key)[] computed = [.. rowsWithoutKeys.Select(row => (row.Key, keyOf(row.Key, row.Value)))];

        // Not Clear, which takes time in proportion to the most rows the dictionary ever held, for every row inserted later.
        rowsWithoutKeys = [];
        foreach ((long rowId, SqlValue[]? key) in computed)
        {
            if (key is not null)
            {
                Keep(rowId, key);
            }
        }
    }

    private void Keep(long rowId, SqlValue[] key)
    {
        keysByRowId.Add(rowId, key);
        if (!rowIdsByKey.TryGetValue(key, out SortedSet<long>? rowIds))
        {
            rowIds = [];
            rowIdsByKey.Add(key, rowIds);
        }

        rowIds.Add(rowId);
    }
}
