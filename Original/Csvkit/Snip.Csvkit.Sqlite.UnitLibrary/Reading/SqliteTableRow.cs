using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>One decoded row: its rowid and the values its record holds, which may be fewer or more than its table's columns.</summary>
internal readonly record struct SqliteTableRow(long RowId, SqlValue[] Values);
