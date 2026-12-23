using Snip.Decompression;

namespace Snip.Gdu.Tui.Actions.Viewing.Compressed;

/// <summary>The text of a file: its own bytes, or what it decompresses to when it starts as a gzip, bzip2 or xz file does, whatever its name.</summary>
internal static class ViewedText
{
    // What gdu's file type library compares, so a text that starts with BZh is taken for bzip2 there too.
    private static readonly byte[] GzipStart = [0x1F, 0x8B, 8];
    private static readonly byte[] Bzip2Start = "BZh"u8.ToArray();

    /// <summary>The text, decompressed only as it is read.</summary>
    /// <param name="file">The file, which can seek.</param>
    /// <exception cref="ViewedFileException">It cannot be read, or cannot be decompressed from its very start.</exception>
    public static Stream Of(Stream file)
    {
        byte[] start = new byte[XzDecoder.HeaderMagic.Length];
        int length = ReadStart(file, start);
        file.Position = 0;
        ReadOnlySpan<byte> head = start.AsSpan(0, length);
        if (head.StartsWith(GzipStart))
        {
            return new DecompressedStream(new GzipText(file).Decompress());
        }

        if (head.StartsWith(Bzip2Start))
        {
            return new DecompressedStream(Bzip2Text.Decompress(file));
        }

        return head.SequenceEqual(XzDecoder.HeaderMagic) ? new DecompressedStream(XzText.Decompress(file)) : file;
    }

    private static int ReadStart(Stream file, byte[] start)
    {
        try
        {
            return file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        }
        catch (ViewedFileException failure)
        {
            throw new ViewedFileException($"error reading file header: {failure.Message}");
        }
    }
}
