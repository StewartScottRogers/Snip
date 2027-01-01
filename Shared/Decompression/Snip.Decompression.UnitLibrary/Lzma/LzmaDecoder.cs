namespace Snip.Decompression.Lzma;

/// <summary>Decodes LZMA data as liblzma 5.8.4 does, into the window its matches copy from.</summary>
/// <param name="window">Receives the decompressed bytes.</param>
internal sealed class LzmaDecoder(SlidingWindow window)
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

    /// <summary>Whether liblzma supports the properties (<c>lc</c>, <c>lp</c> and <c>pb</c>) in a byte.</summary>
    /// <param name="properties">The byte.</param>
    internal static bool AreSupported(byte properties) =>
        properties <= LargestPropertiesByte && (properties % 9) + (properties / 9 % 5) <= 4;

    /// <summary>Takes a byte of supported properties and resets the state.</summary>
    /// <param name="properties">The byte.</param>
    internal void SetProperties(byte properties)
    {
        int literalPositionBits = properties / 9 % 5;
        literalContextBits = properties % 9;
        positionMask = (1 << (properties / 45)) - 1;
        literalPositionMask = (1 << literalPositionBits) - 1;
        Array.Resize(ref literals, LiteralTreeSize << (literalContextBits + literalPositionBits));
        ResetState();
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
    /// <returns>The decompressed bytes in order, each segment valid until the next is asked for. Those before bad data are given before it is reported.</returns>
    internal IEnumerable<ReadOnlyMemory<byte>> Decode(LzmaRangeDecoder bits, long size, bool mayHaveEndMarker)
    {
        long left = size == UnknownSize ? long.MaxValue : size;
        bool isAtEnd = false;
        while (!isAtEnd)
        {
            CompressedDataException? failure = null;
            try
            {
                isAtEnd = DecodeSegment(bits, size == UnknownSize, mayHaveEndMarker, ref left);
            }
            catch (CompressedDataException error)
            {
                failure = error;
            }

            foreach (ReadOnlyMemory<byte> segment in window.TakeNew())
            {
                yield return segment;
            }

            if (failure is not null)
            {
                throw failure;
            }
        }
    }

    /// <summary>Decodes until the window has a full segment or the data ends.</summary>
    /// <returns>Whether the data has ended.</returns>
    private bool DecodeSegment(LzmaRangeDecoder bits, bool isSizeUnknown, bool mayHaveEndMarker, ref long left)
    {
        while (!window.HasFullSegment)
        {
            if (left == 0 && IsAtEndWithoutMarker(bits, mayHaveEndMarker))
            {
                return true;
            }

            int length = DecodeSymbol(bits, left);
            if (length == 0)
            {
                ThrowUnlessMarkerEndsData(bits, isSizeUnknown || left == 0);
                return true;
            }

            left -= length;
        }

        return false;
    }

    private static bool IsAtEndWithoutMarker(LzmaRangeDecoder bits, bool mayHaveEndMarker)
    {
        bits.Normalize();
        return bits.IsFinished || (mayHaveEndMarker ? false : throw CompressedDataException.Corrupt());
    }

    private static void ThrowUnlessMarkerEndsData(LzmaRangeDecoder bits, bool isMarkerValid)
    {
        if (isMarkerValid)
        {
            bits.Normalize();
        }

        if (!isMarkerValid || !bits.IsFinished)
        {
            throw CompressedDataException.Corrupt();
        }
    }

    /// <summary>Decodes a literal or a match.</summary>
    /// <returns>How many bytes it wrote; 0 for the end marker.</returns>
    private int DecodeSymbol(LzmaRangeDecoder bits, long left)
    {
        int positionState = (int)window.Length & positionMask;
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
            throw CompressedDataException.Corrupt();
        }

        window.Write(literal);
        state = state switch
        {
            < 4 => 0,
            < 10 => state - 3,
            _ => state - 6,
        };
    }

    private byte ReadLiteral(LzmaRangeDecoder bits)
    {
        int position = (int)window.Length;
        int previous = window.Length == 0 ? 0 : window.FromBack(1);
        int context = ((position & literalPositionMask) << literalContextBits) + (previous >> (8 - literalContextBits));
        Span<ushort> tree = literals.AsSpan(context * LiteralTreeSize, LiteralTreeSize);
        return state < FirstStateAfterMatch
            ? (byte)bits.ReadTree(tree[..0x100])
            : ReadLiteralAfterMatch(bits, tree, window.FromBack((int)recentDistances[0] + 1));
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
        if (length > left)
        {
            throw CompressedDataException.Corrupt();
        }

        window.CopyFromBack(recentDistances[0], length);
    }
}
