using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>
/// Encodes a row or an index key in the record format (<c>fileformat2.html</c> 2.1): a header of varints, its own length
/// and then one serial type per value, followed by the values' bytes.
/// </summary>
internal static class SqliteRecordEncoder
{
    /// <summary>The longest row SQLite's default limits let it read back (<c>limits.html</c> 1).</summary>
    internal const long LongestRecord = 1_000_000_000;

    // The content lengths of serial types 1 to 6.
    private static readonly List<int> IntegerLengths = [1, 2, 3, 4, 6, 8];

    /// <summary>Encodes the values, each integer in the fewest bytes its serial types allow.</summary>
    /// <exception cref="SqlException">Text cannot be written in the file's encoding, or the record is too long for SQLite.</exception>
    internal static byte[] Encode(IEnumerable<SqlValue> values, Encoding textEncoding)
    {
        (byte[] SerialType, byte[] Content)[] parts = [.. values.Select(value => EncodeValue(value, textEncoding))];
        int typesLength = parts.Sum(part => part.SerialType.Length);
        byte[] headerLength = HeaderLength(typesLength);
        long length = headerLength.Length + (long)typesLength + parts.Sum(part => (long)part.Content.Length);
        RequireReadableLength(length);

        byte[] record = new byte[length];
        headerLength.CopyTo(record, 0);
        int typeOffset = headerLength.Length;
        int contentOffset = typeOffset + typesLength;
        foreach ((byte[] serialType, byte[] content) in parts)
        {
            serialType.CopyTo(record, typeOffset);
            content.CopyTo(record, contentOffset);
            typeOffset += serialType.Length;
            contentOffset += content.Length;
        }

        return record;
    }

    /// <summary>Refuses a record that SQLite could not read back.</summary>
    /// <exception cref="SqlException">SQLite's error for such a row, <c>string or blob too big</c>.</exception>
    internal static void RequireReadableLength(long length)
    {
        if (length > LongestRecord)
        {
            throw new SqlException("string or blob too big");
        }
    }

    // The header's length counts its own varint, which is a byte longer when the count that includes it needs one more.
    private static byte[] HeaderLength(int typesLength)
    {
        int ownLength = SqliteVarintEncoder.Encode(typesLength + 1).Length;
        byte[] varint = SqliteVarintEncoder.Encode(typesLength + ownLength);
        return varint.Length == ownLength ? varint : SqliteVarintEncoder.Encode(typesLength + varint.Length);
    }

    private static (byte[] SerialType, byte[] Content) EncodeValue(SqlValue value, Encoding textEncoding)
    {
        switch (value.StorageClass)
        {
            case SqlStorageClass.Null:
                return ([0], []);
            case SqlStorageClass.Integer:
                return EncodeInteger(value.Integer);
            case SqlStorageClass.Real:
                byte[] bits = new byte[8];
                BinaryPrimitives.WriteDoubleBigEndian(bits, value.Real);
                return ([7], bits);
            case SqlStorageClass.Text:
                byte[] text = EncodeText(value.Text, textEncoding);
                return (SqliteVarintEncoder.Encode((2L * text.Length) + 13), text);
            default:
                return (SqliteVarintEncoder.Encode((2L * value.Blob.Length) + 12), value.Blob.ToArray());
        }
    }

    // Serial types 8 and 9, schema format 4's, are the integers 0 and 1 with no content.
    private static (byte[] SerialType, byte[] Content) EncodeInteger(long integer)
    {
        if (integer is 0 or 1)
        {
            return ([(byte)(8 + integer)], []);
        }

        byte[] wide = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(wide, integer);
        int significantBits = 65 - (int)long.LeadingZeroCount(integer < 0 ? ~integer : integer);
        int type = IntegerLengths.FindIndex(length => 8 * length >= significantBits);
        return ([(byte)(type + 1)], wide[^IntegerLengths[type]..]);
    }

    private static byte[] EncodeText(string text, Encoding textEncoding)
    {
        try
        {
            return textEncoding.GetBytes(text);
        }
        catch (EncoderFallbackException error)
        {
            // Half of a surrogate pair is not text in any encoding; a replacement character would change the value.
            throw new SqlException($"could not encode text as {textEncoding.WebName}", error);
        }
    }
}
