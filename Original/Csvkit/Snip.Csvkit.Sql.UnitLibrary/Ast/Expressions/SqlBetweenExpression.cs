namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>a [NOT] BETWEEN lower AND upper</c> (sqlite.org <c>lang_expr.html</c> section 6).</summary>
/// <param name="Operand">The value tested.</param>
/// <param name="IsNegated">True for <c>NOT BETWEEN</c>.</param>
/// <param name="Lower">The lower bound.</param>
/// <param name="Upper">The upper bound.</param>
public sealed record SqlBetweenExpression(SqlExpression Operand, bool IsNegated, SqlExpression Lower, SqlExpression Upper) : SqlExpression;
