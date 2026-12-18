namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// <c>DEFAULT value</c> on a column: a literal, a signed number, or an expression in parentheses (sqlite.org
/// <c>lang_createtable.html</c>, "The DEFAULT clause").
/// </summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Value">The default value.</param>
public sealed record SqlDefaultColumnConstraint(string? Name, SqlExpression Value) : SqlColumnConstraint(Name);
