using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// A rowid table in the catalogue (<c>rowidtable.html</c>): its schema, and its rows by rowid, scanned in rowid order. An
/// INTEGER PRIMARY KEY column is the rowid itself, so its value in a row is always the row's rowid.
/// </summary>
internal sealed class SqlTable : SqlTableOrView
{
    private readonly Dictionary<long, SqlValue[]> rowsByRowId = [];
    private readonly SortedSet<long> rowIds = [];
    private SqlTableContents? contents;

    /// <summary>Creates an empty table.</summary>
    internal SqlTable(string schema, string name, IReadOnlyList<SqlColumnSchema> columns, SqlTableKey key, IReadOnlyList<SqlCheckRule> checks, string sql)
        : base(schema, name, sql)
    {
        Columns = columns;
        Key = key;
        Checks = checks;
    }

    /// <inheritdoc/>
    internal override string Kind => "table";

    /// <summary>The columns in declared order.</summary>
    internal IReadOnlyList<SqlColumnSchema> Columns { get; }

    /// <summary>The INTEGER PRIMARY KEY, if any, and how rowids are chosen.</summary>
    internal SqlTableKey Key { get; }

    /// <summary>The CHECK constraints, columns' first and then the table's, in declared order.</summary>
    internal IReadOnlyList<SqlCheckRule> Checks { get; }

    /// <summary>What computes the generated columns, or null when there are none.</summary>
    internal SqlGeneratedColumns? Generated { get; set; }

    /// <summary>
    /// What gives a VIRTUAL column's value in a row of the table that has null in its place, or null when no column is generated.
    /// </summary>
    internal SqlVirtualColumnReader? VirtualColumns => Generated is null ? null : Generated.Read;

    /// <summary>What the UNIQUE and PRIMARY KEY constraints' indexes, then the UNIQUE indexes, hold rows to, in the order they were made.</summary>
    internal List<SqlUniqueIndex> UniqueIndexes { get; } = [];

    /// <summary>The rowids in scan order.</summary>
    internal IReadOnlyCollection<long> RowIds => rowIds;

    /// <summary>The largest rowid, or null when the table is empty.</summary>
    internal long? LargestRowId => rowIds.Count == 0 ? null : rowIds.Max;

    /// <summary>
    /// The UNIQUE constraints and indexes in the order SQLite checks them: the latest made first, and those whose own
    /// ON CONFLICT is REPLACE last (observed: <c>a UNIQUE, b UNIQUE, c UNIQUE</c> fails on c first).
    /// </summary>
    internal IEnumerable<SqlUniqueIndex> UniqueIndexesInCheckOrder =>
        Enumerable.Reverse(UniqueIndexes).OrderBy(index => index.OnConflict == SqlConflictResolution.Replace);

    /// <summary>The columns as a SELECT executor reads them.</summary>
    internal IReadOnlyList<SqlTableColumn> SelectColumns => [.. Columns.Select(column => new SqlTableColumn(column.Name, column.Affinity, column.Collation))];

    /// <summary>The columns and rows as the SELECT executor reads them, made again only after a change.</summary>
    internal SqlTableContents Contents => contents ??= new SqlTableContents(
        SelectColumns,
        [.. rowIds.Select(rowId => (IReadOnlyList<SqlValue>)rowsByRowId[rowId])])
    {
        RowIdColumn = Key.AliasColumn,
        RowIds = rowIds,
        VirtualColumns = VirtualColumns,
    };

    /// <summary>
    /// Holds a statement to writing no row while the table has a trigger, whatever its event, columns or WHEN clause: nothing
    /// runs it, so what it does would be missing. Observed: a BEFORE trigger runs even for a row that OR IGNORE or ON CONFLICT
    /// then skips, and none runs for a statement with no row. So this is called with at least one row to write, before the first.
    /// </summary>
    /// <exception cref="SqlException">The table has a trigger; the message, which is Snip's own, names both.</exception>
    internal void RequireNoTrigger()
    {
        if (Triggers.Count > 0)
        {
            throw new SqlException($"cannot write to table {SqlPrintableName.Of(Name)}: Snip does not run its trigger {SqlPrintableName.Of(Triggers[0].Name)}");
        }
    }

    /// <summary>The position of the column with this name, or -1.</summary>
    internal int FindColumn(string name)
    {
        for (int index = 0; index < Columns.Count; index++)
        {
            if (SqlNameComparer.Instance.Equals(Columns[index].Name, name))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Whether a name stands for the rowid: <c>rowid</c>, <c>oid</c> or <c>_rowid_</c>, unless a column takes it.</summary>
    internal bool IsRowIdName(string name) => SqlRowIdNames.Has(name) && FindColumn(name) < 0;

    /// <summary>
    /// The row with this rowid, or null. In a row read from a database file the place of a VIRTUAL column may still be null:
    /// <see cref="ValueIn"/> reads any column.
    /// </summary>
    internal SqlValue[]? FindRow(long rowId) => rowsByRowId.GetValueOrDefault(rowId);

    /// <summary>A column's value in a row of the table, computed if the row does not have it yet.</summary>
    /// <exception cref="SqlException">A VIRTUAL column's expression fails for the row.</exception>
    internal SqlValue ValueIn(SqlValue[] row, int column) => row[column] ?? Generated!.Read(row, 0, column);

    /// <summary>Stores a row under a rowid, replacing any row there, and keeps every unique index in step.</summary>
    /// <returns>The row it replaced, or null.</returns>
    internal SqlValue[]? Put(long rowId, SqlValue[] row)
    {
        SqlValue[]? previous = Remove(rowId);
        rowsByRowId[rowId] = row;
        rowIds.Add(rowId);
        foreach (SqlUniqueIndex index in UniqueIndexes)
        {
            index.Add(rowId, row);
        }

        return previous;
    }

    /// <summary>Removes the row with this rowid, if there is one.</summary>
    /// <returns>The row removed, or null.</returns>
    internal SqlValue[]? Remove(long rowId)
    {
        contents = null;
        if (!rowsByRowId.Remove(rowId, out SqlValue[]? previous))
        {
            return null;
        }

        rowIds.Remove(rowId);
        foreach (SqlUniqueIndex index in UniqueIndexes)
        {
            index.Remove(rowId);
        }

        return previous;
    }
}
