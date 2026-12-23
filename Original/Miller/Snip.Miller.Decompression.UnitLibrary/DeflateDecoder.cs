using Snip.Decompression;

namespace Snip.Miller.Decompression;

/// <summary>
/// Decodes deflate data (RFC 1951) as Go's <c>compress/flate</c> does: damaged data gives every byte before the damage, and then Go's
/// error. <see cref="System.IO.Compression.DeflateStream"/> drops those bytes, and does not say where the data ended (ADR-0307).
/// It holds one window of 64 KiB, which the streams it decodes one after another share.
/// </summary>
internal sealed class DeflateDecoder
{
    private const int WindowLength = 64 * 1024;
    private const int History = 32 * 1024;
    private const int LongestMatch = 258;
    private const int EndOfBlock = 256;
    private const int MostLiteralCodes = 286;
    private const int MostDistanceCodes = 30;
    private const int RepeatPrevious = 16;

    private static readonly DeflateCodeTable FixedLiterals = DeflateCodeTable.Of(
        [.. Enumerable.Repeat((byte)8, 144), .. Enumerable.Repeat((byte)9, 112), .. Enumerable.Repeat((byte)7, 24), .. Enumerable.Repeat((byte)8, 8)]);

    private static readonly DeflateCodeTable FixedDistances = DeflateCodeTable.Of([.. Enumerable.Repeat((byte)5, 32)]);

    private readonly DeflateCodeTable dynamicLiterals = new();
    private readonly DeflateCodeTable dynamicDistances = new();
    private readonly byte[] codeLengths = new byte[MostLiteralCodes + MostDistanceCodes];
    private readonly byte[] window = new byte[WindowLength];
    private int written;
    private DeflateBlock block;
    private bool isLastBlock;
    private int uncompressedLeft;
    private DeflateCodeTable literals = FixedLiterals;
    private DeflateCodeTable distances = FixedDistances;

    private enum DeflateBlock
    {
        None,
        Uncompressed,
        Compressed,
        LastHasEnded,
    }

    private static ReadOnlySpan<byte> CodeLengthOrder => [16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15];

    /// <summary>Decodes the data at the input's position and leaves the position right after it.</summary>
    /// <param name="input">The compressed data.</param>
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for.</returns>
    /// <exception cref="CompressedDataException">The data is cut short; every byte decoded before that has been given.</exception>
    /// <exception cref="IOException">The data is damaged, in Go's words; every byte decoded before that has been given.</exception>
    public IEnumerable<ReadOnlyMemory<byte>> DecodeStream(CompressedInput input)
    {
        DeflateBitReader bits = new(input);
        this.written = 0;
        this.block = DeflateBlock.None;
        while (this.block != DeflateBlock.LastHasEnded)
        {
            if (this.written > WindowLength - LongestMatch)
            {
                this.window.AsSpan(this.written - History, History).CopyTo(this.window);
                this.written = History;
            }

            int given = this.written;
            IOException? damage = this.FillWindow(input, bits);
            yield return this.window.AsMemory(given, this.written - given);
            if (damage is not null)
            {
                throw damage;
            }
        }
    }

    /// <summary>Decodes until the window is full, the last block has ended or the data is damaged, which it returns.</summary>
    private IOException? FillWindow(CompressedInput input, DeflateBitReader bits)
    {
        try
        {
            while (this.block != DeflateBlock.LastHasEnded && this.written <= WindowLength - LongestMatch)
            {
                this.DecodeNext(input, bits);
            }

            return null;
        }
        catch (IOException exception)
        {
            return exception;
        }
    }

    /// <summary>Decodes a symbol or a run of uncompressed bytes, after the start of its block when it is the first.</summary>
    private void DecodeNext(CompressedInput input, DeflateBitReader bits)
    {
        if (this.block == DeflateBlock.None)
        {
            this.isLastBlock = bits.ReadBits(1) == 1;
            this.StartBlock(input, bits);
        }

        bool hasEnded = this.block == DeflateBlock.Uncompressed ? this.CopyUncompressed(input) : this.DecodeSymbol(bits);
        if (hasEnded)
        {
            this.block = this.isLastBlock ? DeflateBlock.LastHasEnded : DeflateBlock.None;
        }
    }

    private void StartBlock(CompressedInput input, DeflateBitReader bits)
    {
        switch (bits.ReadBits(2))
        {
            case 0:
                this.uncompressedLeft = ReadUncompressedLength(input, bits);
                this.block = DeflateBlock.Uncompressed;
                break;
            case 1:
                (this.literals, this.distances) = (FixedLiterals, FixedDistances);
                this.block = DeflateBlock.Compressed;
                break;
            case 2:
                this.ReadDynamicCodes(bits);
                (this.literals, this.distances) = (this.dynamicLiterals, this.dynamicDistances);
                this.block = DeflateBlock.Compressed;
                break;
            default:
                throw bits.Corrupt();
        }
    }

    private static int ReadUncompressedLength(CompressedInput input, DeflateBitReader bits)
    {
        bits.DropPartialByte();
        ReadOnlySpan<byte> lengths = input.ReadBytes(4);
        int length = lengths[0] | (lengths[1] << 8);
        int complement = lengths[2] | (lengths[3] << 8);
        return (length ^ complement) == 0xFFFF ? length : throw bits.Corrupt();
    }

