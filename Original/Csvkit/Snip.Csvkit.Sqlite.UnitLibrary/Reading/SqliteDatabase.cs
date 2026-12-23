using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>A database file's contents.</summary>
/// <param name="Session">A session over the file's tables, rows, indexes and views, with no transaction open.</param>
/// <param name="NotLoaded">
/// The schema objects that are neither in the session nor in <see cref="Kept"/>: any view whose text the session cannot run
/// or could not give back as it was, and any trigger or <c>sqlite_stat</c> table that is damaged or contradicts its schema
/// row. A caller that writes the session back to a file would lose them.
/// </param>
public sealed record SqliteDatabase(SqlSession Session, IReadOnlyList<SqliteSchemaEntry> NotLoaded)
{
    /// <summary>The triggers and ANALYZE's results, which the session does not hold but a file written from it must.</summary>
    internal SqliteKeptObjects Kept { get; init; } = SqliteKeptObjects.None;
}
