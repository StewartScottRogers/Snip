using System.Buffers.Binary;

namespace Snip.Csvkit.In2csv.Xls;

/// <summary>
/// Python's slices and <c>struct.unpack</c> over a <c>bytes</c> object: a slice past the end is short, and a field
/// read from one that is too short raises <c>struct.error</c>.
/// </summary>
internal static class XlsBytes
{
    /// <summary><c>data[start:start + count]</c> for a start of 0 or more; a negative count gives no bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="start">The first byte's position.</param>
    /// <param name="count">The bytes wanted.</param>
    /// <returns>The bytes there are.</returns>
    public static ReadOnlySpan<byte> Slice(byte[] data, long start, long count)
    {
        long from = Math.Min(start, data.Length);
        long length = Math.Clamp(count, 0, data.Length - from);
        return data.AsSpan((int)from, (int)length);
    }

    /// <summary><c>data[start:start + size]</c>, unpacked by a format of <paramref name="size"/> bytes.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="start">The first byte's position.</param>
    /// <param name="size">The format's size.</param>
    /// <returns>Exactly <paramref name="size"/> bytes.</returns>
    /// <exception cref="Agate.Csv.PythonException"><c>struct.error</c> when there are fewer.</exception>
    public static ReadOnlySpan<byte> Fields(byte[] data, long start, int size)
    {
        ReadOnlySpan<byte> fields = Slice(data, start, size);
        return fields.Length == size ? fields : throw XlsErrors.Struct(size);
    }

    /// <summary><c>unpack('&lt;H', data[position:position + 2])</c>.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="position">The field's position.</param>
    /// <returns>The value.</returns>
    public static int UInt16(byte[] data, long position) => UInt16(Fields(data, position, 2));

    /// <summary><c>unpack('&lt;i', data[position:position + 4])</c>.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="position">The field's position.</param>
    /// <returns>The value.</returns>
    public static int Int32(byte[] data, long position) => Int32(Fields(data, position, 4));

    /// <summary>An unsigned 16-bit field of bytes already checked for size.</summary>
    /// <param name="fields">The bytes from the field on.</param>
    /// <returns>The value.</returns>
    public static int UInt16(ReadOnlySpan<byte> fields) => BinaryPrimitives.ReadUInt16LittleEndian(fields);

    /// <summary>A signed 32-bit field of bytes already checked for size.</summary>
    /// <param name="fields">The bytes from the field on.</param>
    /// <returns>The value.</returns>
    public static int Int32(ReadOnlySpan<byte> fields) => BinaryPrimitives.ReadInt32LittleEndian(fields);

    /// <summary><c>data[position]</c>.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="position">The position, 0 or more.</param>
    /// <returns>The byte.</returns>
    /// <exception cref="Agate.Csv.PythonException"><c>IndexError</c> past the end.</exception>
    public static byte At(byte[] data, long position) => position < data.Length ? data[position] : throw XlsErrors.Index(string.Empty);

    /// <summary><c>unpack('&lt;ni', data[start:start + size])</c>: every signed 32-bit entry of a sector.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="start">The first entry's position.</param>
    /// <param name="count">How many entries.</param>
    /// <returns>The entries.</returns>
    public static int[] Int32Array(byte[] data, long start, int count)
    {
        ReadOnlySpan<byte> fields = Fields(data, start, count * 4);
        int[] entries = new int[count];
        for (int index = 0; index < count; index++)
        {
            entries[index] = Int32(fields[(index * 4)..]);
        }

        return entries;
    }
}
