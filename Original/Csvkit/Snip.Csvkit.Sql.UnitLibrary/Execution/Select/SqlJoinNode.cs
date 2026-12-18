using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Two sides joined (<c>lang_select.html</c> section 2.2): every pair of rows for which the USING columns are equal and
/// the ON condition is true. A LEFT or FULL join adds each left row no right row matched, with NULLs on the right; a
/// RIGHT or FULL join then adds each right row no left row matched, with NULLs on the left (observed order, sqlite3
/// 3.50.4).
/// </summary>
/// <param name="left">The left side.</param>
/// <param name="right">The right side.</param>
/// <param name="kind">The join operator.</param>
/// <param name="on">The ON condition, or null.</param>
/// <param name="pairs">The USING or NATURAL columns.</param>
/// <param name="rightStart">Where the right side's first column sits in the row.</param>
/// <param name="rightWidth">How many values the right side holds.</param>
internal sealed class SqlJoinNode(SqlJoinPlan left, SqlJoinPlan right, SqlJoinKind kind, SqlExpression? on, IReadOnlyList<SqlUsingPair> pairs, int rightStart, int rightWidth) : SqlJoinPlan
{
    private bool KeepsUnmatchedLeftRows => kind is SqlJoinKind.Left or SqlJoinKind.Full;

    private bool KeepsUnmatchedRightRows => kind is SqlJoinKind.Right or SqlJoinKind.Full;

    /// <inheritdoc/>
    internal override IEnumerable<SqlValue[]> Rows(int width, Func<SqlExpression, SqlValue[], bool> holds)
    {
        List<SqlValue[]> rightRows = [.. right.Rows(width, holds)];
        bool[] rightMatched = new bool[rightRows.Count];
        IEnumerable<SqlValue[]> paired = left.Rows(width, holds).SelectMany(leftRow => Pair(leftRow, rightRows, rightMatched, holds));
        return KeepsUnmatchedRightRows
            ? paired.Concat(rightRows.Where((_, index) => !rightMatched[index]))
            : paired;
    }

    /// <inheritdoc/>
    internal override IEnumerable<SqlExpression> Conditions() =>
        [.. left.Conditions(), .. right.Conditions(), .. on is null ? Array.Empty<SqlExpression>() : [on]];

    // The joined rows of one left row, or the left row alone, padded with NULLs, when a LEFT or FULL join matched none.
    private List<SqlValue[]> Pair(SqlValue[] leftRow, List<SqlValue[]> rightRows, bool[] rightMatched, Func<SqlExpression, SqlValue[], bool> holds)
    {
        List<SqlValue[]> joined = [];
        for (int index = 0; index < rightRows.Count; index++)
        {
            SqlValue[] row = Combine(leftRow, rightRows[index]);
            if (Matches(row, holds))
            {
                rightMatched[index] = true;
                joined.Add(row);
            }
        }

        if (joined.Count == 0 && KeepsUnmatchedLeftRows)
        {
            joined.Add(leftRow);
        }

        return joined;
    }

    private SqlValue[] Combine(SqlValue[] leftRow, SqlValue[] rightRow)
    {
        SqlValue[] joined = (SqlValue[])leftRow.Clone();
        Array.Copy(rightRow, rightStart, joined, rightStart, rightWidth);
        return joined;
    }

    private bool Matches(SqlValue[] joined, Func<SqlExpression, SqlValue[], bool> holds) =>
        pairs.All(pair => pair.Holds(joined)) && (on is null || holds(on, joined));
}
