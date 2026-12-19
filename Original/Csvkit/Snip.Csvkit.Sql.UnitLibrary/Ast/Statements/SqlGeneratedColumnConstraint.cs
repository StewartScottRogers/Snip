namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>[GENERATED ALWAYS] AS (expression) [STORED|VIRTUAL]</c> on a column (sqlite.org <c>gencol.html</c>).</summary>
/// <param name="Name">The constraint's name, or null.</param>
/// <param name="Expression">The expression that computes the column.</param>
/// <param name="IsStored">True for <c>STORED</c>; false for <c>VIRTUAL</c>, the default.</param>
public sealed record SqlGeneratedColumnConstraint(string? Name, SqlExpression Expression, bool IsStored) : SqlColumnConstraint(Name);
