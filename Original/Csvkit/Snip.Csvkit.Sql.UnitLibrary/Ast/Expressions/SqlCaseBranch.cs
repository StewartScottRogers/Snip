namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>One <c>WHEN condition THEN result</c> of a <see cref="SqlCaseExpression"/>.</summary>
/// <param name="When">The condition, or the value compared with the CASE's operand.</param>
/// <param name="Then">The result when it matches.</param>
public sealed record SqlCaseBranch(SqlExpression When, SqlExpression Then);
