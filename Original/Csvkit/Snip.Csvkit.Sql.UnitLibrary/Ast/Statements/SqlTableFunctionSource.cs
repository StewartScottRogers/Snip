namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>A table-valued function in a FROM clause, <c>name(arguments) [AS alias]</c> (sqlite.org <c>lang_select.html</c> section 8).</summary>
/// <param name="Function">The function's name.</param>
/// <param name="Arguments">The arguments, in order.</param>
/// <param name="Alias">The alias, without quotes, or null.</param>
public sealed record SqlTableFunctionSource(SqlQualifiedName Function, SqlList<SqlExpression> Arguments, string? Alias) : SqlTableSource;
