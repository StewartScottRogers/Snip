namespace Snip.Gdu.Storage.Badger;

/// <summary>One field of a message: its number, and its number's value or its bytes.</summary>
/// <param name="Number">The field's number.</param>
/// <param name="Value">The value of a variable-length number field, else 0.</param>
/// <param name="Bytes">The content of a length-delimited field, else empty.</param>
internal readonly record struct ProtoField(int Number, ulong Value, ReadOnlyMemory<byte> Bytes);

/// <summary>The protocol buffers wire format, as far as badger and gdu use it: read and written without generated code.</summary>
internal static class ProtoMessage
{
    private const int VarintType = 0;
    private const int Fixed64Type = 1;
    private const int BytesType = 2;
    private const int Fixed32Type = 5;

    /// <summary>The number and length-delimited fields of a message; fields of a fixed width are skipped.</summary>
    /// <exception cref="BadgerCorruptException">The message is malformed.</exception>
    public static IEnumerable<ProtoField> Read(ReadOnlyMemory<byte> message)
    {
        int offset = 0;
        while (offset < message.Length)
        {
            if (ReadField(message, ref offset) is ProtoField field)
            {
                yield return field;
            }
        }
    }

    /// <summary>Appends a number field, left out when 0.</summary>
    public static void WriteNumber(List<byte> message, int number, ulong value)
    {
        if (value != 0)
        {
            WriteVarint(message, (ulong)number << 3 | VarintType);
            WriteVarint(message, value);
        }
    }

    /// <summary>Appends a length-delimited field.</summary>
    public static void WriteBytes(List<byte> message, int number, ReadOnlySpan<byte> bytes)
    {
        WriteVarint(message, (ulong)number << 3 | BytesType);
        WriteVarint(message, (ulong)bytes.Length);
        message.AddRange(bytes);
    }

    /// <summary>Appends a variable-length number.</summary>
    public static void WriteVarint(List<byte> message, ulong value)
    {
        for (; value >= 0x80; value >>= 7)
        {
            message.Add((byte)(value | 0x80));
        }

        message.Add((byte)value);
    }

    // Null for a field that is skipped.
    private static ProtoField? ReadField(ReadOnlyMemory<byte> message, ref int offset)
    {
        ulong tag = Number(message.Span, ref offset);
        int number = FieldNumber(tag);
        return (tag & 7) switch
        {
            VarintType => new ProtoField(number, Number(message.Span, ref offset), default),
            BytesType => new ProtoField(number, 0, Bytes(message, ref offset)),
            ulong wireType => Skip(message, ref offset, WidthOf(wireType)),
        };
    }

    private static int FieldNumber(ulong tag) => tag >> 3 is ulong number and > 0 and <= int.MaxValue ? (int)number : throw new BadgerCorruptException();

    private static ReadOnlyMemory<byte> Bytes(ReadOnlyMemory<byte> message, ref int offset)
    {
        ulong length = Number(message.Span, ref offset);
        ReadOnlyMemory<byte> bytes = ByteReading.Slice(message, offset, (long)Math.Min(length, int.MaxValue + 1UL));
        offset += bytes.Length;
        return bytes;
    }

    private static int WidthOf(ulong wireType) => wireType switch
    {
        Fixed64Type => sizeof(ulong),
        Fixed32Type => sizeof(uint),
        _ => throw new BadgerCorruptException(),
    };

    private static ProtoField? Skip(ReadOnlyMemory<byte> message, ref int offset, int width)
    {
        offset += ByteReading.Slice(message, offset, width).Length;
        return null;
    }

    private static ulong Number(ReadOnlySpan<byte> data, ref int offset) =>
        ByteReading.TryReadVarint(data, ref offset, out ulong value) ? value : throw new BadgerCorruptException();
}
