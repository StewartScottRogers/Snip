using Snip.Ripgrep.Options.Flags;
using Snip.StandardStreams;

namespace Snip.Ripgrep.Searching;

/// <summary>
/// Holds output back as rg 16.0.0 does: until the next write does not fit in 8 KiB, or line by line. What a run prints and
/// how it exits when the reader of a pipe has gone or the disk is full depend on it, because ripgrep only then notices (ADR-0317,
/// ADR-0599). What could not be written for another reason than a gone reader stays held, as in Rust's <c>BufWriter</c>.
/// </summary>
/// <param name="inner">Standard output; it is left open.</param>
/// <param name="mode">When to write; <see cref="RipgrepBufferMode.Auto"/> holds back blocks, but not while standard input is waited for.</param>
internal sealed class HeldOutputStream(Stream inner, RipgrepBufferMode mode) : Stream
{
    /// <summary>The most bytes held back, as in Rust's <c>BufWriter</c>.</summary>
    internal const int Capacity = 8 * 1024;

    private readonly byte[] held = new byte[Capacity];
    private int count;
    private int sent;
    private IOException? readerGone;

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
    /// <exception cref="OutputGoneException">The reader of standard output has gone.</exception>
    /// <exception cref="OutputUnwritableException">Standard output cannot be written to, as on a full disk.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        int lines = mode == RipgrepBufferMode.Line ? buffer.LastIndexOf((byte)'\n') + 1 : 0;
        if (lines > 0)
        {
            Hold(buffer[..lines]);
            Flush();
        }

        Hold(buffer[lines..]);
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

    /// <summary>
    /// Writes what is held back before a read of standard input, which may take for ever. ripgrep does not, so
    /// <c>--block-buffered</c> turns it off, and a failure is only told by the write that ripgrep would have made.
    /// </summary>
    public void SendBeforeWaiting()
    {
        if (mode == RipgrepBufferMode.Block || readerGone is not null)
        {
            return;
        }

        try
        {
            SendHeld();
        }
        catch (OutputWriteFailedException)
        {
            // It stays held, and the write that ripgrep would have made tells of it.
        }
        catch (IOException gone)
        {
            readerGone = gone;
        }
    }

    /// <inheritdoc/>
    /// <exception cref="OutputGoneException">The reader of standard output has gone.</exception>
    /// <exception cref="OutputUnwritableException">Standard output cannot be written to, as on a full disk.</exception>
    public override void Flush()
    {
        WriteOrThrow([]);
        count = 0;
        sent = 0;
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    private void Hold(ReadOnlySpan<byte> bytes)
    {
        if (count + bytes.Length > Capacity)
        {
            Flush();
        }

        if (bytes.Length > Capacity)
        {
            WriteOrThrow(bytes);
        }
        else
        {
            bytes.CopyTo(held.AsSpan(count));
            count += bytes.Length;
        }
    }

    /// <summary>Writes what is held and not sent yet, then <paramref name="bytes"/>.</summary>
    private void WriteOrThrow(ReadOnlySpan<byte> bytes)
    {
        if (readerGone is not null)
        {
            throw new OutputGoneException(readerGone);
        }

        try
        {
            SendHeld();
            Send(bytes);
        }
        catch (OutputWriteFailedException failure)
        {
            throw new OutputUnwritableException(failure);
        }
        catch (IOException gone)
        {
            readerGone = gone;
            throw new OutputGoneException(gone);
        }
    }

    private void SendHeld()
    {
        Send(held.AsSpan(sent, count - sent));
        sent = count;
    }

    private void Send(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > 0)
        {
            inner.Write(bytes);
            inner.Flush();
        }
    }
}
