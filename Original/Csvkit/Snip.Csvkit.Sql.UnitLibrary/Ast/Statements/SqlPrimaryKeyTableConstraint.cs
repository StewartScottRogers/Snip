namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>PRIMARY KEY (columns) [ON CONFLICT ...]</c> on a table.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Columns">The key's columns.</param>
/// <param name="OnConflict">The <c>ON CONFLICT</c> algorithm, or null.</param>
public sealed record SqlPrimaryKeyTableConstraint(string? Name, SqlList<SqlIndexedColumn> Columns, SqlConflictResolution? OnConflict) : SqlTableConstraint(Name);
