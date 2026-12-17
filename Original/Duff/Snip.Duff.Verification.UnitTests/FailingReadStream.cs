namespace Snip.Duff.Verification;

/// <summary>A readable stream that yields its prefix and then fails with an I/O error.</summary>
internal sealed class FailingReadStream(byte[] prefix) : Stream
{
    private int position;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (position >= prefix.Length)
        {
            throw new IOException("Input/output error");
        }

        int copied = Math.Min(count, prefix.Length - position);
        Array.Copy(prefix, position, buffer, offset, copied);
        position += copied;
        return copied;
    }

    public override void Flush() => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
