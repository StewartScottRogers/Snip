namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// Decodes LZMA data as liblzma 5.8.4 does. The window matches copy from is the output itself, so its memory grows
/// with what was decoded and not with the size a header declares.
/// </summary>
/// <param name="output">Receives the decompressed bytes.</param>
internal sealed class LzmaDecoder(DecompressedOutput output)
{
    /// <summary>The size to give <see cref="Decode"/> for data that ends only at its end marker.</summary>
    internal const long UnknownSize = -1;

    private const int States = 12;
    private const int FirstStateAfterMatch = 7;
    private const int PositionStates = 16;
    private const int LiteralTreeSize = 0x300;
    private const int LargestPropertiesByte = (((4 * 5) + 4) * 9) + 8;

    private readonly ushort[] isMatch = new ushort[States * PositionStates];
    private readonly ushort[] isRepeat = new ushort[States];
    private readonly ushort[] isLaterRepeat = new ushort[States];
    private readonly ushort[] isLongFirstRepeat = new ushort[States * PositionStates];
    private readonly ushort[] isThirdOrFourthRepeat = new ushort[States];
    private readonly ushort[] isFourthRepeat = new ushort[States];
    private readonly LzmaLengthDecoder matchLengths = new();
    private readonly LzmaLengthDecoder repeatLengths = new();
    private readonly LzmaDistanceDecoder distances = new();
    private readonly uint[] recentDistances = new uint[4];
    private ushort[] literals = [];

    private int literalContextBits;
    private int literalPositionMask;
    private int positionMask;
    private int state;
    private int windowStart;
    private uint windowSize;

    private int WindowPosition => output.Length - windowStart;

    /// <summary>Starts an empty window at the end of the output.</summary>
    /// <param name="size">The most bytes back a match may copy from, as declared.</param>
    internal void StartWindow(uint size)
    {
        windowStart = output.Length;
        windowSize = size;
    }

    /// <summary>Takes a byte of properties (<c>lc</c>, <c>lp</c> and <c>pb</c>) and resets the state.</summary>
    /// <param name="properties">The byte.</param>
    /// <returns>Whether liblzma supports the properties.</returns>
    internal bool TrySetProperties(byte properties)
    {
        int literalPositionBits = properties / 9 % 5;
        literalContextBits = properties % 9;
        if (properties > LargestPropertiesByte || literalContextBits + literalPositionBits > 4)
        {
            return false;
        }

        positionMask = (1 << (properties / 45)) - 1;
        literalPositionMask = (1 << literalPositionBits) - 1;
        Array.Resize(ref literals, LiteralTreeSize << (literalContextBits + literalPositionBits));
        ResetState();
        return true;
    }

    /// <summary>Forgets what the data read so far taught it, but keeps the window and the properties.</summary>
    internal void ResetState()
    {
        state = 0;
        recentDistances.AsSpan().Clear();
        foreach (ushort[] probabilities in (ReadOnlySpan<ushort[]>)[isMatch, isRepeat, isLaterRepeat, isLongFirstRepeat, isThirdOrFourthRepeat, isFourthRepeat, literals])
        {
            probabilities.AsSpan().Fill(LzmaRangeDecoder.InitialProbability);
        }

        matchLengths.Reset();
        repeatLengths.Reset();
        distances.Reset();
    }

    /// <summary>Decodes data of a known size, or up to its end marker.</summary>
    /// <param name="bits">The compressed bits, started.</param>
    /// <param name="size">How many bytes the data decompresses to, or <see cref="UnknownSize"/>.</param>
    /// <param name="mayHaveEndMarker">Whether data of a known size may still end with a marker.</param>
    internal void Decode(LzmaRangeDecoder bits, long size, bool mayHaveEndMarker)
    {
        long left = size == UnknownSize ? long.MaxValue : size;
        while (left > 0 || !IsAtEndWithoutMarker(bits, mayHaveEndMarker))
        {
            int length = DecodeSymbol(bits, left);
            if (length == 0)
            {
                ThrowUnlessMarkerEndsData(bits, size == UnknownSize || left == 0);
                return;
            }

            left -= length;
        }
    }

    private static bool IsAtEndWithoutMarker(LzmaRangeDecoder bits, bool mayHaveEndMarker)
    {
        bits.Normalize();
        return bits.IsFinished || (mayHaveEndMarker ? false : throw CompressedDataErrors.CorruptLzmaData());
    }

