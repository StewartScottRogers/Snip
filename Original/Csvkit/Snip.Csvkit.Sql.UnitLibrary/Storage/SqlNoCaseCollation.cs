namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// NOCASE: as BINARY, except that the 26 upper case ASCII letters are folded to lower case first, and a U+0000 ends the
/// comparison (<c>datatype3.html</c> section 7). Observed from the sqlite3 3.50.4 shell: the bytes are compared over the
/// shorter length, stopping at a U+0000 both share, and then the longer string sorts last, so
/// <c>'ab' || char(0) || 'x'</c> equals <c>'AB' || char(0) || 'y'</c> but sorts before <c>'ab' || char(0) || 'yy'</c>.
/// </summary>
internal sealed class SqlNoCaseCollation : SqlCollation
{
    /// <inheritdoc/>
    public override string Name => "NOCASE";

    /// <inheritdoc/>
    private protected override int CompareBytes(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
    {
        int shared = Math.Min(left.Length, right.Length);
        for (int index = 0; index < shared; index++)
        {
            int difference = SqlAsciiCase.ToLower(left[index]) - SqlAsciiCase.ToLower(right[index]);
            if (difference != 0)
            {
                return difference;
            }

            if (left[index] == 0)
            {
                break;
            }
        }

        return left.Length - right.Length;
    }
}
