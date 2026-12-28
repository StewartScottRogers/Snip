using System.Text;

namespace Snip.Bat.Pager.Builtin;

/// <summary>What is printed to the builtin pager while it runs: written on one thread, taken as text on another. A writer ahead of the
/// pager waits for it, so that each look at the keys comes soon however fast an endless input arrives.</summary>
internal sealed class PagedBytes : Stream
{
    /// <summary>The bytes that may wait to be taken before a write waits.</summary>
    internal const int Limit = 64 * 1024;

    private readonly object gate = new();
    private readonly MemoryStream waiting = new();
    private readonly Decoder decoder = Encoding.UTF8.GetDecoder();
    private bool isClosed;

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

    /// <summary>Takes what was written since the last call. A character cut in two waits for its other bytes.</summary>
    /// <returns>The text, or empty.</returns>
    public string Take()
    {
        lock (gate)
        {
            ReadOnlySpan<byte> bytes = waiting.GetBuffer().AsSpan(0, (int)waiting.Length);
            char[] text = new char[decoder.GetCharCount(bytes, flush: false)];
            _ = decoder.GetChars(bytes, text, flush: false);
            waiting.SetLength(0);
            Monitor.PulseAll(gate);
            return new string(text);
        }
    }

    /// <summary>Takes no more: every write from now on fails, as writing to a pager that has quit does.</summary>
    public void Refuse()
    {
        lock (gate)
        {
            isClosed = true;
            Monitor.PulseAll(gate);
        }
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        lock (gate)
        {
            while (!isClosed && waiting.Length >= Limit)
            {
                Monitor.Wait(gate);
            }

            if (isClosed)
            {
                throw new IOException("The pager has quit.");
            }

            waiting.Write(buffer);
        }
    }

    /// <inheritdoc/>
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();
}
