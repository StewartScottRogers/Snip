namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// Applies an affinity to a value, as SQLite does when it stores the value in a column (<c>datatype3.html</c> section 3)
/// and when it prepares the operands of a comparison (section 4.2). NULL and BLOB values are never converted.
/// </summary>
public static class SqlAffinityConversion
{
    // A REAL becomes an INTEGER only strictly inside (-2^63, 2^63): -9.2233720368547758e18 stays REAL (observed, 3.50.4).
    private const double IntegerRangeLimit = 9223372036854775808.0;

    /// <summary>The value converted as a column of <paramref name="affinity"/> would store it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="affinity">The affinity to apply.</param>
    /// <returns>
    /// TEXT affinity: numbers as their text. NUMERIC and INTEGER: well-formed numeric text as INTEGER or REAL, and a REAL
    /// with no fraction that fits 64 bits as INTEGER. REAL: as NUMERIC, then INTEGER as REAL. BLOB and none: unchanged.
    /// </returns>
    public static SqlValue Apply(SqlValue value, SqlAffinity affinity)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.StorageClass is SqlStorageClass.Null or SqlStorageClass.Blob)
        {
            return value;
        }

        return affinity switch
        {
            SqlAffinity.Text => ToText(value),
            SqlAffinity.Numeric or SqlAffinity.Integer => ToNumeric(value),
            SqlAffinity.Real => ToReal(ToNumeric(value)),
            _ => value,
        };
    }

    /// <summary>The text SQLite gives a number when it converts it to TEXT; TEXT is returned as it is.</summary>
    /// <param name="value">An INTEGER, REAL or TEXT value.</param>
    /// <returns>The TEXT value.</returns>
    internal static SqlValue ToText(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Integer => SqlValue.FromText(value.Integer.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        SqlStorageClass.Real => SqlValue.FromText(SqlRealText.Format(value.Real)),
        _ => value,
    };

    private static SqlValue ToNumeric(SqlValue value)
    {
        if (value.StorageClass == SqlStorageClass.Text)
        {
            if (!SqlNumericText.TryRead(value.Text, out SqlValue? number))
            {
                return value;
            }

            value = number!;
        }

        return value.StorageClass == SqlStorageClass.Real && IsWholeInRange(value.Real) ? SqlValue.FromInteger((long)value.Real) : value;
    }

    private static SqlValue ToReal(SqlValue value) =>
        value.StorageClass == SqlStorageClass.Integer ? SqlValue.FromReal(value.Integer) : value;

    private static bool IsWholeInRange(double real) =>
        real > -IntegerRangeLimit && real < IntegerRangeLimit && real == Math.Floor(real);
}
