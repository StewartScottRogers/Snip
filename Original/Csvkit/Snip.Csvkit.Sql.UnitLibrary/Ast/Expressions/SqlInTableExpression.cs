namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>
/// <c>a [NOT] IN table</c>, or <c>a [NOT] IN function(arguments)</c> for a table-valued function (sqlite.org
/// <c>lang_expr.html</c> section 8).
/// </summary>
/// <param name="Operand">The value tested.</param>
/// <param name="IsNegated">True for <c>NOT IN</c>.</param>
/// <param name="Table">The table or table-valued function's name.</param>
/// <param name="Arguments">The function's arguments, or null when the name is a table's (no parentheses follow it).</param>
public sealed record SqlInTableExpression(SqlExpression Operand, bool IsNegated, SqlQualifiedName Table, SqlList<SqlExpression>? Arguments) : SqlExpression;
