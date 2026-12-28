namespace Snip.Decompression.UnitTests;

/// <summary>Frames written by hand, byte for byte as RFC 8878 lays them out.</summary>
internal static class ZstdTestFrame
{
    internal const int Raw = 0;
    internal const int RunLength = 1;
    internal const int Compressed = 2;

    /// <summary>A window of 128 KiB, so that a block may be as large as blocks get.</summary>
    internal const byte LargestBlockWindow = 7 << 3;

    internal static readonly byte[] Magic = [0x28, 0xB5, 0x2F, 0xFD];

    /// <summary>The modes byte that says each of the three tables repeats one code.</summary>
    internal const byte AllRunLength = 0x54;

    /// <summary>A frame with a window descriptor, no size and no checksum, whose last block is the last of <paramref name="blocks"/>.</summary>
    internal static byte[] Of(params (int Type, byte[] Content)[] blocks)
    {
        List<byte> frame = [.. Magic, 0, LargestBlockWindow];
        for (int index = 0; index < blocks.Length; index++)
        {
            frame.AddRange(Block(blocks[index].Type, blocks[index].Content.Length, index == blocks.Length - 1));
            frame.AddRange(blocks[index].Content);
        }

        return [.. frame];
    }

    internal static byte[] Block(int type, int size, bool isLast)
    {
        int header = (size << 3) | (type << 1) | (isLast ? 1 : 0);
        return [(byte)header, (byte)(header >> 8), (byte)(header >> 16)];
    }

    /// <summary>Literals written as they are, with a one-byte header.</summary>
    internal static byte[] Literals(string text) => [(byte)(text.Length << 3), .. text.Select(letter => (byte)letter)];

    /// <summary>
    /// A compressed block of sequences that all have one literal length code, one offset code and one match length code, so that
    /// <paramref name="bits"/> holds only their extra bits.
    /// </summary>
    internal static (int Type, byte[] Content) Sequences(string literals, byte count, byte literalCode, byte offsetCode, byte matchCode, params byte[] bits) =>
        (Compressed, [.. Literals(literals), count, AllRunLength, literalCode, offsetCode, matchCode, .. bits]);

    /// <summary>The text of every frame in <paramref name="data"/>.</summary>
    internal static byte[] Decode(byte[] data)
    {
        CompressedInput input = Decompressed.Input(data);
        using MemoryStream text = new();
        do
        {
            text.Write(Decompressed.Join(ZstdDecoder.DecodeStream(input)));
        }
        while (!input.IsAtEnd);

        return text.ToArray();
    }
}
