using System.Buffers.Binary;
using System.Text;

namespace Snip.Api.AotConsumer.Symbols;

/// <summary>
/// A Multi-Stream File, the container of a native (non-portable) PDB: a superblock, a block map, a stream
/// directory, and each stream as a list of fixed-size blocks that need not be contiguous.
/// </summary>
internal sealed class MsfFile
{
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("Microsoft C/C++ MSF 7.00\r\n\u001aDS\0\0\0");
    private readonly byte[] _data;
    private readonly int _blockSize;
    private readonly uint[] _sizes;
    private readonly uint[][] _blocks;

    private MsfFile(byte[] data, int blockSize, uint[] sizes, uint[][] blocks)
    {
        _data = data;
        _blockSize = blockSize;
        _sizes = sizes;
        _blocks = blocks;
    }

    /// <summary>Gets the number of streams.</summary>
    public int StreamCount => _sizes.Length;

    /// <summary>Parses the superblock and the stream directory.</summary>
    /// <param name="data">The file's bytes.</param>
    /// <returns>The file.</returns>
    /// <exception cref="InvalidDataException">The bytes are not an MSF file.</exception>
    public static MsfFile Parse(byte[] data)
    {
        if (data.Length < 56 || !data.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            throw new InvalidDataException("Not a Multi-Stream File (no 'Microsoft C/C++ MSF 7.00' header); a portable PDB, perhaps.");
        }

        // Superblock after the 32-byte magic: BlockSize, FreeBlockMapBlock, NumBlocks, NumDirectoryBytes, Unknown, BlockMapAddr.
        int blockSize = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(32));
        int directoryBytes = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(44));
        int blockMapAddress = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(52));

        int directoryBlockCount = (directoryBytes + blockSize - 1) / blockSize;
        uint[] directoryBlocks = new uint[directoryBlockCount];
        for (int i = 0; i < directoryBlockCount; i++)
        {
            directoryBlocks[i] = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((blockMapAddress * blockSize) + (i * 4)));
        }

        byte[] directory = Gather(data, blockSize, directoryBlocks, (uint)directoryBytes);

        // Directory: NumStreams, then each stream's size, then each stream's block numbers back to back.
        int streamCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(directory);
        uint[] sizes = new uint[streamCount];
        uint[][] blocks = new uint[streamCount][];
        int cursor = 4 + (streamCount * 4);
        for (int i = 0; i < streamCount; i++)
        {
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(directory.AsSpan(4 + (i * 4)));
            sizes[i] = size == uint.MaxValue ? 0 : size;
            int count = (int)((sizes[i] + (uint)blockSize - 1) / (uint)blockSize);
            blocks[i] = new uint[count];
            for (int b = 0; b < count; b++)
            {
                blocks[i][b] = BinaryPrimitives.ReadUInt32LittleEndian(directory.AsSpan(cursor));
                cursor += 4;
            }
        }

        return new MsfFile(data, blockSize, sizes, blocks);
    }

    /// <summary>Reads a whole stream.</summary>
    /// <param name="index">The stream number.</param>
    /// <returns>The stream's bytes.</returns>
    public byte[] ReadStream(int index) => Gather(_data, _blockSize, _blocks[index], _sizes[index]);

    /// <summary>Gets the position in the file of a byte of a stream.</summary>
    /// <param name="index">The stream number.</param>
    /// <param name="offset">The offset inside the stream.</param>
    /// <returns>The file offset.</returns>
    public int FileOffset(int index, int offset) => (int)(_blocks[index][offset / _blockSize] * (uint)_blockSize) + (offset % _blockSize);

    private static byte[] Gather(byte[] data, int blockSize, uint[] blocks, uint size)
    {
        byte[] result = new byte[size];
        for (int i = 0; i < blocks.Length; i++)
        {
            int length = Math.Min(blockSize, (int)size - (i * blockSize));
            Array.Copy(data, (long)blocks[i] * blockSize, result, (long)i * blockSize, length);
        }

        return result;
    }
}
