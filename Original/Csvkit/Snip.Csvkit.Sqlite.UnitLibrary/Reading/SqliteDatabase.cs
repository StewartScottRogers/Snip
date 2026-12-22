using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>A database file's contents.</summary>
/// <param name="Session">A session over the file's tables, rows and indexes, with no transaction open.</param>
/// <param name="NotLoaded">
/// The schema objects the session has no place for: views, triggers, and the <c>sqlite_stat</c> tables ANALYZE makes. A
/// caller that writes the session back to a file would lose them.
/// </param>
public sealed record SqliteDatabase(SqlSession Session, IReadOnlyList<SqliteSchemaEntry> NotLoaded);
