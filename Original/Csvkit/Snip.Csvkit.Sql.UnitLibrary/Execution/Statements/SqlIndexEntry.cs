using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One entry of an index.</summary>
/// <param name="Key">One value per indexed term.</param>
/// <param name="RowId">The rowid of the row it is for.</param>
public sealed record SqlIndexEntry(IReadOnlyList<SqlValue> Key, long RowId);
