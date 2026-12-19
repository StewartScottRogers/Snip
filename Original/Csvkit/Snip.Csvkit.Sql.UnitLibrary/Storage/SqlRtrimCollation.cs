namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// RTRIM: the same as BINARY, except that trailing space characters are ignored (<c>datatype3.html</c> section 7). Only
/// U+0020 is trimmed: <c>'abc' &lt; 'abc ' || char(9)</c> (observed, sqlite3 3.50.4).
/// </summary>
internal sealed class SqlRtrimCollation : SqlCollation
{
    /// <inheritdoc/>
    public override string Name => "RTRIM";

    /// <inheritdoc/>
    private protected override int CompareBytes(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) =>
        CompareBinary(left.TrimEnd((byte)' '), right.TrimEnd((byte)' '));
}
