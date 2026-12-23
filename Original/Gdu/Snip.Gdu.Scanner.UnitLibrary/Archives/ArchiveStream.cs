namespace Snip.Gdu.Scanner.Archives;

/// <summary>Reads whole blocks from an archive.</summary>
internal static class ArchiveStream
{
    /// <summary>Fills a buffer.</summary>
    /// <param name="stream">The stream to read.</param>
    /// <param name="buffer">The buffer to fill.</param>
    /// <returns><see langword="true"/> when it was filled, <see langword="false"/> when the stream had already ended.</returns>
    /// <exception cref="UnreadableArchiveException">The stream ended part of the way.</exception>
    public static bool TryFill(Stream stream, Span<byte> buffer)
    {
        int read = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
        if (read == buffer.Length)
        {
            return true;
        }

        return read == 0 ? false : throw new UnreadableArchiveException("it ends inside a block");
    }

    /// <summary>Fills a buffer that must be there.</summary>
    /// <param name="stream">The stream to read.</param>
    /// <param name="buffer">The buffer to fill.</param>
    /// <exception cref="UnreadableArchiveException">The stream ended first.</exception>
    public static void Fill(Stream stream, Span<byte> buffer)
    {
        if (!TryFill(stream, buffer))
        {
            throw new UnreadableArchiveException("it ends before a block");
        }
    }
}
