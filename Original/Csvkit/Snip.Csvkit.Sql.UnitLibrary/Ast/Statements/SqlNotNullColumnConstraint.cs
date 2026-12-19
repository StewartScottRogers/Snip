namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>NOT NULL [ON CONFLICT ...]</c> on a column.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="OnConflict">The <c>ON CONFLICT</c> algorithm, or null.</param>
public sealed record SqlNotNullColumnConstraint(string? Name, SqlConflictResolution? OnConflict) : SqlColumnConstraint(Name);
