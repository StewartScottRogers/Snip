using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>PRIMARY KEY [ASC|DESC] [ON CONFLICT ...] [AUTOINCREMENT]</c> on a column.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Direction">The direction.</param>
/// <param name="OnConflict">The <c>ON CONFLICT</c> algorithm, or null.</param>
/// <param name="IsAutoincrement">True for <c>AUTOINCREMENT</c>.</param>
public sealed record SqlPrimaryKeyColumnConstraint(string? Name, SqlSortDirection Direction, SqlConflictResolution? OnConflict, bool IsAutoincrement) : SqlColumnConstraint(Name);
