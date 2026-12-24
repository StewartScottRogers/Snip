namespace Snip.Miller;

/// <summary>A file that is read from its start on, whose failures are worded as Go words them: <c>read x: input/output error</c>.</summary>
/// <param name="file">The open file.</param>
/// <param name="path">Its name, as the user gave it.</param>
/// <param name="reason">Gives the operating system's reason for a failure.</param>
internal sealed class GoReadErrorStream(Stream file, string path, Func<Exception, string> reason) : Stream
{
    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => false;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override void Flush()
    {
        // Nothing is written.
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        try
        {
            return file.Read(buffer, offset, count);
        }
        catch (Exception exception) when (MillerDiskFiles.IsFileFailure(exception))
        {
            throw new IOException($"read {path}: {reason(exception)}", exception);
        }
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            file.Dispose();
        }

        base.Dispose(disposing);
    }
}
