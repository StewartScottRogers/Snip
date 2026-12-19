using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>One result column of a subquery.</summary>
/// <param name="Affinity">
/// The result expression's affinity: a column's own when the expression is a column, otherwise none. <c>x IN (SELECT y)</c>
/// compares as <c>x = y</c> with it (<c>datatype3.html</c> section 4.2), and a scalar subquery carries it (observed,
/// sqlite3 3.50.4: <c>(SELECT b FROM t) = '5'</c> is 1 for an INTEGER column b holding 5).
/// </param>
/// <param name="Collation">
/// The result column's collating sequence when it is a column, or null. Only <c>x IN (SELECT y)</c> uses it (section 7.1);
/// a scalar subquery does not (observed, sqlite3 3.50.4).
/// </param>
public sealed record SqlSubqueryColumn(SqlAffinity Affinity, SqlCollation? Collation);
