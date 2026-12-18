using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A scalar subquery, <c>(SELECT ...)</c> (sqlite.org <c>lang_expr.html</c> section 11).</summary>
/// <param name="Select">The subquery.</param>
public sealed record SqlSubqueryExpression(SqlSelectStatement Select) : SqlExpression;
