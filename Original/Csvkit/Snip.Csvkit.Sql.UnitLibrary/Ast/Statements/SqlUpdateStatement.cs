namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// <c>[WITH ...] UPDATE [OR algorithm] table [AS alias] SET ... [FROM ...] [WHERE ...] [RETURNING ...]</c>
/// (sqlite.org <c>lang_update.html</c>).
/// </summary>
/// <param name="With">The common table expressions, or empty.</param>
/// <param name="OrConflict">The <c>OR</c> algorithm, or null.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Alias">The alias, or null.</param>
/// <param name="Assignments">The <c>SET</c> assignments, one or more.</param>
/// <param name="From">The <c>FROM</c> clause's source, or null.</param>
/// <param name="Where">The <c>WHERE</c> condition, or null.</param>
/// <param name="Returning">The <c>RETURNING</c> columns, or empty.</param>
public sealed record SqlUpdateStatement(SqlList<SqlCommonTableExpression> With, SqlConflictResolution? OrConflict, SqlQualifiedName Table, string? Alias, SqlList<SqlAssignment> Assignments, SqlTableSource? From, SqlExpression? Where, SqlList<SqlResultColumn> Returning) : SqlStatement;
