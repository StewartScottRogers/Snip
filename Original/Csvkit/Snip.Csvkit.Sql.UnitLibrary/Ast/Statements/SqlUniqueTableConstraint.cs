namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>UNIQUE (columns) [ON CONFLICT ...]</c> on a table.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Columns">The columns that are unique together.</param>
/// <param name="OnConflict">The <c>ON CONFLICT</c> algorithm, or null.</param>
public sealed record SqlUniqueTableConstraint(string? Name, SqlList<SqlIndexedColumn> Columns, SqlConflictResolution? OnConflict) : SqlTableConstraint(Name);
