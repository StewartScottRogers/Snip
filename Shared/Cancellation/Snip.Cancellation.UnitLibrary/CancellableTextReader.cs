using System.Text;

namespace Snip.Cancellation;

/// <summary>
/// The run's standard input when it is not a stream: text the caller has, or a reader of the caller's own, which may wait for ever and is
/// read through <see cref="CancellableCalls.Call"/>. It is read a block at a time, with a look at the cancellation before each, so one line
/// without end stops too.
/// </summary>
/// <param name="input">The caller's reader, which this never closes.</param>
/// <param name="calls">The run's calls.</param>
internal sealed class CancellableTextReader(TextReader input, CancellableCalls calls) : TextReader
{
    private const int BlockLength = 4096;

    private readonly bool mayWait = input is not StringReader;

    /// <summary>The block. A read that is left behind still writes to it, but the run reads no more then.</summary>
    private readonly char[] block = new char[BlockLength];

    private int next;
    private int end;

    /// <inheritdoc/>
    public override int Peek() => this.HasMore() ? this.block[this.next] : -1;

    /// <inheritdoc/>
    public override int Read() => this.HasMore() ? this.block[this.next++] : -1;

    /// <inheritdoc/>
    public override int Read(char[] buffer, int index, int count) => this.Read(buffer.AsSpan(index, count));

    /// <inheritdoc/>
    public override int Read(Span<char> buffer)
    {
        if (buffer.IsEmpty || !this.HasMore())
        {
            return 0;
        }

        int count = Math.Min(buffer.Length, this.end - this.next);
        this.block.AsSpan(this.next, count).CopyTo(buffer);
        this.next += count;
        return count;
    }

    /// <inheritdoc/>
    public override string? ReadLine()
    {
        if (!this.HasMore())
        {
            return null;
        }

        StringBuilder line = new();
        do
        {
            ReadOnlySpan<char> rest = this.block.AsSpan(this.next, this.end - this.next);
            int length = rest.IndexOfAny('\r', '\n');
            if (length >= 0)
            {
                line.Append(rest[..length]);
                this.next += length;
                this.SkipLineEnding();
                break;
            }

            line.Append(rest);
            this.next = this.end;
        }
        while (this.HasMore());
        return line.ToString();
    }

    private void SkipLineEnding()
    {
        if (this.Read() == '\r' && this.Peek() == '\n')
        {
            this.next++;
        }
    }

    private bool HasMore()
    {
        if (this.next == this.end)
        {
            calls.Cancellation.ThrowIfCancellationRequested();
            this.next = 0;
            this.end = this.mayWait ? calls.Call(this.ReadBlock) : this.ReadBlock();
        }

        return this.next < this.end;
    }

    private int ReadBlock() => input.Read(this.block, 0, BlockLength);
}
