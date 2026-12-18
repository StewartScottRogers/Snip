namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>The postfix <c>COLLATE</c> operator: <c>a COLLATE nocase</c> (sqlite.org <c>lang_expr.html</c> section 2).</summary>
/// <param name="Operand">The operand.</param>
/// <param name="Collation">The collating sequence's name, without quotes, in the case it was written.</param>
public sealed record SqlCollateExpression(SqlExpression Operand, string Collation) : SqlExpression;
