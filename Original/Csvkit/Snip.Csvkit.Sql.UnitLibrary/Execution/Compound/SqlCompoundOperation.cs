using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Compound;

/// <summary>
/// One compound operator applied to its sides' rows (<c>lang_select.html</c> section 3). UNION ALL keeps every row, the
/// left's first. UNION, INTERSECT and EXCEPT keep one of each set of duplicate rows (NULLs equal, no affinity) and return
/// them in the order of their values, column by column. Which of the duplicates is kept follows the sqlite3 3.50.4
/// shell (observed): without an ORDER BY, the last of the left's then the right's rows (UNION), or the last of the left's
/// (INTERSECT, EXCEPT); with one, the first of the right's, else the first of the left's (UNION), or the first of the
/// left's. SQLite promises no order without ORDER BY; csvsql prints the shell's.
/// </summary>
internal static class SqlCompoundOperation
{
    /// <summary>The rows of <c>left operator right</c>.</summary>
    /// <param name="operation">The operator.</param>
    /// <param name="left">The left side's rows.</param>
    /// <param name="right">The right side's rows.</param>
    /// <param name="comparer">Tells rows apart.</param>
    /// <param name="ordered">True when the statement has an ORDER BY.</param>
    internal static IReadOnlyList<IReadOnlyList<SqlValue>> Apply(
        SqlCompoundOperator operation,
        IReadOnlyList<IReadOnlyList<SqlValue>> left,
        IReadOnlyList<IReadOnlyList<SqlValue>> right,
        SqlRowComparer comparer,
        bool ordered) => operation switch
        {
            SqlCompoundOperator.UnionAll => left.Concat(right).ToList(),
            SqlCompoundOperator.Union => Union(left, right, comparer, ordered),
            _ => LeftRows(left, right, comparer, ordered, inRight: operation == SqlCompoundOperator.Intersect),
        };

    /// <summary>The text of an operator in SQLite's messages.</summary>
    internal static string TextOf(SqlCompoundOperator operation) => operation switch
    {
        SqlCompoundOperator.Union => "UNION",
        SqlCompoundOperator.UnionAll => "UNION ALL",
        SqlCompoundOperator.Intersect => "INTERSECT",
        _ => "EXCEPT",
    };

    private static List<IReadOnlyList<SqlValue>> Union(IReadOnlyList<IReadOnlyList<SqlValue>> left, IReadOnlyList<IReadOnlyList<SqlValue>> right, SqlRowComparer comparer, bool ordered) =>
        ordered ? Distinct([.. right, .. left], comparer, keepLast: false) : Distinct([.. left, .. right], comparer, keepLast: true);

    // INTERSECT keeps the left's distinct rows the right has; EXCEPT those it has not.
    private static List<IReadOnlyList<SqlValue>> LeftRows(IReadOnlyList<IReadOnlyList<SqlValue>> left, IReadOnlyList<IReadOnlyList<SqlValue>> right, SqlRowComparer comparer, bool ordered, bool inRight) =>
        [.. Distinct(left, comparer, keepLast: !ordered).Where(row => In(right, row, comparer) == inRight)];

    private static bool In(IReadOnlyList<IReadOnlyList<SqlValue>> rows, IReadOnlyList<SqlValue> row, SqlRowComparer comparer) =>
        rows.Any(candidate => comparer.Compare(candidate, row) == 0);

    // One row of each set of duplicates, in the rows' order: a stable sort puts duplicates side by side in their order.
    private static List<IReadOnlyList<SqlValue>> Distinct(IReadOnlyList<IReadOnlyList<SqlValue>> rows, SqlRowComparer comparer, bool keepLast)
    {
        List<IReadOnlyList<SqlValue>> kept = [];
        foreach (IReadOnlyList<SqlValue> row in rows.OrderBy(row => row, comparer))
        {
            if (kept.Count > 0 && comparer.Compare(kept[^1], row) == 0)
            {
                kept[^1] = keepLast ? row : kept[^1];
            }
            else
            {
                kept.Add(row);
            }
        }

        return kept;
    }
}
