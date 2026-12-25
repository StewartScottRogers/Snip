using System.Text;

namespace Snip.Miller;

/// <summary>What a command writes that then goes on without writing or ending: a read waits until this is closed, as it does when the command is stopped.</summary>
/// <param name="text">What the command writes first.</param>
/// <param name="onSilence">Called by the read that then waits.</param>
internal sealed class SilentAfter(string text, Action onSilence) : MemoryStream(Encoding.UTF8.GetBytes(text))
{
    private readonly TaskCompletionSource isWaitedFor = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource isDisposed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets a task that ends once a read waits.</summary>
    public Task IsWaitedFor => this.isWaitedFor.Task;

    /// <summary>Gets a value indicating whether the command was stopped.</summary>
    public bool IsDisposed => this.isDisposed.Task.IsCompleted;

    public override int Read(byte[] buffer, int offset, int count) => this.Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        if (this.Position < this.Length)
        {
            byte[] read = new byte[buffer.Length];
            int count = base.Read(read, 0, read.Length);
            read.AsSpan(0, count).CopyTo(buffer);
            return count;
        }

        this.isWaitedFor.TrySetResult();
        onSilence();
        this.isDisposed.Task.GetAwaiter().GetResult();
        return 0;
    }

    protected override void Dispose(bool disposing)
    {
        this.isDisposed.TrySetResult();
        base.Dispose(disposing);
    }
}
