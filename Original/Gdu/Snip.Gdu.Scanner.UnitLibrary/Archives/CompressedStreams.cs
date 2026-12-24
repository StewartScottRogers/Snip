using Snip.Decompression;

namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// Decompresses a bzip2 or xz file as Go's <c>compress/bzip2</c> and gdu's xz reader do: its streams one after another, a
/// block at a time, and anything else after a stream refused.
/// </summary>
internal static class CompressedStreams
{
    private const int XzPaddingUnit = 4;

    /// <summary>What the streams of a bzip2 file hold.</summary>
    /// <param name="file">The file.</param>
    /// <returns>Segments, each valid until the next is asked for. Asking throws <see cref="CompressedDataException"/> where the file is damaged, ends early or holds no stream.</returns>
    public static IEnumerable<ReadOnlyMemory<byte>> DecodeBzip2(Stream file)
    {
        CompressedInput input = new(file);
        Bzip2Decoder decoder = new();
        do
        {
            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input))
            {
                yield return segment;
            }
        }
        while (!input.IsAtEnd);
    }

    /// <summary>What the streams of an xz file hold. The whole file's structure is checked at once, before any segment is asked for.</summary>
    /// <param name="file">The file, which can seek.</param>
    /// <returns>Segments, each valid until the next is asked for. Asking throws <see cref="CompressedDataException"/> where the file is damaged or holds no stream.</returns>
    /// <exception cref="InvalidDataException">gdu's check refuses the file (<see cref="XzDictionaryCheck"/>).</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> DecodeXz(Stream file)
    {
        new XzDictionaryCheck(file).ThrowUnlessReadable();
        file.Position = 0;
        return DecodeXzStreams(new CompressedInput(file));
    }

    private static IEnumerable<ReadOnlyMemory<byte>> DecodeXzStreams(CompressedInput input)
    {
        // The limit holds here too: the index the check goes by may name other blocks than the file holds.
        XzDecoder decoder = new((uint)XzDictionaryCheck.LargestDictionary);
        do
        {
            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input))
            {
                yield return segment;
            }

            while (input.Peek(XzPaddingUnit).SequenceEqual(new byte[XzPaddingUnit]))
            {
                input.ReadBytes(XzPaddingUnit);
            }
        }
        while (!input.IsAtEnd);
    }
}
