namespace Snip.Cancellation;

/// <summary>A pipe whose other end does nothing: every read, write, flush and close waits until the test lets it go, and says that it has started.</summary>
internal sealed class WaitingStream(bool canWrite = false) : Stream
{
    private readonly ManualResetEventSlim letGo = new();

    /// <summary>Gets what is completed when something waits.</summary>
    public TaskCompletionSource Waits { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets what is completed when the stream has been closed.</summary>
    public TaskCompletionSource Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets or sets what closing throws once it has been let go.</summary>
    public Exception? FailureOnClose { get; set; }

    public override bool CanRead => !canWrite;

    public override bool CanSeek => false;

    public override bool CanWrite => canWrite;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public void LetGo() => this.letGo.Set();

    public override void Flush() => this.Wait();

    public override int Read(byte[] buffer, int offset, int count)
    {
        this.Wait();
        return 0;
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => this.Wait();

    protected override void Dispose(bool disposing)
    {
        if (canWrite)
        {
            this.Wait();
        }

        this.Closed.TrySetResult();
        if (this.FailureOnClose is not null)
        {
            throw this.FailureOnClose;
        }

        base.Dispose(disposing);
    }

    private void Wait()
    {
        this.Waits.TrySetResult();
        this.letGo.Wait();
    }
}
