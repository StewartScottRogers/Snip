using System.Buffers.Binary;
using System.Numerics;

namespace Snip.Gdu.Storage.Badger;

/// <summary>Reads the numbers of badger's files, every offset checked, and computes their CRC-32C checksums.</summary>
internal static class ByteReading
{
    /// <summary>A part of a file.</summary>
    /// <exception cref="BadgerCorruptException">The part reaches outside the data.</exception>
    public static ReadOnlyMemory<byte> Slice(ReadOnlyMemory<byte> data, long offset, long length) =>
        offset >= 0 && length >= 0 && offset <= data.Length - length ? data.Slice((int)offset, (int)length) : throw new BadgerCorruptException();

    /// <summary>A big-endian 32-bit number.</summary>
    public static uint BigEndian32(ReadOnlyMemory<byte> data, long offset) => BinaryPrimitives.ReadUInt32BigEndian(Slice(data, offset, 4).Span);

    /// <summary>A little-endian 32-bit number.</summary>
    public static uint LittleEndian32(ReadOnlyMemory<byte> data, long offset) => BinaryPrimitives.ReadUInt32LittleEndian(Slice(data, offset, 4).Span);

    /// <summary>A little-endian 16-bit number.</summary>
    public static ushort LittleEndian16(ReadOnlyMemory<byte> data, long offset) => BinaryPrimitives.ReadUInt16LittleEndian(Slice(data, offset, 2).Span);

    /// <summary>Reads a variable-length number (seven bits a byte, low first), and moves past it.</summary>
    /// <returns><see langword="false"/> when the data ends inside it or it does not fit 64 bits.</returns>
    public static bool TryReadVarint(ReadOnlySpan<byte> data, ref int offset, out ulong value)
    {
        value = 0;
        for (int shift = 0; shift < 64 && offset < data.Length; shift += 7)
        {
            byte next = data[offset++];
            value |= (ulong)(next & 0x7F) << shift;
            if (next < 0x80)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The CRC-32C (Castagnoli) of the data.</summary>
    public static uint Crc32C(ReadOnlySpan<byte> data)
    {
        uint crc = uint.MaxValue;
        for (; data.Length >= sizeof(ulong); data = data[sizeof(ulong)..])
        {
            crc = BitOperations.Crc32C(crc, BinaryPrimitives.ReadUInt64LittleEndian(data));
        }

        foreach (byte next in data)
        {
            crc = BitOperations.Crc32C(crc, next);
        }

        return ~crc;
    }
}
