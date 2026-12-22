using Snip.Csvkit.Sql.Session;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>A database file's contents.</summary>
/// <param name="Session">A session over the file's tables, rows, indexes and views, with no transaction open.</param>
/// <param name="NotLoaded">
/// The schema objects the session does not hold: triggers, the <c>sqlite_stat</c> tables ANALYZE makes, and any view whose
/// text the session cannot run or could not give back as it was. A
/// caller that writes the session back to a file would lose them.
/// </param>
public sealed record SqliteDatabase(SqlSession Session, IReadOnlyList<SqliteSchemaEntry> NotLoaded);
