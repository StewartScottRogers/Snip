namespace Snip.Decompression.UnitTests;

/// <summary>The whole text of one compressed stream.</summary>
internal static class Decompressed
{
    internal static byte[] Bzip2(byte[] stream) => Join(new Bzip2Decoder().DecodeStream(Input(stream)));

    internal static byte[] Xz(byte[] stream) => Join(new XzDecoder().DecodeStream(Input(stream)));

    internal static byte[] LzmaAlone(byte[] stream) => Join(LzmaAloneDecoder.DecodeStream(Input(stream)));

    internal static CompressedInput Input(byte[] bytes) => new(new MemoryStream(bytes));

    internal static byte[] Join(IEnumerable<ReadOnlyMemory<byte>> segments)
    {
        using MemoryStream text = new();
        foreach (ReadOnlyMemory<byte> segment in segments)
        {
            text.Write(segment.Span);
        }

        return text.ToArray();
    }
}
