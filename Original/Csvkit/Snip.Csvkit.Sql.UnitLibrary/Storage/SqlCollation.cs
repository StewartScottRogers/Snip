using System.Text;

namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// A collating sequence: how two TEXT values compare (<c>datatype3.html</c> section 7, "Collating Sequences"). SQLite
/// text is UTF-8, so every built-in collation compares the UTF-8 bytes of the two strings, as <c>memcmp()</c> does,
/// and a string that is a prefix of the other sorts first.
/// </summary>
public abstract class SqlCollation
{
    /// <summary>The collation's name as SQLite spells it: <c>BINARY</c>, <c>NOCASE</c> or <c>RTRIM</c>.</summary>
    public abstract string Name { get; }

    /// <summary>Compares two strings.</summary>
    /// <param name="left">The left string.</param>
    /// <param name="right">The right string.</param>
    /// <returns>Less than zero, zero or more than zero as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public int Compare(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return CompareBytes(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
    }

    /// <summary>Compares the UTF-8 bytes of two strings.</summary>
    /// <param name="left">The left string's bytes.</param>
    /// <param name="right">The right string's bytes.</param>
    /// <returns>Less than zero, zero or more than zero.</returns>
    private protected abstract int CompareBytes(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right);

    /// <summary>Compares bytes as <c>memcmp()</c> over the shorter length, then by length.</summary>
    /// <param name="left">The left bytes.</param>
    /// <param name="right">The right bytes.</param>
    /// <returns>Less than zero, zero or more than zero.</returns>
    private protected static int CompareBinary(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right) => left.SequenceCompareTo(right);
}
