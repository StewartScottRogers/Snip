using Snip.Csvkit.Sql.Execution.Select;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// The columns of a compound select (<c>lang_select.html</c> section 3). As a result, they are the left SELECT's: its
/// names and collations, with the affinity both sides share, one side's when the other has none, the left's when both
/// are numeric, else none (observed, sqlite3 3.50.4, through a FROM subquery and a MATERIALIZED common table
/// expression). Rows are compared, deduplicated and ordered under the collation the <c>=</c> operator would choose between
/// the left and right columns, without the precedence a COLLATE otherwise has: the left's (its COLLATE, else its
/// column's) unless it has none, then the right's.
/// </summary>
internal static class SqlCompoundColumns
{
    /// <summary>The compound's result columns, one per pair of left and right columns.</summary>
    internal static SqlSelectedColumn[] Of(IReadOnlyList<SqlSelectedColumn> left, IReadOnlyList<SqlSelectedColumn> right) =>
        [.. left.Select((column, index) => column with { Affinity = AffinityOf(column.Affinity, right[index].Affinity) })];

    /// <summary>The columns whose collations compare the compound's rows, one per pair of left and right columns.</summary>
    internal static SqlSelectedColumn[] CollatingOf(IReadOnlyList<SqlSelectedColumn> left, IReadOnlyList<SqlSelectedColumn> right) =>
        [.. left.Select((column, index) => column.ExplicitCollation is not null || column.ColumnCollation is not null ? column : right[index])];

    /// <summary>The comparers that tell two rows of the compound apart, one per column.</summary>
    /// <exception cref="SqlException">A column's COLLATE names no collation SQLite knows.</exception>
    internal static SqlValueComparer[] ComparersOf(IEnumerable<SqlSelectedColumn> collating) =>
        [.. collating.Select(column => new SqlValueComparer(column.FindCollation() ?? SqlCollations.Binary))];

    private static SqlAffinity AffinityOf(SqlAffinity left, SqlAffinity right) => (left, right) switch
    {
        _ when left == right || right == SqlAffinity.None => left,
        (SqlAffinity.None, _) => right,
        _ when IsNumeric(left) && IsNumeric(right) => left,
        _ => SqlAffinity.None,
    };

    private static bool IsNumeric(SqlAffinity affinity) => affinity is SqlAffinity.Numeric or SqlAffinity.Integer or SqlAffinity.Real;
}
