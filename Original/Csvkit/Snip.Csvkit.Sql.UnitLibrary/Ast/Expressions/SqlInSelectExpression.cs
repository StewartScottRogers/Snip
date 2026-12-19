using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>a [NOT] IN (SELECT ...)</c> (sqlite.org <c>lang_expr.html</c> section 8).</summary>
/// <param name="Operand">The value tested.</param>
/// <param name="IsNegated">True for <c>NOT IN</c>.</param>
/// <param name="Select">The subquery.</param>
public sealed record SqlInSelectExpression(SqlExpression Operand, bool IsNegated, SqlSelectStatement Select) : SqlExpression;
