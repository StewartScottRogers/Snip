using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Snip.Miller;

/// <summary>
/// The standard output of a command that is running. Disposed before its end, it closes the pipe, which ends a command that goes on
/// writing, and then stops the command and what it started if they still run. A command whose output ended is left to finish, as mlr leaves it.
/// Once the run is cancelled the command is stopped first: a read that was left behind (ADR-0381) still uses the pipe, and on Linux closing it
/// waits for that read.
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

    /// <summary>How long the end of a command that was stopped is waited for. It takes a moment, unless the system is stuck.</summary>
    private static readonly TimeSpan TimeToEndWhenStopped = TimeSpan.FromSeconds(5);

    private bool hasEnded;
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
        int count = output.Read(buffer);
        this.hasEnded |= count == 0 && !buffer.IsEmpty;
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

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !this.isDisposed)
        {
            this.isDisposed = true;
            if (cancellation.IsCancellationRequested && !waitForEnd(TimeSpan.Zero))
            {
                this.StopQuietly();
                waitForEnd(TimeToEndWhenStopped);
            }

            output.Dispose();
            this.StopUnlessEnded();
        }

        base.Dispose(disposing);
    }

    private void StopUnlessEnded()
    {
        if (this.hasEnded || waitForEnd(TimeToEnd))
        {
            return;
        }

        this.StopQuietly();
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
