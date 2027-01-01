using System.Buffers.Binary;

namespace Snip.Decompression.Zstd;

/// <summary>One frame being decoded: its blocks, the window they are written to, and what is checked at its end.</summary>
/// <param name="header">The frame's header.</param>
internal sealed class ZstdFrame(ZstdFrameHeader header)
{
    /// <summary>The most bytes a block may hold, compressed or not, whatever the window.</summary>
    private const int LargestBlock = 128 * 1024;

    private const int RawBlock = 0;
    private const int RunLengthBlock = 1;
    private const int CompressedBlock = 2;

    private readonly SlidingWindow window = new(header.WindowSize);
    private readonly XxHash64 hash = new();
    private readonly ZstdLiterals literals = new();
    private readonly ZstdSequences sequences = new();
    private readonly int blockMaximum = (int)Math.Min(header.WindowSize, LargestBlock);
    private uint checksum;

    /// <summary>Gets a value indicating whether the last block has been decoded.</summary>
    internal bool HasEnded { get; private set; }

    /// <summary>Decodes the next block into the window and, after the last one, reads the checksum.</summary>
    /// <param name="input">The compressed data.</param>
    /// <exception cref="CompressedDataException">The data is bad or truncated.</exception>
    internal void DecodeBlock(CompressedInput input)
    {
        ReadOnlySpan<byte> start = input.ReadBytes(3);
        int blockHeader = start[0] | (start[1] << 8) | (start[2] << 16);
        HasEnded = (blockHeader & 1) != 0;
        int type = (blockHeader >> 1) & 3;
        if (type > CompressedBlock)
        {
            throw CompressedDataException.ReservedBlockType();
        }

        int size = blockHeader >> 3;
        if (size > blockMaximum)
        {
            throw CompressedDataException.Corrupt();
        }

        Decode(input, type, size);
        if (HasEnded && header.HasChecksum)
        {
            checksum = BinaryPrimitives.ReadUInt32LittleEndian(input.ReadBytes(4));
        }
    }

    /// <summary>The bytes of the block decoded last, hashed as they are taken.</summary>
    internal IEnumerable<ReadOnlyMemory<byte>> TakeNew()
    {
        foreach (ReadOnlyMemory<byte> segment in window.TakeNew())
        {
            hash.Append(segment.Span);
            yield return segment;
        }
    }

    /// <summary>Throws when more bytes have been decoded than the header declares.</summary>
    internal void ThrowIfContentIsTooLong()
    {
        if ((ulong)window.Length > header.ContentSize)
        {
            throw CompressedDataException.ContentSizeExceeded();
        }
    }

    /// <summary>Checks the whole frame's size and checksum, once every byte has been taken.</summary>
    /// <exception cref="CompressedDataException">Either is wrong.</exception>
    internal void Verify()
    {
        if ((ulong)window.Length < header.ContentSize)
        {
            throw CompressedDataException.ContentSizeNotReached();
        }

        if (header.HasChecksum && (uint)hash.Digest() != checksum)
        {
            throw CompressedDataException.WrongChecksum();
        }
    }

    private void Decode(CompressedInput input, int type, int size)
    {
        if (type == RawBlock)
        {
            window.Write(input.ReadBytes(size));
        }
        else if (type == RunLengthBlock)
        {
            Repeat(input.ReadByte(), size);
        }
        else
        {
            byte[] block = input.ReadBytes(size).ToArray();
            ReadOnlyMemory<byte> text = literals.Read(block, blockMaximum, out int consumed);
            sequences.Execute(block.AsMemory(consumed), text.Span, window, blockMaximum);
        }
    }

    private void Repeat(byte value, int count)
    {
        if (count > 0)
        {
            window.Write(value);
            window.CopyFromBack(0, count - 1);
        }
    }
}
