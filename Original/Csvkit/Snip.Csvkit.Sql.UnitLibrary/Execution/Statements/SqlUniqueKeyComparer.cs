using System.Diagnostics.CodeAnalysis;
using System.Text;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// Whether two keys of a UNIQUE index are one key: as <see cref="SqlValueComparer"/> finds each term under its collation. Every
/// byte of a value that can make keys differ is hashed, as a database file may hold any number of keys that are alike in part.
/// </summary>
/// <param name="collations">Each term's collation.</param>
internal sealed class SqlUniqueKeyComparer(IReadOnlyList<SqlCollation> collations) : IEqualityComparer<SqlValue[]>
{
    private readonly SqlValueComparer[] terms = [.. collations.Select(collation => new SqlValueComparer(collation))];

    /// <inheritdoc/>
    public bool Equals(SqlValue[]? x, SqlValue[]? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        return Enumerable.Range(0, terms.Length).All(index => terms[index].Compare(x[index], y[index]) == 0);
    }

    /// <inheritdoc/>
    public int GetHashCode([DisallowNull] SqlValue[] obj)
    {
        HashCode hash = default;
        for (int index = 0; index < obj.Length; index++)
        {
            Add(ref hash, obj[index], terms[index].Collation);
        }

        return hash.ToHashCode();
    }

    // Equal values hash alike: an integer by its double (1 = 1.0), and text by the bytes its collation compares.
    private static void Add(ref HashCode hash, SqlValue value, SqlCollation collation)
    {
        switch (value.StorageClass)
        {
            case SqlStorageClass.Integer:
                AddNumber(ref hash, value.Integer);
                break;
            case SqlStorageClass.Real:
                AddNumber(ref hash, value.Real);
                break;
            case SqlStorageClass.Text:
                AddText(ref hash, value.Text, collation);
                break;
            default:
                hash.AddBytes(value.Blob.Span);
                break;
        }
    }

    // Its two halves apart, as double.GetHashCode mixes them in a way a file could be made to collide under. 0.0 = -0.0.
    private static void AddNumber(ref HashCode hash, double number)
    {
        long bits = number == 0 ? 0 : BitConverter.DoubleToInt64Bits(number);
        hash.Add((int)bits);
        hash.Add((int)(bits >> 32));
    }

    private static void AddText(ref HashCode hash, string text, SqlCollation collation)
    {
        if (collation == SqlCollations.NoCase)
        {
            // NOCASE compares up to a U+0000 both texts have, and then only how many bytes they are.
            int nul = text.IndexOf('\0', StringComparison.Ordinal);
            hash.Add(Encoding.UTF8.GetByteCount(text));
            text = SqlAsciiCase.ToUpper(nul < 0 ? text : text[..nul]);
        }
        else if (collation == SqlCollations.Rtrim)
        {
            text = text.TrimEnd(' ');
        }

        hash.AddBytes(Encoding.UTF8.GetBytes(text));
    }
}
