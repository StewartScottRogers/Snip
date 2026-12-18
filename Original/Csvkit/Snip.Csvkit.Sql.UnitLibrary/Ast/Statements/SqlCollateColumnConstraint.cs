namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>COLLATE name</c> on a column: its default collating sequence.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Collation">The collating sequence's name, without quotes.</param>
public sealed record SqlCollateColumnConstraint(string? Name, string Collation) : SqlColumnConstraint(Name);
