namespace Snip.Csvkit.Arguments.Input.Decompression;

/// <summary>
/// The compressed body of one <c>.gz</c> member, given to the inflater in small blocks and, from a chosen place on, byte by
/// byte. An inflater asks for more only when it has used all it was given, so a body that ends after a single byte ends
/// exactly there; one that ends within a longer block ends somewhere inside it.
/// </summary>
/// <param name="file">The whole file.</param>
/// <param name="start">Where the body starts.</param>
/// <param name="byteByByteFrom">Where in the file to start giving single bytes.</param>
internal sealed class GzipMemberBody(byte[] file, int start, int byteByByteFrom) : MemoryStream(file, start, file.Length - start, writable: false)
{
    /// <summary>The longest block. A small one keeps short the part of a body that is read byte by byte, which is slow.</summary>
    internal const int BlockSize = 512;

    private readonly int start = start;
    private int lastCount;

    /// <summary>Gets a value indicating that the stream cannot seek, so that no inflater moves its position.</summary>
    public override bool CanSeek => false;

    /// <summary>Gets where in the file the next block starts.</summary>
    internal int FilePosition => start + (int)Position;

    /// <summary>Gets where in the file the last block given starts.</summary>
    internal int LastBlockStart => FilePosition - lastCount;

    /// <summary>Gets a value indicating whether the last block was one byte, so that a finished inflater used all of it.</summary>
    internal bool IsEndExact => lastCount == 1;

    /// <summary>Gets a value indicating whether more was asked for than the file holds.</summary>
    internal bool HasRunOut { get; private set; }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        int block = Math.Clamp(byteByByteFrom - FilePosition, 1, BlockSize);
        lastCount = base.Read(buffer, offset, Math.Min(count, block));
        HasRunOut = lastCount == 0;
        return lastCount;
    }
}
