namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A row value, <c>(a, b, ...)</c> with two or more values (sqlite.org <c>rowvalue.html</c>).</summary>
/// <param name="Values">The values, in order.</param>
public sealed record SqlRowValueExpression(SqlList<SqlExpression> Values) : SqlExpression;
