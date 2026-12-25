using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>Rowids given and chosen (<c>lang_createtable.html</c> 3.5, <c>autoinc.html</c>).</summary>
internal static class SqlRowIds
{
    /// <summary>What a BEFORE INSERT trigger reads as the rowid of a row that is not given one (observed).</summary>
    internal const long NotChosen = -1;

    /// <summary>
    /// A rowid written into a row: the value as an INTEGER column stores it, which must be an integer, else
    /// <c>datatype mismatch</c> (observed: <c>'8'</c>, <c>9.0</c> and <c>'1e1'</c> are taken; <c>9.5</c>, <c>'abc'</c>,
    /// <c>x'31'</c> and <c>1e30</c> are not).
    /// </summary>
    internal static long FromValue(SqlValue value)
    {
        SqlValue stored = SqlAffinityConversion.Apply(value, SqlAffinity.Integer);
        return stored.StorageClass == SqlStorageClass.Integer ? stored.Integer : throw new SqlException("datatype mismatch", PythonSqliteErrorClass.IntegrityError);
    }

    /// <summary>
    /// The rowid a new row without one takes. Without AUTOINCREMENT: one more than the largest, 1 in an empty table;
    /// after the largest possible, the lowest unused positive rowid (SQLite tries random ones). With AUTOINCREMENT: one
    /// more than the largest the table ever held, and <c>database or disk is full</c> past the largest possible. In a WITHOUT
    /// ROWID table it is the number this library gives the row.
    /// </summary>
    internal static long Next(SqlCatalogue catalogue, SqlTable table)
    {
        long largest = table.LargestRowId ?? 0;
        if (table.Key.IsAutoincrement)
        {
            largest = Math.Max(largest, SqlSequence.Read(catalogue, table));
            return largest < long.MaxValue ? largest + 1 : throw new SqlException("database or disk is full");
        }

        return largest < long.MaxValue ? largest + 1 : LowestUnused(table);
    }

    private static long LowestUnused(SqlTable table)
    {
        long candidate = 1;
        while (table.FindRow(candidate) is not null)
        {
            candidate++;
        }

        return candidate;
    }
}
