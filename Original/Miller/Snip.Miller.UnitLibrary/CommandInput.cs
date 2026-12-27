namespace Snip.Miller;

/// <summary>
/// The standard input of a <c>| command</c> or <c>tee -p</c>, which may end or close its input before it was given everything.
/// <para>
/// mlr 6.24.0 keeps its own copy of the end the command reads from. What the pipe has room for therefore goes in without an error whether or
/// not the command still reads, and the write after that waits, until Go's garbage collector closes the copy two minutes later and the write
/// fails (measured). This stream does the same, but lets go of the copy as soon as a write that has taken <see cref="LongestWait"/> waits
/// for room in the pipe. A command that does read then goes on reading; for one that has gone, the write fails with mlr's error (ADR-0359).
/// A write that is only late, as on a busy computer, is not waiting, and the copy is kept (ADR-0461).
/// </para>
/// </summary>
/// <param name="pipe">The end that is written to, unbuffered.</param>
/// <param name="readEnd">This process's own copy of the end the command reads from.</param>
/// <param name="goneReason">Why a write to a command that has gone fails, in the operating system's words.</param>
/// <param name="clock">Measures how long a write waits.</param>
/// <param name="waitForEnd">Waits for the command to end, once its input is closed.</param>
/// <param name="isWaiting">
/// Tells whether the write under way waits for room in the pipe. Where that cannot be told, it answers <see langword="true"/>, and time
/// alone decides.
/// </param>
internal sealed class CommandInput(Stream pipe, IDisposable readEnd, string goneReason, TimeProvider clock, Action waitForEnd, Func<bool> isWaiting) : Stream
{
    /// <summary>What every pipe has room for: 4,096 bytes on Windows, 65,536 on Linux unless the user has too many pipes. No write waits before that.</summary>
    internal const int SmallestPipe = 4096;

    /// <summary>How long a write may wait for the command to read before it is found out whether the command is still there.</summary>
    internal static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private readonly Lock timing = new();
    private ITimer? waitTimer;
    private bool isTimed;
    private long bytesWritten;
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

    /// <inheritdoc/>
    public override void Flush()
    {
        // Every write goes to the pipe at once.
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => this.Write(buffer.AsSpan(offset, count));

    /// <inheritdoc/>
    /// <exception cref="IOException">The command has gone, and the pipe has no more room; the message is Go's.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        this.bytesWritten += buffer.Length;
        bool mayWait = this.bytesWritten > SmallestPipe;
        if (mayWait)
        {
            this.TimeTheWrite(true);
        }

        try
        {
            pipe.Write(buffer);
        }
        catch (IOException exception)
        {
            throw new IOException($"write |1: {goneReason}", exception);
        }
        finally
        {
            if (mayWait)
            {
                this.TimeTheWrite(false);
            }
        }
    }

    /// <summary>Closes the command's input and waits for the command to end.</summary>
    /// <param name="disposing">Always <see langword="true"/>: a stream has no finalizer.</param>
    protected override void Dispose(bool disposing)
    {
        if (!this.isClosed)
        {
            this.isClosed = true;
            this.waitTimer?.Dispose();
            pipe.Dispose();
            readEnd.Dispose();
            waitForEnd();
        }

        base.Dispose(disposing);
    }

    private void TimeTheWrite(bool isStarting)
    {
        lock (this.timing)
        {
            this.isTimed = isStarting;
            this.waitTimer ??= clock.CreateTimer(_ => this.LetGoIfTheWriteWaits(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            this.waitTimer.Change(isStarting ? LongestWait : Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// Runs once a write has taken <see cref="LongestWait"/>. It may run late, after that write has returned: it then does nothing, and so
    /// never asks about a pipe that is closed. The write does not hold the lock while it writes.
    /// </summary>
    private void LetGoIfTheWriteWaits()
    {
        lock (this.timing)
        {
            if (!this.isTimed)
            {
                return;
            }

            if (!isWaiting())
            {
                this.waitTimer!.Change(LongestWait, Timeout.InfiniteTimeSpan);
            }
            else
            {
                readEnd.Dispose();
            }
        }
    }
}
