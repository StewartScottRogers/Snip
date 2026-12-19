namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>A subquery in a FROM clause, <c>(SELECT ...) [AS alias]</c>.</summary>
/// <param name="Select">The subquery.</param>
/// <param name="Alias">The alias, without quotes, or null.</param>
public sealed record SqlSubquerySource(SqlSelectStatement Select, string? Alias) : SqlTableSource;
