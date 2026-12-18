namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>A result column computed by an expression, optionally named by <c>AS alias</c>.</summary>
/// <param name="Expression">The expression.</param>
/// <param name="Alias">The alias, without quotes, or null.</param>
/// <param name="Text">
/// The expression exactly as written, from its first token to its last: SQLite names an unaliased result column by
/// it (<c>a+1</c> stays <c>a+1</c>, <c>a + 1</c> stays <c>a + 1</c>).
/// </param>
public sealed record SqlExpressionResultColumn(SqlExpression Expression, string? Alias, string Text) : SqlResultColumn;
