using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>
/// The real standard output or error. Not a <see cref="FileStream"/> on the descriptor: that writes to a file at a position of its
/// own, so what the shell's next command writes to the same file would overwrite it.
/// </summary>
/// <param name="descriptor">The descriptor.</param>
[ExcludeFromCodeCoverage(Justification = "Writes to the real standard streams; DescriptorStreamTests use a fake.")]
internal sealed class StandardDescriptor(int descriptor) : IDescriptorWriter
{
    private const int InterruptedSystemCall = 4;
    private const int BrokenPipe = 32;
    private const short WriteReady = 4;
    private const int LongestWaitInMilliseconds = 50;

    /// <summary>Standard output.</summary>
    public static readonly StandardDescriptor Output = new(1);

    /// <summary>Standard error.</summary>
    public static readonly StandardDescriptor Error = new(2);

    private static int WouldBlock => OperatingSystem.IsLinux() ? 11 : 35;

    /// <inheritdoc/>
    public int Write(ReadOnlySpan<byte> bytes)
    {
        nint written = Write(descriptor, ref MemoryMarshal.GetReference(bytes), bytes.Length);
        if (written >= 0)
        {
            return (int)written;
        }

        int error = Marshal.GetLastPInvokeError();
        if (error == WouldBlock)
        {
            // Another process left it non-blocking. What the wait says does not matter: the write is tried again.
            PollRequest request = new() { Descriptor = descriptor, Events = WriteReady };
            _ = Poll(ref request, 1, LongestWaitInMilliseconds);
            return 0;
        }

        return error switch
        {
            InterruptedSystemCall => 0,
            BrokenPipe => bytes.Length, // Its reader has gone; as .NET's console streams, the rest is dropped.
            _ => throw new IOException(Marshal.GetPInvokeErrorMessage(error), error),
        };
    }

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
