namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>a [NOT] LIKE b [ESCAPE c]</c>, or the same with <c>GLOB</c>, <c>REGEXP</c> or <c>MATCH</c>.</summary>
/// <param name="Operator">The operator.</param>
/// <param name="IsNegated">True for the <c>NOT</c> form.</param>
/// <param name="Operand">The text matched, on the left.</param>
/// <param name="Pattern">The pattern, on the right.</param>
/// <param name="Escape">The <c>ESCAPE</c> expression, or null when there is none.</param>
public sealed record SqlPatternExpression(SqlPatternOperator Operator, bool IsNegated, SqlExpression Operand, SqlExpression Pattern, SqlExpression? Escape) : SqlExpression;
