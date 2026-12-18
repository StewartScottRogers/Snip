namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// Two select bodies joined by a compound operator. The operators are left-associative and of equal precedence
/// (sqlite.org <c>lang_select.html</c> section 3), so <c>a UNION b EXCEPT c</c> has <c>a UNION b</c> on its left.
/// </summary>
/// <param name="Left">The left body.</param>
/// <param name="Operator">The operator.</param>
/// <param name="Right">The right body.</param>
public sealed record SqlCompoundSelect(SqlSelectBody Left, SqlCompoundOperator Operator, SqlSelectBody Right) : SqlSelectBody;
