namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>A table or view named in a FROM clause, optionally with an alias.</summary>
/// <param name="Table">The table's name.</param>
/// <param name="Alias">The alias, without quotes, or null.</param>
public sealed record SqlTableReference(SqlQualifiedName Table, string? Alias) : SqlTableSource;
