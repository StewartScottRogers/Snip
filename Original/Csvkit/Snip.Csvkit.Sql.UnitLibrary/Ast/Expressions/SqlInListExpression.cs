namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>a [NOT] IN (x, y, ...)</c>, the list possibly empty (sqlite.org <c>lang_expr.html</c> section 8).</summary>
/// <param name="Operand">The value tested.</param>
/// <param name="IsNegated">True for <c>NOT IN</c>.</param>
/// <param name="Values">The values in the parentheses.</param>
public sealed record SqlInListExpression(SqlExpression Operand, bool IsNegated, SqlList<SqlExpression> Values) : SqlExpression;
