namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A prefix operator applied to its operand, such as <c>-a</c> or <c>NOT a</c>.</summary>
/// <param name="Operator">The operator.</param>
/// <param name="Operand">The operand.</param>
public sealed record SqlUnaryExpression(SqlUnaryOperator Operator, SqlExpression Operand) : SqlExpression;
