using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One entry of an index.</summary>
/// <param name="Values">
/// The values of its record in a database file (<c>fileformat2.html</c> 2.5): one per indexed term, then what names the row it is
/// for, its rowid or what the terms leave out of a WITHOUT ROWID table's PRIMARY KEY.
/// </param>
public sealed record SqlIndexEntry(IReadOnlyList<SqlValue> Values);
