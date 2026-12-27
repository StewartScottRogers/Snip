using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO.Pipes;
using System.Runtime.InteropServices;

namespace Snip.Miller;

/// <summary>
/// The written end of a pipe on Linux, which knows whether a write waits for room. A write is first made without waiting; only when the
/// system answers that the pipe takes no more does this stream wait, and <see cref="IsWaiting"/> says so until it can go on (ADR-0461).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Writes to a real pipe through the C library, on Linux only; Snip.Conformance.Miller.IntegrationTests run it.")]
internal sealed class LinuxPipeWriteStream : Stream
{
    // From fcntl.h, poll.h and errno.h on Linux.
    private const int SetStatusFlags = 4;
    private const int WriteOnly = 1;
    private const int DoNotWait = 0x800;
    private const short ReadyToBeWritten = 4;
    private const int InterruptedCall = 4;
    private const int WouldWait = 11;

    private readonly AnonymousPipeServerStream pipe;
    private volatile bool isWaiting;

    /// <summary>Takes over a pipe: from now on a write to its handle never waits by itself.</summary>
    /// <param name="pipe">The pipe, which this stream closes.</param>
    /// <exception cref="IOException">The system refused; the message is its own.</exception>
    public LinuxPipeWriteStream(AnonymousPipeServerStream pipe)
    {
        this.pipe = pipe;
        if (SetFlags(this.Descriptor, SetStatusFlags, WriteOnly | DoNotWait) < 0)
        {
            throw LastError();
        }
    }

    /// <summary>Gets a value indicating whether a write waits for the pipe to take more.</summary>
    public bool IsWaiting => this.isWaiting;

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

    private int Descriptor => (int)this.pipe.SafePipeHandle.DangerousGetHandle();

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
    /// <exception cref="IOException">The pipe cannot be written to, as when nothing has its read end open.</exception>
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        while (!buffer.IsEmpty)
        {
            nint written = WriteBytes(this.Descriptor, in MemoryMarshal.GetReference(buffer), buffer.Length);
            if (written >= 0)
            {
                buffer = buffer[(int)written..];
                continue;
            }

            int error = Marshal.GetLastPInvokeError();
            if (error == WouldWait)
            {
                this.WaitForRoom();
            }
            else if (error != InterruptedCall)
            {
                throw LastError();
            }
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        this.pipe.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>Waits until the pipe takes more, or nothing has its read end open. The next write finds out which.</summary>
    private void WaitForRoom()
    {
        PollDescriptor writeEnd = new() { Descriptor = this.Descriptor, Events = ReadyToBeWritten };
        this.isWaiting = true;
        _ = Poll(ref writeEnd, 1, -1); // Interrupted or not, the write is tried again.
        this.isWaiting = false;
    }

    private static IOException LastError() => new(new Win32Exception(Marshal.GetLastPInvokeError()).Message);

    [StructLayout(LayoutKind.Sequential)]
    private struct PollDescriptor
    {
        public int Descriptor;
        public short Events;
        public short ReturnedEvents;
    }

    [DllImport("libc", EntryPoint = "fcntl", SetLastError = true)]
    private static extern int SetFlags(int descriptor, int command, int flags);

    [DllImport("libc", EntryPoint = "write", SetLastError = true)]
    private static extern nint WriteBytes(int descriptor, in byte bytes, nint count);

    [DllImport("libc", EntryPoint = "poll")]
    private static extern int Poll(ref PollDescriptor descriptors, nuint count, int timeout);
}
