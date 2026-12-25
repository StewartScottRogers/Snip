using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// A table in the catalogue: its schema and its rows. A rowid table (<c>rowidtable.html</c>) has its rows by rowid and is scanned
/// in rowid order. An INTEGER PRIMARY KEY column is the rowid itself, so its value in a row is always the row's rowid. A WITHOUT
/// ROWID table (<c>withoutrowid.html</c>) is scanned in the order of its PRIMARY KEY; here its rows are numbered as they come,
/// and what is called a rowid is that number, which no statement and no file ever sees.
/// </summary>
internal sealed class SqlTable : SqlTableOrView, ISqlKeyedRows
{
    // The one whole REAL that is a rowid and that no affinity makes an INTEGER.
    private const double SmallestRowId = long.MinValue;

    private readonly Dictionary<long, SqlValue[]> rowsByRowId = [];
    private readonly SortedSet<long> rowIds;
    private long largestRowNumber;
    private SqlTableContents? contents;

    /// <summary>Creates an empty table.</summary>
    internal SqlTable(string schema, string name, IReadOnlyList<SqlColumnSchema> columns, SqlTableKey key, IReadOnlyList<SqlCheckRule> checks, string sql)
        : base(schema, name, sql)
    {
        Columns = columns;
        Key = key;
        Checks = checks;
        rowIds = new SortedSet<long>(Comparer<long>.Create(CompareInScanOrder));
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

    /// <summary>The key of a WITHOUT ROWID table, or null for a rowid table; set before the first row.</summary>
    internal SqlPrimaryKey? PrimaryKey { get; set; }

    /// <summary>
    /// The column each value of a row's record in a database file is of: none is a VIRTUAL generated one (<c>fileformat2.html</c>
    /// 2.1), and a WITHOUT ROWID table's begin with its key's (2.4).
    /// </summary>
    internal int[] RecordColumns
    {
        get
        {
            IEnumerable<int> recorded = Enumerable.Range(0, Columns.Count).Where(column => !Columns[column].IsVirtual);
            return PrimaryKey?.RecordColumnsFrom(recorded) ?? [.. recorded];
        }
    }

    /// <summary>
    /// What gives a VIRTUAL column's value in a row of the table that has null in its place, or null when no column is generated.
    /// </summary>
    internal SqlVirtualColumnReader? VirtualColumns => Generated is null ? null : Generated.Read;

    /// <summary>Whether it is no table but the rows of a view that a statement writes to, which INSTEAD OF triggers act on; they have no rowid.</summary>
    internal bool IsViewRows { get; init; }

    /// <summary>What the UNIQUE and PRIMARY KEY constraints' indexes, then the UNIQUE indexes, hold rows to, in the order they were made.</summary>
    internal List<SqlUniqueIndex> UniqueIndexes { get; } = [];

    /// <summary>The rowid's place among the columns: the INTEGER PRIMARY KEY's, else the one after the last.</summary>
    internal int RowIdPlace => Key.AliasColumn ?? Columns.Count;

    /// <inheritdoc/>
    int ISqlKeyedRows.Count => rowIds.Count;

    /// <inheritdoc/>
    IReadOnlyList<SqlRowKey> ISqlKeyedRows.Keys =>
        [.. HasRowIds ? [new SqlRowKey([new SqlRowKeyTerm(RowIdPlace, null)], true, FindByRowId)] : Array.Empty<SqlRowKey>(), .. UniqueIndexes.Where(index => index.Terms is not null).Select(KeyOf)];

    /// <summary>The rowids in scan order.</summary>
    internal IReadOnlyCollection<long> RowIds => rowIds;

    /// <summary>The largest rowid, or null when the table is empty; in a WITHOUT ROWID table the largest number a row ever had.</summary>
    internal long? LargestRowId => PrimaryKey is not null ? largestRowNumber : rowIds.Count == 0 ? null : rowIds.Max;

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
        new SqlLazyRows(() => [.. rowIds.Select(rowId => (IReadOnlyList<SqlValue>)rowsByRowId[rowId])]))
    {
        RowIdColumn = Key.AliasColumn,
        RowIds = PrimaryKey is null ? rowIds : null,
        KeyedRows = this,
        VirtualColumns = VirtualColumns,
    };

