namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One column of a CREATE TABLE: <c>name [type-name] [constraints]</c>.</summary>
/// <param name="Name">The column's name, without quotes.</param>
/// <param name="TypeName">The declared type exactly as written, or empty when none is given; its affinity comes from it.</param>
/// <param name="Constraints">The column's constraints, in order.</param>
public sealed record SqlColumnDefinition(string Name, string TypeName, SqlList<SqlColumnConstraint> Constraints);
