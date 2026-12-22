using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// Reads a SQLite 3 database file, as <c>fileformat2.html</c> describes it, into a <see cref="SqlSession"/>. The file is
/// untrusted: it is read whole and well-formed, or not at all.
/// </summary>
public static class SqliteDatabaseReader
{
    /// <summary>Reads the whole database. An empty file is an empty database, as it is to SQLite.</summary>
    /// <param name="file">The file, which must be seekable; it is left open.</param>
    /// <param name="clock">The new session's clock.</param>
    /// <returns>The session holding the tables, rows, indexes and views, and the schema objects it does not hold.</returns>
    /// <exception cref="SqlException">
    /// The file is not a database, is malformed or cut short, is in write-ahead-log mode, or holds a table or index the
    /// session cannot; the message says which.
    /// </exception>
    public static SqliteDatabase Read(Stream file, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(clock);
        if (!file.CanSeek)
        {
            throw new ArgumentException("The database file must be seekable.", nameof(file));
        }

        SqlSession session = new(clock);
        if (file.Length == 0)
        {
            return new SqliteDatabase(session, []);
        }

        SqliteDatabaseHeader header = SqliteDatabaseHeader.Read(file);
        SqliteTableRows rows = new(new SqlitePages(file, header), header.TextEncoding);
        SqliteSchemaEntry[] schema = [.. rows.Read(1).Select(row => SqliteSchemaEntry.FromRecord(row.Values))];
        return new SqliteDatabase(session, new SqliteSessionLoader(session, rows).Load(schema));
    }
}
