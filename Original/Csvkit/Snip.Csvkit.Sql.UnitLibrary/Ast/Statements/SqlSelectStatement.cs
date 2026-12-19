using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// A SELECT statement (sqlite.org <c>lang_select.html</c>): common table expressions, a body of one or more compound
/// parts, then ORDER BY and LIMIT, which apply to the whole. A subquery is one too.
/// </summary>
/// <param name="With">The <c>WITH</c> clause's common table expressions, or empty.</param>
/// <param name="Body">The select core, VALUES or compound select.</param>
/// <param name="OrderBy">The <c>ORDER BY</c> terms, or empty.</param>
/// <param name="Limit">The <c>LIMIT</c> expression, or null.</param>
/// <param name="Offset">The <c>OFFSET</c> expression (or the first of <c>LIMIT a, b</c>), or null.</param>
public sealed record SqlSelectStatement(SqlList<SqlCommonTableExpression> With, SqlSelectBody Body, SqlList<SqlOrderingTerm> OrderBy, SqlExpression? Limit, SqlExpression? Offset) : SqlStatement;
