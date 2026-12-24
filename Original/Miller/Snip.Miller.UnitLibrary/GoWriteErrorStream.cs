namespace Snip.Miller;

/// <summary>A file that is written, whose failures, such as a full disk, are worded as Go words them: <c>write x: no space left on device</c>.</summary>
/// <param name="file">The open file.</param>
/// <param name="path">Its name, as the user gave it.</param>
/// <param name="reason">Gives the operating system's reason for a failure.</param>
internal sealed class GoWriteErrorStream(Stream file, string path, Func<Exception, string> reason) : Stream
{
    /// <inheritdoc/>
    public override bool CanRead => false;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => true;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override void Flush() => this.Attempt(file.Flush);

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => this.Attempt(() => file.Write(buffer, offset, count));

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.Attempt(file.Dispose);
        }

        base.Dispose(disposing);
    }

    private void Attempt(Action write)
    {
        try
        {
            write();
        }
        catch (IOException exception)
        {
            throw new IOException($"write {path}: {reason(exception)}", exception);
        }
    }
}
