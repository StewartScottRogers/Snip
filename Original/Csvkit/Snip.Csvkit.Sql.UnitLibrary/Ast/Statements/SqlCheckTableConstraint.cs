namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>CHECK (condition)</c> on a table.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Condition">The condition.</param>
public sealed record SqlCheckTableConstraint(string? Name, SqlExpression Condition) : SqlTableConstraint(Name);
