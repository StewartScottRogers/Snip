using System.IO.Compression;

namespace Snip.Eza.Git.Objects;

/// <summary>Inflates one object's bytes, never more than a header promised nor than any commit or tree needs.</summary>
internal static class GitObjectInflater
{
    /// <summary>The most bytes one object may hold. Only commits and trees are read, and none comes near it.</summary>
    public const int MaximumLength = 1 << 28;

    /// <summary>Inflates exactly <paramref name="length"/> bytes from the start of a zlib stream.</summary>
    /// <param name="compressed">The stream, at the first compressed byte.</param>
    /// <param name="length">The length the object's header gave.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="InvalidDataException">The length is not one an object may have, or the stream is malformed or ends before it.</exception>
    public static byte[] Inflate(Stream compressed, long length)
    {
        if ((ulong)length > MaximumLength)
        {
            throw new InvalidDataException($"A git object claims {length} bytes.");
        }

        using ZLibStream zlib = new(compressed, CompressionMode.Decompress, leaveOpen: true);
        byte[] content = ReadUpTo(zlib, (int)length);
        return content.Length == length ? content : throw new InvalidDataException("A git object ends before its length.");
    }

    /// <summary>Reads a stream to its end or to a number of bytes, whichever comes first, taking memory only as the bytes come.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="maximumLength">The most bytes to read.</param>
    /// <returns>The bytes.</returns>
    public static byte[] ReadUpTo(Stream stream, int maximumLength)
    {
        using MemoryStream content = new();
        byte[] buffer = new byte[1 << 14];
        while (content.Length < maximumLength
            && stream.Read(buffer, 0, (int)Math.Min(buffer.Length, maximumLength - content.Length)) is int count and > 0)
        {
            content.Write(buffer, 0, count);
        }

        return content.ToArray();
    }
}