    /// <summary>Copies what is left of an uncompressed block, as far as the window has room and the input holds it.</summary>
    /// <returns>Whether the block has ended.</returns>
    private bool CopyUncompressed(CompressedInput input)
    {
        if (this.uncompressedLeft == 0)
        {
            return true;
        }

        int available = input.Peek(Math.Min(this.uncompressedLeft, WindowLength - this.written)).Length;
        input.ReadBytes(Math.Max(1, available)).CopyTo(this.window.AsSpan(this.written));
        this.written += available;
        this.uncompressedLeft -= available;
        return this.uncompressedLeft == 0;
    }

    /// <summary>Decodes a byte, or a copy of earlier bytes.</summary>
    /// <returns>Whether it was the end of the block.</returns>
    private bool DecodeSymbol(DeflateBitReader bits)
    {
        int symbol = bits.ReadSymbol(this.literals);
        if (symbol < EndOfBlock)
        {
            this.window[this.written++] = (byte)symbol;
        }
        else if (symbol > EndOfBlock)
        {
            int length = ReadMatchLength(bits, symbol);
            this.CopyMatch(length, this.ReadDistance(bits));
        }

        return symbol == EndOfBlock;
    }

    /// <summary>Reads the length that symbols 257 to 285 stand for: eight without further bits, then four for each number of further bits from 1 to 5, then 258.</summary>
    private static int ReadMatchLength(DeflateBitReader bits, int symbol)
    {
        int index = symbol - (EndOfBlock + 1);
        if (index < 8)
        {
            return index + 3;
        }

        if (symbol >= MostLiteralCodes)
        {
            throw bits.Corrupt();
        }

        int extraBits = (index >> 2) - 1;
        return symbol == MostLiteralCodes - 1 ? LongestMatch : ((4 + (index & 3)) << extraBits) + 3 + bits.ReadBits(extraBits);
    }

    private int ReadDistance(DeflateBitReader bits)
    {
        int symbol = bits.ReadSymbol(this.distances);
        if (symbol >= MostDistanceCodes)
        {
            throw bits.Corrupt();
        }

        int extraBits = Math.Max(0, (symbol >> 1) - 1);
        int distance = symbol < 4 ? symbol + 1 : ((2 + (symbol & 1)) << extraBits) + 1 + bits.ReadBits(extraBits);
        return distance <= this.written ? distance : throw bits.Corrupt();
    }

    private void CopyMatch(int length, int distance)
    {
        Span<byte> from = this.window.AsSpan(this.written - distance);
        if (distance >= length)
        {
            from[..length].CopyTo(from[distance..]);
        }
        else
        {
            // The copy runs into its own start, which repeats the bytes.
            for (int index = 0; index < length; index++)
            {
                from[distance + index] = from[index];
            }
        }

        this.written += length;
    }

    /// <summary>Reads the codes of a block that brings its own, whose lengths are written in a code of their own.</summary>
    private void ReadDynamicCodes(DeflateBitReader bits)
    {
        int literalCount = ReadCount(bits, 5, 257, MostLiteralCodes);
        int distanceCount = ReadCount(bits, 5, 1, MostDistanceCodes);
        int codeLengthCount = ReadCount(bits, 4, 4, CodeLengthOrder.Length);
        Span<byte> lengthsOfCodeLengths = stackalloc byte[CodeLengthOrder.Length];
        lengthsOfCodeLengths.Clear();
        foreach (byte symbol in CodeLengthOrder[..codeLengthCount])
        {
            lengthsOfCodeLengths[symbol] = (byte)bits.ReadBits(3);
        }

        // The literals' table holds the codes of the lengths until these are read.
        Require(bits, this.dynamicLiterals.TrySet(lengthsOfCodeLengths));
        Span<byte> lengths = this.codeLengths.AsSpan(0, literalCount + distanceCount);
        this.ReadCodeLengths(bits, lengths);
        Require(bits, this.dynamicLiterals.TrySet(lengths[..literalCount]) && this.dynamicDistances.TrySet(lengths[literalCount..]));
        this.dynamicLiterals.StartWithAtLeast(lengths[EndOfBlock]);
    }

    private void ReadCodeLengths(DeflateBitReader bits, Span<byte> lengths)
    {
        int index = 0;
        while (index < lengths.Length)
        {
            int symbol = bits.ReadSymbol(this.dynamicLiterals);
            if (symbol < RepeatPrevious)
            {
                lengths[index++] = (byte)symbol;
            }
            else
            {
                index = RepeatCodeLength(bits, lengths, index, symbol);
            }
        }
    }

    /// <summary>Writes a repeated length, the one before or 0, and gives the place after it.</summary>
    private static int RepeatCodeLength(DeflateBitReader bits, Span<byte> lengths, int index, int symbol)
    {
        byte repeated = 0;
        if (symbol == RepeatPrevious)
        {
            Require(bits, index > 0);
            repeated = lengths[index - 1];
        }

        int count = symbol switch
        {
            RepeatPrevious => 3 + bits.ReadBits(2),
            RepeatPrevious + 1 => 3 + bits.ReadBits(3),
            _ => 11 + bits.ReadBits(7),
        };
        Require(bits, index + count <= lengths.Length);
        lengths.Slice(index, count).Fill(repeated);
        return index + count;
    }

    private static int ReadCount(DeflateBitReader bits, int width, int least, int most)
    {
        int count = least + bits.ReadBits(width);
        Require(bits, count <= most);
        return count;
    }

    private static void Require(DeflateBitReader bits, bool isSound)
    {
        if (!isSound)
        {
            throw bits.Corrupt();
        }
    }
}
