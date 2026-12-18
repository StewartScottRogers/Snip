namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A binary operator applied to its two operands, such as <c>a + b</c> or <c>a IS NOT b</c>.</summary>
/// <param name="Operator">The operator.</param>
/// <param name="Left">The left operand.</param>
/// <param name="Right">The right operand.</param>
public sealed record SqlBinaryExpression(SqlBinaryOperator Operator, SqlExpression Left, SqlExpression Right) : SqlExpression;
