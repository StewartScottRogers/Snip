using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>Decompresses an xz file: its streams one after another, with the padding allowed between them.</summary>
internal static class XzText
{
    private const int PaddingUnit = 4;

    /// <summary>The text of every stream. The file's structure is checked at once, before any text is asked for.</summary>
    /// <param name="file">The file, which can seek.</param>
    /// <returns>Segments, each valid until the next is asked for.</returns>
    /// <exception cref="ViewedFileException">gdu's check refuses it (<see cref="XzDictionaryCheck"/>).</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decompress(Stream file)
    {
        new XzDictionaryCheck(file).ThrowUnlessReadable();
        file.Position = 0;
        return DecompressStreams(file);
    }

    private static IEnumerable<ReadOnlyMemory<byte>> DecompressStreams(Stream file)
    {
        CompressedInput input = new(file);
        XzDecoder decoder = new((uint)XzDictionaryCheck.LargestDictionary);
        while (!input.IsAtEnd)
        {
            if (!input.Peek(PaddingUnit).ContainsAnyExcept((byte)0))
            {
                input.ReadBytes(input.Peek(PaddingUnit).Length);
                continue;
            }

            foreach (ReadOnlyMemory<byte> segment in decoder.DecodeStream(input).WithViewedFailures("xz: corrupt input"))
            {
                yield return segment;
            }
        }
    }
}
