namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// SQLite's order of values (<c>datatype3.html</c> section 4.1, "Sort Order", and section 6): NULL first, then INTEGER
/// and REAL values in numeric order, then TEXT in the collation's order, then BLOBs in <c>memcmp()</c> order. No
/// affinity is applied here; a comparison operator applies <see cref="SqlComparisonAffinity"/> first. Two NULLs compare
/// equal, as ORDER BY and GROUP BY need; that <c>NULL = NULL</c> is NULL is the comparison operator's rule.
/// </summary>
/// <param name="collation">The collation for two TEXT values.</param>
public sealed class SqlValueComparer(SqlCollation collation) : IComparer<SqlValue>
{
    private const double TwoToThe63 = 9223372036854775808.0;

    /// <summary>The order under the BINARY collation.</summary>
    public static SqlValueComparer Binary { get; } = new(SqlCollations.Binary);

    /// <summary>The collation used for two TEXT values.</summary>
    public SqlCollation Collation { get; } = collation ?? throw new ArgumentNullException(nameof(collation));

    /// <summary>Compares two values in SQLite's order.</summary>
    /// <param name="x">The left value.</param>
    /// <param name="y">The right value.</param>
    /// <returns>Less than zero, zero or more than zero as <paramref name="x"/> sorts before, with or after <paramref name="y"/>.</returns>
    public int Compare(SqlValue? x, SqlValue? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        int byClass = Rank(x).CompareTo(Rank(y));
        if (byClass != 0)
        {
            return byClass;
        }

        if (x.IsNumeric)
        {
            return CompareNumbers(x, y);
        }

        if (x.StorageClass == SqlStorageClass.Text)
        {
            return Math.Sign(Collation.Compare(x.Text, y.Text));
        }

        return x.IsNull ? 0 : Math.Sign(x.Blob.Span.SequenceCompareTo(y.Blob.Span));
    }

    /// <summary>Orders storage classes: NULL, numbers (INTEGER and REAL together), TEXT, BLOB.</summary>
    private static int Rank(SqlValue value) =>
        value.StorageClass == SqlStorageClass.Real ? (int)SqlStorageClass.Integer : (int)value.StorageClass;

    private static int CompareNumbers(SqlValue x, SqlValue y) => (x.StorageClass, y.StorageClass) switch
    {
        (SqlStorageClass.Integer, SqlStorageClass.Integer) => x.Integer.CompareTo(y.Integer),
        (SqlStorageClass.Integer, _) => CompareIntegerToReal(x.Integer, y.Real),
        (_, SqlStorageClass.Integer) => -CompareIntegerToReal(y.Integer, x.Real),
        _ => x.Real.CompareTo(y.Real),
    };

    /// <summary>
    /// Compares an INTEGER with a REAL exactly, without rounding the integer to a double:
    /// <c>9223372036854775807 &lt; 9223372036854775807.0</c> and <c>9007199254740993 &gt; 9007199254740992.0</c>
    /// (observed, sqlite3 3.50.4).
    /// </summary>
    private static int CompareIntegerToReal(long integer, double real)
    {
        if (real >= TwoToThe63)
        {
            return -1;
        }

        int rounded = ((double)integer).CompareTo(real);
        return rounded != 0 ? rounded : integer.CompareTo((long)real);
    }
}
