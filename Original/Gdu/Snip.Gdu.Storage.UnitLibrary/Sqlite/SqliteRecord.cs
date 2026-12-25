using System.Buffers.Binary;
using Snip.Gdu.Scanner;
using Snip.UnixPaths;

namespace Snip.Gdu.Storage.Sqlite;

/// <summary>SQLite's record format for the values gdu stores: integers, text and NULL.</summary>
internal static class SqliteRecord
{
    private const int TextSerialType = 13;

    // The bytes of the integers of serial types 0 to 6; 8 and 9 are the integers 0 and 1, with no bytes.
    private static readonly int[] IntegerLengths = [0, 1, 2, 3, 4, 6, 8];

    /// <summary>Encodes a record.</summary>
    /// <param name="values">Its values, each a <see cref="long"/>, a <see cref="string"/> or <see langword="null"/>.</param>
    public static byte[] Encode(params object?[] values)
    {
        List<byte> types = [];
        List<byte> body = [];
        foreach (object? value in values)
        {
            (long serialType, byte[] bytes) = value switch
            {
                null => (0, []),
                string text => EncodeText(text),
                _ => EncodeInteger((long)value),
            };
            types.AddRange(SqliteVarint.Encode(serialType));
            body.AddRange(bytes);
        }

        // The header's length counts itself; gdu's ten columns keep it to one byte.
        return [.. SqliteVarint.Encode(types.Count + 1), .. types, .. body];
    }

    /// <summary>Decodes a record; a real number or a blob, which gdu never stores, is read as <see langword="null"/>.</summary>
    /// <param name="record">The record.</param>
    /// <exception cref="SqliteCorruptException">The record contradicts its header.</exception>
    public static object?[] Decode(ReadOnlySpan<byte> record)
    {
        int typeOffset = 0;
        long headerLength = SqliteVarint.Read(record, ref typeOffset);
        if (headerLength < typeOffset || headerLength > record.Length)
        {
            throw new SqliteCorruptException();
        }

        List<object?> values = [];
        int bodyOffset = (int)headerLength;
        while (typeOffset < headerLength)
        {
            long serialType = SqliteVarint.Read(record, ref typeOffset);
            long length = LengthOf(serialType);
            if (length < 0 || length > record.Length - bodyOffset)
            {
                throw new SqliteCorruptException();
            }

            values.Add(ValueOf(serialType, record.Slice(bodyOffset, (int)length)));
            bodyOffset += (int)length;
        }

        return [.. values];
    }

    private static (long SerialType, byte[] Bytes) EncodeText(string text)
    {
        byte[] bytes = PathBytes.Of(text);
        return (TextSerialType + (2L * bytes.Length), bytes);
    }

    private static (long SerialType, byte[] Bytes) EncodeInteger(long value)
    {
        if (value is 0 or 1)
        {
            return (8 + value, []);
        }

        int serialType = 1;
        while (IntegerLengths[serialType] < 8 && value >> ((IntegerLengths[serialType] * 8) - 1) is not (0 or -1))
        {
            serialType++;
        }

        byte[] bytes = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(bytes, value);
        return (serialType, bytes[^IntegerLengths[serialType]..]);
    }

    private static long LengthOf(long serialType) => serialType switch
    {
        >= 0 and <= 6 => IntegerLengths[serialType],
        7 => 8,
        8 or 9 => 0,
        >= 12 => (serialType - 12) / 2,
        _ => -1,
    };

    private static object? ValueOf(long serialType, ReadOnlySpan<byte> bytes) => serialType switch
    {
        0 or 7 => null,
        <= 6 => IntegerOf(bytes),
        8 or 9 => serialType - 8,
        _ => serialType % 2 == 1 ? PathBytes.TextOf(bytes) : null,
    };

    private static long IntegerOf(ReadOnlySpan<byte> bytes)
    {
        long value = (sbyte)bytes[0];
        foreach (byte next in bytes[1..])
        {
            value = (value << 8) | next;
        }

        return value;
    }
}