    private bool HasRowIds => PrimaryKey is null && !IsViewRows;

    /// <inheritdoc/>
    bool ISqlKeyedRows.IsComputed(int column) => column < Columns.Count && Columns[column].IsVirtual;

    /// <inheritdoc/>
    IReadOnlyList<SqlValue> ISqlKeyedRows.RowOf(long rowId) => rowsByRowId[rowId];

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

    /// <summary>Whether a name stands for the rowid: <c>rowid</c>, <c>oid</c> or <c>_rowid_</c>, unless a column takes it or the table has none.</summary>
    internal bool IsRowIdName(string name) => PrimaryKey is null && SqlRowIdNames.Has(name) && FindColumn(name) < 0;

    /// <summary>
    /// The row with this rowid, or null. In a row read from a database file the place of a VIRTUAL column may still be null:
    /// <see cref="ValueIn"/> reads any column.
    /// </summary>
    internal SqlValue[]? FindRow(long rowId) => rowsByRowId.GetValueOrDefault(rowId);

    /// <summary>
    /// The rowid of the row that is now where a row was found earlier in the statement, or null when none is: the row with its
    /// rowid, or in a WITHOUT ROWID table with its key. It may be another one, which a REPLACE put there.
    /// </summary>
    internal long? FindRowAt(long rowId, SqlValue[] found) =>
        PrimaryKey is not null ? PrimaryKey.FindRowLike(found) : rowsByRowId.ContainsKey(rowId) ? rowId : null;

    /// <summary>A column's value in a row of the table, computed if the row does not have it yet.</summary>
    /// <exception cref="SqlException">A VIRTUAL column's expression fails for the row.</exception>
    internal SqlValue ValueIn(SqlValue[] row, int column) => row[column] ?? Generated!.Read(row, 0, column);

    /// <summary>Stores a row under a rowid, replacing any row there, and gives it to every unique index, which computes its key when one is compared.</summary>
    /// <returns>The row it replaced, or null.</returns>
    internal SqlValue[]? Put(long rowId, SqlValue[] row)
    {
        SqlValue[]? previous = Remove(rowId);
        rowsByRowId[rowId] = row;
        rowIds.Add(rowId);
        largestRowNumber = Math.Max(largestRowNumber, rowId);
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
        if (!rowsByRowId.TryGetValue(rowId, out SqlValue[]? previous))
        {
            return null;
        }

        // Before the row itself, whose key says where in the order its number is.
        rowIds.Remove(rowId);
        rowsByRowId.Remove(rowId);
        foreach (SqlUniqueIndex index in UniqueIndexes)
        {
            index.Remove(rowId);
        }

        return previous;
    }

    private long[] FindByRowId(SqlValue[] key)
    {
        SqlValue number = SqlAffinityConversion.Apply(key[0], SqlAffinity.Integer);
        long? rowId = number.StorageClass switch
        {
            SqlStorageClass.Integer => number.Integer,
            SqlStorageClass.Real when number.Real == SmallestRowId => long.MinValue,
            _ => null,
        };
        return rowId is long found && rowsByRowId.ContainsKey(found) ? [found] : [];
    }

    private SqlRowKey KeyOf(SqlUniqueIndex index) => new(index.Terms!, false, key => [.. index.FindAll(key).Order(rowIds.Comparer)]);

    private int CompareInScanOrder(long left, long right)
    {
        int order = PrimaryKey is null ? 0 : PrimaryKey.Compare(rowsByRowId[left], rowsByRowId[right]);
        return order != 0 ? order : left.CompareTo(right);
    }
}
