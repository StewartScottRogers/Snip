namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// <c>[WITH ...] INSERT [OR algorithm] INTO table [AS alias] [(columns)] VALUES ... | select | DEFAULT VALUES
/// [upsert] [RETURNING ...]</c>, or <c>REPLACE INTO ...</c> (sqlite.org <c>lang_insert.html</c>).
/// </summary>
/// <param name="With">The common table expressions, or empty.</param>
/// <param name="OrConflict">The <c>OR</c> algorithm (<see cref="SqlConflictResolution.Replace"/> for <c>REPLACE INTO</c>), or null.</param>
/// <param name="Table">The table's name.</param>
/// <param name="Alias">The alias, or null.</param>
/// <param name="Columns">The column names, or empty for every column in order.</param>
/// <param name="Source">The rows: a SELECT, a VALUES body being one; or null for <c>DEFAULT VALUES</c>.</param>
/// <param name="Upserts">The upsert clauses, or empty.</param>
/// <param name="Returning">The <c>RETURNING</c> columns, or empty.</param>
public sealed record SqlInsertStatement(SqlList<SqlCommonTableExpression> With, SqlConflictResolution? OrConflict, SqlQualifiedName Table, string? Alias, SqlList<string> Columns, SqlSelectStatement? Source, SqlList<SqlUpsertClause> Upserts, SqlList<SqlResultColumn> Returning) : SqlStatement;
