using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// Reads a subquery's result as an expression's value (sqlite.org <c>lang_expr.html</c> section 11): its first row, or
/// NULLs when it returns none. A subquery of one column is a scalar; of two or more, a row value that only a comparison
/// may use.
/// </summary>
internal static class SqlSubqueryRows
{
    /// <summary>A scalar subquery's operand: its first row's value, with its column's affinity but not its collation.</summary>
    /// <exception cref="SqlException">The subquery returns more than one column.</exception>
    internal static SqlOperand ToScalar(SqlSubqueryResult result, SqlExpression expression)
    {
        RequireColumns(result, 1);
        return new SqlOperand(expression, FirstRow(result)[0], result.Columns[0].Affinity, null);
    }

    /// <summary>A subquery as one side of a comparison: a scalar for one column, a row value for more.</summary>
    internal static SqlComparand ToComparand(SqlSubqueryResult result, SqlExpression expression)
    {
        if (result.Columns.Count == 1)
        {
            return SqlComparand.Scalar(ToScalar(result, expression));
        }

        IReadOnlyList<SqlValue> row = FirstRow(result);
        return new SqlComparand([.. result.Columns.Select((column, index) => new SqlOperand(null, row[index], column.Affinity, null))], true);
    }

    /// <summary>Each row of the right of <c>IN</c>, as a side compared like <c>x = y</c>: with each column's affinity and collation.</summary>
    /// <exception cref="SqlException">The subquery's column count is not the left side's.</exception>
    internal static IEnumerable<SqlComparand> ToMembers(SqlSubqueryResult result, SqlComparand left)
    {
        RequireColumns(result, left.Items.Count);
        return result.Rows.Select(row => new SqlComparand(
            [.. result.Columns.Select((column, index) => new SqlOperand(null, row[index], column.Affinity, column.Collation))],
            left.IsRow));
    }

    private static void RequireColumns(SqlSubqueryResult result, int expected)
    {
        if (result.Columns.Count != expected)
        {
            throw new SqlException(string.Create(
                CultureInfo.InvariantCulture,
                $"sub-select returns {result.Columns.Count} columns - expected {expected}"));
        }
    }

    private static IReadOnlyList<SqlValue> FirstRow(SqlSubqueryResult result) =>
        result.Rows.Count > 0 ? result.Rows[0] : [.. result.Columns.Select(_ => SqlValue.Null)];
}
