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

    // The content lengths of serial types 0 to 9 in 2.1's table.
    private static ReadOnlySpan<byte> FixedLengths => [0, 1, 2, 3, 4, 6, 8, 8, 0, 0];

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

    // Types 10 and 11 are reserved and never in a well-formed file.
    private static long ContentLength(long serialType)
    {
        if (serialType >= FirstBlobType)
        {
            return (serialType - FirstBlobType) / 2;
        }

        return serialType >= 0 && serialType < FixedLengths.Length ? FixedLengths[(int)serialType] : throw SqliteErrors.Malformed();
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
