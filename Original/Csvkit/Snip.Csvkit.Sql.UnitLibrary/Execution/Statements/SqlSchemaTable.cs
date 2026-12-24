using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A table as <see cref="SqlCatalogue"/> lists it.</summary>
public sealed class SqlSchemaTable : SqlSchemaObject
{
    private readonly SqlTable table;
    private readonly int[] recorded;
    private readonly bool recordIsRow;

    /// <summary>Lists a table.</summary>
    internal SqlSchemaTable(SqlTable table)
        : base(table.Name, table.Name, table.Sql)
    {
        this.table = table;
        recorded = table.RecordColumns;
        recordIsRow = recorded.SequenceEqual(Enumerable.Range(0, table.Columns.Count));
    }

    /// <inheritdoc/>
    public override string Type => "table";

    /// <summary>The columns in declared order.</summary>
    public IReadOnlyList<SqlTableColumn> Columns => table.Contents.Columns;

    /// <summary>
    /// The position in <see cref="Rows"/> of the INTEGER PRIMARY KEY column, whose value in every row is the rowid (a
    /// database file stores NULL there, <c>fileformat2.html</c> 2.3), or null.
    /// </summary>
    public int? RowIdColumn => table.Key.AliasColumn is int column ? Array.IndexOf(recorded, column) : null;

    /// <summary>
    /// What orders the rows of a WITHOUT ROWID table: its PRIMARY KEY's terms, one for each of the first values of a row in
    /// <see cref="Rows"/> (<c>fileformat2.html</c> 2.4). Null for a rowid table.
    /// </summary>
    public IReadOnlyList<SqlIndexTerm>? KeyTerms => table.PrimaryKey?.Index.Keys.EntryTerms;

    /// <summary>
    /// A copy of the rows, in scan order, each with the values a database file's record holds, in the record's order: one for
    /// each column but the VIRTUAL generated ones (<c>fileformat2.html</c> 2.1), which are not computed for it. In a WITHOUT
    /// ROWID table the PRIMARY KEY's come first, and every rowid is 0.
    /// </summary>
    public IReadOnlyList<SqlTableRow> Rows =>
        [.. table.RowIds.Select(rowId => new SqlTableRow(table.PrimaryKey is null ? rowId : 0, Recorded(table.FindRow(rowId)!)))];

    // The row itself where it is the record: a reader may then know an unchanged row by its reference.
    private SqlValue[] Recorded(SqlValue[] row) => recordIsRow ? row : [.. recorded.Select(column => row[column])];
}
