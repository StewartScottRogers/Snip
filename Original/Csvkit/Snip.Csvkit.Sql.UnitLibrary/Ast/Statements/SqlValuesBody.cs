namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>VALUES (a, b), (c, d)</c> (sqlite.org <c>lang_select.html</c> section 6).</summary>
/// <param name="Rows">The rows, each a list of the same number of values.</param>
public sealed record SqlValuesBody(SqlList<SqlList<SqlExpression>> Rows) : SqlSelectBody;