    private static void ThrowUnlessMarkerEndsData(LzmaRangeDecoder bits, bool isMarkerValid)
    {
        if (isMarkerValid)
        {
            bits.Normalize();
        }

        if (!isMarkerValid || !bits.IsFinished)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }
    }

    /// <summary>Decodes a literal or a match.</summary>
    /// <returns>How many bytes it wrote; 0 for the end marker.</returns>
    private int DecodeSymbol(LzmaRangeDecoder bits, long left)
    {
        int positionState = WindowPosition & positionMask;
        if (bits.ReadBit(ref isMatch[(state * PositionStates) + positionState]) == 0)
        {
            byte literal = ReadLiteral(bits);
            WriteLiteral(literal, left);
            return 1;
        }

        int length = bits.ReadBit(ref isRepeat[state]) == 0
            ? ReadMatch(bits, positionState)
            : ReadRepeat(bits, positionState);
        if (recentDistances[0] == uint.MaxValue)
        {
            return 0;
        }

        CopyMatch(length, left);
        return length;
    }

    private void WriteLiteral(byte literal, long left)
    {
        if (left == 0)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        output.Write(literal);
        state = state switch
        {
            < 4 => 0,
            < 10 => state - 3,
            _ => state - 6,
        };
    }

    private byte ReadLiteral(LzmaRangeDecoder bits)
    {
        int position = WindowPosition;
        int previous = position == 0 ? 0 : output.FromBack(1);
        int context = ((position & literalPositionMask) << literalContextBits) + (previous >> (8 - literalContextBits));
        Span<ushort> tree = literals.AsSpan(context * LiteralTreeSize, LiteralTreeSize);
        return state < FirstStateAfterMatch
            ? (byte)bits.ReadTree(tree[..0x100])
            : ReadLiteralAfterMatch(bits, tree, output.FromBack((int)recentDistances[0] + 1));
    }

    /// <summary>Reads a literal that differs from <paramref name="matched"/>, the byte the last match would have gone on with.</summary>
    private static byte ReadLiteralAfterMatch(LzmaRangeDecoder bits, Span<ushort> tree, int matched)
    {
        int node = 1;
        int offset = 0x100;
        while (node < 0x100)
        {
            matched <<= 1;
            int matchedBit = matched & offset;
            int bit = bits.ReadBit(ref tree[offset + matchedBit + node]);
            node = (node << 1) | bit;
            offset &= bit == 0 ? ~matchedBit : matchedBit;
        }

        return (byte)node;
    }

    private int ReadMatch(LzmaRangeDecoder bits, int positionState)
    {
        int length = matchLengths.ReadLength(bits, positionState);
        MoveDistancesBack(3);
        recentDistances[0] = distances.ReadDistance(bits, length);
        state = state < FirstStateAfterMatch ? 7 : 10;
        return length;
    }

    /// <summary>Reads a match at one of the last four distances.</summary>
    private int ReadRepeat(LzmaRangeDecoder bits, int positionState)
    {
        bool isAfterLiteral = state < FirstStateAfterMatch;
        if (bits.ReadBit(ref isLaterRepeat[state]) == 1)
        {
            TakeLaterDistance(bits);
        }
        else if (bits.ReadBit(ref isLongFirstRepeat[(state * PositionStates) + positionState]) == 0)
        {
            state = isAfterLiteral ? 9 : 11;
            return 1;
        }

        state = isAfterLiteral ? 8 : 11;
        return repeatLengths.ReadLength(bits, positionState);
    }

    private void TakeLaterDistance(LzmaRangeDecoder bits)
    {
        int index = 1;
        if (bits.ReadBit(ref isThirdOrFourthRepeat[state]) == 1)
        {
            index = 2 + bits.ReadBit(ref isFourthRepeat[state]);
        }

        uint distance = recentDistances[index];
        MoveDistancesBack(index);
        recentDistances[0] = distance;
    }

    private void MoveDistancesBack(int count) => recentDistances.AsSpan(0, count).CopyTo(recentDistances.AsSpan(1));

    private void CopyMatch(int length, long left)
    {
        uint distance = recentDistances[0];
        if (distance >= (uint)WindowPosition || distance >= windowSize || length > left)
        {
            throw CompressedDataErrors.CorruptLzmaData();
        }

        output.CopyFromBack((int)distance + 1, length);
    }
}
