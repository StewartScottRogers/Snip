using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A table as <see cref="SqlCatalogue"/> lists it.</summary>
public sealed class SqlSchemaTable : SqlSchemaObject
{
    private readonly SqlTable table;

    /// <summary>Lists a table.</summary>
    internal SqlSchemaTable(SqlTable table)
        : base(table.Name, table.Name, table.Sql)
    {
        this.table = table;
    }

    /// <inheritdoc/>
    public override string Type => "table";

    /// <summary>The columns in declared order.</summary>
    public IReadOnlyList<SqlTableColumn> Columns => table.Contents.Columns;

    /// <summary>
    /// The position of the INTEGER PRIMARY KEY column, whose value in every row is the rowid (a database file stores NULL
    /// there, <c>fileformat2.html</c> 2.3), or null.
    /// </summary>
    public int? RowIdColumn => table.Key.AliasColumn;

    /// <summary>A copy of the rows, in rowid order.</summary>
    public IReadOnlyList<SqlTableRow> Rows => [.. table.RowIds.Select(rowId => new SqlTableRow(rowId, table.FindRow(rowId)!))];
}
