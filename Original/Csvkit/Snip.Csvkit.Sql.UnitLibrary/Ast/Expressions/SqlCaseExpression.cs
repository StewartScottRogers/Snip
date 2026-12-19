namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>CASE [operand] WHEN ... THEN ... [ELSE ...] END</c> (sqlite.org <c>lang_expr.html</c> section 7).</summary>
/// <param name="Operand">The value each WHEN is compared with, or null for the form whose WHENs are conditions.</param>
/// <param name="Branches">The WHEN branches, at least one, in order.</param>
/// <param name="Else">The ELSE result, or null when there is none.</param>
public sealed record SqlCaseExpression(SqlExpression? Operand, SqlList<SqlCaseBranch> Branches, SqlExpression? Else) : SqlExpression;
