using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary><c>EXISTS (SELECT ...)</c>; <c>NOT EXISTS</c> is <c>NOT</c> applied to it (sqlite.org <c>lang_expr.html</c> section 10).</summary>
/// <param name="Select">The subquery.</param>
public sealed record SqlExistsExpression(SqlSelectStatement Select) : SqlExpression;
