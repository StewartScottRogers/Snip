namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>CAST(operand AS type-name)</c> (sqlite.org <c>lang_expr.html</c> section 13).</summary>
/// <param name="Operand">The value converted.</param>
/// <param name="TypeName">
/// The type name exactly as written, from its first token to its last (<c>VARCHAR (10)</c>), or empty when none is
/// given: SQLite accepts <c>CAST(x AS)</c>. The evaluator finds the affinity from it.
/// </param>
public sealed record SqlCastExpression(SqlExpression Operand, string TypeName) : SqlExpression;
