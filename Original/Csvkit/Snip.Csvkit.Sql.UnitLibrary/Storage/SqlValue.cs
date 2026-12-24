namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// One SQLite value: NULL, an INTEGER (<see cref="long"/>), a REAL (<see cref="double"/>), TEXT (<see cref="string"/>)
/// or a BLOB (bytes), as <c>datatype3.html</c> section 2 describes. A value is immutable; each content accessor
/// answers only for its own storage class.
/// </summary>
public sealed class SqlValue
{
    private readonly long integer;
    private readonly double real;
    private readonly string? text;
    private readonly byte[]? blob;

    private SqlValue(SqlStorageClass storageClass, long integer, double real, string? text, byte[]? blob)
    {
        StorageClass = storageClass;
        this.integer = integer;
        this.real = real;
        this.text = text;
        this.blob = blob;
    }

    /// <summary>The NULL value.</summary>
    public static SqlValue Null { get; } = new(SqlStorageClass.Null, 0, 0, null, null);

    /// <summary>The value's storage class.</summary>
    public SqlStorageClass StorageClass { get; }

    /// <summary>True for a NULL value.</summary>
    public bool IsNull => StorageClass == SqlStorageClass.Null;

    /// <summary>True for an INTEGER or a REAL value.</summary>
    public bool IsNumeric => StorageClass is SqlStorageClass.Integer or SqlStorageClass.Real;

    /// <summary>An INTEGER's content.</summary>
    /// <exception cref="InvalidOperationException">The value is not an INTEGER.</exception>
    public long Integer => Require(SqlStorageClass.Integer).integer;

    /// <summary>A REAL's content.</summary>
    /// <exception cref="InvalidOperationException">The value is not a REAL.</exception>
    public double Real => Require(SqlStorageClass.Real).real;

    /// <summary>A TEXT value's content.</summary>
    /// <exception cref="InvalidOperationException">The value is not TEXT.</exception>
    public string Text => Require(SqlStorageClass.Text).text!;

    /// <summary>A BLOB's bytes, as a read-only view.</summary>
    /// <exception cref="InvalidOperationException">The value is not a BLOB.</exception>
    public ReadOnlyMemory<byte> Blob => Require(SqlStorageClass.Blob).blob!;

    /// <summary>An INTEGER value.</summary>
    /// <param name="value">The integer.</param>
    /// <returns>The value.</returns>
    public static SqlValue FromInteger(long value) => new(SqlStorageClass.Integer, value, 0, null, null);

    /// <summary>
    /// A REAL value, or NULL for a NaN: SQLite has no NaN, and <c>1e400 - 1e400</c> is NULL (observed, sqlite3 3.50.4).
    /// </summary>
    /// <param name="value">The floating point number.</param>
    /// <returns>The value.</returns>
    public static SqlValue FromReal(double value) =>
        double.IsNaN(value) ? Null : new(SqlStorageClass.Real, 0, value, null, null);

    /// <summary>A TEXT value.</summary>
    /// <param name="value">The text.</param>
    /// <returns>The value.</returns>
    public static SqlValue FromText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(SqlStorageClass.Text, 0, 0, value, null);
    }

    /// <summary>A BLOB value holding a copy of <paramref name="bytes"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The value.</returns>
    public static SqlValue FromBlob(ReadOnlySpan<byte> bytes) => new(SqlStorageClass.Blob, 0, 0, null, bytes.ToArray());

    /// <summary>
    /// Whether a database file holds two values alike. 5 and 5.0 are equal to SQL but not in a file, and a REAL is compared by its
    /// bits, as 0.0 equals -0.0.
    /// </summary>
    internal static bool AreIdentical(SqlValue left, SqlValue right) => left.StorageClass == right.StorageClass && left.StorageClass switch
    {
        SqlStorageClass.Null => true,
        SqlStorageClass.Integer => left.Integer == right.Integer,
        SqlStorageClass.Real => BitConverter.DoubleToInt64Bits(left.Real) == BitConverter.DoubleToInt64Bits(right.Real),
        SqlStorageClass.Text => string.Equals(left.Text, right.Text, StringComparison.Ordinal),
        _ => left.Blob.Span.SequenceEqual(right.Blob.Span),
    };

    /// <summary>The value as SQLite's <c>typeof()</c> names its storage class: <c>integer</c>, <c>text</c> and so on.</summary>
    /// <returns>The lower-case storage class name.</returns>
    public override string ToString() => StorageClass.ToString().ToLowerInvariant();

    private SqlValue Require(SqlStorageClass expected)
    {
        if (StorageClass != expected)
        {
            throw new InvalidOperationException($"A {this} value has no {expected.ToString().ToLowerInvariant()} content.");
        }

        return this;
    }
}
