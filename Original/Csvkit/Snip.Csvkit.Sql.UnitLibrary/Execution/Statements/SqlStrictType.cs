using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The datatype of a column of a STRICT table (<c>stricttables.html</c> 2): INT, INTEGER, REAL, TEXT, BLOB or ANY. Every
/// value but NULL must have the type's storage class once the column's affinity is applied; ANY takes and converts nothing.
/// </summary>
internal sealed class SqlStrictType
{
    private static readonly SqlStrictType[] All =
    [
        new("INT", SqlAffinity.Integer, SqlStorageClass.Integer),
        new("INTEGER", SqlAffinity.Integer, SqlStorageClass.Integer),
        new("REAL", SqlAffinity.Real, SqlStorageClass.Real),
        new("TEXT", SqlAffinity.Text, SqlStorageClass.Text),
        new("BLOB", SqlAffinity.Blob, SqlStorageClass.Blob),
        new("ANY", SqlAffinity.Blob, null),
    ];

    private readonly SqlStorageClass? storageClass;

    private SqlStrictType(string name, SqlAffinity affinity, SqlStorageClass? storageClass)
    {
        Name = name;
        Affinity = affinity;
        this.storageClass = storageClass;
    }

    /// <summary>The type's name in upper case, as messages show it (observed).</summary>
    internal string Name { get; }

    /// <summary>The affinity applied to a value before its type is checked.</summary>
    internal SqlAffinity Affinity { get; }

    /// <summary>The type a declared type names, ASCII case ignored, or null when it is none of the six.</summary>
    internal static SqlStrictType? Find(string declaredType)
    {
        string name = SqlAsciiCase.ToUpper(declaredType);
        return Array.Find(All, type => type.Name == name);
    }

    /// <summary>
    /// Holds a row about to be written to its columns' types; a row of an ordinary table always passes. Observed: SQLite
    /// never checks a VIRTUAL column's type, and a STORED one's only in a table with a CHECK; here every STORED one is checked,
    /// as <c>PRAGMA integrity_check</c> finds fault with the file otherwise (ADR-0357).
    /// </summary>
    /// <param name="table">The table.</param>
    /// <param name="row">The row's values, with each column's affinity applied.</param>
    /// <exception cref="SqlException"><c>cannot store TEXT value in INT column t.a</c> for the first value of another type.</exception>
    internal static void RequireStorable(SqlTable table, SqlValue[] row)
    {
        for (int index = 0; index < row.Length; index++)
        {
            RequireStorable(table, table.Columns[index], row[index]);
        }
    }

    /// <summary>
    /// Holds the ordinary columns of a row to their types before its generated columns are computed from them. Observed: so a table
    /// with generated columns finds a wrong type before NOT NULL and before any conflict.
    /// </summary>
    /// <exception cref="SqlException"><c>cannot store TEXT value in INT column t.a</c> for the first value of another type.</exception>
    internal static void RequireOrdinaryStorable(SqlTable table, SqlValue[] row)
    {
        for (int index = 0; index < row.Length; index++)
        {
            if (!table.Columns[index].IsGenerated)
            {
                RequireStorable(table, table.Columns[index], row[index]);
            }
        }
    }

    private static void RequireStorable(SqlTable table, SqlColumnSchema column, SqlValue value)
    {
        if (column is { IsVirtual: false, StrictType: SqlStrictType type } && !type.Holds(value))
        {
            throw new SqlException(
                $"cannot store {NameOf(value.StorageClass)} value in {type.Name} column {table.Name}.{column.Name}",
                PythonSqliteErrorClass.IntegrityError);
        }
    }

    /// <summary>
    /// Holds a row read from a database file to its columns' types before any affinity converts it, so that no value of the
    /// file is changed unseen. A REAL column's whole numbers may be stored as integers (<c>fileformat2.html</c> 2.1).
    /// </summary>
    /// <exception cref="SqlException"><c>non-INT value in t.a</c>, as <c>PRAGMA integrity_check</c> says it (observed).</exception>
    internal static void RequireStored(SqlTable table, SqlValue[] row)
    {
        for (int index = 0; index < row.Length; index++)
        {
            if (table.Columns[index] is { IsVirtual: false, StrictType: SqlStrictType type } && !type.HoldsStored(row[index]))
            {
                throw new SqlException($"non-{type.Name} value in {table.Name}.{table.Columns[index].Name}");
            }
        }
    }

    private static string NameOf(SqlStorageClass storageClass) =>
        storageClass == SqlStorageClass.Integer ? "INT" : SqlAsciiCase.ToUpper(storageClass.ToString());

    private bool Holds(SqlValue value) => storageClass is null || value.IsNull || value.StorageClass == storageClass;

    private bool HoldsStored(SqlValue value) =>
        Holds(value) || (storageClass == SqlStorageClass.Real && value.StorageClass == SqlStorageClass.Integer);
}
