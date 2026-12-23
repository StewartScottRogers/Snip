namespace Snip.Gdu.Storage.Sqlite;

/// <summary>A database file that is cut short or contradicts its format, with the message gdu's SQLite library gives.</summary>
internal sealed class SqliteCorruptException() : Exception("database disk image is malformed (11)");
