using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Snip.Miller;

/// <summary>
/// The standard output of a command that is running. Disposed before its end, it closes the pipe, which ends a command that goes on
/// writing, and then stops the command and what it started if they still run. A command whose output ended has <see cref="TimeToFinish"/> for the rest of its work
/// (ADR-0451). Once the run is cancelled, or when a read was left behind (ADR-0381), the command is stopped first: that read still uses the pipe,
/// and on Linux closing it waits for that read.
/// </summary>
/// <param name="output">What the command writes.</param>
/// <param name="waitForEnd">Waits no longer than a time for the command to end, and tells whether it has.</param>
/// <param name="stop">Stops the command and every process it started.</param>
/// <param name="cancellation">The run's cancellation.</param>
[ExcludeFromCodeCoverage(Justification = "Reads from and stops a real child process; Snip.Conformance.Miller.IntegrationTests run it.")]
internal sealed class StartedCommandOutput(Stream output, Func<TimeSpan, bool> waitForEnd, Action stop, CancellationToken cancellation) : Stream
{
    /// <summary>How long a command may take to end by itself once nothing reads its output.</summary>
    private static readonly TimeSpan TimeToEnd = TimeSpan.FromMilliseconds(500);

    /// <summary>How long a command may go on once it has closed its output. Nearly every command closes it by ending.</summary>
    private static readonly TimeSpan TimeToFinish = TimeSpan.FromSeconds(10);

    /// <summary>How long a cancelled run may go unnoticed while a command finishes.</summary>
    private static readonly TimeSpan TimeBetweenLooks = TimeSpan.FromMilliseconds(100);

    /// <summary>How long the pipe may take to close. It takes a moment, unless a program that left the command's process tree still has it.</summary>
    private static readonly TimeSpan TimeToClose = TimeSpan.FromMilliseconds(500);

    /// <summary>How long the end of a command that was stopped is waited for. It takes a moment, unless the system is stuck.</summary>
    private static readonly TimeSpan TimeToEndWhenStopped = TimeSpan.FromSeconds(5);

    private volatile bool isBeingRead;
    private volatile bool hasEnded;
    private bool isDisposed;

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
    public override int Read(Span<byte> buffer)
    {
        this.isBeingRead = true;
        try
        {
            int count = output.Read(buffer);
            this.hasEnded |= count == 0 && !buffer.IsEmpty;
            return count;
        }
        finally
        {
            this.isBeingRead = false;
        }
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

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !this.isDisposed)
        {
            this.isDisposed = true;
            bool readIsLeftBehind = this.isBeingRead;
            if ((readIsLeftBehind || cancellation.IsCancellationRequested) && !waitForEnd(TimeSpan.Zero))
            {
                this.StopQuietly();
                waitForEnd(TimeToEndWhenStopped);
            }

            this.CloseOutput(readIsLeftBehind);
            this.StopUnlessEnded();
        }

        base.Dispose(disposing);
    }

    private void CloseOutput(bool readIsLeftBehind)
    {
        if (!readIsLeftBehind)
        {
            output.Dispose();
            return;
        }

        Thread closing = new(output.Dispose) { IsBackground = true };
        closing.Start();
        closing.Join(TimeToClose);
    }

    private void StopUnlessEnded()
    {
        if (!(this.hasEnded ? this.Finishes() : waitForEnd(TimeToEnd)))
        {
            this.StopQuietly();
        }
    }

    private bool Finishes()
    {
        long start = Stopwatch.GetTimestamp();
        while (!cancellation.IsCancellationRequested && Stopwatch.GetElapsedTime(start) < TimeToFinish)
        {
            if (waitForEnd(TimeBetweenLooks))
            {
                return true;
            }
        }

        return waitForEnd(TimeSpan.Zero);
    }

    private void StopQuietly()
    {
        try
        {
            stop();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or AggregateException)
        {
            // It ended by itself meanwhile.
        }
    }
}
