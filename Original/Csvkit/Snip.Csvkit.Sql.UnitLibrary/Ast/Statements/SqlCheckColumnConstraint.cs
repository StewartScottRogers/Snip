namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>CHECK (condition)</c> on a column.</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Condition">The condition.</param>
/// <param name="Text">The condition as written between its parentheses, which SQLite names an unnamed CHECK by in
/// <c>CHECK constraint failed: text</c> (observed).</param>
public sealed record SqlCheckColumnConstraint(string? Name, SqlExpression Condition, string Text) : SqlColumnConstraint(Name);
