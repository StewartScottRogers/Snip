namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>One row of a table b-tree: its rowid, and its record still encoded.</summary>
internal readonly record struct SqliteTreeRow(long RowId, byte[] Payload);
