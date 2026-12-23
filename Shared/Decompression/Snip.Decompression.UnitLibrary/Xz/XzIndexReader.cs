using System.Buffers.Binary;

namespace Snip.Decompression.Xz;

/// <summary>Reads the index of an xz stream, whose first byte has been read, and compares it with the blocks that came before it.</summary>
/// <param name="input">The compressed data.</param>
internal sealed class XzIndexReader(CompressedInput input)
{
    private const int CrcSize = 4;

    private ulong crc = ReflectedCrc.Crc32.Append(0, [0]);
    private long size = 1;

    /// <summary>Reads the index; one that disagrees with <paramref name="blocks"/> is bad data.</summary>
    /// <param name="blocks">The sizes of the blocks decoded.</param>
    /// <returns>The index's size in bytes, its CRC-32 included.</returns>
    internal long ReadAndVerify(XzBlockSizes blocks)
    {
        ThrowUnlessIntact(XzVariableLengthInteger.Read(ReadByte) == blocks.Count);
        using XzBlockSizes records = new();
        while (records.Count < blocks.Count)
        {
            long unpaddedSize = XzVariableLengthInteger.Read(ReadByte);
            records.Add(unpaddedSize, XzVariableLengthInteger.Read(ReadByte));
            ThrowUnlessIntact(!records.Exceeds(blocks));
        }

        while (size % 4 != 0)
        {
            ThrowUnlessIntact(ReadByte() == 0);
        }

        ThrowUnlessIntact(records.Matches(blocks));
        ThrowUnlessIntact(crc == BinaryPrimitives.ReadUInt32LittleEndian(input.ReadBytes(CrcSize)));
        return size + CrcSize;
    }

    private byte ReadByte()
    {
        byte value = input.ReadByte();
        crc = ReflectedCrc.Crc32.Append(crc, new ReadOnlySpan<byte>(in value));
        size++;
        return value;
    }

    private static void ThrowUnlessIntact(bool isIntact)
    {
        if (!isIntact)
        {
            throw CompressedDataException.Corrupt();
        }
    }
}
