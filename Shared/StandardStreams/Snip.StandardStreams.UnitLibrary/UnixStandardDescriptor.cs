using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.StandardStreams;

/// <summary>
/// A real standard stream off Windows, through libc. Not a <see cref="FileStream"/> on the descriptor: that reads and writes a file
/// at a position of its own, so what the shell's next command writes to the same file would overwrite it.
/// </summary>
/// <param name="descriptor">The descriptor.</param>
/// <param name="saysReaderHasGone">
/// Whether writing to a pipe whose reader has gone fails with an <see cref="OutputPipeClosedException"/>; otherwise the bytes are dropped.
/// </param>
[ExcludeFromCodeCoverage(Justification = "Reads and writes the real standard streams; DescriptorStreamTests use a fake.")]
internal sealed class UnixStandardDescriptor(int descriptor, bool saysReaderHasGone) : IStandardDescriptor
{
    private const int InterruptedSystemCall = 4;
    private const int BrokenPipe = 32;
    private const short ReadReady = 1;
    private const short WriteReady = 4;
    private const int LongestWaitInMilliseconds = 50;

    /// <summary>Standard input.</summary>
    public static readonly UnixStandardDescriptor Input = new(0, saysReaderHasGone: false);

    /// <summary>Standard output.</summary>
    public static readonly UnixStandardDescriptor Output = new(1, saysReaderHasGone: true);

    /// <summary>Standard error.</summary>
    public static readonly UnixStandardDescriptor Error = new(2, saysReaderHasGone: false);

    private static int WouldBlock => OperatingSystem.IsLinux() ? 11 : 35;

    /// <inheritdoc/>
    public int? Read(Span<byte> buffer)
    {
        nint count = Read(descriptor, ref MemoryMarshal.GetReference(buffer), buffer.Length);
        if (count >= 0)
        {
            return (int)count;
        }

        int error = Marshal.GetLastPInvokeError();
        WaitOrThrow(error, ReadReady);
        return null;
    }

    /// <inheritdoc/>
    public int Write(ReadOnlySpan<byte> bytes)
    {
        nint written = Write(descriptor, ref MemoryMarshal.GetReference(bytes), bytes.Length);
        if (written >= 0)
        {
            return (int)written;
        }

        int error = Marshal.GetLastPInvokeError();
        if (error == BrokenPipe)
        {
            return saysReaderHasGone ? throw new OutputPipeClosedException(Marshal.GetPInvokeErrorMessage(error)) : bytes.Length;
        }

        WaitOrThrow(error, WriteReady);
        return 0;
    }

    // Returns when the call that failed is worth trying again.
    private void WaitOrThrow(int error, short readiness)
    {
        if (error == WouldBlock)
        {
            // Another process left it non-blocking. What the wait says does not matter: the call is tried again.
            PollRequest request = new() { Descriptor = descriptor, Events = readiness };
            _ = Poll(ref request, 1, LongestWaitInMilliseconds);
            return;
        }

        if (error != InterruptedSystemCall)
        {
            throw new IOException(Marshal.GetPInvokeErrorMessage(error), error);
        }
    }

    [DllImport("libc", EntryPoint = "read", SetLastError = true)]
    private static extern nint Read(int descriptor, ref byte bytes, nint count);

    [DllImport("libc", EntryPoint = "write", SetLastError = true)]
    private static extern nint Write(int descriptor, ref byte bytes, nint count);

    // The count is nfds_t, which is wider on Linux than on macOS; a register holds either.
    [DllImport("libc", EntryPoint = "poll", SetLastError = true)]
    private static extern int Poll(ref PollRequest requests, nuint count, int timeoutInMilliseconds);

    /// <summary><c>struct pollfd</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PollRequest
    {
        public int Descriptor;
        public short Events;
        public short ReturnedEvents;
    }
}
