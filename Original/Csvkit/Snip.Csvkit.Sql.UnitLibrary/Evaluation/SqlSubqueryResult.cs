using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>What a subquery or the table on the right of <c>IN</c> returned.</summary>
/// <param name="Columns">The result columns, at least one.</param>
/// <param name="Rows">Every row, each with one value per column, in order.</param>
public sealed record SqlSubqueryResult(IReadOnlyList<SqlSubqueryColumn> Columns, IReadOnlyList<IReadOnlyList<SqlValue>> Rows);
