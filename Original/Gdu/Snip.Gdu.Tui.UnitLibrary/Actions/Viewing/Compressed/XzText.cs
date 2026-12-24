using Snip.Gdu.Scanner.Archives;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>Decompresses an xz file: its streams one after another, with the padding allowed between them.</summary>
internal static class XzText
{
    /// <summary>The text of every stream. The file's structure is checked at once, before any text is asked for.</summary>
    /// <param name="file">The file, which can seek.</param>
    /// <returns>Segments, each valid until the next is asked for.</returns>
    /// <exception cref="ViewedFileException">gdu's check refuses it (<see cref="XzDictionaryCheck"/>).</exception>
    public static IEnumerable<ReadOnlyMemory<byte>> Decompress(Stream file)
    {
        try
        {
            return CompressedStreams.DecodeXz(file).WithViewedFailures("xz: corrupt input");
        }
        catch (InvalidDataException refusal)
        {
            throw new ViewedFileException(refusal.Message);
        }
    }
}
