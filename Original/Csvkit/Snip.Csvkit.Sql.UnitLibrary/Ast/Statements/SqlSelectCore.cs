namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary><c>SELECT [DISTINCT|ALL] columns [FROM ...] [WHERE ...] [GROUP BY ...] [HAVING ...]</c> (sqlite.org <c>lang_select.html</c> section 2).</summary>
/// <param name="IsDistinct">True for <c>SELECT DISTINCT</c>.</param>
/// <param name="Columns">The result columns, at least one.</param>
/// <param name="From">The <c>FROM</c> clause's source, joins included, or null when there is no FROM.</param>
/// <param name="Where">The <c>WHERE</c> condition, or null.</param>
/// <param name="GroupBy">The <c>GROUP BY</c> expressions, or empty.</param>
/// <param name="Having">The <c>HAVING</c> condition, or null.</param>
public sealed record SqlSelectCore(bool IsDistinct, SqlList<SqlResultColumn> Columns, SqlTableSource? From, SqlExpression? Where, SqlList<SqlExpression> GroupBy, SqlExpression? Having) : SqlSelectBody;
