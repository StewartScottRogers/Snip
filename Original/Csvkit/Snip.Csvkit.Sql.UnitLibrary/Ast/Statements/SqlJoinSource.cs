namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>Two sources joined: <c>left [NATURAL] kind JOIN right [ON condition | USING (columns)]</c>. Joins nest to the left.</summary>
/// <param name="Left">The left source.</param>
/// <param name="Kind">The join operator.</param>
/// <param name="IsNatural">True for a <c>NATURAL</c> join.</param>
/// <param name="Right">The right source.</param>
/// <param name="On">The <c>ON</c> condition, or null.</param>
/// <param name="Using">The <c>USING</c> column names, or empty.</param>
public sealed record SqlJoinSource(SqlTableSource Left, SqlJoinKind Kind, bool IsNatural, SqlTableSource Right, SqlExpression? On, SqlList<string> Using) : SqlTableSource;
