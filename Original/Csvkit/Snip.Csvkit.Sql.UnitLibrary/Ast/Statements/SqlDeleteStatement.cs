namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>[WITH ...] DELETE FROM table [AS alias] [WHERE ...] [RETURNING ...]</c> (sqlite.org <c>lang_delete.html</c>).</summary>
/// <param name="With">The common table expressions, or empty.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Alias">The alias, or null.</param>
/// <param name="Where">The <c>WHERE</c> condition, or null.</param>
/// <param name="Returning">The <c>RETURNING</c> columns, or empty.</param>
public sealed record SqlDeleteStatement(SqlList<SqlCommonTableExpression> With, SqlQualifiedName Table, string? Alias, SqlExpression? Where, SqlList<SqlResultColumn> Returning) : SqlStatement;
