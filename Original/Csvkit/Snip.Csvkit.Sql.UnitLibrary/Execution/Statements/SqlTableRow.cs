using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One row of a table.</summary>
/// <param name="RowId">The row's rowid (<c>rowidtable.html</c>); it means nothing in a WITHOUT ROWID table.</param>
/// <param name="Values">One value per column, as stored.</param>
public sealed record SqlTableRow(long RowId, IReadOnlyList<SqlValue> Values);
