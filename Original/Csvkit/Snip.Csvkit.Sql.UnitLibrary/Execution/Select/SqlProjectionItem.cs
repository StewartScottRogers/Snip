using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One column of a select core's result: an expression, or a column a <c>*</c> expanded to.</summary>
/// <param name="Output">The column as the result describes it.</param>
/// <param name="Expression">The expression, or null for a column of a <c>*</c>.</param>
/// <param name="Column">The column a <c>*</c> expanded to, or null for an expression.</param>
/// <param name="Alias">The expression's <c>AS</c> alias, or null.</param>
internal sealed record SqlProjectionItem(SqlSelectedColumn Output, SqlExpression? Expression, SqlBoundColumn? Column, string? Alias);
