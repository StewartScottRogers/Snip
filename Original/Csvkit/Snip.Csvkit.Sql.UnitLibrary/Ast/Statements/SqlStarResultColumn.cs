namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>*</c>, every column of every source, or <c>table.*</c>, every column of one.</summary>
/// <param name="Table">The table name or alias before <c>.*</c>, or null for a bare <c>*</c>.</param>
public sealed record SqlStarResultColumn(string? Table) : SqlResultColumn;
