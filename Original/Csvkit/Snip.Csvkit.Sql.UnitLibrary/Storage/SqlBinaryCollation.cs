namespace Snip.Csvkit.Sql.Storage;

/// <summary>BINARY: compares string data using <c>memcmp()</c> (<c>datatype3.html</c> section 7). The default collation.</summary>
internal sealed class SqlBinaryCollation : SqlCollation
{
    /// <inheritdoc/>
    public override string Name => "BINARY";

    /// <inheritdoc/>
    private protected override int CompareBytes(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) => CompareBinary(left, right);
}
