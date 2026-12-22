using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;
using Snip.Csvkit.Sqlite.Reading;

namespace Snip.Csvkit.Sqlite.UnitTests.Reading;

/// <summary>Reads built files, and writes their rows as text: values joined with <c>|</c>, each as <c>typeof:value</c>.</summary>
internal static class DatabaseFiles
{
    /// <summary>Reads a file's bytes.</summary>
    internal static SqliteDatabase Read(byte[] file) => SqliteDatabaseReader.Read(new MemoryStream(file), TimeProvider.System);

    /// <summary>The message of the error a file ends in.</summary>
    internal static string ErrorOf(byte[] file) => Assert.ThrowsExactly<SqlException>(() => Read(file)).Message;

    /// <summary>A query's rows.</summary>
    internal static string[] Query(SqliteDatabase database, string sql) =>
        [.. database.Session.Execute(sql).Rows.Select(row => string.Join('|', row.Select(Show)))];

    /// <summary>A table's rowids, which only UPDATE and DELETE can read (BL-446), found by overwriting a column with them.</summary>
    internal static string[] RowIds(SqliteDatabase database, string table, string column)
    {
        database.Session.Execute($"UPDATE {table} SET {column} = rowid");
        string[] rowIds = Query(database, $"SELECT {column} FROM {table}");
        database.Session.Rollback();
        return rowIds;
    }

    /// <summary>The file with bytes at an offset of a page replaced.</summary>
    internal static byte[] Patch(byte[] file, int offset, params byte[] bytes)
    {
        byte[] patched = [.. file];
        bytes.CopyTo(patched, offset);
        return patched;
    }

    /// <summary>A value as <c>typeof:value</c>.</summary>
    internal static string Show(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "null",
        SqlStorageClass.Integer => FormattableString.Invariant($"integer:{value.Integer}"),
        SqlStorageClass.Real => FormattableString.Invariant($"real:{value.Real:R}"),
        SqlStorageClass.Text => $"text:{value.Text}",
        _ => $"blob:{Convert.ToHexString(value.Blob.Span)}",
    };
}
