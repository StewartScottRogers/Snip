namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// The affinity SQLite applies to each operand of a comparison before comparing (<c>datatype3.html</c> section 4.2,
/// "Type Conversions Prior To Comparison"), by its rules in the order shown.
/// </summary>
public static class SqlComparisonAffinity
{
    /// <summary>The affinities to apply to the left and right operands, <see cref="SqlAffinity.None"/> meaning none.</summary>
    /// <param name="left">The left operand's own affinity.</param>
    /// <param name="right">The right operand's own affinity.</param>
    /// <returns>
    /// NUMERIC for an operand of TEXT, BLOB or no affinity facing one of INTEGER, REAL or NUMERIC affinity; else TEXT for
    /// an operand of no affinity facing one of TEXT affinity; otherwise none for both.
    /// </returns>
    public static (SqlAffinity Left, SqlAffinity Right) ToApply(SqlAffinity left, SqlAffinity right)
    {
        if (IsNumeric(left) || IsNumeric(right))
        {
            return (IsNumeric(left) ? SqlAffinity.None : SqlAffinity.Numeric, IsNumeric(right) ? SqlAffinity.None : SqlAffinity.Numeric);
        }

        return (ToTextWhenFacingText(left, right), ToTextWhenFacingText(right, left));
    }

    private static bool IsNumeric(SqlAffinity affinity) =>
        affinity is SqlAffinity.Integer or SqlAffinity.Real or SqlAffinity.Numeric;

    private static SqlAffinity ToTextWhenFacingText(SqlAffinity operand, SqlAffinity other) =>
        operand == SqlAffinity.None && other == SqlAffinity.Text ? SqlAffinity.Text : SqlAffinity.None;
}
