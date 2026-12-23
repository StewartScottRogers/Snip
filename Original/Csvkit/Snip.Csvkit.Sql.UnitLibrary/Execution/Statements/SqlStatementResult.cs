using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What a statement other than SELECT did.</summary>
/// <param name="RowsWritten">The rows it inserted, updated or deleted (<c>changes()</c>); 0 for any other statement.</param>
/// <param name="Returned">The columns and rows of its RETURNING clause (<c>lang_returning.html</c>), or null without one.</param>
public sealed record SqlStatementResult(int RowsWritten, SqlSelectResult? Returned);
