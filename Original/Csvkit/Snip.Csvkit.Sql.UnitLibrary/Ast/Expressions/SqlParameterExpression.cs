namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>A parameter (sqlite.org <c>lang_expr.html</c> section 4).</summary>
/// <param name="Name">The parameter as written, prefix included: <c>?</c>, <c>?3</c>, <c>:name</c>, <c>@name</c> or <c>$name</c>.</param>
public sealed record SqlParameterExpression(string Name) : SqlExpression;
