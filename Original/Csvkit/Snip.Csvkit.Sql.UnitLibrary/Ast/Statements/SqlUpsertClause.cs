namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>
/// One <c>ON CONFLICT [(target) [WHERE ...]] DO NOTHING | DO UPDATE SET ... [WHERE ...]</c> of an INSERT (sqlite.org
/// <c>lang_upsert.html</c>).
/// </summary>
/// <param name="Target">The conflict target's columns, or empty when no target is given.</param>
/// <param name="TargetWhere">The target's <c>WHERE</c> condition, or null.</param>
/// <param name="Updates">The <c>DO UPDATE SET</c> assignments, or null for <c>DO NOTHING</c>.</param>
/// <param name="UpdateWhere">The <c>DO UPDATE</c>'s <c>WHERE</c> condition, or null.</param>
public sealed record SqlUpsertClause(SqlList<SqlIndexedColumn> Target, SqlExpression? TargetWhere, SqlList<SqlAssignment>? Updates, SqlExpression? UpdateWhere);
