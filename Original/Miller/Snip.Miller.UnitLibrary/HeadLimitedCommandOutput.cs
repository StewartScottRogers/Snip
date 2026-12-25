using Snip.Cancellation;

namespace Snip.Miller;

/// <summary>
/// What a <c>--prepipe</c> command writes, read for no longer than <see cref="LongestReadOn"/> once <c>head</c> ignores every further record, also when the
/// command is silent by then. Without that end a command that never ends would keep the run going, as it keeps mlr 6.24.0 going when it is silent or not
/// the first to be stopped (ADR-0451). The time starts anew for each command, and not before it has written something.
/// </summary>
/// <param name="output">What the command writes. Closing this closes it, also while a read that was given up still waits.</param>
/// <param name="ignoresFurtherRecords">Tells whether the verbs ignore every further record. Once they do, they always do.</param>
/// <param name="clock">Measures the time.</param>
internal sealed class HeadLimitedCommandOutput(Stream output, Func<bool> ignoresFurtherRecords, TimeProvider clock) : Stream
{
    /// <summary>How long a command is read once every further record is ignored.</summary>
    internal static readonly TimeSpan LongestReadOn = TimeSpan.FromSeconds(10);

    private CancellationTokenSource? timeLimit;
    private CancellableCalls? limitedCalls;
    private byte[] room = [];
    private bool hasWritten;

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
    public override int Read(byte[] buffer, int offset, int count) => this.Read(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="CommandOutputLeftException">The time is up. The command is still to be stopped, by closing this.</exception>
    public override int Read(Span<byte> buffer)
    {
        if (this.hasWritten && ignoresFurtherRecords())
        {
            return this.ReadWithinTheTime(buffer);
        }

        int count = output.Read(buffer);
        this.hasWritten |= count > 0;
        return count;
    }

    /// <inheritdoc/>
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>Closes the command's output, which stops the command.</summary>
    /// <param name="disposing">Always <see langword="true"/>: a stream has no finalizer.</param>
    protected override void Dispose(bool disposing)
    {
        output.Dispose();
        this.limitedCalls?.Dispose();
        this.timeLimit?.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>Reads on a thread of its own, into room of its own, because a read that is given up goes on until the command is stopped.</summary>
    private int ReadWithinTheTime(Span<byte> buffer)
    {
        this.timeLimit ??= new CancellationTokenSource(LongestReadOn, clock);
        this.limitedCalls ??= new CancellableCalls(this.timeLimit.Token);
        int most = buffer.Length;
        if (this.room.Length < most)
        {
            this.room = new byte[most];
        }

        int count;
        try
        {
            count = this.limitedCalls.Call(() => output.Read(this.room, 0, most));
        }
        catch (OperationCanceledException exception) when (exception.CancellationToken == this.timeLimit.Token)
        {
            throw new CommandOutputLeftException(exception);
        }

        this.room.AsSpan(0, count).CopyTo(buffer);
        return count;
    }
}
