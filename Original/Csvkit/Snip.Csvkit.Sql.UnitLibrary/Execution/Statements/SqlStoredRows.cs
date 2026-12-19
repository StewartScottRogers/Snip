using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A row as a table stores it (<c>datatype3.html</c> 3).</summary>
internal static class SqlStoredRows
{
    /// <summary>Applies each column's affinity, and puts the rowid in its INTEGER PRIMARY KEY column.</summary>
    internal static void Store(SqlTable table, long rowId, SqlValue[] row)
    {
        for (int column = 0; column < row.Length; column++)
        {
            row[column] = column == table.Key.AliasColumn
                ? SqlValue.FromInteger(rowId)
                : SqlAffinityConversion.Apply(row[column], table.Columns[column].Affinity);
        }
    }
}
