using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// One column a USING or NATURAL join compares: the left's and the right's, which match when <c>left = right</c> is true,
/// with each column's affinity and the left's collation (<c>lang_select.html</c> section 2.2, <c>datatype3.html</c>).
/// </summary>
/// <param name="Left">The left side's column: the leftmost visible column of that name (observed).</param>
/// <param name="Right">The right side's column.</param>
internal sealed record SqlUsingPair(SqlBoundColumn Left, SqlBoundColumn Right)
{
    /// <summary>True when the two columns are equal in a row; a NULL on either side matches nothing.</summary>
    internal bool Holds(IReadOnlyList<SqlValue> row) => SqlComparison.Compare(OperandOf(Left, row), OperandOf(Right, row)) == 0;

    private static SqlOperand OperandOf(SqlBoundColumn column, IReadOnlyList<SqlValue> row) =>
        new(null, column.ValueIn(row), column.Column.Affinity, column.Column.Collation);
}
