using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One table or subquery of a FROM clause, as name resolution sees it.</summary>
/// <param name="Name">The name a column reference qualifies it by: its alias, else a table's name; null for a subquery without one.</param>
/// <param name="Qualifier">
/// What a <c>*</c> expansion qualifies its columns by, as SQLite's ambiguity message shows it (observed): a table's schema
/// as written, else <c>main</c>; <c>*</c> for a subquery.
/// </param>
/// <param name="AnswersToSchema">
/// True for a table, which <c>schema.name.column</c> also reaches by its alias or name (observed: <c>main.x.a</c> reaches
/// <c>t AS x</c>); false for a subquery.
/// </param>
/// <param name="Columns">Its columns.</param>
/// <param name="Offset">Where its first column sits in a row of the whole FROM clause.</param>
internal sealed record SqlSource(string? Name, string Qualifier, bool AnswersToSchema, IReadOnlyList<SqlTableColumn> Columns, int Offset)
{
    /// <summary>The definition of a rowid that is no column: named <c>rowid</c> however it is written (observed).</summary>
    private static readonly SqlTableColumn RowId = new("rowid", SqlAffinity.Integer, SqlCollations.Binary);

    /// <summary>
    /// Which of its values <c>rowid</c>, <c>oid</c> and <c>_rowid_</c> read when no column has the name: the INTEGER PRIMARY
    /// KEY column's, or the one after the last column's, where a scan puts the rowid; null when it has none to read.
    /// </summary>
    internal int? RowIdIndex { get; init; }

    /// <summary>What computes a VIRTUAL generated column the first time a row's is read; null for a source that has none.</summary>
    internal SqlVirtualColumnReader? VirtualColumns { get; init; }

    /// <summary>How many values it takes in a row: one per column, then the rowid's when that is no column.</summary>
    internal int Width => RowIdIndex == Columns.Count ? Columns.Count + 1 : Columns.Count;

    /// <summary>Its columns as references reach them, each at its own place in the row.</summary>
    internal IEnumerable<SqlBoundColumn> BoundColumns() => Columns.Select((column, index) => new SqlBoundColumn(this, column, [Offset + index]));

    /// <summary>
    /// The rowid as a reference reaches it, or null when it has none to read: named by the INTEGER PRIMARY KEY column, else
    /// <c>rowid</c>, and compared as BINARY whatever that column's collation (observed).
    /// </summary>
    internal SqlBoundColumn? BoundRowId() => RowIdIndex is int index
        ? new SqlBoundColumn(this, index < Columns.Count ? RowId with { Name = Columns[index].Name } : RowId, [Offset + index])
        : null;

    /// <summary>The value at one of its places in a row of the whole FROM clause.</summary>
    /// <exception cref="SqlException">A VIRTUAL column's expression fails for the row.</exception>
    internal SqlValue ValueIn(SqlValue[] row, int slot) => row[slot] ?? VirtualColumns!(row, Offset, slot - Offset);

    /// <summary>True when a reference qualified by <paramref name="table"/> (and <paramref name="schema"/>, if any) reaches it.</summary>
    internal bool AnswersTo(string? schema, string table) =>
        Name is not null && SqlNames.Match(Name, table) && (schema is null || (AnswersToSchema && SqlNames.Match(Qualifier, schema)));

    /// <summary>True when it has a column of that name.</summary>
    internal bool HasColumn(string name) => Columns.Any(column => SqlNames.Match(column.Name, name));
}
