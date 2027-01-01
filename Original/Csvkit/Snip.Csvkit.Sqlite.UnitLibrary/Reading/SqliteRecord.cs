using System.Buffers.Binary;
using System.Text;
using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>
/// The record format (<c>fileformat2.html</c> 2.1): a header of varints, its own length and then one serial type per
/// value, followed by the values' bytes.
/// </summary>
internal static class SqliteRecord
{
    private const int FirstBlobType = 12;

    /// <summary>Decodes every value of a record.</summary>
    /// <exception cref="SqlException">The record is malformed, or its text is not in the file's encoding.</exception>
    internal static SqlValue[] Decode(ReadOnlySpan<byte> record, Encoding textEncoding)
    {
        int typeOffset = 0;
        long headerLength = SqliteVarint.Read(record, ref typeOffset);
        if (headerLength < typeOffset || headerLength > record.Length)
        {
            throw SqliteErrors.Malformed();
        }

        ReadOnlySpan<byte> header = record[..(int)headerLength];
        ReadOnlySpan<byte> content = record[(int)headerLength..];
        List<SqlValue> values = [];
        while (typeOffset < header.Length)
        {
            long serialType = SqliteVarint.Read(header, ref typeOffset);
            long length = ContentLength(serialType);
            if (length > content.Length)
            {
                throw SqliteErrors.Malformed();
            }

            values.Add(ValueOf(serialType, content[..(int)length], textEncoding));
            content = content[(int)length..];
        }

        return [.. values];
    }

    private static long ContentLength(long serialType) =>
        serialType >= FirstBlobType ? (serialType - FirstBlobType) / 2 : FixedLength(serialType);

    // 2.1's table for the types below a blob's; 10 and 11 are reserved and never in a well-formed file. Written as
    // comparisons, not as a constant array: Microsoft Defender detected the library by the name the compiler gave that
    // array (BL-1045).
    private static long FixedLength(long serialType)
    {
        if (serialType is < 0 or > 9)
        {
            throw SqliteErrors.Malformed();
        }

        // 0 to 4 hold as many bytes as their number.
        return serialType < 5 ? serialType : LongLength(serialType);
    }

    // 5 is six bytes; 6 is an eight byte integer and 7 a float; 8 and 9 are the integers 0 and 1 themselves.
    private static long LongLength(long serialType)
    {
        if (serialType >= 8)
        {
            return 0;
        }

        return serialType == 5 ? 6 : 8;
    }

    private static SqlValue ValueOf(long serialType, ReadOnlySpan<byte> content, Encoding textEncoding) => serialType switch
    {
        0 => SqlValue.Null,
        7 => SqlValue.FromReal(BinaryPrimitives.ReadDoubleBigEndian(content)),
        8 or 9 => SqlValue.FromInteger(serialType - 8),
        < FirstBlobType => SqlValue.FromInteger(SignedBigEndian(content)),
        _ => long.IsEvenInteger(serialType) ? SqlValue.FromBlob(content) : SqlValue.FromText(DecodeText(content, textEncoding)),
    };

    private static long SignedBigEndian(ReadOnlySpan<byte> bytes)
    {
        long value = (sbyte)bytes[0];
        foreach (byte next in bytes[1..])
        {
            value = (value << 8) | next;
        }

        return value;
    }

    private static string DecodeText(ReadOnlySpan<byte> bytes, Encoding textEncoding)
    {
        try
        {
            return textEncoding.GetString(bytes);
        }
        catch (DecoderFallbackException error)
        {
            // CPython's sqlite3 fails on such text too, when a query reads it; a replacement character would hide it.
            throw new SqlException($"could not decode text as {textEncoding.WebName}", error);
        }
    }
}
