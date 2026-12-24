using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A row as a table stores it (<c>datatype3.html</c> 3).</summary>
internal static class SqlStoredRows
{
    /// <summary>
    /// Applies each ordinary column's affinity, puts the rowid in its INTEGER PRIMARY KEY column, and computes the generated
    /// columns from them, whatever the row has in their places.
    /// </summary>
    /// <exception cref="SqlException">A generated column's expression fails for the row, or a value it may read is not of its STRICT type.</exception>
    internal static void Store(SqlTable table, long rowId, SqlValue[] row)
    {
        ApplyAffinities(table, rowId, row, column => !column.IsGenerated);
        if (table.Generated is not null)
        {
            SqlStrictType.RequireOrdinaryStorable(table, row);
            table.Generated.ComputeAll(row);
        }
    }

    /// <summary>
    /// Applies the affinities of a row read from a database file, STORED columns' too, whose values SQLite reads and does not
    /// compute again (observed). A VIRTUAL column's place stays null until it is read.
    /// </summary>
    internal static void StoreAsRead(SqlTable table, long rowId, SqlValue[] row) =>
        ApplyAffinities(table, rowId, row, column => !column.IsVirtual);

    private static void ApplyAffinities(SqlTable table, long rowId, SqlValue[] row, Func<SqlColumnSchema, bool> isGiven)
    {
        for (int column = 0; column < row.Length; column++)
        {
            if (isGiven(table.Columns[column]))
            {
                row[column] = column == table.Key.AliasColumn
                    ? SqlValue.FromInteger(rowId)
                    : SqlAffinityConversion.Apply(row[column], table.Columns[column].Affinity);
            }
        }
    }
}
