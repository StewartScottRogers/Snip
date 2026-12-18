namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A reference to a column: <c>name</c>, <c>table.name</c> or <c>schema.table.name</c>.</summary>
/// <param name="Schema">The schema name, or null.</param>
/// <param name="Table">The table name or alias, or null.</param>
/// <param name="Name">The column name, without quotes, in the case it was written.</param>
/// <param name="IsDoubleQuoted">
/// True when an unqualified name was written in "double quotes". SQLite reads such a name that matches no column as a
/// string literal instead (sqlite.org <c>quirks.html</c> section 8), so the evaluator needs to know.
/// </param>
public sealed record SqlColumnExpression(string? Schema, string? Table, string Name, bool IsDoubleQuoted) : SqlExpression;
