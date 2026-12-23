using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// A table of ANALYZE's results (<c>fileformat2.html</c> 2.6.3 to 2.6.6). The session does not hold it, so its rows are kept
/// as the file has them.
/// </summary>
/// <param name="Entry">Its schema row.</param>
/// <param name="Rows">Its rows, in rowid order.</param>
internal sealed record SqliteStatisticsTable(SqliteSchemaEntry Entry, IReadOnlyList<SqliteTableRow> Rows)
{
    private const int TableNameColumn = 0;
    private const int IndexNameColumn = 1;

    // SQLite always makes them with these texts, so a table with another is something else.
    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        ["sqlite_stat1"] = "CREATE TABLE sqlite_stat1(tbl,idx,stat)",
        ["sqlite_stat2"] = "CREATE TABLE sqlite_stat2(tbl,idx,sampleno,sample)",
        ["sqlite_stat3"] = "CREATE TABLE sqlite_stat3(tbl,idx,neq,nlt,ndlt,sample)",
        ["sqlite_stat4"] = "CREATE TABLE sqlite_stat4(tbl,idx,neq,nlt,ndlt,sample)",
    };

    /// <summary>Whether a schema row is exactly what SQLite writes for one of these tables.</summary>
    internal static bool IsOne(SqliteSchemaEntry entry) =>
        entry.Type == "table" && entry.TableName == entry.Name && Texts.GetValueOrDefault(entry.Name) is string text && entry.Sql == text;

    /// <summary>
    /// The table without the rows about tables and indexes that were dropped, which DROP TABLE and DROP INDEX delete
    /// (observed: by the exact name). The table itself stays when none is left (observed).
    /// </summary>
    internal SqliteStatisticsTable Without(IReadOnlySet<string> tables, IReadOnlySet<string> indexes) =>
        this with { Rows = [.. Rows.Where(row => !IsNamed(row, TableNameColumn, tables) && !IsNamed(row, IndexNameColumn, indexes))] };

    private static bool IsNamed(SqliteTableRow row, int column, IReadOnlySet<string> names) =>
        column < row.Values.Length && row.Values[column].StorageClass == SqlStorageClass.Text && names.Contains(row.Values[column].Text);
}
