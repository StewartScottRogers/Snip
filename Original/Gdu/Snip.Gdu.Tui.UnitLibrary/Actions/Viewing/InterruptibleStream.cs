namespace Snip.Gdu.Tui.Actions.Viewing;

/// <summary>
/// A file being viewed, whose reads end when the viewer has been left. A compressed file may be read for minutes without
/// giving any text, so what decompresses it must be stopped where it reads.
/// </summary>
/// <param name="file">The file; disposing this closes it.</param>
/// <param name="isLeft">Whether the viewer has been left.</param>
/// <param name="describe">The text of a failed read.</param>
internal sealed class InterruptibleStream(Stream file, Func<bool> isLeft, Func<Exception, string> describe) : Stream
{
    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanSeek => true;

    /// <inheritdoc/>
    public override bool CanWrite => false;

    /// <inheritdoc/>
    public override long Length => file.Length;

    /// <inheritdoc/>
    public override long Position
    {
        get => file.Position;
        set => file.Position = value;
    }

    /// <inheritdoc/>
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="OperationCanceledException">The viewer has been left.</exception>
    /// <exception cref="ViewedFileException">The system refuses.</exception>
    public override int Read(Span<byte> buffer)
    {
        if (isLeft())
        {
            throw new OperationCanceledException();
        }

        try
        {
            return file.Read(buffer);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw new ViewedFileException(describe(failure));
        }
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => file.Seek(offset, origin);

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        file.Dispose();
        base.Dispose(disposing);
    }
}
